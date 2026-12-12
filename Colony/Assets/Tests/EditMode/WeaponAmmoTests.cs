using NUnit.Framework;

namespace Colony.Core.Tests
{
    public class WeaponAmmoTests
    {
        [Test]
        public void Magazine_empties_after_its_size()
        {
            var a = new WeaponAmmo(24, 96, 192);
            for (int i = 0; i < 24; i++) Assert.IsTrue(a.TryConsume());
            Assert.IsFalse(a.TryConsume());
            Assert.AreEqual(0, a.Loaded);
        }

        [Test]
        public void Reload_moves_only_what_is_missing()
        {
            var a = new WeaponAmmo(24, 96, 192);
            for (int i = 0; i < 4; i++) a.TryConsume();
            Assert.AreEqual(4, a.Reload());
            Assert.AreEqual(24, a.Loaded);
            Assert.AreEqual(92, a.Reserve);
        }

        [Test]
        public void Reload_with_short_or_empty_reserve()
        {
            var a = new WeaponAmmo(24, 10, 192);
            for (int i = 0; i < 24; i++) a.TryConsume();
            Assert.AreEqual(10, a.Reload());
            Assert.AreEqual(10, a.Loaded);
            Assert.AreEqual(0, a.Reserve);
            for (int i = 0; i < 10; i++) a.TryConsume();
            Assert.AreEqual(0, a.Reload());
            Assert.IsTrue(a.IsEmpty);
            Assert.IsFalse(a.TryConsume());
        }

        [Test]
        public void AddReserve_clamps_and_reports_what_was_added()
        {
            var a = new WeaponAmmo(24, 96, 192);
            Assert.AreEqual(96, a.AddReserve(500));
            Assert.AreEqual(192, a.Reserve);
            Assert.AreEqual(0, a.AddReserve(-3));
        }
    }
}
