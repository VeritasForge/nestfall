using NUnit.Framework;
using UnityEngine;

namespace Colony.Game.Tests
{
    // 화면 밝기: 코드로 만든 전역 Volume 하나가 밝기 보정(postExposure)만 덮어쓴다. 장면이 바뀌어도 하나로 남는다.
    // (검사 어셈블리는 URP를 참조하지 않아 값은 ScreenBrightness가 알려 주는 것으로 본다. 화면은 캡처로 확인한다.)
    public class ScreenBrightnessTests
    {
        [TearDown]
        public void TearDown() => ScreenBrightness.ResetOnPlay();

        [Test]
        public void Apply_makes_a_global_volume_with_the_exposure()
        {
            Assert.AreEqual(0, ScreenBrightness.VolumeCount);
            ScreenBrightness.Apply(0.8f);
            Assert.AreEqual(1, ScreenBrightness.VolumeCount);
            Assert.IsNotNull(GameObject.Find(ScreenBrightness.ObjectName));
            Assert.IsTrue(ScreenBrightness.Overrides);
            Assert.AreEqual(0.8f, ScreenBrightness.Exposure, 0.001f);
        }

        [Test]
        public void Brightness_volume_is_single_and_survives_reapply()
        {
            ScreenBrightness.Apply(0.8f);
            ScreenBrightness.Apply(1.2f);
            Assert.AreEqual(1, ScreenBrightness.VolumeCount);
            Assert.AreEqual(1.2f, ScreenBrightness.Exposure, 0.001f);
        }
    }
}
