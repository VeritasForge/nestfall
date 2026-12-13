using UnityEngine;

namespace Colony.Game
{
    // 점액 생물의 수치. 몸(체력·속도)은 EnemyTuning에서 물려받는다.
    [CreateAssetMenu(menuName = "Colony/Spitter Tuning")]
    public sealed class SpitterTuning : EnemyTuning
    {
        [Header("점액")]
        public float preferredDistance = 10f;   // 이 거리 밖이면 다가온다
        public float spitRange = 16f;           // 이 거리 안에서 보이면 뱉는다
        public float tooCloseDistance = 6f;     // 이보다 가까우면 물러난다
        public float spitWindup = 0.5f;         // 몸을 젖히는 예고 시간
        public float spitInterval = 2.2f;
        public float projectileSpeed = 14f;
        public int projectileDamage = 12;
        public AcidGlob glob;
    }
}
