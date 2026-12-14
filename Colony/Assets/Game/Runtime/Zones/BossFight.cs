using System;
using System.Collections.Generic;
using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 둥지 중심의 보스전(둥지 중심 프리팹에 붙는다): 보스를 만들어 그 구역의 전투(ZoneEncounter)에 맡긴다.
    // 그래서 레이더, 처치 집계(시료), 탄약 떨어뜨리기가 구역 전투와 똑같이 돈다.
    // 보스가 불러내면 둥지 구멍을 돌아가며 떼 생물을 만든다(불러낸 것은 동시에 summonMaxAlive까지).
    // 보스가 쓰러지면 남은 불러낸 것도 함께 쓰러지고, 그러면 구역 전투가 정리된다(판의 승리).
    public sealed class BossFight : MonoBehaviour
    {
        [SerializeField] EnemyBoss bossPrefab;
        [SerializeField] BossTuning tuning;
        [SerializeField] Transform bossSpawn;
        [SerializeField] Transform[] nestHoles;

        ZoneEncounter _encounter;
        readonly List<Enemy> _summoned = new List<Enemy>();
        int _nextHole;

        public EnemyBoss Boss { get; private set; }
        public bool IsDefeated { get; private set; }
        public int SummonedAlive => _summoned.Count;
        public event Action Defeated;   // 한 번만

        public void Begin(ZoneEncounter encounter, Damageable target, PlayerWeapon weapon, PlayerStats stats)
        {
            _encounter = encounter;
            encounter.BeginWaves(target, weapon, stats, Array.Empty<WaveSpec>(), 9);
            Boss = Instantiate(bossPrefab, bossSpawn.position, bossSpawn.rotation, encounter.transform);
            Boss.gameObject.SetActive(true);
            Boss.Init(tuning, target);
            Boss.SummonRequested += Summon;
            Boss.Died += OnBossDied;
            encounter.Adopt(Boss);   // 위의 구독보다 뒤: 보스가 쓰러지면 불러낸 것을 먼저 정리한 뒤 구역 전투가 보스를 뺀다
        }

        void Summon(int count)
        {
            if (IsDefeated || nestHoles == null || nestHoles.Length == 0) return;
            int room = Mathf.Min(count, tuning.summonMaxAlive - _summoned.Count);
            for (int i = 0; i < room; i++)
            {
                var hole = nestHoles[_nextHole++ % nestHoles.Length];
                var swarmer = _encounter.SpawnSwarmer(hole);
                if (swarmer == null) continue;
                _summoned.Add(swarmer);
                swarmer.Died += enemy => _summoned.Remove(enemy);
            }
        }

        void OnBossDied(Enemy boss)
        {
            if (IsDefeated) return;
            IsDefeated = true;
            foreach (var swarmer in new List<Enemy>(_summoned))
                if (swarmer != null && !swarmer.IsDead) swarmer.GetComponent<Damageable>().ApplyDamage(int.MaxValue);
            _summoned.Clear();
            Defeated?.Invoke();
        }
    }
}
