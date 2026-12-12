using System;
using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 적 무리를 차례로 내보낸다. 한 무리가 모두 죽으면 잠시 뒤 더 큰 무리가 나온다.
    public sealed class WaveSpawner : MonoBehaviour
    {
        const float PickupHeight = 0.3f;

        [SerializeField] WaveTuning tuning;
        [SerializeField] EnemyTuning enemyTuning;
        [SerializeField] EnemyCharger chargerPrefab;
        [SerializeField] AmmoPickup ammoPickupPrefab;
        [SerializeField] Transform[] spawnPoints;

        Damageable _target;
        PlayerWeapon _weapon;
        bool _running;
        int _toSpawn;
        int _spawnedThisWave;
        float _spawnTimer;
        float _pauseTimer;

        public int Wave { get; private set; }     // 1부터
        public int Alive { get; private set; }
        public event Action<int> WaveStarted;

        public void Configure(WaveTuning waves, EnemyTuning enemy, EnemyCharger charger,
            AmmoPickup ammoPickup, Transform[] points)
        {
            tuning = waves;
            enemyTuning = enemy;
            chargerPrefab = charger;
            ammoPickupPrefab = ammoPickup;
            spawnPoints = points;
        }

        public void Begin(Damageable target, PlayerWeapon weapon)
        {
            _target = target;
            _weapon = weapon;
            _running = true;
            StartWave(1);
        }

        void StartWave(int wave)
        {
            Wave = wave;
            _toSpawn = WaveSchedule.EnemyCount(wave, tuning.firstWaveCount, tuning.addPerWave, tuning.maxAlive);
            _spawnedThisWave = 0;
            _spawnTimer = 0f;
            _pauseTimer = 0f;
            WaveStarted?.Invoke(wave);
        }

        void Update()
        {
            if (!_running || _target == null || _target.Health.IsDead) return;
            float dt = Time.deltaTime;

            if (_toSpawn > 0)
            {
                _spawnTimer -= dt;
                if (_spawnTimer <= 0f && Alive < tuning.maxAlive)
                {
                    SpawnOne();
                    _spawnTimer = tuning.spawnInterval;
                }
                return;
            }

            if (Alive > 0) return;
            _pauseTimer += dt;
            if (_pauseTimer >= tuning.secondsBetweenWaves) StartWave(Wave + 1);
        }

        void SpawnOne()
        {
            Transform point = SpawnPointByDistance(_spawnedThisWave);
            // 만든 적과 탄약은 이 오브젝트 아래에 모아 둔다.
            EnemyCharger enemy = Instantiate(chargerPrefab, point.position, point.rotation, transform);
            enemy.Init(enemyTuning, _target);
            enemy.Died += OnEnemyDied;
            Alive++;
            _toSpawn--;
            _spawnedThisWave++;
        }

        // 표적에게서 먼 출현 지점부터 차례로 돌아가며 쓴다.
        Transform SpawnPointByDistance(int order)
        {
            var sorted = (Transform[])spawnPoints.Clone();
            Vector3 origin = _target.transform.position;
            Array.Sort(sorted, (a, b) =>
                (b.position - origin).sqrMagnitude.CompareTo((a.position - origin).sqrMagnitude));
            return sorted[order % sorted.Length];
        }

        void OnEnemyDied(EnemyCharger enemy)
        {
            Alive--;
            if (ammoPickupPrefab == null) return;
            float chance = enemyTuning.ammoDropChance;
            if (chance < 1f && UnityEngine.Random.value >= chance) return;

            Vector3 position = enemy.transform.position + Vector3.up * PickupHeight;
            AmmoPickup pickup = Instantiate(ammoPickupPrefab, position, Quaternion.identity, transform);
            pickup.Init(enemyTuning.ammoDropAmount, _weapon);
        }
    }
}
