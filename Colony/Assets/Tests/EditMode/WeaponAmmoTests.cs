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

        [Test]
        public void SetMagazineSize_moves_overflow_to_reserve()
        {
            var a = new WeaponAmmo(30, 10, 100);
            a.SetMagazineSize(20);
            Assert.AreEqual(20, a.MagazineSize);
            Assert.AreEqual(20, a.Loaded);
            Assert.AreEqual(20, a.Reserve);
            a.SetMagazineSize(39);              // 늘면 다음 재장전에 채운다
            Assert.AreEqual(39, a.MagazineSize);
            Assert.AreEqual(20, a.Loaded);
            Assert.AreEqual(19, a.Reload());
        }

        // 탄창이 1/4 이하로 남으면 "적다"(화면의 R 재장전 알림).
        [Test]
        public void Low_means_a_quarter_or_less()
        {
            var ammo = new WeaponAmmo(24, 96, 192);
            for (int i = 0; i < 17; i++) ammo.TryConsume();   // 7발 남음
            Assert.IsFalse(ammo.IsLow);
            ammo.TryConsume();                                 // 6발 = 1/4
            Assert.IsTrue(ammo.IsLow);
        }
    }
}
