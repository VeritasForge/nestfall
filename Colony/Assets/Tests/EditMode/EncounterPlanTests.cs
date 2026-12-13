using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 구역 깊이(1~9)에 따른 적 구성. 시작 수치: 깊이 1~3은 웨이브 2개, 4부터 3개.
    // 웨이브마다 떼 5 + 깊이, 점액은 깊이 2부터 1 + (깊이 - 2) / 3, 큰 것은 깊이 4부터 마지막 웨이브에만 1 + (깊이 - 4) / 3.
    public class EncounterPlanTests
    {
        static readonly EncounterRules Rules = EncounterRules.Default;

        [TestCase(1, 2, 6, 0)]
        [TestCase(2, 2, 7, 1)]
        [TestCase(5, 3, 10, 2)]
        [TestCase(9, 3, 14, 3)]
        public void Waves_follow_the_depth_rules(int depth, int waves, int swarmers, int spitters)
        {
            var plan = EncounterPlan.Waves(depth, Rules);
            Assert.AreEqual(waves, plan.Count);
            foreach (var wave in plan)
            {
                Assert.AreEqual(swarmers, wave.Swarmers);
                Assert.AreEqual(spitters, wave.Spitters);
            }
        }

        [TestCase(3, 0)]
        [TestCase(4, 1)]
        [TestCase(7, 2)]
        public void Brutes_appear_only_in_the_last_wave_from_depth_four(int depth, int lastWaveBrutes)
        {
            var plan = EncounterPlan.Waves(depth, Rules);
            for (int i = 0; i < plan.Count - 1; i++) Assert.AreEqual(0, plan[i].Brutes);
            Assert.AreEqual(lastWaveBrutes, plan[plan.Count - 1].Brutes);
        }

        [Test]
        public void Depth_below_one_is_treated_as_one()
        {
            Assert.AreEqual(EncounterPlan.Waves(1, Rules).Count, EncounterPlan.Waves(0, Rules).Count);
            Assert.AreEqual(6, EncounterPlan.Waves(-2, Rules)[0].Swarmers);
        }
    }
}
