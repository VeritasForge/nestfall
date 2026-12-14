using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 효과: 장면의 Effects 하나가 종류별 풀(최대 32개)에서 파티클을 꺼내 쓴다.
    // 쏘면 총구에서 불꽃, 적을 맞히면 체액, 벽을 맞히면 불똥, 폭발 한 번에 폭발 효과 하나.
    public class EffectsTests
    {
        GameObject _root;
        Effects _effects;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            var holder = new GameObject("Effects");
            holder.SetActive(false);
            holder.transform.SetParent(_root.transform);
            _effects = holder.AddComponent<Effects>();
            var prefabs = new ParticleSystem[System.Enum.GetValues(typeof(EffectKind)).Length];
            for (int i = 0; i < prefabs.Length; i++) prefabs[i] = MakePrefab(((EffectKind)i).ToString());
            TestRig.SetField(_effects, "prefabs", prefabs);
            holder.SetActive(true);
        }

        [TearDown]
        public void TearDown() => Object.Destroy(_root);

        ParticleSystem MakePrefab(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(_root.transform);
            var particles = go.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.duration = 0.3f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 0.3f;
            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 3) });
            return particles;
        }

        [UnityTest]
        public IEnumerator Firing_plays_a_muzzle_effect_at_the_muzzle()
        {
            var player = TestRig.MakePlayer(_root.transform, Vector3.zero, withMuzzle: true);
            var weapon = (WeaponTuning)typeof(Player).GetField("weaponTuning",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(player);
            weapon.muzzleScale = 1.6f;
            yield return null;
            var muzzle = player.GetComponentInChildren<MuzzleFlash>().transform;
            Vector3 atShot = muzzle.position;                 // 쏜 뒤에는 총이 뒤로 밀리므로 쏘기 직전의 총구 자리
            int before = Effects.PlayedCount(EffectKind.Muzzle);
            player.Weapon.SetFireHeld(true);
            yield return null;
            player.Weapon.SetFireHeld(false);
            Assert.AreEqual(before + 1, Effects.PlayedCount(EffectKind.Muzzle));
            Assert.Less(Vector3.Distance(atShot, Effects.LastPosition(EffectKind.Muzzle)), 0.01f);
            Assert.AreEqual(1.6f, Effects.LastScale(EffectKind.Muzzle), 0.001f);
            var flash = muzzle.GetComponentInChildren<ParticleSystem>();
            Assert.IsNotNull(flash);                                                     // 총구에 붙어 따라간다
            Assert.AreEqual(ParticleSystemSimulationSpace.Local, flash.main.simulationSpace);
            Assert.AreEqual(1, _effects.InstanceCount(EffectKind.Muzzle));
        }

        [UnityTest]
        public IEnumerator Muzzle_flash_moves_with_the_gun()
        {
            var gun = new GameObject("Gun").transform;
            gun.SetParent(_root.transform);
            gun.position = new Vector3(0f, 1f, 0f);
            Effects.Play(EffectKind.Muzzle, gun.position, Vector3.forward, 1f, gun);
            yield return null;
            gun.position += new Vector3(3f, 0f, 0f);                          // 쏘면서 옆으로 움직임
            yield return null;
            var flash = gun.GetComponentInChildren<ParticleSystem>();
            var alive = new ParticleSystem.Particle[16];
            int count = flash.GetParticles(alive);
            Assert.Greater(count, 0);
            var main = flash.main;
            Assert.AreEqual(0, _effects.GetComponentsInChildren<ParticleSystem>().Length);   // 풀 아래에 남겨지지 않음
            for (int i = 0; i < count; i++)
            {
                Vector3 world = main.simulationSpace == ParticleSystemSimulationSpace.Custom
                    ? main.customSimulationSpace.TransformPoint(alive[i].position)
                    : main.simulationSpace == ParticleSystemSimulationSpace.Local ? flash.transform.TransformPoint(alive[i].position) : alive[i].position;
                Assert.Greater(world.x, 1.5f);                                // 총을 따라왔다: 옛 자리(0)보다 새 자리(3)에 가깝다(퍼지는 각도만큼 옆으로 흩어짐)
            }
        }

        [UnityTest]
        public IEnumerator Hitting_an_enemy_plays_goo_and_hitting_a_wall_plays_sparks()
        {
            var shooter = new GameObject("Shooter");
            shooter.transform.SetParent(_root.transform);
            shooter.transform.position = new Vector3(0f, 1f, 0f);
            var camera = shooter.AddComponent<Camera>();
            var weapon = shooter.AddComponent<PlayerWeapon>();
            var enemy = GameObject.CreatePrimitive(PrimitiveType.Cube);
            enemy.transform.SetParent(_root.transform);
            enemy.transform.position = new Vector3(0f, 1f, 5f);
            enemy.AddComponent<Damageable>().Init(1000);
            var tuning = ScriptableObject.CreateInstance<WeaponTuning>();
            weapon.Init(ScriptableObject.CreateInstance<PlayerTuning>(), tuning, camera);
            Physics.SyncTransforms();

            int goo = Effects.PlayedCount(EffectKind.Goo), sparks = Effects.PlayedCount(EffectKind.Spark);
            weapon.SetFireHeld(true);
            yield return null;
            weapon.SetFireHeld(false);
            Assert.AreEqual(goo + 1, Effects.PlayedCount(EffectKind.Goo));
            Assert.AreEqual(sparks, Effects.PlayedCount(EffectKind.Spark));
            Assert.AreEqual(4.5f, Effects.LastPosition(EffectKind.Goo).z, 0.01f);   // 맞은 면

            Object.Destroy(enemy.GetComponent<Damageable>());   // 이제 그냥 벽
            yield return new WaitForSeconds(0.2f);
            weapon.SetFireHeld(true);
            yield return null;
            weapon.SetFireHeld(false);
            Assert.AreEqual(goo + 1, Effects.PlayedCount(EffectKind.Goo));
            Assert.AreEqual(sparks + 1, Effects.PlayedCount(EffectKind.Spark));
            Object.Destroy(tuning);
        }

        [UnityTest]
        public IEnumerator Explosion_plays_once_per_detonation()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_root.transform);
            floor.transform.localScale = new Vector3(20f, 1f, 20f);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            Physics.SyncTransforms();
            var launcher = ScriptableObject.CreateInstance<WeaponTuning>();
            launcher.kind = WeaponKind.Grenade;
            int before = Effects.PlayedCount(EffectKind.Explosion);
            var grenade = new GameObject("Grenade").AddComponent<Grenade>();
            grenade.transform.SetParent(_root.transform);
            grenade.Launch(new Vector3(0f, 1f, 0f), new Vector3(0f, -2f, 6f), launcher, ~0, 1, null, null);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(grenade == null);
            Assert.AreEqual(before + 1, Effects.PlayedCount(EffectKind.Explosion));     // 유탄 1발 → 폭발 1

            Explosion.Detonate(new Vector3(3f, 1f, 3f), 2.5f, 20, 1, null, null);        // 처치 폭발도 같은 길
            Assert.AreEqual(before + 2, Effects.PlayedCount(EffectKind.Explosion));
            Assert.AreEqual(new Vector3(3f, 1f, 3f), Effects.LastPosition(EffectKind.Explosion));
            Object.Destroy(launcher);
        }

        [UnityTest]
        public IEnumerator Pool_reuses_effects_under_load()
        {
            int before = Effects.PlayedCount(EffectKind.Spark);
            for (int i = 0; i < 200; i++) Effects.Play(EffectKind.Spark, new Vector3(i * 0.1f, 1f, 0f), Vector3.up);
            yield return null;
            Assert.AreEqual(before + 200, Effects.PlayedCount(EffectKind.Spark));
            Assert.LessOrEqual(_effects.InstanceCount(EffectKind.Spark), Effects.PoolSize);
            Assert.AreEqual(Effects.PoolSize, 32);
        }

        [UnityTest]
        public IEnumerator Acid_glob_puffs_on_launch_and_splashes_where_it_hits()
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(_root.transform);
            wall.transform.position = new Vector3(0f, 1f, 4f);
            Physics.SyncTransforms();
            int spit = Effects.PlayedCount(EffectKind.Spit), splash = Effects.PlayedCount(EffectKind.SpitSplash);
            var glob = new GameObject("Glob").AddComponent<AcidGlob>();
            glob.transform.SetParent(_root.transform);
            glob.Launch(new Vector3(0f, 1f, 0f), new Vector3(0f, 0f, 12f), 10, null, ~0);
            Assert.AreEqual(spit + 1, Effects.PlayedCount(EffectKind.Spit));
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(glob == null);
            Assert.AreEqual(splash + 1, Effects.PlayedCount(EffectKind.SpitSplash));
            Assert.AreEqual(3.5f, Effects.LastPosition(EffectKind.SpitSplash).z, 0.01f);   // 벽의 앞면
        }

        [UnityTest]
        public IEnumerator Without_an_effects_object_playing_does_nothing()
        {
            Object.Destroy(_effects.gameObject);
            yield return null;
            int before = Effects.PlayedCount(EffectKind.Steam);
            Assert.DoesNotThrow(() => Effects.Play(EffectKind.Steam, Vector3.zero, Vector3.up));
            Assert.AreEqual(before + 1, Effects.PlayedCount(EffectKind.Steam));   // 셈은 하되 아무것도 만들지 않는다
        }
    }
}
