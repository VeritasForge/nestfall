using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 둥지 여왕(보스)의 수치. 몸(체력·속도·샘플)은 EnemyTuning에서 물려받고, 새로 만들 때 크고 단단하게 시작한다.
    // 모두 시작값이며 Jay의 플레이로 고친다.
    [CreateAssetMenu(menuName = "Colony/Boss Tuning")]
    public sealed class BossTuning : EnemyTuning
    {
        [Header("내려찍기")]
        public float slamRange = 4.5f;       // 이 거리 안이면 예고를 시작한다
        public float slamWindup = 0.8f;
        public int slamDamage = 35;
        public float slamRadius = 5f;        // 앞쪽 반원 안에 있으면 맞는다
        [Header("점액 연발")]
        public float volleyRange = 24f;
        public float volleyWindup = 0.6f;
        public float volleyInterval1 = 3f;   // 단계마다 연발 간격
        public float volleyInterval2 = 2.5f;
        public float volleyInterval3 = 2f;
        public float volleySpreadDegrees = 14f;
        public float volleyShotGap = 0.12f;
        public float globSpeed = 16f;
        public int globDamage = 12;
        public AcidGlob glob;
        [Header("돌진 (3단계만)")]
        public float chargeRange = 14f;
        public float chargeWindup = 0.9f;
        public float chargeSpeed = 16f;
        public float chargeDuration = 0.8f;
        public int chargeDamage = 30;
        public float chargeCooldown = 5f;
        [Header("불러내기 (2단계부터)")]
        public float summonInterval2 = 6f;
        public float summonInterval3 = 5f;
        public int summonCount = 3;
        public int summonMaxAlive = 8;
        [Header("그 밖")]
        public float recoverSeconds = 0.9f;
        public float phaseShiftSeconds = 1.5f;
        public float phase3SpeedMultiplier = 1.5f;

        public BossTuning()
        {
            maxHealth = 6000;
            moveSpeed = 2.2f;
            knockbackScale = 0f;
            sampleValue = 50;
            ammoDropChance = 1f;
        }

        public BossTimings Timings => new BossTimings
        {
            SlamRange = slamRange, SlamWindUp = slamWindup,
            VolleyRange = volleyRange, VolleyWindUp = volleyWindup,
            ChargeRange = chargeRange, ChargeWindUp = chargeWindup, ChargeDuration = chargeDuration, ChargeCooldown = chargeCooldown,
            Recover = recoverSeconds, PhaseShift = phaseShiftSeconds,
            VolleyInterval = new[] { volleyInterval1, volleyInterval2, volleyInterval3 },
            SummonInterval = new[] { 0f, summonInterval2, summonInterval3 },
        };
    }
}
