using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 큰 생물: 느리고 단단하다. 가까우면 몸을 낮추는 예고(0.7초) 뒤 앞을 내리찍고,
    // 중간 거리에서 보이면 예고(0.8초) 뒤 곧게 돌진한다. 공격 뒤 1초 동안 숨을 고른다.
    // 예고를 시작한 순간의 방향으로 공격하므로, 예고 중에 옆이나 등 뒤로 돌면 피할 수 있다.
    // 벽 너머나 높은 단 위의 표적에게는 예고하지 않고, 맞히는 순간에도 벽에 가렸거나 높이가 다르면 피해를 주지 않는다.
    // 무엇을 할지는 BruteBrain이 정하고, 여기서는 그 결정을 몸의 움직임과 피해로 옮긴다.
    public sealed class EnemyBrute : Enemy
    {
        const float EyeHeight = 2f;
        const float TargetChestHeight = 1.1f;
        const float ContactDistance = 1.4f;   // 돌진 중 이 거리 안이면 부딪힌 것이다(몸 반지름 0.8 + 여유)
        const float CrouchScale = 0.85f;      // 예고 중에는 몸을 낮춘다(회색 단계의 표시)
        const float MaxHeightDifference = 1.5f;  // 떼 생물과 같다: 낮은 상자 위는 닿고, 높은 단 위는 닿지 않는다

        [SerializeField] Transform body;           // 예고 때 낮아지는 몸. 없어도 동작한다
        [SerializeField] LayerMask sightMask = 1;  // 시야를 가리는 벽(Default)

        BruteTuning _brute;
        BruteBrain _brain;
        bool _chargeHit;
        Vector3 _bodyScale = Vector3.one;

        public BruteAction Action { get; private set; }

        public override void Init(EnemyTuning tuning, Damageable target)
        {
            base.Init(tuning, target);
            _brute = (BruteTuning)tuning;
            _brain = new BruteBrain(_brute.Timings);
            Agent.stoppingDistance = _brute.slamRange * 0.5f;
            if (body != null) _bodyScale = body.localScale;
        }

        protected override void Think(float dt)
        {
            Vector3 toTarget = Target.transform.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            var action = _brain.Tick(dt, distance, CanReachTarget());
            bool starting = action != Action;
            Action = action;

            switch (action)
            {
                case BruteAction.Approach:
                    Chase(dt);
                    break;
                case BruteAction.SlamWindUp:
                case BruteAction.ChargeWindUp:
                    if (starting)
                    {
                        StandStill();
                        if (toTarget.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(toTarget);
                    }
                    break;
                case BruteAction.Slam:
                    if (distance <= _brute.slamRadius && Vector3.Dot(transform.forward, toTarget) >= 0f && CanReachTarget())
                        Target.ApplyDamage(_brute.slamDamage);
                    break;
                case BruteAction.Charge:
                    if (starting) _chargeHit = false;
                    // 예고를 시작할 때 바라본 방향으로 곧게. 길 찾기 영역 밖(벽, 바닥 끝)으로는 나가지 않는다.
                    if (Agent.isOnNavMesh) Agent.Move(transform.forward * (_brute.chargeSpeed * dt));
                    Vector3 now = Target.transform.position - transform.position;
                    now.y = 0f;
                    if (!_chargeHit && now.magnitude <= ContactDistance && CanReachTarget())
                    {
                        _chargeHit = true;
                        Target.ApplyDamage(_brute.chargeDamage);
                    }
                    break;
                default:   // Recover
                    StandStill();
                    break;
            }

            if (body != null)
            {
                bool crouching = action == BruteAction.SlamWindUp || action == BruteAction.ChargeWindUp;
                body.localScale = crouching
                    ? new Vector3(_bodyScale.x, _bodyScale.y * CrouchScale, _bodyScale.z)
                    : _bodyScale;
            }
        }

        // 벽에 가리지 않고 높이 차가 MaxHeightDifference 이하인가.
        bool CanReachTarget()
        {
            if (Mathf.Abs(Target.transform.position.y - transform.position.y) > MaxHeightDifference) return false;
            Vector3 eye = transform.position + Vector3.up * EyeHeight;
            Vector3 chest = Target.transform.position + Vector3.up * TargetChestHeight;
            Vector3 direction = chest - eye;
            float distance = direction.magnitude;
            if (distance < 0.01f) return true;
            if (!Physics.Raycast(eye, direction / distance, out RaycastHit hit, distance, sightMask,
                    QueryTriggerInteraction.Ignore))
                return true;
            return hit.collider.GetComponentInParent<Damageable>() == Target;
        }

        void StandStill()
        {
            if (Agent.isOnNavMesh && Agent.hasPath) Agent.ResetPath();
        }
    }
}
