using NUnit.Framework;
using UnityEngine;

namespace Colony.Game.Tests
{
    // 화면 주사율 맞춤: 게임이 어느 장면으로 켜지든(이제 수송선) 처음부터 켠다. 꺼져 있으면 초당 수천 장을 그려 열과 전력을 낭비한다.
    public class FrameRateTests
    {
        [Test]
        public void Vsync_is_on_from_the_first_scene()
        {
            int keep = QualitySettings.vSyncCount;
            try
            {
                QualitySettings.vSyncCount = 0;
                FrameRate.Apply();
                Assert.AreEqual(1, QualitySettings.vSyncCount);
            }
            finally
            {
                QualitySettings.vSyncCount = keep;
            }
        }
    }
}
