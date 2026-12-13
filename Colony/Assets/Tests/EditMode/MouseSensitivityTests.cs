using NUnit.Framework;

namespace Colony.Core.Tests
{
    public class MouseSensitivityTests
    {
        [TestCase(0.3f, 1, 0.33f)]
        [TestCase(0.3f, -1, 0.27f)]
        [TestCase(0.3f, 0, 0.3f)]
        [TestCase(0.3f, 3, 0.4f)]        // 0.3 × 1.1³ = 0.3993 → 소수 둘째 자리로
        [TestCase(1.95f, 1, 2f)]         // 위 끝
        [TestCase(0.05f, -1, 0.05f)]     // 아래 끝
        public void Step_moves_ten_percent_per_press_and_stays_in_range(float current, int steps, float expected) =>
            Assert.AreEqual(expected, MouseSensitivity.Step(current, steps), 1e-5f);

        [TestCase(5f, 2f)]
        [TestCase(0f, 0.05f)]
        [TestCase(0.42f, 0.42f)]
        public void Clamp_keeps_a_saved_value_in_range(float value, float expected) =>
            Assert.AreEqual(expected, MouseSensitivity.Clamp(value), 1e-5f);
    }
}
