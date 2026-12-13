using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 점액 생물의 판단. 선호 거리 10, 뱉는 거리 16, 너무 가까움 6, 준비 0.5초, 간격 2.2초.
    public class SpitterBrainTests
    {
        static SpitterBrain Make() => new SpitterBrain(10f, 16f, 6f, 0.5f, 2.2f);

        [Test]
        public void Approaches_when_out_of_range_or_blind()
        {
            Assert.AreEqual(SpitterAction.Approach, Make().Tick(0.1f, 20f, true));
            Assert.AreEqual(SpitterAction.Approach, Make().Tick(0.1f, 8f, false));
        }

        [Test]
        public void Retreats_when_too_close()
        {
            Assert.AreEqual(SpitterAction.Retreat, Make().Tick(0.1f, 4f, true));
        }

        [Test]
        public void Winds_up_then_spits_once()
        {
            var brain = Make();
            Assert.AreEqual(SpitterAction.WindUp, brain.Tick(0.1f, 10f, true));
            Assert.IsTrue(brain.IsWindingUp);
            int spits = 0;
            for (int i = 0; i < 4; i++)
            {
                var action = brain.Tick(0.1f, 10f, true);
                if (action == SpitterAction.Spit) spits++;
                else Assert.AreEqual(SpitterAction.WindUp, action);
            }
            Assert.AreEqual(0, spits);                                       // 0.4초: 아직 준비 중
            Assert.AreEqual(SpitterAction.Spit, brain.Tick(0.1f, 10f, true)); // 0.5초: 뱉는다
            Assert.IsFalse(brain.IsWindingUp);
            Assert.AreEqual(SpitterAction.Hold, brain.Tick(0.1f, 10f, true));
        }

        [Test]
        public void Waits_the_interval_between_spits()
        {
            var brain = Make();
            brain.Tick(0.1f, 10f, true);
            for (int i = 0; i < 5; i++) brain.Tick(0.1f, 10f, true);         // 여기서 뱉는다
            for (int i = 0; i < 21; i++)
                Assert.AreNotEqual(SpitterAction.WindUp, brain.Tick(0.1f, 10f, true), "tick " + i);
            bool started = false;
            for (int i = 0; i < 3; i++) started |= brain.Tick(0.1f, 10f, true) == SpitterAction.WindUp;
            Assert.IsTrue(started);
        }

        [Test]
        public void Losing_sight_cancels_the_wind_up()
        {
            var brain = Make();
            Assert.AreEqual(SpitterAction.WindUp, brain.Tick(0.1f, 10f, true));
            brain.Tick(0.3f, 10f, true);
            Assert.AreEqual(SpitterAction.Approach, brain.Tick(0.1f, 10f, false));
            Assert.IsFalse(brain.IsWindingUp);
            Assert.AreEqual(SpitterAction.WindUp, brain.Tick(0.1f, 10f, true));   // 처음부터 다시
            Assert.AreEqual(SpitterAction.WindUp, brain.Tick(0.4f, 10f, true));   // 0.4초로는 아직
            Assert.AreEqual(SpitterAction.Spit, brain.Tick(0.1f, 10f, true));
        }
    }
}
