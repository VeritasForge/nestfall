using UnityEngine;

namespace Colony.Game
{
    // 적 무리(웨이브)의 조정 가능한 수치. Inspector에서 고친다.
    [CreateAssetMenu(menuName = "Colony/Wave Tuning")]
    public sealed class WaveTuning : ScriptableObject
    {
        public int firstWaveCount = 4;
        public int addPerWave = 2;
        public int maxAlive = 20;
        public float secondsBetweenWaves = 3f;
        public float spawnInterval = 0.3f;
        [Tooltip("플레이어에게서 이 거리(m) 안의 출현 지점은 쓰지 않는다. 모든 지점이 가까우면 가장 먼 곳을 쓴다.")]
        public float minSpawnDistance = 8f;
    }
}
