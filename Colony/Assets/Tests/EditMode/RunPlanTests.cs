using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 한 판의 계획: 구역 모양 12종 중 9개를 시드에 따라 다른 순서로 뽑고, 무기 상자가 놓일 구역을 정한다.
    public class RunPlanTests
    {
        [Test]
        public void Picks_nine_distinct_shapes_out_of_twelve()
        {
            var plan = RunPlan.Create(7, 12);
            Assert.AreEqual(9, plan.ZoneOrder.Count);
            Assert.AreEqual(9, plan.ZoneOrder.Distinct().Count());
            Assert.IsTrue(plan.ZoneOrder.All(shape => shape >= 0 && shape < 12));
        }

        [Test]
        public void Same_seed_gives_the_same_run()
        {
            var a = RunPlan.Create(42, 12);
            var b = RunPlan.Create(42, 12);
            Assert.AreEqual(42, a.Seed);
            CollectionAssert.AreEqual(a.ZoneOrder, b.ZoneOrder);
            Assert.AreEqual(a.ShotgunDepth, b.ShotgunDepth);
            Assert.AreEqual(a.LauncherDepth, b.LauncherDepth);
        }

        [Test]
        public void Different_seeds_give_different_orders()
        {
            CollectionAssert.AreNotEqual(RunPlan.Create(1, 12).ZoneOrder, RunPlan.Create(2, 12).ZoneOrder);
        }

        [Test]
        public void Weapon_depths_stay_in_their_ranges()
        {
            var shotguns = new HashSet<int>();
            var launchers = new HashSet<int>();
            for (int seed = 1; seed <= 200; seed++)
            {
                var plan = RunPlan.Create(seed, 12);
                Assert.That(plan.ShotgunDepth, Is.InRange(2, 4));
                Assert.That(plan.LauncherDepth, Is.InRange(5, 7));
                shotguns.Add(plan.ShotgunDepth);
                launchers.Add(plan.LauncherDepth);
            }
            Assert.AreEqual(3, shotguns.Count);    // 늘 같은 구역이 아니라 세 곳 모두 나온다
            Assert.AreEqual(3, launchers.Count);
        }

        [Test]
        public void Fewer_shapes_than_zones_still_fill_nine_without_back_to_back_repeats()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var order = RunPlan.Create(seed, 3).ZoneOrder;
                Assert.AreEqual(9, order.Count);
                for (int i = 1; i < order.Count; i++)
                    Assert.AreNotEqual(order[i - 1], order[i], $"시드 {seed}의 {i}번째와 {i + 1}번째 구역이 같은 모양");
                for (int shape = 0; shape < 3; shape++)
                    Assert.AreEqual(3, order.Count(s => s == shape));   // 묶음마다 한 번씩
            }
        }

        [Test]
        public void Weapon_spot_pick_is_stable_and_in_range()
        {
            var plan = RunPlan.Create(5, 12);
            var picks = new HashSet<int>();
            for (int depth = 1; depth <= 9; depth++)
            {
                int pick = plan.WeaponSpotPick(depth, 2);
                Assert.That(pick, Is.InRange(0, 1));
                Assert.AreEqual(pick, plan.WeaponSpotPick(depth, 2));
                picks.Add(pick);
            }
            Assert.AreEqual(2, picks.Count);                   // 두 자리 모두 쓰인다
            Assert.AreEqual(-1, plan.WeaponSpotPick(3, 0));    // 자리가 없으면 놓지 않는다
        }

        [Test]
        public void Record_depths_avoid_weapon_depths()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                var plan = RunPlan.Create(seed, 12);
                var depths = plan.RecordDepths(2);
                Assert.AreEqual(2, depths.Count);
                Assert.Less(depths[0], depths[1]);                       // 서로 다르고 오름차순
                foreach (int depth in depths)
                {
                    Assert.That(depth, Is.InRange(1, 9));
                    Assert.AreNotEqual(plan.ShotgunDepth, depth);
                    Assert.AreNotEqual(plan.LauncherDepth, depth);
                }
                CollectionAssert.AreEqual(depths, RunPlan.Create(seed, 12).RecordDepths(2));
            }
            Assert.AreEqual(0, RunPlan.Create(1, 12).RecordDepths(0).Count);
        }
    }
}
