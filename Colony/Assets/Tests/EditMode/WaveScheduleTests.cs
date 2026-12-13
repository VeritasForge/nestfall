using NUnit.Framework;

namespace Colony.Core.Tests
{
    public class WaveScheduleTests
    {
        [TestCase(1, 4f)]
        [TestCase(2, 4.25f)]
        [TestCase(9, 6f)]
        [TestCase(30, 6f)]
        [TestCase(0, 4f)]
        public void EnemySpeed_grows_then_stops_at_the_top_speed(int wave, float expected) =>
            Assert.AreEqual(expected, WaveSchedule.EnemySpeed(wave, first: 4f, addPerWave: 0.25f, max: 6f), 1e-5f);

        [Test]
        public void EnemySpeed_never_exceeds_the_top_speed_even_on_the_first_wave() =>
            Assert.AreEqual(0.5f, WaveSchedule.EnemySpeed(1, first: 4f, addPerWave: 0.25f, max: 0.5f), 1e-5f);
    }
}
