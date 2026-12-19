using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 칼: 4번 키로 꺼내는, 늘 가지고 있는 근접 무기. 사격 버튼을 누르고 있으면 0.35초마다 눈앞 2.4m 안의 적을 모두 벤다.
    // 탄약·재장전·조준이 없고, 총 칸 목록(1·2·3)과 탄약 규칙에는 들어가지 않는다. 칼을 들고 F(근접 공격)를 누르면 칼로 벤다.
    public class KnifeTests : InputTestFixture
    {
        Keyboard _keyboard;
        Mouse _mouse;
        GameObject _root;
        Player _player;
        WeaponTuning _knife;
        Damageable _nearLeft, _nearRight, _far;
        int _slashed, _fired;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _root = new GameObject("TestRoot");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            _nearLeft = MakeTarget(new Vector3(-0.5f, 1.6f, 1.5f));
            _nearRight = MakeTarget(new Vector3(0.5f, 1.6f, 1.5f));
            _far = MakeTarget(new Vector3(0f, 1.6f, 5f));
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.05f, 0f));
            _knife = ScriptableObject.CreateInstance<WeaponTuning>();
            _knife.displayName = "칼";
            _knife.kind = WeaponKind.Melee;
            _knife.damage = 60;
            _knife.shotsPerSecond = 1f / 0.35f;
            _knife.range = 2.4f;
            TestRig.SetField(_player.Weapon, "knife", _knife);
            _slashed = 0;
            _fired = 0;
            _player.Weapon.Slashed += () => _slashed++;
            _player.Weapon.Fired += () => _fired++;
            Physics.SyncTransforms();
        }

        public override void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_knife);
            base.TearDown();
        }

        Damageable MakeTarget(Vector3 position)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(_root.transform);
            box.transform.position = position;
            box.transform.localScale = Vector3.one * 0.6f;
            var target = box.AddComponent<Damageable>();
            target.Init(200);
            return target;
        }

        IEnumerator Tap(KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Four_draws_the_knife_and_one_goes_back()
        {
            yield return null;
            yield return Tap(_keyboard.digit4Key);
            Assert.IsTrue(_player.Weapon.KnifeOut);
            Assert.AreEqual(WeaponKind.Melee, _player.Weapon.Current.Tuning.kind);
            yield return Tap(_keyboard.digit1Key);
            Assert.IsFalse(_player.Weapon.KnifeOut);
            Assert.AreNotEqual(WeaponKind.Melee, _player.Weapon.Current.Tuning.kind);
        }

        [UnityTest]
        public IEnumerator Slash_hits_everything_close_in_front()
        {
            _player.Weapon.EquipKnife();
            yield return new WaitForSeconds(0.3f);                  // 무기를 바꾼 직후에는 못 벤다
            _player.Weapon.SetFireHeld(true);
            yield return null;
            _player.Weapon.SetFireHeld(false);
            Assert.AreEqual(1, _slashed);
            Assert.AreEqual(0, _fired);
            Assert.AreEqual(140, _nearLeft.Health.Current);
            Assert.AreEqual(140, _nearRight.Health.Current);
            Assert.AreEqual(200, _far.Health.Current);
        }

        [UnityTest]
        public IEnumerator Holding_the_button_slashes_every_035()
        {
            Cursor.lockState = CursorLockMode.Locked;               // 사격 입력은 마우스가 잡혀 있을 때만 받는다
            yield return null;
            if (Cursor.lockState != CursorLockMode.Locked) Assert.Ignore("이 환경에서는 마우스를 잠글 수 없어 누르고 있기를 볼 수 없다");
            _player.Weapon.EquipKnife();
            yield return new WaitForSeconds(0.3f);
            Press(_mouse.leftButton);
            yield return new WaitForSeconds(1.2f);
            Release(_mouse.leftButton);
            yield return null;
            Assert.GreaterOrEqual(_slashed, 3);
            Assert.LessOrEqual(_slashed, 4);
        }

        [UnityTest]
        public IEnumerator Knife_ignores_reload_and_aim()
        {
            for (int i = 0; i < 5; i++) _player.Weapon.Ammo.TryConsume();
            _player.Weapon.EquipKnife();
            yield return null;
            _player.Weapon.RequestReload();
            Assert.IsFalse(_player.Weapon.IsReloading);
            Assert.IsFalse(_player.Weapon.CanAim);
        }

        [UnityTest]
        public IEnumerator Knife_stays_out_of_the_gun_slots()
        {
            _player.Weapon.EquipKnife();
            yield return null;
            Assert.AreEqual(1, _player.Weapon.Slots.Count);
            int reserve = _player.Weapon.Slots[0].Ammo.Reserve;
            Assert.DoesNotThrow(() => _player.Weapon.AddPickupAmmo());
            Assert.GreaterOrEqual(_player.Weapon.Slots[0].Ammo.Reserve, reserve);
            Assert.IsTrue(_player.Weapon.KnifeOut);
            var shotgun = ScriptableObject.CreateInstance<WeaponTuning>();
            shotgun.displayName = "산탄총";
            Assert.IsTrue(_player.Weapon.Give(shotgun));            // 새 총을 주우면 그 총을 든다
            Assert.AreEqual(2, _player.Weapon.Slots.Count);
            Assert.IsFalse(_player.Weapon.KnifeOut);
            Assert.AreSame(shotgun, _player.Weapon.Current.Tuning);
            Object.Destroy(shotgun);
        }

        // 칼을 들고 F를 누르면 총으로 때리는 대신 칼로 벤다(클릭과 같은 베기, 같은 간격).
        [UnityTest]
        public IEnumerator Melee_key_slashes_with_the_knife_out()
        {
            int bashes = 0;
            _player.Weapon.MeleeSwung += () => bashes++;
            _player.Weapon.EquipKnife();
            yield return null;
            _player.Weapon.RequestMelee();
            Assert.AreEqual(0, _slashed, "칼을 꺼내는 동안에는 베지 못한다");
            yield return new WaitForSeconds(0.3f);
            _player.Weapon.RequestMelee();
            Assert.AreEqual(1, _slashed);
            _player.Weapon.RequestMelee();                              // 베는 간격(0.35초) 안이라 무시된다
            Assert.AreEqual(1, _slashed);
            Assert.AreEqual(0, bashes, "총으로 때리는 동작은 나오지 않는다");
        }

        // 화면이 열려 있으면 4를 눌러도 칼을 꺼내지 않는다.
        [UnityTest]
        public IEnumerator Four_does_nothing_while_a_menu_is_open()
        {
            yield return null;
            _player.SetMenuOpen(true);
            yield return null;
            yield return Tap(_keyboard.digit4Key);
            Assert.IsFalse(_player.Weapon.KnifeOut);
            _player.SetMenuOpen(false);
            yield return null;
        }
    }
}
