using System.Linq;
using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 판과 판 사이에 이어지는 진행: 샘플로 장비를 해금하고, 판의 결과(샘플, 찾은 기록, 승리)를 더한다.
    public class ProgressTests
    {
        static Progress WithSamples(int samples) => Progress.FromData(new ProgressData { samples = samples });

        [Test]
        public void Unlock_spends_samples_and_raises_the_level()
        {
            var progress = WithSamples(100);
            Assert.IsTrue(progress.TryUnlock(UnlockId.ArmoredVest));
            Assert.AreEqual(50, progress.Samples);
            Assert.AreEqual(1, progress.Level(UnlockId.ArmoredVest));
            Assert.AreEqual(100, progress.NextCost(UnlockId.ArmoredVest));
        }

        [Test]
        public void Unlock_without_enough_samples_changes_nothing()
        {
            var progress = WithSamples(49);
            Assert.IsFalse(progress.TryUnlock(UnlockId.ArmoredVest));
            Assert.AreEqual(49, progress.Samples);
            Assert.AreEqual(0, progress.Level(UnlockId.ArmoredVest));
        }

        [Test]
        public void Maxed_unlock_has_no_next_cost()
        {
            var progress = WithSamples(1000);
            for (int i = 0; i < 3; i++) Assert.IsTrue(progress.TryUnlock(UnlockId.ArmoredVest));
            Assert.AreEqual(-1, progress.NextCost(UnlockId.ArmoredVest));
            Assert.IsFalse(progress.TryUnlock(UnlockId.ArmoredVest));
            Assert.AreEqual(1000 - 50 - 100 - 150, progress.Samples);
        }

        // 5~8번째 도전에 엔딩(설계 5절): 해금을 다 사는 데 1,000, 핵심 해금(방탄복 1단계 + 보조 추진기)은 200.
        [Test]
        public void Unlock_costs_total_1000()
        {
            Assert.AreEqual(1000, UnlockCatalog.All.Sum(unlock => unlock.Costs.Sum()));
        }

        [Test]
        public void Core_unlocks_are_cheap()
        {
            CollectionAssert.AreEqual(new[] { 50, 100, 150 }, UnlockCatalog.Get(UnlockId.ArmoredVest).Costs);
            CollectionAssert.AreEqual(new[] { 150 }, UnlockCatalog.Get(UnlockId.AuxThruster).Costs);
        }

        [Test]
        public void Loadout_follows_the_unlock_levels()
        {
            var progress = WithSamples(5000);
            progress.TryUnlock(UnlockId.ArmoredVest);
            progress.TryUnlock(UnlockId.ArmoredVest);
            progress.TryUnlock(UnlockId.AuxThruster);
            progress.TryUnlock(UnlockId.Resupply);
            progress.TryUnlock(UnlockId.CarryShotgun);
            var loadout = progress.Loadout;
            Assert.AreEqual(40, loadout.MaxHealthBonus);
            Assert.AreEqual(1, loadout.ExtraDashCharges);
            Assert.AreEqual(1, loadout.Rerolls);
            Assert.IsTrue(loadout.StartWithShotgun);
            Assert.IsFalse(loadout.StartWithLauncher);
            Assert.IsFalse(loadout.AdvanceSupply);
        }

        [Test]
        public void RecordRun_adds_samples_records_and_a_sortie()
        {
            var progress = new Progress();
            progress.RecordRun(new RunResult { Samples = 37, Records = new[] { 1, 2 }, Depth = 4 });
            Assert.AreEqual(37, progress.Samples);
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, progress.FoundRecords.ToArray());
            Assert.AreEqual(1, progress.Sorties);
            Assert.IsFalse(progress.EndingSeen);
            Assert.AreEqual(0f, progress.BestClearSeconds);
            progress.RecordRun(new RunResult { Samples = 3, Records = new[] { 2, 3 }, Depth = 2 });
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, progress.FoundRecords.ToArray());
            Assert.AreEqual(40, progress.Samples);
            Assert.AreEqual(2, progress.Sorties);
        }

        [Test]
        public void Won_run_marks_the_ending_and_keeps_the_best_time()
        {
            var progress = new Progress();
            progress.RecordRun(new RunResult { Won = true, Seconds = 900f, Depth = 10 });
            Assert.IsTrue(progress.EndingSeen);
            Assert.AreEqual(900f, progress.BestClearSeconds);
            progress.RecordRun(new RunResult { Won = true, Seconds = 1000f, Depth = 10 });
            Assert.AreEqual(900f, progress.BestClearSeconds);
            progress.RecordRun(new RunResult { Won = false, Seconds = 100f, Depth = 3 });
            Assert.AreEqual(900f, progress.BestClearSeconds);           // 진 판은 기록이 아니다
            progress.RecordRun(new RunResult { Won = true, Seconds = 800f, Depth = 10 });
            Assert.AreEqual(800f, progress.BestClearSeconds);
        }

        [Test]
        public void FromData_repairs_bad_values()
        {
            var levels = new int[UnlockCatalog.All.Count + 2];
            levels[(int)UnlockId.ArmoredVest] = 9;
            levels[(int)UnlockId.AuxThruster] = -1;
            var progress = Progress.FromData(new ProgressData
            {
                samples = -5,
                unlockLevels = levels,
                foundRecords = new[] { 0, 13, 3, 3 },
                sorties = -2,
                bestClearSeconds = -1f,
            });
            Assert.AreEqual(0, progress.Samples);
            Assert.AreEqual(3, progress.Level(UnlockId.ArmoredVest));
            Assert.AreEqual(0, progress.Level(UnlockId.AuxThruster));
            CollectionAssert.AreEquivalent(new[] { 3 }, progress.FoundRecords.ToArray());
            Assert.AreEqual(0, progress.Sorties);
            Assert.AreEqual(0f, progress.BestClearSeconds);

            var fresh = Progress.FromData(null);
            Assert.AreEqual(0, fresh.Samples);
            Assert.AreEqual(0, fresh.Level(UnlockId.Resupply));
            Assert.AreEqual(0, Progress.FromData(new ProgressData { unlockLevels = new[] { 1 } }).Level(UnlockId.Resupply));
        }

        [Test]
        public void Data_round_trip_keeps_everything()
        {
            var progress = WithSamples(1000);
            progress.TryUnlock(UnlockId.CarryLauncher);
            progress.TryUnlock(UnlockId.ArmoredVest);
            progress.RecordRun(new RunResult { Samples = 12, Records = new[] { 5, 1 }, Won = true, Seconds = 1100f, Depth = 10 });
            var copy = Progress.FromData(progress.ToData());
            Assert.AreEqual(progress.Samples, copy.Samples);
            Assert.AreEqual(1, copy.Level(UnlockId.CarryLauncher));
            Assert.AreEqual(1, copy.Level(UnlockId.ArmoredVest));
            CollectionAssert.AreEquivalent(new[] { 1, 5 }, copy.FoundRecords.ToArray());
            Assert.AreEqual(1, copy.Sorties);
            Assert.IsTrue(copy.EndingSeen);
            Assert.AreEqual(1100f, copy.BestClearSeconds);
        }

        // 같은 파일을 두 곳이 쓸 때 합치기: 이쪽에서 바뀐 만큼만 파일의 진행에 더하고, 범위를 넘는 값은 고친다.
        [Test]
        public void Merge_adds_only_this_sides_changes_and_fixes_out_of_range_values()
        {
            var before = new ProgressData { samples = 300, sorties = 4, unlockLevels = new[] { 1, 0, 0, 0, 0, 0 }, foundRecords = new[] { 1 } };
            // 다른 쪽: 유탄 발사기 휴대(200)를 사고 판을 하나 끝냈다(기록 5, 엔딩, 완주 300초)
            var onDisk = new ProgressData
            {
                samples = 120, sorties = 5, unlockLevels = new[] { 1, 0, 0, 1, 0, 0 }, foundRecords = new[] { 1, 5 },
                endingSeen = true, bestClearSeconds = 300f,
            };
            // 이쪽: 같은 유탄 발사기 휴대(200)와 방탄복 2단계(100)를 사고 기록 2를 찾았다. 완주 250초
            var now = new ProgressData
            {
                samples = 0, sorties = 5, unlockLevels = new[] { 2, 0, 0, 1, 0, 0 }, foundRecords = new[] { 1, 2 },
                bestClearSeconds = 250f,
            };
            var merged = Progress.Merge(onDisk, before, now);
            Assert.AreEqual(0, merged.samples);                              // 120 - 300 → 음수는 0
            Assert.AreEqual(6, merged.sorties);
            Assert.AreEqual(new[] { 2, 0, 0, 1, 0, 0 }, merged.unlockLevels); // 양쪽이 산 한 단계짜리는 최고 단계(1)에서 멈춘다
            Assert.AreEqual(new[] { 1, 2, 5 }, merged.foundRecords);
            Assert.IsTrue(merged.endingSeen);
            Assert.AreEqual(250f, merged.bestClearSeconds);
        }

        [Test]
        public void Catalog_lists_six_unlocks_in_id_order()
        {
            Assert.AreEqual(6, UnlockCatalog.All.Count);
            for (int i = 0; i < UnlockCatalog.All.Count; i++) Assert.AreEqual((UnlockId)i, UnlockCatalog.All[i].Id);
            Assert.AreEqual(new[] { 50, 100, 150 }, UnlockCatalog.Get(UnlockId.ArmoredVest).Costs);
            Assert.AreEqual("강화 방탄복", UnlockCatalog.Get(UnlockId.ArmoredVest).Title);
        }
    }
}
