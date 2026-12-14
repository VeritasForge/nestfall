using System;
using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 둥지 여왕(보스): 크고 느리다. 무엇을 할지는 BossBrain이 정하고, 여기서는 그 결정을 몸의 움직임과 공격으로 옮긴다.
    //   점액 연발: 몸을 낮추는 예고 뒤 부채꼴로 3발(0.12초 간격). 내려찍기: 예고 뒤 앞쪽 반원. 돌진(3단계): 예고 뒤 곧게.
    //   단계가 바뀌면 멈춰 몸을 떤다. 3단계에서는 빨라진다. 불러내기는 요청만 하고 실제로 만드는 것은 BossFight다.
    // 큰 생물과 같은 규칙으로, 벽에 가렸거나 높이 차가 1.5m를 넘으면 공격하지 않고 맞히는 순간에도 다시 본다.
    public sealed class EnemyBoss : Enemy
    {
        const float EyeHeight = 3.2f;
        const float TargetChestHeight = 1.1f;
        const float MouthForward = 1.4f;
        const float ContactDistance = 2.4f;      // 돌진 중 이 거리 안이면 부딪힌 것이다(몸 반지름 1.2 + 여유)
        const float MaxHeightDifference = 1.5f;
        const float CrouchScale = 0.85f;         // 예고 중에는 몸을 낮춘다
        const float ShakeAmplitude = 0.15f;      // 단계가 바뀔 때 좌우로 떠는 폭(m)
        const float ShakeFrequency = 28f;
        const int VolleyShots = 3;

        [SerializeField] Transform body;           // 예고 때 낮아지고 떨리는 몸. 없어도 동작한다
        [SerializeField] LayerMask sightMask = 1;  // 시야를 가리는 벽(Default)

        BossTuning _boss;
        BossBrain _brain;
        Damageable _self;
        bool _chargeHit;
        Vector3 _bodyScale = Vector3.one;
        Vector3 _bodyPosition;
        LayerMask _globMask;
        int _shotsLeft;
        float _shotTimer;

        public int Phase => _brain != null ? _brain.Phase : 1;
        public BossAction Action { get; private set; }
        public event Action<int> SummonRequested;    // 불러낼 마리 수

        public override void Init(EnemyTuning tuning, Damageable target)
        {
            base.Init(tuning, target);
            _boss = (BossTuning)tuning;
            _brain = new BossBrain(_boss.Timings);
            _self = GetComponent<Damageable>();
            Agent.stoppingDistance = _boss.slamRange * 0.6f;
            _globMask = ~LayerMask.GetMask("Enemy");   // 점액은 다른 적을 지나간다
            if (body != null)
            {
                _bodyScale = body.localScale;
                _bodyPosition = body.localPosition;
            }
        }

        protected override void Think(float dt)
        {
            Vector3 toTarget = Target.transform.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            var health = _self.Health;
            float fraction = health.Max > 0 ? (float)health.Current / health.Max : 0f;
            var action = _brain.Tick(dt, distance, CanReachTarget(), fraction);
            bool starting = action != Action;
            Action = action;
            Agent.speed = _boss.moveSpeed * (Phase >= 3 ? _boss.phase3SpeedMultiplier : 1f);

            switch (action)
            {
                case BossAction.Approach:
                    Chase(dt);
                    break;
                case BossAction.Summon:
                    SummonRequested?.Invoke(_boss.summonCount);
                    Chase(dt);
                    break;
                case BossAction.PhaseShift:
                    StandStill();
                    break;
                case BossAction.SlamWindUp:
                case BossAction.VolleyWindUp:
                case BossAction.ChargeWindUp:
                    if (starting)
                    {
                        StandStill();
                        if (toTarget.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(toTarget);
                    }
                    break;
                case BossAction.Slam:
                    if (distance <= _boss.slamRadius && Vector3.Dot(transform.forward, toTarget) >= 0f && CanReachTarget())
                        Target.ApplyDamage(_boss.slamDamage);
                    break;
                case BossAction.Volley:
                    _shotsLeft = VolleyShots;
                    _shotTimer = 0f;
                    break;
                case BossAction.Charge:
                    if (starting) _chargeHit = false;
                    if (Agent.isOnNavMesh) Agent.Move(transform.forward * (_boss.chargeSpeed * dt));
                    Vector3 now = Target.transform.position - transform.position;
                    now.y = 0f;
                    if (!_chargeHit && now.magnitude <= ContactDistance && CanReachTarget())
                    {
                        _chargeHit = true;
                        Target.ApplyDamage(_boss.chargeDamage);
                    }
                    break;
                default:   // Recover
                    StandStill();
                    break;
            }

            UpdateVolley(dt);
            UpdateBody(action);
        }

        // 연발은 한 번의 결정으로 3발을 조금씩 간격을 두고 쏜다. 가운데 발이 표적을 향하고 양옆이 부채꼴로 벌어진다.
        void UpdateVolley(float dt)
        {
            if (_shotsLeft <= 0) return;
            _shotTimer -= dt;
            if (_shotTimer > 0f) return;
            int index = VolleyShots - _shotsLeft;
            Fire((index - 1) * _boss.volleySpreadDegrees);
            _shotsLeft--;
            _shotTimer = _boss.volleyShotGap;
        }

        void Fire(float angle)
        {
            if (_boss.glob == null) return;
            Vector3 mouth = transform.position + Vector3.up * EyeHeight + transform.forward * MouthForward;
            Vector3 aim = Target.transform.position + Vector3.up * TargetChestHeight;
            Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * (aim - mouth).normalized;
            var glob = Instantiate(_boss.glob, mouth, Quaternion.identity);
            glob.Launch(mouth, direction * _boss.globSpeed, _boss.globDamage, Target, _globMask);
        }

        void UpdateBody(BossAction action)
        {
            if (body == null) return;
            bool crouching = action == BossAction.SlamWindUp || action == BossAction.VolleyWindUp || action == BossAction.ChargeWindUp;
            body.localScale = crouching ? new Vector3(_bodyScale.x, _bodyScale.y * CrouchScale, _bodyScale.z) : _bodyScale;
            float shake = action == BossAction.PhaseShift ? Mathf.Sin(Time.time * ShakeFrequency) * ShakeAmplitude : 0f;
            body.localPosition = _bodyPosition + Vector3.right * shake;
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
            if (!Physics.Raycast(eye, direction / distance, out RaycastHit hit, distance, sightMask, QueryTriggerInteraction.Ignore))
                return true;
            return hit.collider.GetComponentInParent<Damageable>() == Target;
        }

        void StandStill()
        {
            if (Agent.isOnNavMesh && Agent.hasPath) Agent.ResetPath();
        }
    }
}
