using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 구역 전투의 수치: 깊이에 따른 적 구성, 출현 규칙, 떼 생물의 빠르기.
    [CreateAssetMenu(menuName = "Colony/Encounter Tuning")]
    public sealed class EncounterTuning : ScriptableObject
    {
        [Header("구역 깊이에 따른 적 구성 (EncounterPlan)")]
        public int wavesEarly = 2;
        public int wavesLate = 3;
        public int lateFromDepth = 4;
        public int swarmerBase = 5;
        public int spitterFromDepth = 2;
        public int spitterEvery = 3;
        public int bruteFromDepth = 4;
        public int bruteEvery = 3;

        [Header("출현")]
        public int maxAlive = 20;
        public float secondsBetweenWaves = 3f;
        public float spawnInterval = 0.3f;
        [Tooltip("플레이어에게서 이 거리(m) 안의 출현 지점은 쓰지 않는다. 모든 지점이 가까우면 가장 먼 곳을 쓴다.")]
        public float minSpawnDistance = 8f;

        [Header("떼 생물 빠르기: 첫 구역에서 느리게 시작해 깊이마다 빨라지고, 떼 생물 수치의 moveSpeed에서 멈춘다")]
        public float swarmerFirstSpeed = 4f;
        public float swarmerSpeedPerDepth = 0.25f;

        [Header("보상")]
        [Tooltip("구역을 정리하면 얻는 샘플")]
        public int zoneClearSamples = 5;

        public EncounterRules Rules => new EncounterRules
        {
            WavesEarly = wavesEarly, WavesLate = wavesLate, LateFromDepth = lateFromDepth,
            SwarmerBase = swarmerBase,
            SpitterFromDepth = spitterFromDepth, SpitterEvery = spitterEvery,
            BruteFromDepth = bruteFromDepth, BruteEvery = bruteEvery,
        };
    }
}
