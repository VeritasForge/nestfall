using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 무기 여러 개: 얻기, 숫자 키로 바꾸기, 탄약 상자 나눠 담기. 소총(시작 무기) + 산탄총.
    public class WeaponSlotsTests
    {
        GameObject _root;
        Player _player;
        WeaponTuning _shotgun;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            _player = TestRig.MakePlayer(_root.transform, Vector3.zero);
            _player.SetControlEnabled(false);
            _shotgun = ScriptableObject.CreateInstance<WeaponTuning>();
            _shotgun.displayName = "산탄총";
            _shotgun.magazineSize = 6;
            _shotgun.startReserve = 18;
            _shotgun.reserveMax = 36;
            _shotgun.pickupAmount = 2;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_shotgun);
        }

        [UnityTest]
        public IEnumerator Giving_a_new_weapon_adds_a_slot_and_equips_it()
        {
            yield return null;
            var weapon = _player.Weapon;
            Assert.IsTrue(weapon.Give(_shotgun));
            Assert.AreEqual(2, weapon.Slots.Count);
            Assert.AreEqual(1, weapon.CurrentIndex);
            Assert.AreSame(_shotgun, weapon.Current.Tuning);
        }

        [UnityTest]
        public IEnumerator Giving_an_owned_weapon_adds_reserve_instead()
        {
            yield return null;
            var weapon = _player.Weapon;
            weapon.Give(_shotgun);
            Assert.IsFalse(weapon.Give(_shotgun));
            Assert.AreEqual(2, weapon.Slots.Count);
            Assert.AreEqual(18 + 2 * 3, weapon.Slots[1].Ammo.Reserve);   // pickupAmount × 3
        }

        [UnityTest]
        public IEnumerator Switching_cancels_reload_and_missing_slot_is_ignored()
        {
            yield return null;
            var weapon = _player.Weapon;
            weapon.Give(_shotgun);
            weapon.Equip(0);
            for (int i = 0; i < 5; i++) weapon.Ammo.TryConsume();
            weapon.RequestReload();
            Assert.IsTrue(weapon.IsReloading);
            weapon.Equip(1);
            Assert.IsFalse(weapon.IsReloading);
            Assert.AreEqual(1, weapon.CurrentIndex);
            weapon.Equip(5);
            weapon.Equip(-1);
            Assert.AreEqual(1, weapon.CurrentIndex);
        }

        [UnityTest]
        public IEnumerator Cannot_fire_right_after_switching()
        {
            yield return null;
            var weapon = _player.Weapon;
            int fired = 0;
            weapon.Fired += () => fired++;
            weapon.Give(_shotgun);                          // 바로 산탄총으로 바뀐다 (0.25초 동안 못 쏨)
            weapon.SetFireHeld(true);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0, fired);
            yield return new WaitForSeconds(0.15f);
            Assert.Greater(fired, 0);
        }

        [UnityTest]
        public IEnumerator Ammo_pickup_fills_every_carried_weapon_by_its_amount()
        {
            yield return null;
            var weapon = _player.Weapon;
            weapon.Give(_shotgun);
            int rifleBefore = weapon.Slots[0].Ammo.Reserve;    // 96 (최대 192)
            int shotgunBefore = weapon.Slots[1].Ammo.Reserve;  // 18 (최대 36)
            Assert.AreEqual(10, weapon.AddPickupAmmo());
            Assert.AreEqual(rifleBefore + 8, weapon.Slots[0].Ammo.Reserve);
            Assert.AreEqual(shotgunBefore + 2, weapon.Slots[1].Ammo.Reserve);
        }

        [UnityTest]
        public IEnumerator Switching_back_does_not_skip_the_fire_gap()
        {
            yield return null;
            var weapon = _player.Weapon;
            _shotgun.shotsPerSecond = 1f;                              // 발사 간격 1초
            int fired = 0;
            weapon.Fired += () => fired++;
            weapon.Give(_shotgun);
            yield return new WaitForSeconds(0.3f);                     // 바꾸기 잠김(0.25초)이 지나고
            weapon.SetFireHeld(true);
            yield return null;
            weapon.SetFireHeld(false);
            Assert.AreEqual(1, fired);
            weapon.Equip(0);
            weapon.Equip(1);                                           // 바꿨다가 바로 돌아옴
            yield return new WaitForSeconds(0.35f);
            weapon.SetFireHeld(true);
            yield return new WaitForSeconds(0.2f);
            weapon.SetFireHeld(false);
            Assert.AreEqual(1, fired);                                 // 1초가 지나기 전에는 다시 쏘지 못한다
            yield return new WaitForSeconds(0.6f);
            weapon.SetFireHeld(true);
            yield return null;
            yield return null;
            weapon.SetFireHeld(false);
            Assert.AreEqual(2, fired);
        }
    }
}
