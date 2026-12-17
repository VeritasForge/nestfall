using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 조준 모드: 마우스 오른쪽 버튼을 누르고 있는 동안 시야가 좁아지고(확대), 마우스가 느려지고, 걷기가 느려진다.
    // 재장전 중이거나 화면이 열려 있으면 조준이 풀리고 모두 평소로 돌아온다. 산탄총은 조준하면 덜 퍼진다.
    public class AimTests : InputTestFixture
    {
        Mouse _mouse;
        GameObject _root;
        Player _player;
        Camera _camera;
        float _baseFov;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _root = new GameObject("TestRoot");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.05f, 0f), withMuzzle: true, withViews: true);
            _camera = _player.GetComponentInChildren<Camera>();
            _baseFov = _camera.fieldOfView;
            Physics.SyncTransforms();
        }

        public override void TearDown()
        {
            Object.Destroy(_root);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator Right_button_zooms_and_slows()
        {
            yield return null;
            Assert.IsFalse(_player.IsAiming);
            Press(_mouse.rightButton);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(_player.IsAiming);
            Assert.AreEqual(_player.Feel.aimFov, _camera.fieldOfView, 0.5f);
            Assert.AreEqual(0.6f, _player.Look.SensitivityScale, 0.001f);
            Assert.AreEqual(0.7f, _player.Motor.SpeedScale, 0.001f);
            Release(_mouse.rightButton);
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(_player.IsAiming);
            Assert.AreEqual(_baseFov, _camera.fieldOfView, 0.5f);
            Assert.AreEqual(1f, _player.Look.SensitivityScale, 0.001f);
            Assert.AreEqual(1f, _player.Motor.SpeedScale, 0.001f);
        }

        [UnityTest]
        public IEnumerator Aim_ends_when_reloading_or_in_a_menu()
        {
            Press(_mouse.rightButton);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(_player.IsAiming);
            for (int i = 0; i < 5; i++) _player.Weapon.Ammo.TryConsume();
            _player.Weapon.RequestReload();
            Assert.IsTrue(_player.Weapon.IsReloading);
            yield return null;
            yield return null;
            Assert.IsFalse(_player.IsAiming);
            Assert.AreEqual(1f, _player.Motor.SpeedScale, 0.001f);
            float end = Time.time + 5f;
            while (_player.Weapon.IsReloading && Time.time < end) yield return null;
            yield return null;
            yield return null;
            Assert.IsTrue(_player.IsAiming);                       // 버튼을 계속 누르고 있었다
            _player.SetMenuOpen(true);
            yield return null;
            yield return null;
            Assert.IsFalse(_player.IsAiming);
            Assert.AreEqual(1f, _player.Look.SensitivityScale, 0.001f);
            _player.SetMenuOpen(false);
            Release(_mouse.rightButton);
            yield return null;
        }

        [Test]
        public void Aiming_halves_the_shotgun_spread()
        {
            var shotgun = ScriptableObject.CreateInstance<WeaponTuning>();
            shotgun.kind = WeaponKind.Pellets;
            shotgun.spreadDegrees = 6f;
            _player.Weapon.Give(shotgun);
            Assert.AreEqual(6f, _player.Weapon.SpreadDegrees, 0.001f);
            _player.Weapon.Aiming = true;
            Assert.AreEqual(3f, _player.Weapon.SpreadDegrees, 0.001f);
            _player.Weapon.Aiming = false;
            Assert.AreEqual(6f, _player.Weapon.SpreadDegrees, 0.001f);
            Object.Destroy(shotgun);
        }

        [UnityTest]
        public IEnumerator Dash_speed_ignores_the_aim_slowdown()
        {
            yield return new WaitForSeconds(0.2f);
            float normal = 0f, slowed = 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                _player.Motor.SpeedScale = pass == 0 ? 1f : 0.7f;
                yield return new WaitForSeconds(1.2f);              // 대시가 다시 찰 때까지
                Vector3 from = _player.transform.position;
                Assert.IsTrue(_player.Motor.RequestDash());
                yield return new WaitForSeconds(0.3f);
                float moved = Vector3.Distance(from, _player.transform.position);
                if (pass == 0) normal = moved; else slowed = moved;
            }
            _player.Motor.SpeedScale = 1f;
            Assert.Greater(normal, 1f);
            Assert.AreEqual(normal, slowed, normal * 0.05f);
        }

        [UnityTest]
        public IEnumerator Drawing_the_knife_or_dying_ends_aim()
        {
            var knife = ScriptableObject.CreateInstance<WeaponTuning>();
            knife.kind = WeaponKind.Melee;
            TestRig.SetField(_player.Weapon, "knife", knife);
            Press(_mouse.rightButton);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(_player.IsAiming);
            _player.Weapon.EquipKnife();
            yield return null;
            yield return null;
            Assert.IsFalse(_player.IsAiming);
            Assert.AreEqual(1f, _player.Motor.SpeedScale, 0.001f);
            Assert.AreEqual(1f, _player.Look.SensitivityScale, 0.001f);
            _player.Weapon.Equip(0);
            yield return new WaitForSeconds(0.4f);                // 총 바꾸기 지연이 지나면 다시 조준
            Assert.IsTrue(_player.IsAiming);
            _player.SetControlEnabled(false);                     // 쓰러짐·엔딩
            yield return null;
            yield return null;
            Assert.IsFalse(_player.IsAiming);
            Assert.AreEqual(1f, _player.Motor.SpeedScale, 0.001f);
            Release(_mouse.rightButton);
            Object.Destroy(knife);
        }

        // 조준한 채 시간이 멈추는 화면(보급품, 멈춤 메뉴)이 열려도 시야는 평소로 돌아온다.
        [UnityTest]
        public IEnumerator Fov_returns_while_time_is_stopped()
        {
            Press(_mouse.rightButton);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(_player.Feel.aimFov, _camera.fieldOfView, 0.5f);
            _player.SetMenuOpen(true);
            Time.timeScale = 0f;
            try
            {
                yield return new WaitForSecondsRealtime(0.4f);
                Assert.AreEqual(_baseFov, _camera.fieldOfView, 0.5f);
            }
            finally
            {
                Time.timeScale = 1f;
                _player.SetMenuOpen(false);
                Release(_mouse.rightButton);
            }
        }
    }
}
