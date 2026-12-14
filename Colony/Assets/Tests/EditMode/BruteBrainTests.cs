using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 큰 생물의 판단. 내리찍기 거리 2.8·준비 0.7초, 돌진 거리 9·준비 0.8초·0.6초·간격 5초, 숨 고르기 1초.
    public class BruteBrainTests
    {
        static BruteBrain Make() => new BruteBrain(new BruteTimings
        {
            SlamRange = 2.8f, SlamWindUp = 0.7f,
            ChargeRange = 9f, ChargeWindUp = 0.8f, ChargeDuration = 0.6f, ChargeCooldown = 5f,
            Recover = 1f,
        });

        // dt 간격으로 seconds 동안 Tick해서 마지막 행동을 돌려주고, 그동안 나온 행동을 센다.
        static BruteAction Run(BruteBrain brain, float seconds, float distance, bool canSee, out int count, BruteAction counted)
        {
            count = 0;
            var last = BruteAction.Approach;
            for (float t = 0f; t < seconds - 1e-4f; t += 0.1f)
            {
                last = brain.Tick(0.1f, distance, canSee);
                if (last == counted) count++;
            }
            return last;
        }

        [Test]
        public void Slams_when_close_after_the_wind_up()
        {
            var brain = Make();
            Assert.AreEqual(BruteAction.SlamWindUp, brain.Tick(0.1f, 2f, true));
            Assert.AreEqual(BruteAction.SlamWindUp, Run(brain, 0.6f, 2f, true, out int early, BruteAction.Slam));
            Assert.AreEqual(0, early);
            Assert.AreEqual(BruteAction.Slam, brain.Tick(0.1f, 2f, true));            // 0.7초
            Assert.AreEqual(BruteAction.Recover, Run(brain, 0.9f, 2f, true, out int again, BruteAction.Slam));
            Assert.AreEqual(0, again);
            Assert.AreNotEqual(BruteAction.Recover, brain.Tick(0.1f, 2f, true));      // 숨 고르기 1초 끝
        }

        [Test]
        public void Charges_from_mid_range_when_it_can_see()
        {
            var brain = Make();
            Assert.AreEqual(BruteAction.ChargeWindUp, brain.Tick(0.1f, 7f, true));
            Assert.AreEqual(BruteAction.ChargeWindUp, Run(brain, 0.7f, 7f, true, out _, BruteAction.Charge));
            Assert.AreEqual(BruteAction.Charge, Run(brain, 0.5f, 7f, true, out int charging, BruteAction.Charge));
            Assert.AreEqual(5, charging);
            Assert.AreEqual(BruteAction.Recover, Run(brain, 0.2f, 7f, true, out _, BruteAction.Charge));
        }

        [Test]
        public void Does_not_charge_again_before_the_cooldown()
        {
            var brain = Make();
            Run(brain, 2.5f, 7f, true, out int windups, BruteAction.ChargeWindUp);   // 예고 0.8 + 돌진 0.6 + 숨 1 + 여유
            Assert.Greater(windups, 0);
            Run(brain, 2.4f, 7f, true, out int second, BruteAction.ChargeWindUp);    // 돌진 시작에서 5초 전까지
            Assert.AreEqual(0, second);
            Run(brain, 1.0f, 7f, true, out int third, BruteAction.ChargeWindUp);
            Assert.Greater(third, 0);
        }

        [Test]
        public void Does_not_charge_without_sight()
        {
            Assert.AreEqual(BruteAction.Approach, Make().Tick(0.1f, 7f, false));
        }

        [Test]
        public void Slam_needs_sight_too()
        {
            Assert.AreEqual(BruteAction.Approach, Make().Tick(0.1f, 2f, false));   // 벽 너머나 단 위
        }
    }
}
