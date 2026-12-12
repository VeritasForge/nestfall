using NUnit.Framework;

namespace Colony.Core.Tests
{
    public class WaveScheduleTests
    {
        [TestCase(1, 4)]
        [TestCase(2, 6)]
        [TestCase(9, 20)]
        [TestCase(50, 20)]
        [TestCase(0, 4)]
        [TestCase(-3, 4)]
        public void EnemyCount_grows_then_caps(int wave, int expected) =>
            Assert.AreEqual(expected, WaveSchedule.EnemyCount(wave, first: 4, addPerWave: 2, cap: 20));
    }
}
