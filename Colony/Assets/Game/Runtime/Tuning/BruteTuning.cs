using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 큰 생물의 수치. 몸(체력·속도·밀려남)은 EnemyTuning에서 물려받고, 새로 만들 때 무겁게 시작한다.
    [CreateAssetMenu(menuName = "Colony/Brute Tuning")]
    public sealed class BruteTuning : EnemyTuning
    {
        [Header("내리찍기")]
        public float slamRange = 2.8f;       // 이 거리 안이면 내리찍기 예고를 시작한다
        public float slamWindup = 0.7f;
        public int slamDamage = 30;
        public float slamRadius = 3f;        // 앞쪽 반원 안에 있으면 맞는다

        [Header("돌진")]
        public float chargeRange = 9f;
        public float chargeWindup = 0.8f;
        public float chargeSpeed = 14f;
        public float chargeDuration = 0.6f;
        public int chargeDamage = 25;
        public float chargeCooldown = 5f;

        [Header("공격 뒤")]
        public float recoverSeconds = 1f;

        public BruteTuning()
        {
            maxHealth = 400;
            moveSpeed = 2.6f;
            knockbackScale = 0.2f;
        }

        public BruteTimings Timings => new BruteTimings
        {
            SlamRange = slamRange, SlamWindUp = slamWindup,
            ChargeRange = chargeRange, ChargeWindUp = chargeWindup, ChargeDuration = chargeDuration,
            ChargeCooldown = chargeCooldown, Recover = recoverSeconds,
        };
    }
}
