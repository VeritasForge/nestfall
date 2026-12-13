using System;
using System.Collections.Generic;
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
        readonly List<Transform> _candidates = new List<Transform>();
        readonly List<EnemyCharger> _enemies = new List<EnemyCharger>();

        public int Wave { get; private set; }     // 1부터
        public int Alive { get; private set; }
        public IReadOnlyList<EnemyCharger> Enemies => _enemies;   // 살아 있는 적(레이더가 읽는다). 죽으면 바로 빠진다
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
            Transform point = PickSpawnPoint(_spawnedThisWave);
            // 만든 적과 탄약은 이 오브젝트 아래에 모아 둔다.
            EnemyCharger enemy = Instantiate(chargerPrefab, point.position, point.rotation, transform);
            enemy.Init(enemyTuning, _target);
            enemy.SetMoveSpeed(WaveSchedule.EnemySpeed(Wave, tuning.firstWaveSpeed, tuning.speedPerWave, enemyTuning.moveSpeed));
            enemy.Died += OnEnemyDied;
            _enemies.Add(enemy);
            Alive++;
            _toSpawn--;
            _spawnedThisWave++;
        }

        // 표적에게서 minSpawnDistance보다 먼 출현 지점을, 먼 곳부터 차례로 돌아가며 쓴다.
        // 그런 지점이 없으면 가장 먼 곳을 쓴다(구석에 선 플레이어 바로 옆에서 적이 나오지 않게).
        Transform PickSpawnPoint(int order)
        {
            Vector3 origin = _target.transform.position;
            float minSqr = tuning.minSpawnDistance * tuning.minSpawnDistance;
            Transform farthest = null;
            float farthestSqr = -1f;
            _candidates.Clear();
            foreach (var point in spawnPoints)
            {
                float sqr = (point.position - origin).sqrMagnitude;
                if (sqr > farthestSqr)
                {
                    farthestSqr = sqr;
                    farthest = point;
                }
                if (sqr >= minSqr) _candidates.Add(point);
            }
            if (_candidates.Count == 0) return farthest;
            _candidates.Sort((a, b) =>
                (b.position - origin).sqrMagnitude.CompareTo((a.position - origin).sqrMagnitude));
            return _candidates[order % _candidates.Count];
        }

        void OnEnemyDied(EnemyCharger enemy)
        {
            Alive--;
            _enemies.Remove(enemy);
            if (ammoPickupPrefab == null) return;
            float chance = enemyTuning.ammoDropChance;
            if (chance < 1f && UnityEngine.Random.value >= chance) return;

            Vector3 position = enemy.transform.position + Vector3.up * PickupHeight;
            AmmoPickup pickup = Instantiate(ammoPickupPrefab, position, Quaternion.identity, transform);
            pickup.Init(enemyTuning.ammoDropAmount, _weapon);
        }
    }
}
