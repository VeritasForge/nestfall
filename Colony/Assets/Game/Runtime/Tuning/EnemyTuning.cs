using UnityEngine;

namespace Colony.Game
{
    // 적의 조정 가능한 수치. Inspector에서 고친다.
    [CreateAssetMenu(menuName = "Colony/Enemy Tuning")]
    public class EnemyTuning : ScriptableObject
    {
        [Header("몸")]
        public int maxHealth = 50;
        [Tooltip("맞았을 때 밀려나는 거리에 곱하는 값. 큰 생물처럼 잘 밀리지 않는 적은 작게.")]
        public float knockbackScale = 1f;
        public float moveSpeed = 6f;   // 가장 빠른 속도. 떼 생물은 첫 구역에서 느리게 시작해 깊이마다 여기까지 빨라진다(EncounterTuning)

        [Header("공격")]
        public int contactDamage = 10;
        public float attackInterval = 0.8f;
        public float attackRange = 1.6f;

        [Header("탄약 떨어뜨리기")]
        // 상자 하나에 담긴 양은 무기마다 다르다(WeaponTuning.pickupAmount, 소총 8).
        // 소총 기준 한 마리당 평균 0.4 × 8 = 3.2발이 돌아온다. 한 마리를 잡는 데 2발(다 맞힐 때)~4발이 드므로
        // 탄약이 조금씩 줄어, 적이 많아질수록 탄약을 주우러 달려들거나 근접 타격을 써야 한다.
        [Range(0f, 1f)] public float ammoDropChance = 0.4f;

        [Header("보상")]
        [Tooltip("처치하면 얻는 샘플. 수송선에서 장비를 해금하는 데 쓴다.")]
        public int sampleValue = 1;
    }
}
