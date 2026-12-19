using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 수류탄: G 키로 조준 방향에 던진다. 판을 2개로 시작하고 최대 4개, 무엇에 닿으면 터진다.
    // 화면(보급품 카드, 멈춤 메뉴)이 열려 있는 동안에는 던지지 않는다.
    public class GrenadeThrowTests : InputTestFixture
    {
        Keyboard _keyboard;
        Mouse _mouse;
        GameObject _root;
        Player _player;
        WeaponTuning _grenade;
        Damageable _target;
        int _thrown;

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
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);          // 5m 앞의 벽
            wall.transform.SetParent(_root.transform);
            wall.transform.position = new Vector3(0f, 2f, 5.5f);
            wall.transform.localScale = new Vector3(8f, 4f, 1f);
            var target = GameObject.CreatePrimitive(PrimitiveType.Cube);        // 벽 앞 옆자리의 표적
            target.transform.SetParent(_root.transform);
            target.transform.position = new Vector3(1.2f, 1.5f, 4.4f);
            _target = target.AddComponent<Damageable>();
            _target.Init(100);

            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.05f, 0f));
            var template = new GameObject("Grenade Template").AddComponent<Grenade>();
            template.transform.SetParent(_root.transform);
            _grenade = ScriptableObject.CreateInstance<WeaponTuning>();
            _grenade.kind = WeaponKind.Grenade;
            _grenade.grenadePrefab = template;
            _grenade.projectileGravity = 0f;
            _grenade.explosionRadius = 3.5f;
            _grenade.explosionDamage = 90;
            TestRig.SetField(_player.Weapon, "handGrenade", _grenade);
            _thrown = 0;
            _player.Weapon.GrenadeThrown += () => _thrown++;
            Physics.SyncTransforms();
        }

        public override void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_grenade);
            base.TearDown();
        }

        IEnumerator Tap(KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [Test]
        public void Starts_with_two_grenades()
        {
            Assert.AreEqual(2, _player.Weapon.Grenades);
            Assert.AreEqual(4, _player.Weapon.GrenadeMax);
        }

        [UnityTest]
        public IEnumerator G_throws_one_and_it_explodes()
        {
            yield return null;
            yield return Tap(_keyboard.gKey);
            Assert.AreEqual(1, _player.Weapon.Grenades);
            Assert.AreEqual(1, _thrown);
            yield return new WaitForSeconds(1f);                                 // 5m를 초속 14로
            Assert.Less(_target.Health.Current, 100);
        }

        [UnityTest]
        public IEnumerator Throw_needs_a_grenade()
        {
            yield return null;
            Assert.IsTrue(_player.Weapon.ThrowGrenade());
            Assert.IsTrue(_player.Weapon.ThrowGrenade());
            Assert.AreEqual(0, _player.Weapon.Grenades);
            yield return Tap(_keyboard.gKey);
            Assert.AreEqual(2, _thrown);
            Assert.IsFalse(_player.Weapon.ThrowGrenade());
        }

        [Test]
        public void Grenades_cap_at_the_maximum()
        {
            Assert.AreEqual(2, _player.Weapon.AddGrenades(5));
            Assert.AreEqual(4, _player.Weapon.Grenades);
            Assert.AreEqual(0, _player.Weapon.AddGrenades(1));
        }

        // 화면이 열려 있는 동안: G·F·오른쪽 버튼이 수류탄을 던지거나 근접 공격을 하거나 조준하지 않는다.
        [UnityTest]
        public IEnumerator Keys_do_nothing_while_a_menu_is_open()
        {
            yield return null;
            int punches = 0;
            _player.Weapon.MeleeSwung += () => punches++;
            _player.SetMenuOpen(true);
            yield return null;
            yield return Tap(_keyboard.gKey);
            yield return Tap(_keyboard.fKey);
            Press(_mouse.rightButton);
            yield return null;
            yield return null;
            Assert.AreEqual(2, _player.Weapon.Grenades);
            Assert.AreEqual(0, _thrown);
            Assert.AreEqual(0, punches);
            Assert.IsFalse(_player.IsAiming);
            Release(_mouse.rightButton);
            _player.SetMenuOpen(false);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Unarmed_player_does_not_throw()
        {
            yield return null;
            _player.SetArmed(false);                                             // 수송선
            yield return Tap(_keyboard.gKey);
            Assert.AreEqual(2, _player.Weapon.Grenades);
        }
    }
}
