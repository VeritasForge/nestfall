using NUnit.Framework;

namespace Colony.Core.Tests
{
    public class CooldownTests
    {
        [Test]
        public void Blocks_until_duration_passes()
        {
            var c = new Cooldown(0.1f);
            Assert.IsTrue(c.TryStart());
            Assert.IsFalse(c.TryStart());
            c.Tick(0.05f);
            Assert.IsFalse(c.Ready);
            c.Tick(0.06f);
            Assert.IsTrue(c.Ready);
        }

        [Test]
        public void Long_frame_overshoot_is_credited_to_the_next_cycle()
        {
            var c = new Cooldown(0.1f);
            c.TryStart();
            c.Tick(0.13f);
            Assert.IsTrue(c.TryStart());   // 0.03초가 넘침
            c.Tick(0.05f);
            Assert.IsFalse(c.Ready);
            c.Tick(0.03f);
            Assert.IsTrue(c.Ready);        // 0.1초가 아니라 0.07초만 기다리면 됨
        }

        [Test]
        public void Dropped_credit_is_not_applied()
        {
            var c = new Cooldown(0.1f);
            c.TryStart();
            c.Tick(5f);
            c.DropCredit();
            Assert.IsTrue(c.TryStart());
            c.Tick(0.05f);
            Assert.IsFalse(c.Ready);       // 쉬었다 쏴도 다음 발은 0.1초를 다 기다림
        }

        [Test]
        public void SetDuration_keeps_the_time_left()
        {
            var c = new Cooldown(1f);
            Assert.IsTrue(c.TryStart());
            c.Tick(0.3f);
            c.SetDuration(0.5f);                    // 남은 0.7초는 그대로
            c.Tick(0.6f);
            Assert.IsFalse(c.Ready);
            c.Tick(0.1f);
            Assert.IsTrue(c.Ready);
            Assert.IsTrue(c.TryStart());
            c.Tick(0.5f);
            Assert.IsTrue(c.Ready);                 // 다음 간격은 새 길이
        }
    }
}
