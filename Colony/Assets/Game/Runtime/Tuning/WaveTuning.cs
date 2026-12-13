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
        [Tooltip("첫 웨이브 적의 빠르기(m/초). 웨이브마다 speedPerWave씩 빨라지고, 적 수치의 moveSpeed에서 멈춘다.")]
        public float firstWaveSpeed = 4f;
        public float speedPerWave = 0.25f;
    }
}
