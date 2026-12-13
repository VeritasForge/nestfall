using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 레이더 좌표: 가운데가 플레이어, 위(+y)가 바라보는 방향, 반경 1이 레이더 가장자리.
    public class RadarTests
    {
        static void AssertProjects(float dx, float dz, float yaw, float expectedX, float expectedY, bool expectedInside)
        {
            bool inside = Radar.Project(dx, dz, yaw, range: 20f, out float x, out float y);
            Assert.AreEqual(expectedX, x, 1e-4f, "x");
            Assert.AreEqual(expectedY, y, 1e-4f, "y");
            Assert.AreEqual(expectedInside, inside, "inside");
        }

        [Test] public void Enemy_ahead_is_at_the_top() => AssertProjects(0f, 10f, 0f, 0f, 0.5f, true);
        [Test] public void Enemy_to_the_right_is_on_the_right() => AssertProjects(10f, 0f, 0f, 0.5f, 0f, true);
        [Test] public void Enemy_behind_is_at_the_bottom() => AssertProjects(0f, -10f, 0f, 0f, -0.5f, true);

        [Test]
        public void Turning_right_brings_an_enemy_on_the_right_to_the_top() =>
            AssertProjects(10f, 0f, 90f, 0f, 0.5f, true);

        [Test]
        public void Turning_right_moves_an_enemy_ahead_to_the_left() =>
            AssertProjects(0f, 10f, 90f, -0.5f, 0f, true);

        [Test]
        public void Enemy_out_of_range_sticks_to_the_edge() => AssertProjects(0f, 40f, 0f, 0f, 1f, false);
    }
}
