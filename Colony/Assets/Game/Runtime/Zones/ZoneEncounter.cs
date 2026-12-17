using System;
using System.Collections.Generic;
using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 구역 전투: 웨이브를 차례로 내보낸다. 한 웨이브가 모두 죽으면 잠시 뒤 다음 웨이브가 나오고,
    // 마지막 웨이브까지 모두 죽으면 구역이 정리된다(ZoneCleared 한 번). 적 3종이 섞여 나온다.
    // 1단계 WaveSpawner의 규칙(가까운 출현 지점 피하기, 동시 출현 상한, 죽으면 탄약 떨어뜨리기)을 이어받았다.
    public sealed class ZoneEncounter : MonoBehaviour
    {
        const float PickupHeight = 0.3f;

        enum Kind { Swarmer, Spitter, Brute }

        EncounterTuning _tuning;
        EnemyRoster _roster;
        AmmoPickup _ammoPickup;
        Transform[] _spawnPoints = new Transform[0];

        Damageable _target;
        PlayerWeapon _weapon;
        PlayerStats _stats;
        IReadOnlyList<WaveSpec> _waves = new WaveSpec[0];
        int _waveIndex;
        float _swarmerSpeed;
        bool _running;
        float _spawnTimer;
        float _pauseTimer;
        int _spawnedThisWave;
        readonly Queue<Kind> _queue = new Queue<Kind>();
        readonly List<Enemy> _enemies = new List<Enemy>();
        readonly List<AmmoPickup> _pickups = new List<AmmoPickup>();
        static readonly Predicate<AmmoPickup> Gone = pickup => pickup == null;
        readonly List<Transform> _candidates = new List<Transform>();

        public int Wave => _waves.Count == 0 ? 0 : _waveIndex + 1;   // 1부터
        public int WaveCount => _waves.Count;
        public int Alive => _enemies.Count;
        public IReadOnlyList<Enemy> Enemies => _enemies;   // 살아 있는 적(레이더가 읽는다). 죽으면 바로 빠진다

        // 바닥에 남은 탄약(전체 지도가 읽는다). 주워 사라진 것은 읽을 때 뺀다.
        public IReadOnlyList<AmmoPickup> Pickups
        {
            get
            {
                _pickups.RemoveAll(Gone);
                return _pickups;
            }
        }
        public bool IsCleared { get; private set; }
        public event Action ZoneCleared;   // 한 번만
        public event Action<Enemy> EnemyKilled;
        public event Action<int> WaveStarted;

        public void Configure(EncounterTuning tuning, EnemyRoster roster, AmmoPickup ammoPickup, Transform[] spawnPoints)
        {
            _tuning = tuning;
            _roster = roster;
            _ammoPickup = ammoPickup;
            _spawnPoints = spawnPoints ?? new Transform[0];
        }

        // 깊이(1~9)에 맞는 웨이브로 시작한다.
        public void Begin(Damageable target, PlayerWeapon weapon, PlayerStats stats, int depth)
        {
            BeginWaves(target, weapon, stats, EncounterPlan.Waves(depth, _tuning.Rules), depth);
        }

        // 정해 준 웨이브로 시작한다(성능 측정, 검사). 깊이는 떼 생물의 빠르기에 쓴다.
        public void BeginWaves(Damageable target, PlayerWeapon weapon, PlayerStats stats, IReadOnlyList<WaveSpec> waves, int depth)
        {
            _target = target;
            _weapon = weapon;
            _stats = stats ?? new PlayerStats();
            _waves = waves;
            _swarmerSpeed = WaveSchedule.EnemySpeed(depth, _tuning.swarmerFirstSpeed, _tuning.swarmerSpeedPerDepth,
                _roster.swarmerTuning.moveSpeed);
            IsCleared = false;
            _running = true;
            StartWave(0);
        }

        // 바깥에서 만든 적(보스)을 살아 있는 목록에 넣는다. 죽으면 웨이브의 적과 똑같이 처리한다(알림, 탄약).
        // 살아 있는 동안 구역은 정리되지 않는다.
        public void Adopt(Enemy enemy)
        {
            enemy.Died += OnEnemyDied;
            _enemies.Add(enemy);
        }

        // 지점에 떼 생물 하나를 지금 깊이의 빠르기로 만들어 살아 있는 목록에 넣는다(보스의 불러내기). BeginWaves 뒤에 부른다.
        public Enemy SpawnSwarmer(Transform point)
        {
            return Spawn(Kind.Swarmer, point);
        }

        void StartWave(int index)
        {
            _waveIndex = index;
            _queue.Clear();
            _spawnedThisWave = 0;
            _spawnTimer = 0f;
            _pauseTimer = 0f;
            if (index < _waves.Count)
            {
                // 종류를 번갈아 섞는다: 떼, 점액, 큰 것, 떼, 점액, …
                var wave = _waves[index];
                int longest = Math.Max(wave.Swarmers, Math.Max(wave.Spitters, wave.Brutes));
                for (int i = 0; i < longest; i++)
                {
                    if (i < wave.Swarmers) _queue.Enqueue(Kind.Swarmer);
                    if (i < wave.Spitters) _queue.Enqueue(Kind.Spitter);
                    if (i < wave.Brutes) _queue.Enqueue(Kind.Brute);
                }
            }
            WaveStarted?.Invoke(Wave);
        }

        void Update()
        {
            if (!_running || _target == null || _target.Health == null || _target.Health.IsDead) return;
            float dt = Time.deltaTime;

            if (_queue.Count > 0)
            {
                _spawnTimer -= dt;
                if (_spawnTimer <= 0f && Alive < _tuning.maxAlive)
                {
                    SpawnOne(_queue.Dequeue());
                    _spawnTimer = _tuning.spawnInterval;
                }
                return;
            }

            if (Alive > 0) return;
            if (_waveIndex + 1 >= _waves.Count)
            {
                _running = false;
                IsCleared = true;
                ZoneCleared?.Invoke();
                return;
            }
            _pauseTimer += dt;
            if (_pauseTimer >= _tuning.secondsBetweenWaves) StartWave(_waveIndex + 1);
        }

        void SpawnOne(Kind kind)
        {
            Transform point = PickSpawnPoint(_spawnedThisWave);
            if (point == null) return;
            Spawn(kind, point);
            _spawnedThisWave++;
        }

        Enemy Spawn(Kind kind, Transform point)
        {
            Enemy prefab = kind == Kind.Swarmer ? _roster.swarmer : kind == Kind.Spitter ? _roster.spitter : _roster.brute;
            EnemyTuning tuning = kind == Kind.Swarmer ? _roster.swarmerTuning
                : kind == Kind.Spitter ? _roster.spitterTuning : (EnemyTuning)_roster.bruteTuning;
            // 만든 적과 탄약은 이 오브젝트 아래에 모아 둔다(구역을 지우면 함께 사라진다).
            Enemy enemy = Instantiate(prefab, point.position, point.rotation, transform);
            enemy.Init(tuning, _target);
            if (kind == Kind.Swarmer) enemy.SetMoveSpeed(_swarmerSpeed);
            enemy.Died += OnEnemyDied;
            _enemies.Add(enemy);
            return enemy;
        }

        // 표적에게서 minSpawnDistance보다 먼 출현 지점을, 먼 곳부터 차례로 돌아가며 쓴다.
        // 그런 지점이 없으면 가장 먼 곳을 쓴다(구석에 선 플레이어 바로 옆에서 적이 나오지 않게).
        Transform PickSpawnPoint(int order)
        {
            if (_spawnPoints.Length == 0) return null;
            Vector3 origin = _target.transform.position;
            float minSqr = _tuning.minSpawnDistance * _tuning.minSpawnDistance;
            Transform farthest = null;
            float farthestSqr = -1f;
            _candidates.Clear();
            foreach (var point in _spawnPoints)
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

        void OnEnemyDied(Enemy enemy)
        {
            _enemies.Remove(enemy);
            EnemyKilled?.Invoke(enemy);
            if (_ammoPickup == null) return;
            float chance = enemy.DropChance + _stats.AmmoDropBonus;
            if (chance < 1f && UnityEngine.Random.value >= chance) return;
            Vector3 position = enemy.transform.position + Vector3.up * PickupHeight;
            AmmoPickup pickup = Instantiate(_ammoPickup, position, Quaternion.identity, transform);
            pickup.Init(_weapon);
            _pickups.Add(pickup);
        }
    }
}
