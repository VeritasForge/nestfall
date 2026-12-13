using UnityEngine;

namespace Colony.Game
{
    // 구역 전투에 나오는 적 3종의 프리팹과 수치.
    [CreateAssetMenu(menuName = "Colony/Enemy Roster")]
    public sealed class EnemyRoster : ScriptableObject
    {
        public Enemy swarmer;
        public EnemyTuning swarmerTuning;
        public Enemy spitter;
        public SpitterTuning spitterTuning;
        public Enemy brute;
        public BruteTuning bruteTuning;
    }
}
