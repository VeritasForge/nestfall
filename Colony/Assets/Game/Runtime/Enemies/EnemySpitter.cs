using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 점액 생물: 거리를 두고, 몸을 젖히는 예고(0.5초) 뒤에 점액을 뱉는다. 너무 가까우면 물러난다.
    // 무엇을 할지는 SpitterBrain이 정하고, 여기서는 그 결정을 몸의 움직임과 발사로 옮긴다.
    public sealed class EnemySpitter : Enemy
    {
        const float EyeHeight = 1.3f;
        const float TargetChestHeight = 1.1f;
        const float MouthForward = 0.6f;
        const float RetreatStep = 4f;
        const float RetreatRepathSeconds = 0.25f;
        const float TurnDegreesPerSecond = 540f;
        const float WindUpStretch = 1.2f;    // 예고 중에는 몸이 위로 늘어난다(회색 단계의 표시)

        [SerializeField] Transform body;           // 예고 때 늘어나는 몸. 없어도 동작한다
        [SerializeField] LayerMask sightMask = 1;  // 시야와 점액을 막는 벽(Default)

        SpitterTuning _spit;
        SpitterBrain _brain;
        float _retreatLeft;
        Vector3 _bodyScale = Vector3.one;
        LayerMask _globMask;

        public bool IsWindingUp => _brain != null && _brain.IsWindingUp;

        public override void Init(EnemyTuning tuning, Damageable target)
        {
            base.Init(tuning, target);
            _spit = (SpitterTuning)tuning;
            Agent.stoppingDistance = 0f;
            _brain = new SpitterBrain(_spit.preferredDistance, _spit.spitRange, _spit.tooCloseDistance,
                _spit.spitWindup, _spit.spitInterval);
            if (body != null) _bodyScale = body.localScale;
            _globMask = ~LayerMask.GetMask("Enemy");   // 점액은 다른 적을 지나간다
        }

        protected override void Think(float dt)
        {
            Vector3 toTarget = Target.transform.position - transform.position;
            toTarget.y = 0f;
            var action = _brain.Tick(dt, toTarget.magnitude, CanSeeTarget());
            switch (action)
            {
                case SpitterAction.Approach:
                    Chase(dt);
                    break;
                case SpitterAction.Retreat:
                    Retreat(dt, toTarget);
                    break;
                case SpitterAction.Spit:
                    StandStill();
                    Face(toTarget, dt);
                    Spit();
                    break;
                default:   // Hold, WindUp
                    StandStill();
                    Face(toTarget, dt);
                    break;
            }
            if (body != null)
                body.localScale = IsWindingUp
                    ? new Vector3(_bodyScale.x, _bodyScale.y * WindUpStretch, _bodyScale.z)
                    : _bodyScale;
        }

        bool CanSeeTarget()
        {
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

        // 표적 반대쪽으로 몇 걸음 떨어진 길 찾기 지점으로 간다.
        void Retreat(float dt, Vector3 toTarget)
        {
            _retreatLeft -= dt;
            if (_retreatLeft > 0f || !Agent.isOnNavMesh) return;
            _retreatLeft = RetreatRepathSeconds;
            Vector3 away = toTarget.sqrMagnitude > 0.0001f ? -toTarget.normalized : -transform.forward;
            Vector3 goal = transform.position + away * RetreatStep;
            if (UnityEngine.AI.NavMesh.SamplePosition(goal, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas))
                Agent.SetDestination(hit.position);
        }

        void StandStill()
        {
            if (Agent.isOnNavMesh && Agent.hasPath) Agent.ResetPath();
        }

        void Face(Vector3 toTarget, float dt)
        {
            if (toTarget.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toTarget),
                TurnDegreesPerSecond * dt);
        }

        void Spit()
        {
            if (_spit.glob == null) return;
            Vector3 mouth = transform.position + Vector3.up * EyeHeight + transform.forward * MouthForward;
            Vector3 aim = Target.transform.position + Vector3.up * TargetChestHeight;
            Vector3 velocity = (aim - mouth).normalized * _spit.projectileSpeed;
            var glob = Instantiate(_spit.glob, mouth, Quaternion.identity);
            glob.Launch(mouth, velocity, _spit.projectileDamage, Target, _globMask);
        }
    }
}
