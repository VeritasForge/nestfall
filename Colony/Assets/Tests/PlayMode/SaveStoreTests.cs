using System;
using System.IO;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;

namespace Colony.Game.Tests
{
    // 저장 파일: 없으면 처음 상태, 저장한 것은 그대로 읽힌다. 임시 파일에 다 쓴 뒤에만 바꿔 넣어
    // 저장 도중에 꺼져도 옛 파일이 남는다. 깨진 파일은 처음 상태로 시작하고 이름을 바꿔 남긴다.
    // 검사는 임시 폴더만 쓴다(Jay의 저장 파일을 건드리지 않는다).
    public class SaveStoreTests
    {
        string _folder;
        string _path;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "save-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _path = Path.Combine(_folder, SaveStore.FileName);
        }

        [TearDown]
        public void TearDown()
        {
            SaveStore.Default = null;
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        static Progress Sample()
        {
            var progress = Progress.FromData(new ProgressData { samples = 500 });
            progress.TryUnlock(UnlockId.ArmoredVest);
            progress.RecordRun(new RunResult { Samples = 20, Records = new[] { 2 }, Depth = 5 });
            return progress;
        }

        // 두 곳(에디터의 ▶와 만든 앱)이 같은 파일을 쓸 때, 늦게 저장하는 쪽이 그 사이 다른 쪽이 저장한 것을 지우지 않는다
        // (2026-12-20: 앱에서 산 장비가, 그 전에 시작해 둔 에디터의 판이 끝나며 사라졌다).
        [Test]
        public void Late_run_end_keeps_what_the_other_side_bought()
        {
            new SaveStore(_path).Save(Progress.FromData(new ProgressData { samples = 300, sorties = 5 }));
            var runSide = new SaveStore(_path);
            var running = runSide.Load();                                   // 판을 시작하며 읽어 둔다
            var shipSide = new SaveStore(_path);
            var shopping = shipSide.Load();
            Assert.IsTrue(shopping.TryUnlock(UnlockId.CarryShotgun));       // 그 사이 다른 쪽에서 산다(샘플 100)
            shipSide.SaveChanges(shopping);

            running.RecordRun(new RunResult { Samples = 27, Records = new[] { 3 } });
            runSide.SaveChanges(running);                                   // 옛 진행을 들고 있던 판이 끝난다

            var saved = new SaveStore(_path).Load();
            Assert.AreEqual(1, saved.Level(UnlockId.CarryShotgun), "다른 쪽에서 산 장비가 남는다");
            Assert.AreEqual(227, saved.Samples);                            // 300 - 100 + 27
            Assert.AreEqual(6, saved.Sorties);
            CollectionAssert.Contains(saved.FoundRecords, 3);
        }

        [Test]
        public void Late_purchase_keeps_the_runs_the_other_side_finished()
        {
            new SaveStore(_path).Save(Progress.FromData(new ProgressData { samples = 200, sorties = 5 }));
            var shipSide = new SaveStore(_path);
            var shopping = shipSide.Load();                                 // 수송선에 서 있다
            var runSide = new SaveStore(_path);
            var running = runSide.Load();
            running.RecordRun(new RunResult { Samples = 40, Records = new[] { 7 } });
            runSide.SaveChanges(running);                                   // 그 사이 다른 쪽에서 판이 끝난다

            Assert.IsTrue(shopping.TryUnlock(UnlockId.ArmoredVest));        // 샘플 50
            shipSide.SaveChanges(shopping);

            var saved = new SaveStore(_path).Load();
            Assert.AreEqual(6, saved.Sorties, "다른 쪽에서 끝난 판이 남는다");
            Assert.AreEqual(190, saved.Samples);                            // 200 + 40 - 50
            Assert.AreEqual(1, saved.Level(UnlockId.ArmoredVest));
            CollectionAssert.Contains(saved.FoundRecords, 7);
        }

        // 같은 쪽이 이어서 두 번 저장하면 새로 바뀐 것만 더한다(앞에 더한 것을 또 더하지 않는다).
        [Test]
        public void Saving_changes_twice_adds_each_change_once()
        {
            new SaveStore(_path).Save(Progress.FromData(new ProgressData { samples = 200, sorties = 5 }));
            var store = new SaveStore(_path);
            var progress = store.Load();
            Assert.IsTrue(progress.TryUnlock(UnlockId.ArmoredVest));        // 50
            store.SaveChanges(progress);
            Assert.IsTrue(progress.TryUnlock(UnlockId.ArmoredVest));        // 100
            store.SaveChanges(progress);
            var saved = new SaveStore(_path).Load();
            Assert.AreEqual(50, saved.Samples);
            Assert.AreEqual(2, saved.Level(UnlockId.ArmoredVest));
            Assert.AreEqual(5, saved.Sorties);
        }

        // 파일이 아직 없으면(처음 판) 가진 진행을 그대로 쓴다.
        [Test]
        public void Saving_changes_without_a_file_writes_everything()
        {
            var store = new SaveStore(_path);
            var progress = store.Load();
            progress.RecordRun(new RunResult { Samples = 12, Records = new[] { 1 } });
            store.SaveChanges(progress);
            var saved = new SaveStore(_path).Load();
            Assert.AreEqual(12, saved.Samples);
            Assert.AreEqual(1, saved.Sorties);
        }

        [Test]
        public void Missing_file_loads_a_fresh_progress()
        {
            var progress = new SaveStore(_path).Load();
            Assert.AreEqual(0, progress.Samples);
            Assert.AreEqual(0, progress.Sorties);
        }

        [Test]
        public void Saved_progress_loads_back()
        {
            new SaveStore(_path).Save(Sample());
            var loaded = new SaveStore(_path).Load();
            Assert.AreEqual(500 - 50 + 20, loaded.Samples);
            Assert.AreEqual(1, loaded.Level(UnlockId.ArmoredVest));
            CollectionAssert.AreEquivalent(new[] { 2 }, loaded.FoundRecords);
            Assert.AreEqual(1, loaded.Sorties);
        }

        [Test]
        public void Save_writes_a_temp_file_then_replaces()
        {
            var store = new SaveStore(_path);
            store.Save(Sample());
            Assert.IsTrue(File.Exists(_path));
            Assert.IsFalse(File.Exists(_path + ".tmp"));
            File.WriteAllText(_path + ".tmp", "{\"samples\":");        // 임시 파일을 쓰다 꺼진 상태
            Assert.AreEqual(470, store.Load().Samples);                   // 옛 파일이 그대로 읽힌다
            store.Save(Progress.FromData(new ProgressData { samples = 7 }));
            Assert.AreEqual(7, store.Load().Samples);
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }

        [Test]
        public void Broken_file_starts_fresh_and_is_kept_aside()
        {
            File.WriteAllText(_path, "{깨짐");
            var progress = new SaveStore(_path).Load();
            Assert.AreEqual(0, progress.Samples);
            Assert.IsFalse(File.Exists(_path));
            Assert.AreEqual(1, Directory.GetFiles(_folder, "progress.broken-*.json").Length);
        }

        [Test]
        public void Empty_file_is_broken_too()
        {
            File.WriteAllText(_path, "");
            Assert.AreEqual(0, new SaveStore(_path).Load().Samples);
            Assert.AreEqual(1, Directory.GetFiles(_folder, "progress.broken-*.json").Length);
        }

        [Test]
        public void Default_store_is_reset_when_play_starts()
        {
            SaveStore.Default = new SaveStore(_path);
            SaveStore.ResetOnPlay();
            Assert.AreEqual(Path.Combine(Application.persistentDataPath, SaveStore.FileName), SaveStore.Default.Path);
        }

        static void Chmod(string mode, string path)
        {
            using (var process = System.Diagnostics.Process.Start("/bin/chmod", mode + " \"" + path + "\"")) process.WaitForExit();
        }

        [Test]
        public void Unreadable_file_is_left_alone_and_not_overwritten()
        {
            new SaveStore(_path).Save(Sample());
            string before = File.ReadAllText(_path);
            Chmod("000", _path);                                          // 백업 프로그램이 잠깐 잠근 것처럼 읽을 수 없게
            try
            {
                var store = new SaveStore(_path);
                Assert.AreEqual(0, store.Load().Samples);
                Assert.AreEqual(0, Directory.GetFiles(_folder, "progress.broken-*.json").Length);   // 깨진 파일로 치우지 않는다
                store.Save(Progress.FromData(new ProgressData { samples = 1 }));                   // 읽지 못한 파일을 덮어쓰지 않는다
            }
            finally
            {
                Chmod("644", _path);
            }
            Assert.AreEqual(before, File.ReadAllText(_path));
        }

        [Test]
        public void Broken_file_that_cannot_be_moved_is_left_alone()
        {
            File.WriteAllText(_path, "{깨짐");
            Chmod("555", _folder);                                        // 폴더에 쓸 수 없어 이름을 바꿀 수 없다
            try
            {
                var store = new SaveStore(_path);
                Assert.AreEqual(0, store.Load().Samples);                 // 예외 없이 처음 상태
                Assert.DoesNotThrow(() => store.Save(Progress.FromData(new ProgressData { samples = 1 })));
            }
            finally
            {
                Chmod("755", _folder);
            }
            Assert.AreEqual("{깨짐", File.ReadAllText(_path));
        }

        // 처음부터 다시 전에 지금 진행을 같은 폴더에 복사해 둔다.
        [Test]
        public void Backup_copies_the_file()
        {
            new SaveStore(_path).Save(Sample());
            string backup = new SaveStore(_path).Backup(new DateTime(2026, 12, 15, 21, 4, 5));
            StringAssert.IsMatch(@"^progress\.backup-\d{8}-\d{6}\.json$", Path.GetFileName(backup));
            Assert.AreEqual(File.ReadAllText(_path), File.ReadAllText(backup));
        }

        [Test]
        public void Backup_without_a_file_returns_null()
        {
            Assert.IsNull(new SaveStore(_path).Backup(DateTime.Now));
        }

        [Test]
        public void Two_backups_in_the_same_second_are_both_kept()
        {
            new SaveStore(_path).Save(Sample());
            var at = new DateTime(2026, 12, 15, 21, 4, 5);
            string first = new SaveStore(_path).Backup(at);
            string second = new SaveStore(_path).Backup(at);
            Assert.AreNotEqual(first, second);
            Assert.IsTrue(File.Exists(first));
            Assert.IsTrue(File.Exists(second));
        }

        // 이름을 Colony → Nestfall로 바꾸면 저장 위치가 바뀐다. 새 위치에 없을 때만 옛 파일을 복사하고, 옛 파일은 남긴다.
        string OldSave(string text)
        {
            string old = Path.Combine(_folder, "Colony", SaveStore.FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(old));
            File.WriteAllText(old, text);
            return old;
        }

        [Test]
        public void Old_save_is_copied_to_the_new_place()
        {
            string old = OldSave("{\"samples\": 169}");
            string fresh = Path.Combine(_folder, "Nestfall", SaveStore.FileName);
            Assert.IsTrue(SaveStore.CopyIfMissing(old, fresh));
            Assert.AreEqual(File.ReadAllText(old), File.ReadAllText(fresh));
            Assert.IsTrue(File.Exists(old));
        }

        [Test]
        public void Old_save_is_not_copied_over_a_newer_one()
        {
            string old = OldSave("{\"samples\": 169}");
            string fresh = Path.Combine(_folder, "Nestfall", SaveStore.FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(fresh));
            File.WriteAllText(fresh, "{\"samples\": 300}");
            Assert.IsFalse(SaveStore.CopyIfMissing(old, fresh));
            Assert.AreEqual("{\"samples\": 300}", File.ReadAllText(fresh));
        }

        [Test]
        public void Nothing_happens_without_an_old_save()
        {
            string fresh = Path.Combine(_folder, "Nestfall", SaveStore.FileName);
            Assert.IsFalse(SaveStore.CopyIfMissing(Path.Combine(_folder, "Colony", SaveStore.FileName), fresh));
            Assert.IsFalse(File.Exists(fresh));
        }

        [Test]
        public void Legacy_path_is_next_to_the_new_folder()
        {
            Assert.AreEqual("/Users/x/Library/Application Support/DefaultCompany/Colony/progress.json",
                SaveStore.LegacyPath("/Users/x/Library/Application Support/DefaultCompany/Nestfall"));
        }

        // 에디터의 ▶와 만든 앱이 같은 진행을 쓴다: Mac에서는 둘 다 ~/Library/Application Support/<회사>/<제품>
        // (Unity 6의 Mac 앱은 기본 저장 폴더가 번들 식별자 이름이라 에디터와 달라서 직접 정한다).
        [Test]
        public void Editor_and_app_share_the_save_folder_on_mac()
        {
            if (Application.platform != RuntimePlatform.OSXEditor) Assert.Ignore("Mac 에디터에서만 본다");
            string expected = Path.Combine(Environment.GetEnvironmentVariable("HOME"), "Library", "Application Support",
                Application.companyName, Application.productName);
            Assert.AreEqual(expected, SaveStore.DefaultFolder());
        }
    }
}
