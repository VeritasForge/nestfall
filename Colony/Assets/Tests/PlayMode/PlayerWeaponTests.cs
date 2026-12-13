using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 원점 높이 1m의 카메라가 z+를 보고, 5m 앞에 체력 100의 표적이 있다.
    public class PlayerWeaponTests
    {
        GameObject _root;
        PlayerWeapon _weapon;
        WeaponTuning _tuning;
        PlayerTuning _player;
        Damageable _target;
        int _fired;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            var shooter = new GameObject("Shooter");
            shooter.transform.SetParent(_root.transform);
            shooter.transform.position = new Vector3(0f, 1f, 0f);
            var camera = shooter.AddComponent<Camera>();
            _weapon = shooter.AddComponent<PlayerWeapon>();

            var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.name = "Target";
            target.transform.SetParent(_root.transform);
            target.transform.position = new Vector3(0f, 1f, 5f);
            _target = target.AddComponent<Damageable>();
            _target.Init(100);

            _tuning = ScriptableObject.CreateInstance<WeaponTuning>();
            _player = ScriptableObject.CreateInstance<PlayerTuning>();   // 근접 타격 수치
            _fired = 0;
            Physics.SyncTransforms();
        }

        // 검사마다 수치를 바꾼 뒤에 부른다.
        void Arm()
        {
            _weapon.Init(_player, _tuning, _weapon.GetComponent<Camera>());
            _weapon.Fired += () => _fired++;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_tuning);
            Object.Destroy(_player);
        }

        [UnityTest]
        public IEnumerator Holding_fire_damages_the_target_in_front()
        {
            Arm();
            _weapon.SetFireHeld(true);
            yield return new WaitForSeconds(0.35f);   // 초당 10발 → 3~5발
            Assert.GreaterOrEqual(_fired, 3);
            Assert.LessOrEqual(_fired, 5);
            Assert.AreEqual(Mathf.Max(0, 100 - 25 * _fired), _target.Health.Current);
        }

        [UnityTest]
        public IEnumerator Releasing_fire_stops_shooting()
        {
            Arm();
            _weapon.SetFireHeld(true);
            yield return new WaitForSeconds(0.15f);
            _weapon.SetFireHeld(false);
            int firedAtRelease = _fired;
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(firedAtRelease, 0);
            Assert.AreEqual(firedAtRelease, _fired);
        }

        [UnityTest]
        public IEnumerator Empty_magazine_reloads_from_reserve()
        {
            _tuning.magazineSize = 3;
            _tuning.startReserve = 5;
            _tuning.shotsPerSecond = 30f;
            _tuning.reloadSeconds = 0.2f;
            Arm();
            _weapon.SetFireHeld(true);
            float deadline = Time.time + 1f;
            while (_weapon.Ammo.Loaded > 0 && Time.time < deadline) yield return null;
            _weapon.SetFireHeld(false);
            Assert.AreEqual(3, _fired);
            Assert.IsTrue(_weapon.IsReloading);       // 탄창이 비면 스스로 재장전을 시작한다
            yield return new WaitForSeconds(0.35f);
            Assert.IsFalse(_weapon.IsReloading);
            Assert.AreEqual(3, _weapon.Ammo.Loaded);
            Assert.AreEqual(2, _weapon.Ammo.Reserve);
        }

        [UnityTest]
        public IEnumerator Fully_empty_weapon_ignores_fire_and_reload()
        {
            _tuning.magazineSize = 2;
            _tuning.startReserve = 0;
            _tuning.shotsPerSecond = 30f;
            Arm();
            _weapon.SetFireHeld(true);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(2, _fired);
            Assert.IsTrue(_weapon.Ammo.IsEmpty);
            _weapon.RequestReload();
            Assert.IsFalse(_weapon.IsReloading);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(2, _fired);
            Assert.AreEqual(50, _target.Health.Current);
        }

        [UnityTest]
        public IEnumerator Shots_pass_through_trigger_volumes()
        {
            var trigger = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trigger.transform.SetParent(_root.transform);
            trigger.transform.position = new Vector3(0f, 1f, 2.5f);
            trigger.GetComponent<Collider>().isTrigger = true;
            Physics.SyncTransforms();
            Arm();
            _weapon.SetFireHeld(true);
            yield return new WaitForSeconds(0.15f);
            Assert.Less(_target.Health.Current, 100);
        }

        [UnityTest]
        public IEnumerator Melee_hits_a_target_within_range()
        {
            _target.transform.position = new Vector3(0f, 1f, 1.5f);   // meleeRange 2.2 안
            Physics.SyncTransforms();
            Arm();
            yield return null;
            _weapon.RequestMelee();
            Assert.AreEqual(60, _target.Health.Current);              // meleeDamage 40
        }

        [UnityTest]
        public IEnumerator Melee_misses_a_target_out_of_range()
        {
            Arm();                                                    // 표적은 5m 앞
            yield return null;
            _weapon.RequestMelee();
            Assert.AreEqual(100, _target.Health.Current);
        }

        [UnityTest]
        public IEnumerator Melee_waits_for_its_cooldown()
        {
            _target.transform.position = new Vector3(0f, 1f, 1.5f);
            Physics.SyncTransforms();
            Arm();
            yield return null;
            _weapon.RequestMelee();
            _weapon.RequestMelee();                                   // 같은 순간의 두 번째 요청은 무시
            Assert.AreEqual(60, _target.Health.Current);
            yield return new WaitForSeconds(0.3f);
            _weapon.RequestMelee();                                   // meleeCooldown 0.6이 지나지 않았다
            Assert.AreEqual(60, _target.Health.Current);
            yield return new WaitForSeconds(0.45f);
            _weapon.RequestMelee();
            Assert.AreEqual(20, _target.Health.Current);
        }

        [UnityTest]
        public IEnumerator Melee_works_with_no_ammo_at_all()
        {
            _target.transform.position = new Vector3(0f, 1f, 1.5f);
            Physics.SyncTransforms();
            _tuning.startReserve = 0;
            Arm();
            while (_weapon.Ammo.TryConsume()) { }
            Assert.IsTrue(_weapon.Ammo.IsEmpty);
            yield return null;
            _weapon.RequestMelee();
            Assert.AreEqual(60, _target.Health.Current);
        }

        [UnityTest]
        public IEnumerator Hit_reports_the_target_and_whether_it_died()
        {
            _tuning.damage = 60;
            Arm();
            Damageable hit = null;
            int hits = 0, kills = 0;
            _weapon.HitTarget += (target, killed) => { hit = target; hits++; if (killed) kills++; };
            _weapon.SetFireHeld(true);
            yield return new WaitForSeconds(0.25f);      // 60 + 60 → 두 번째에 죽는다
            _weapon.SetFireHeld(false);
            Assert.AreEqual(_target, hit);
            Assert.GreaterOrEqual(hits, 2);
            Assert.AreEqual(1, kills);
        }

        [UnityTest]
        public IEnumerator Melee_hit_is_reported_too()
        {
            _target.transform.position = new Vector3(0f, 1f, 1.5f);
            Physics.SyncTransforms();
            Arm();
            int hits = 0;
            _weapon.HitTarget += (target, killed) => hits++;
            yield return null;
            _weapon.RequestMelee();
            Assert.AreEqual(1, hits);
        }

        // 산탄총: 탄창 6, 알갱이 8 × 12, 퍼짐 6°
        void MakeShotgun(float spreadDegrees)
        {
            _tuning.kind = WeaponKind.Pellets;
            _tuning.pelletCount = 8;
            _tuning.damage = 12;
            _tuning.spreadDegrees = spreadDegrees;
            _tuning.magazineSize = 6;
            _tuning.shotsPerSecond = 1.25f;
        }

        [UnityTest]
        public IEnumerator Shotgun_fires_all_pellets_in_one_shot()
        {
            MakeShotgun(6f);
            _target.transform.localScale = Vector3.one * 4f;     // 5m 앞 4×4m: 퍼진 알갱이가 모두 맞는다
            Physics.SyncTransforms();
            Arm();
            int hits = 0;
            _weapon.HitTarget += (target, killed) => hits++;
            _weapon.SetFireHeld(true);
            yield return null;
            _weapon.SetFireHeld(false);
            Assert.AreEqual(100 - 8 * 12, _target.Health.Current);
            Assert.AreEqual(1, _fired);
            Assert.AreEqual(1, hits);                            // 같은 대상은 한 번에 모아서 알린다
            Assert.AreEqual(5, _weapon.Ammo.Loaded);
        }

        [UnityTest]
        public IEnumerator Launcher_fires_a_grenade_that_hurts_the_target()
        {
            var template = new GameObject("Grenade Template").AddComponent<Grenade>();   // 날리기 전에는 아무것도 안 한다
            template.transform.SetParent(_root.transform);
            _tuning.kind = WeaponKind.Grenade;
            _tuning.grenadePrefab = template;
            _tuning.projectileSpeed = 22f;
            _tuning.projectileGravity = 0f;
            _tuning.explosionRadius = 3f;
            _tuning.explosionDamage = 90;
            Arm();
            bool reported = false;
            _weapon.HitTarget += (target, killed) => reported |= target == _target;
            _weapon.SetFireHeld(true);
            yield return null;
            _weapon.SetFireHeld(false);
            Assert.AreEqual(1, _fired);
            Assert.AreEqual(100, _target.Health.Current);               // 곧게 맞는 총알이 아니라 날아가는 중이다
            yield return new WaitForSeconds(0.5f);                     // 4.5m를 초속 22로
            Assert.LessOrEqual(_target.Health.Current, 100 - 80);     // 표적 면에서 터져 거의 90을 다 받는다
            Assert.IsTrue(reported);
        }

        [UnityTest]
        public IEnumerator Pellets_spread_within_the_cone()
        {
            MakeShotgun(6f);
            _target.transform.position = new Vector3(0f, 1f, 20f);
            _target.transform.localScale = new Vector3(20f, 20f, 0.2f);   // 20m 앞 큰 벽: 알갱이가 다 닿는다
            Physics.SyncTransforms();
            Arm();
            var points = new System.Collections.Generic.List<Vector3>();
            _weapon.Impact += point => points.Add(point);
            _weapon.SetFireHeld(true);
            yield return null;
            _weapon.SetFireHeld(false);
            Assert.AreEqual(8, points.Count);
            float coneRadius = Mathf.Tan(6f * Mathf.Deg2Rad) * 19.9f;
            float widest = 0f;
            foreach (var point in points)
            {
                float offset = new Vector2(point.x, point.y - 1f).magnitude;
                Assert.LessOrEqual(offset, coneRadius + 0.01f);
                widest = Mathf.Max(widest, offset);
            }
            Assert.Greater(widest, 0.05f);                        // 한 점에 몰리지 않고 퍼진다
        }
    }
}
