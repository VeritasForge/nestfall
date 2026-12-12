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
    }
}
