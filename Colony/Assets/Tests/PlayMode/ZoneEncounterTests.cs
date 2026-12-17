using System.Collections;
using System.Collections.Generic;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 구역 전투: 웨이브를 차례로 내보내고 모두 처치하면 한 번 정리된다. 적 3종이 섞인다.
    // 바닥 40×40m(가장자리 ±20), 플레이어는 원점, 출현 지점 A(0, 0, 12)와 B(12, 0, 0).
    public class ZoneEncounterTests
    {
        GameObject _root;
        Player _player;
        ZoneEncounter _encounter;
        EncounterTuning _tuning;
        EnemyRoster _roster;
        EnemyTuning _swarmer;
        SpitterTuning _spitter;
        BruteTuning _brute;
        AmmoPickup _pickupTemplate;
        Transform _spawnA, _spawnB;
        int _cleared;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            TestRig.MakeNavFloor(_root.transform, 40f);
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, 0f));

            // 프리팹 대신 쓰는 견본. 구석에 두고 복제해서 쓴다(Init 전에는 움직이지 않는다).
            _swarmer = ScriptableObject.CreateInstance<EnemyTuning>();
            _swarmer.moveSpeed = 0.5f;                      // 검사 도중 플레이어에게 닿지 않게 느리게
            _swarmer.ammoDropChance = 0f;
            _spitter = ScriptableObject.CreateInstance<SpitterTuning>();
            _spitter.moveSpeed = 0.5f;
            _spitter.ammoDropChance = 0f;
            _spitter.spitRange = 0f;                        // 검사에서는 뱉지 않는다
            _brute = ScriptableObject.CreateInstance<BruteTuning>();
            _brute.moveSpeed = 0.5f;
            _brute.ammoDropChance = 0f;
            _brute.chargeRange = 0f;
            _roster = ScriptableObject.CreateInstance<EnemyRoster>();
            _roster.swarmer = Template<EnemyCharger>("Swarmer Template", new Vector3(18f, 0f, 18f));
            _roster.swarmerTuning = _swarmer;
            _roster.spitter = Template<EnemySpitter>("Spitter Template", new Vector3(-18f, 0f, 18f));
            _roster.spitterTuning = _spitter;
            _roster.brute = Template<EnemyBrute>("Brute Template", new Vector3(18f, 0f, -18f));
            _roster.bruteTuning = _brute;

            var pickup = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pickup.name = "Pickup Template";
            pickup.transform.SetParent(_root.transform);
            pickup.transform.position = new Vector3(-18f, 0.3f, -18f);
            pickup.transform.localScale = Vector3.one * 0.4f;
            pickup.GetComponent<Collider>().isTrigger = true;
            pickup.AddComponent<Rigidbody>().isKinematic = true;
            _pickupTemplate = pickup.AddComponent<AmmoPickup>();

            _spawnA = Point("Spawn A", new Vector3(0f, 0f, 12f));
            _spawnB = Point("Spawn B", new Vector3(12f, 0f, 0f));

            _tuning = ScriptableObject.CreateInstance<EncounterTuning>();
            _tuning.spawnInterval = 0.05f;
            _tuning.secondsBetweenWaves = 0.3f;
            _tuning.swarmerFirstSpeed = 0.2f;
            _tuning.swarmerSpeedPerDepth = 0.2f;
            _encounter = new GameObject("Encounter").AddComponent<ZoneEncounter>();
            _encounter.transform.SetParent(_root.transform);
            _encounter.Configure(_tuning, _roster, _pickupTemplate, new[] { _spawnA, _spawnB });
            _cleared = 0;
            _encounter.ZoneCleared += () => _cleared++;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            foreach (var asset in new Object[] { _tuning, _roster, _swarmer, _spitter, _brute }) Object.Destroy(asset);
        }

        Enemy Template<T>(string name, Vector3 position) where T : Enemy
        {
            var body = new GameObject(name);
            body.transform.SetParent(_root.transform);
            body.transform.position = position;
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.5f, 0f);
            capsule.height = 1f;
            capsule.radius = 0.4f;
            return body.AddComponent<T>();
        }

        Transform Point(string name, Vector3 position)
        {
            var point = new GameObject(name).transform;
            point.SetParent(_root.transform);
            point.position = position;
            return point;
        }

        void Begin(params WaveSpec[] waves) =>
            _encounter.BeginWaves(_player.Body, _player.Weapon, new PlayerStats(), waves, 1);

        static WaveSpec Swarm(int n) => new WaveSpec { Swarmers = n };

        List<T> Spawned<T>() where T : Enemy
        {
            var result = new List<T>();
            foreach (var enemy in _encounter.Enemies) if (enemy is T typed) result.Add(typed);
            return result;
        }

        List<AmmoPickup> Pickups()
        {
            var result = new List<AmmoPickup>();
            foreach (var pickup in Object.FindObjectsByType<AmmoPickup>(FindObjectsSortMode.None))
                if (pickup != _pickupTemplate) result.Add(pickup);
            return result;
        }

        void KillAll()
        {
            foreach (var enemy in new List<Enemy>(_encounter.Enemies)) enemy.GetComponent<Damageable>().ApplyDamage(100000);
        }

        void MovePlayer(Vector3 position)
        {
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = position;
            controller.enabled = true;
        }

        [UnityTest]
        public IEnumerator Waves_come_in_order_and_the_zone_clears_once()
        {
            Begin(Swarm(2), Swarm(1));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, _encounter.Wave);
            Assert.AreEqual(2, _encounter.WaveCount);
            Assert.AreEqual(2, _encounter.Alive);
            KillAll();
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(1, _encounter.Wave);                     // 웨이브 사이 0.3초가 지나지 않았다
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(2, _encounter.Wave);
            Assert.AreEqual(1, _encounter.Alive);
            Assert.AreEqual(0, _cleared);
            KillAll();
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(1, _cleared);
            Assert.IsTrue(_encounter.IsCleared);
            Assert.AreEqual(0, _encounter.Alive);
        }

        [UnityTest]
        public IEnumerator Mixed_wave_spawns_each_kind()
        {
            Begin(new WaveSpec { Swarmers = 2, Spitters = 1, Brutes = 1 });
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(2, Spawned<EnemyCharger>().Count);
            Assert.AreEqual(1, Spawned<EnemySpitter>().Count);
            Assert.AreEqual(1, Spawned<EnemyBrute>().Count);
        }

        [UnityTest]
        public IEnumerator Swarmers_get_faster_with_depth_up_to_their_top_speed()
        {
            _encounter.BeginWaves(_player.Body, _player.Weapon, new PlayerStats(), new[] { Swarm(1) }, 1);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0.2f, Spawned<EnemyCharger>()[0].MoveSpeed, 1e-4f);   // 깊이 1: 처음 빠르기
            KillAll();
            yield return new WaitForSeconds(0.1f);
            _encounter.BeginWaves(_player.Body, _player.Weapon, new PlayerStats(), new[] { Swarm(1) }, 2);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0.4f, Spawned<EnemyCharger>()[0].MoveSpeed, 1e-4f);   // 깊이 2: +0.2
            KillAll();
            yield return new WaitForSeconds(0.1f);
            _encounter.BeginWaves(_player.Body, _player.Weapon, new PlayerStats(), new[] { Swarm(1) }, 5);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0.5f, Spawned<EnemyCharger>()[0].MoveSpeed, 1e-4f);   // 떼 생물의 가장 빠른 속도에서 멈춘다
        }

        [UnityTest]
        public IEnumerator Alive_enemies_never_exceed_the_cap()
        {
            _tuning.maxAlive = 4;
            Begin(Swarm(10));
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(4, _encounter.Alive);
            KillAll();
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(4, _encounter.Alive);                     // 한 웨이브 안에서도 동시에 4마리까지만
        }

        [UnityTest]
        public IEnumerator Dead_enemy_drops_ammo_that_refills_the_reserve_on_touch()
        {
            _swarmer.ammoDropChance = 1f;
            Begin(Swarm(1));
            _player.Weapon.Current.Tuning.pickupAmount = 12;
            yield return new WaitForSeconds(0.2f);
            var ammo = _player.Weapon.Ammo;
            while (ammo.TryConsume()) { }
            ammo.Reload();                                             // 예비 96 → 72
            KillAll();
            yield return null;
            Assert.AreEqual(1, Pickups().Count);
            var pickup = Pickups()[0];
            Assert.AreEqual(1, _encounter.Pickups.Count);              // 전체 지도가 읽는 목록
            Assert.AreSame(pickup, _encounter.Pickups[0]);
            MovePlayer(new Vector3(pickup.transform.position.x, 0.1f, pickup.transform.position.z));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(84, ammo.Reserve);
            Assert.AreEqual(0, Pickups().Count);
            Assert.AreEqual(0, _encounter.Pickups.Count);
        }

        [UnityTest]
        public IEnumerator Full_reserve_leaves_the_pickup_on_the_floor()
        {
            _swarmer.ammoDropChance = 1f;
            Begin(Swarm(1));
            yield return new WaitForSeconds(0.2f);
            var ammo = _player.Weapon.Ammo;
            ammo.AddReserve(1000);
            int full = ammo.Reserve;
            KillAll();
            yield return null;
            var pickup = Pickups()[0];
            MovePlayer(new Vector3(pickup.transform.position.x, 0.1f, pickup.transform.position.z));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(full, ammo.Reserve);
            Assert.AreEqual(1, Pickups().Count);
        }

        [UnityTest]
        public IEnumerator Player_death_stops_new_spawns()
        {
            _tuning.spawnInterval = 0.2f;
            Begin(Swarm(5));
            yield return new WaitForSeconds(0.3f);
            int aliveAtDeath = _encounter.Alive;
            Assert.Greater(aliveAtDeath, 0);
            Assert.Less(aliveAtDeath, 5);
            _player.Body.ApplyDamage(1000);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(aliveAtDeath, _encounter.Alive);
        }

        [UnityTest]
        public IEnumerator Spawn_points_close_to_the_player_are_skipped()
        {
            MovePlayer(new Vector3(0f, 0.1f, 10f));                   // A에서 2m, B에서 약 15.6m
            Begin(Swarm(3));
            yield return new WaitForSeconds(0.3f);
            var spawned = Spawned<EnemyCharger>();
            Assert.AreEqual(3, spawned.Count);
            foreach (var enemy in spawned)
                Assert.Greater(Vector3.Distance(enemy.transform.position, _player.transform.position), 8f);
        }

        [UnityTest]
        public IEnumerator When_every_point_is_close_the_farthest_one_is_used()
        {
            _tuning.minSpawnDistance = 100f;
            MovePlayer(new Vector3(0f, 0.1f, 2f));                    // A까지 10m, B까지 약 12.2m
            Begin(Swarm(2));
            yield return new WaitForSeconds(0.3f);
            var spawned = Spawned<EnemyCharger>();
            Assert.AreEqual(2, spawned.Count);
            foreach (var enemy in spawned)
                Assert.Less(Vector3.Distance(enemy.transform.position, _spawnB.position), 1.5f);
        }

        [UnityTest]
        public IEnumerator Stuck_enemy_near_the_map_is_moved_back_onto_it()
        {
            _spawnA.position = new Vector3(0f, 0f, 22f);              // 바닥 끝(20)에서 2m 밖
            _spawnB.position = new Vector3(0f, 0f, 22f);
            Begin(Swarm(1));
            yield return new WaitForSeconds(2.5f);
            var enemy = Spawned<EnemyCharger>()[0];
            Assert.IsTrue(enemy.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh);
            Assert.LessOrEqual(enemy.transform.position.z, 20f);
        }

        [UnityTest]
        public IEnumerator Stuck_enemy_far_from_the_map_is_removed_so_the_zone_can_clear()
        {
            _spawnA.position = new Vector3(0f, 0f, 40f);              // 지도에서 20m 밖
            _spawnB.position = new Vector3(0f, 0f, 40f);
            Begin(Swarm(1));
            yield return new WaitForSeconds(2.8f);
            Assert.AreEqual(1, _cleared);
        }

        [UnityTest]
        public IEnumerator Scavenger_raises_ammo_drop_chance()
        {
            UnityEngine.Random.InitState(20261214);                 // 같은 결과가 나오게
            _swarmer.ammoDropChance = 0.4f;
            _tuning.spawnInterval = 0f;
            var stats = new PlayerStats();
            stats.Apply(UpgradeId.Scavenger);                       // 0.4 + 0.2
            _encounter.BeginWaves(_player.Body, _player.Weapon, stats, new[] { new WaveSpec { Swarmers = 300 } }, 1);
            float end = Time.realtimeSinceStartup + 60f;
            while (_cleared == 0 && Time.realtimeSinceStartup < end)
            {
                foreach (var enemy in new List<Enemy>(_encounter.Enemies)) enemy.GetComponent<Damageable>().ApplyDamage(100000);
                yield return null;
            }
            Assert.AreEqual(1, _cleared);
            float ratio = _encounter.GetComponentsInChildren<AmmoPickup>(true).Length / 300f;
            Assert.AreEqual(0.6f, ratio, 0.07f);
        }

        // ── 3단계: 보스전이 바깥에서 만든 적을 맡긴다 ──

        [UnityTest]
        public IEnumerator Adopted_enemy_keeps_the_zone_open_until_it_dies()
        {
            var killed = new List<Enemy>();
            _encounter.EnemyKilled += enemy => killed.Add(enemy);
            _encounter.BeginWaves(_player.Body, _player.Weapon, null, new WaveSpec[0], 9);
            var outsider = Object.Instantiate(_roster.swarmer, new Vector3(0f, 0f, 15f), Quaternion.identity, _root.transform);
            outsider.Init(_swarmer, _player.Body);
            _encounter.Adopt(outsider);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(_encounter.IsCleared);
            Assert.AreEqual(1, _encounter.Alive);
            outsider.GetComponent<Damageable>().ApplyDamage(100000);
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(_encounter.IsCleared);
            Assert.AreEqual(1, _cleared);
            Assert.AreEqual(1, killed.Count);
        }

        [UnityTest]
        public IEnumerator SpawnSwarmer_is_tracked_like_a_wave_enemy()
        {
            _encounter.BeginWaves(_player.Body, _player.Weapon, null, new WaveSpec[0], 2);
            var guard = Object.Instantiate(_roster.swarmer, new Vector3(0f, 0f, -15f), Quaternion.identity, _root.transform);
            guard.Init(_swarmer, _player.Body);
            _encounter.Adopt(guard);                                      // 정리되지 않게 하나를 맡겨 둔다
            var swarmer = _encounter.SpawnSwarmer(_spawnA);
            Assert.IsNotNull(swarmer);
            Assert.AreEqual(2, _encounter.Alive);
            Assert.Less(Vector3.Distance(swarmer.transform.position, _spawnA.position), 0.5f);
            Assert.AreEqual(_tuning.swarmerFirstSpeed + _tuning.swarmerSpeedPerDepth, swarmer.MoveSpeed, 0.01f);   // 깊이 2의 빠르기
            swarmer.GetComponent<Damageable>().ApplyDamage(100000);
            yield return null;
            Assert.AreEqual(1, _encounter.Alive);
        }
    }
}
