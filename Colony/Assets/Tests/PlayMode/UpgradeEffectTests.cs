using System.Collections;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 강화를 플레이어에 직접 적용했을 때 무기·이동·체력·화면이 따라 바뀌는지.
    // 검사의 플레이어는 소총 기본 수치(피해 25, 초당 10발, 탄창 24), 체력 100, 이동 속도 8, 대시 2회다.
    public class UpgradeEffectTests
    {
        GameObject _root;
        Player _player;
        Hud _hud;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            Physics.SyncTransforms();
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, 0f));
            _player.SetControlEnabled(false);   // 실제 마우스 상태(누르지 않음)가 사격을 끄지 않게
            _hud = new GameObject("Hud").AddComponent<Hud>();
            _hud.transform.SetParent(_root.transform);
            var loop = new GameObject("Game").AddComponent<GameLoop>();
            loop.transform.SetParent(_root.transform);
            loop.RestartAction = () => { };
            loop.Begin(_player, _hud);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
        }

        Damageable MakeTargetInFront(int health)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(_root.transform);
            cube.transform.position = new Vector3(0f, 1.7f, 4f);
            Physics.SyncTransforms();
            var target = cube.AddComponent<Damageable>();
            target.Init(health);
            return target;
        }

        IEnumerator FireOneShot()
        {
            _player.Weapon.SetFireHeld(true);
            yield return null;
            _player.Weapon.SetFireHeld(false);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Damage_upgrade_raises_rifle_damage()
        {
            var target = MakeTargetInFront(1000);
            int last = 0;
            target.Damaged += amount => last = amount;
            _player.Stats.Apply(UpgradeId.HighVelocityRounds);
            yield return FireOneShot();
            Assert.AreEqual(29, last);                      // 25 × 1.15 = 28.75 → 29
        }

        [UnityTest]
        public IEnumerator Quick_bolt_raises_fire_rate()
        {
            yield return null;
            Assert.AreEqual(10f, _player.Weapon.ShotsPerSecond, 0.001f);
            _player.Stats.Apply(UpgradeId.QuickBolt);
            Assert.AreEqual(11.5f, _player.Weapon.ShotsPerSecond, 0.001f);
        }

        [UnityTest]
        public IEnumerator Magazine_upgrade_enlarges_every_weapon_magazine()
        {
            yield return null;
            _player.Stats.Apply(UpgradeId.ExtendedMagazine);
            Assert.AreEqual(31, _player.Weapon.Ammo.MagazineSize);   // 24 × 1.3 = 31.2 → 31
            var shotgun = ScriptableObject.CreateInstance<WeaponTuning>();
            shotgun.magazineSize = 6;
            _player.Weapon.Give(shotgun);                           // 나중에 주운 무기도
            Assert.AreEqual(8, _player.Weapon.Ammo.MagazineSize);    // 6 × 1.3 = 7.8 → 8
            Assert.AreEqual(8, _player.Weapon.Ammo.Loaded);
            Object.Destroy(shotgun);
        }

        [UnityTest]
        public IEnumerator Light_gear_raises_move_speed()
        {
            yield return null;
            Assert.AreEqual(8f, _player.Motor.MoveSpeed, 0.001f);
            _player.Stats.Apply(UpgradeId.LightGear);
            Assert.AreEqual(8.8f, _player.Motor.MoveSpeed, 0.001f);
        }

        [UnityTest]
        public IEnumerator Thrusters_add_a_dash_pip_on_the_hud()
        {
            yield return null;
            Assert.AreEqual(2, _hud.DashPipCount);
            _player.Stats.Apply(UpgradeId.ExtraThruster);
            yield return null;
            Assert.AreEqual(3, _player.Motor.Dash.Max);
            Assert.AreEqual(3, _player.Motor.Dash.Available);
            Assert.AreEqual(3, _hud.DashPipCount);
            Assert.AreEqual(3, _hud.DashPipsLit);
        }

        [UnityTest]
        public IEnumerator Exoskeleton_raises_max_health_and_heals()
        {
            yield return null;
            _player.Body.ApplyDamage(60);
            _player.Stats.Apply(UpgradeId.Exoskeleton);
            Assert.AreEqual(125, _player.Body.Health.Max);
            Assert.AreEqual(65, _player.Body.Health.Current);
            yield return null;
            Assert.AreEqual("65", _hud.HealthText);
            Assert.AreEqual(0.52f, _hud.HealthFill, 0.001f);
        }

        [UnityTest]
        public IEnumerator Leech_heals_on_kill()
        {
            var target = MakeTargetInFront(10);
            _player.Body.ApplyDamage(50);
            _player.Stats.Apply(UpgradeId.Leech);
            yield return FireOneShot();
            Assert.IsTrue(target.Health.IsDead);
            Assert.AreEqual(52, _player.Body.Health.Current);
        }
    }
}
