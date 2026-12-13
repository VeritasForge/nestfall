using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    public class WaveSpawnerTests
    {
        GameObject _root;
        Player _player;
        WaveSpawner _spawner;
        WaveTuning _waves;
        EnemyTuning _enemy;
        EnemyCharger _chargerTemplate;
        AmmoPickup _pickupTemplate;
        readonly List<int> _started = new List<int>();

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            TestRig.MakeNavFloor(_root.transform, 40f);
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, 0f));

            // 프리팹 대신 쓰는 견본. 구석에 두고 복제해서 쓴다.
            var charger = new GameObject("Charger Template");
            charger.transform.SetParent(_root.transform);
            charger.transform.position = new Vector3(18f, 0f, 18f);
            var capsule = charger.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.5f, 0f);
            capsule.height = 1f;
            capsule.radius = 0.4f;
            _chargerTemplate = charger.AddComponent<EnemyCharger>();

            var pickup = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pickup.name = "Pickup Template";
            pickup.transform.SetParent(_root.transform);
            pickup.transform.position = new Vector3(-18f, 0.3f, 18f);
            pickup.transform.localScale = Vector3.one * 0.4f;
            pickup.GetComponent<Collider>().isTrigger = true;
            pickup.AddComponent<Rigidbody>().isKinematic = true;
            _pickupTemplate = pickup.AddComponent<AmmoPickup>();

            var spawnA = new GameObject("Spawn A").transform;
            spawnA.SetParent(_root.transform);
            spawnA.position = new Vector3(0f, 0f, 12f);
            var spawnB = new GameObject("Spawn B").transform;
            spawnB.SetParent(_root.transform);
            spawnB.position = new Vector3(12f, 0f, 0f);

            _waves = ScriptableObject.CreateInstance<WaveTuning>();
            _waves.spawnInterval = 0.05f;
            _waves.secondsBetweenWaves = 0.3f;
            _enemy = ScriptableObject.CreateInstance<EnemyTuning>();
            _enemy.moveSpeed = 0.5f;          // 검사 도중 플레이어에게 닿지 않게 느리게
            _enemy.ammoDropChance = 0f;

            var spawnerObject = new GameObject("Waves");
            spawnerObject.transform.SetParent(_root.transform);
            _spawner = spawnerObject.AddComponent<WaveSpawner>();
            _spawner.Configure(_waves, _enemy, _chargerTemplate, _pickupTemplate, new[] { spawnA, spawnB });
            _started.Clear();
            _spawner.WaveStarted += wave => _started.Add(wave);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_waves);
            Object.Destroy(_enemy);
        }

        List<EnemyCharger> Spawned()
        {
            var result = new List<EnemyCharger>();
            foreach (var charger in Object.FindObjectsByType<EnemyCharger>(FindObjectsSortMode.None))
                if (charger != _chargerTemplate) result.Add(charger);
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
            foreach (var charger in Spawned()) charger.GetComponent<Damageable>().ApplyDamage(1000);
        }

        [UnityTest]
        public IEnumerator Enemies_get_faster_each_wave_up_to_their_top_speed()
        {
            _waves.firstWaveCount = 1;
            _waves.addPerWave = 0;
            _waves.firstWaveSpeed = 0.2f;
            _waves.speedPerWave = 0.2f;
            _enemy.moveSpeed = 0.5f;                       // 가장 빠른 속도
            _spawner.Begin(_player.Body, _player.Weapon);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0.2f, Spawned()[0].MoveSpeed, 1e-4f);

            KillAll();
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(2, _spawner.Wave);
            Assert.AreEqual(0.4f, Spawned()[0].MoveSpeed, 1e-4f);

            KillAll();
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(3, _spawner.Wave);
            Assert.AreEqual(0.5f, Spawned()[0].MoveSpeed, 1e-4f);   // 0.6이 아니라 가장 빠른 속도에서 멈춘다
        }

        [UnityTest]
        public IEnumerator First_wave_spawns_its_scheduled_number()
        {
            _waves.firstWaveCount = 3;
            _spawner.Begin(_player.Body, _player.Weapon);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, _spawner.Wave);
            Assert.AreEqual(3, _spawner.Alive);
            Assert.AreEqual(3, Spawned().Count);
            Assert.AreEqual(new[] { 1 }, _started.ToArray());
        }

        [UnityTest]
        public IEnumerator Next_wave_starts_after_the_pause_once_everyone_is_dead()
        {
            _waves.firstWaveCount = 2;
            _waves.addPerWave = 1;
            _spawner.Begin(_player.Body, _player.Weapon);
            yield return new WaitForSeconds(0.3f);
            KillAll();
            Assert.AreEqual(0, _spawner.Alive);
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(1, _spawner.Wave);            // secondsBetweenWaves 0.3이 지나지 않았다
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(2, _spawner.Wave);
            Assert.AreEqual(3, _spawner.Alive);           // 2 + 1
            Assert.AreEqual(new[] { 1, 2 }, _started.ToArray());
        }

        [UnityTest]
        public IEnumerator Alive_enemies_never_exceed_the_cap()
        {
            _waves.firstWaveCount = 10;
            _waves.maxAlive = 4;
            _spawner.Begin(_player.Body, _player.Weapon);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(4, _spawner.Alive);
            Assert.AreEqual(4, Spawned().Count);
        }

        [UnityTest]
        public IEnumerator Dead_enemy_drops_ammo_that_refills_the_reserve_on_touch()
        {
            _waves.firstWaveCount = 1;
            _enemy.ammoDropChance = 1f;
            _spawner.Begin(_player.Body, _player.Weapon);
            _player.Weapon.Current.Tuning.pickupAmount = 12;   // 줍는 양은 무기마다 정한다
            yield return new WaitForSeconds(0.2f);
            var ammo = _player.Weapon.Ammo;
            while (ammo.TryConsume()) { }
            ammo.Reload();                                 // 예비 96 → 72
            Assert.AreEqual(72, ammo.Reserve);

            KillAll();
            yield return null;
            Assert.AreEqual(1, Pickups().Count);
            var pickup = Pickups()[0];

            // 플레이어를 탄약 위로 옮긴다
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = new Vector3(pickup.transform.position.x, 0.1f, pickup.transform.position.z);
            controller.enabled = true;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(84, ammo.Reserve);
            Assert.AreEqual(0, Pickups().Count);
        }

        [UnityTest]
        public IEnumerator Full_reserve_leaves_the_pickup_on_the_floor()
        {
            _waves.firstWaveCount = 1;
            _enemy.ammoDropChance = 1f;
            _spawner.Begin(_player.Body, _player.Weapon);
            yield return new WaitForSeconds(0.2f);
            var ammo = _player.Weapon.Ammo;
            ammo.AddReserve(1000);                         // 예비를 가득 채운다
            int full = ammo.Reserve;

            KillAll();
            yield return null;
            var pickup = Pickups()[0];
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = new Vector3(pickup.transform.position.x, 0.1f, pickup.transform.position.z);
            controller.enabled = true;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(full, ammo.Reserve);
            Assert.AreEqual(1, Pickups().Count);
        }

        [UnityTest]
        public IEnumerator Game_loop_starts_the_waves_and_death_stops_new_spawns()
        {
            _waves.firstWaveCount = 5;
            _waves.spawnInterval = 0.2f;
            var loop = new GameObject("Game").AddComponent<GameLoop>();
            loop.transform.SetParent(_root.transform);
            loop.RestartAction = () => { };
            loop.Begin(_player, _spawner);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, _spawner.Wave);
            int aliveAtDeath = _spawner.Alive;
            Assert.Greater(aliveAtDeath, 0);
            Assert.Less(aliveAtDeath, 5);

            _player.Body.ApplyDamage(1000);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(aliveAtDeath, _spawner.Alive);   // 전사한 뒤에는 더 나오지 않는다
        }

        void MovePlayer(Vector3 position)
        {
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = position;
            controller.enabled = true;
        }

        [UnityTest]
        public IEnumerator Spawn_points_close_to_the_player_are_skipped()
        {
            MovePlayer(new Vector3(0f, 0.1f, 10f));          // Spawn A(0, 0, 12)에서 2m, Spawn B(12, 0, 0)에서 약 15.6m
            _waves.firstWaveCount = 3;
            _waves.minSpawnDistance = 8f;
            _spawner.Begin(_player.Body, _player.Weapon);
            yield return new WaitForSeconds(0.3f);
            var spawned = Spawned();
            Assert.AreEqual(3, spawned.Count);
            foreach (var charger in spawned)
                Assert.Greater(Vector3.Distance(charger.transform.position, _player.transform.position), 8f);
        }

        [UnityTest]
        public IEnumerator When_every_point_is_close_the_farthest_one_is_used()
        {
            _waves.firstWaveCount = 2;
            _waves.minSpawnDistance = 100f;                   // 모든 지점이 가깝다
            MovePlayer(new Vector3(0f, 0.1f, 2f));           // A까지 10m, B까지 약 12.2m → B가 가장 멀다
            _spawner.Begin(_player.Body, _player.Weapon);
            yield return new WaitForSeconds(0.3f);
            var spawned = Spawned();
            Assert.AreEqual(2, spawned.Count);
            foreach (var charger in spawned)
                Assert.Less(Vector3.Distance(charger.transform.position, new Vector3(12f, 0f, 0f)), 1.5f);
        }
    }
}
