using UnityEngine;

namespace Colony.Game
{
    // 적의 조정 가능한 수치. Inspector에서 고친다.
    [CreateAssetMenu(menuName = "Colony/Enemy Tuning")]
    public sealed class EnemyTuning : ScriptableObject
    {
        [Header("몸")]
        public int maxHealth = 50;
        public float moveSpeed = 6f;

        [Header("공격")]
        public int contactDamage = 10;
        public float attackInterval = 0.8f;
        public float attackRange = 1.6f;

        [Header("탄약 떨어뜨리기")]
        [Range(0f, 1f)] public float ammoDropChance = 0.5f;
        public int ammoDropAmount = 12;
    }
}
