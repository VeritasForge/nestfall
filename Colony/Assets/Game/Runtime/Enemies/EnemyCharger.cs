using System;
using Colony.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Colony.Game
{
    // 표적을 향해 곧장 달려와 가까이에서 때리는 적.
    [RequireComponent(typeof(NavMeshAgent), typeof(Damageable))]
    public sealed class EnemyCharger : MonoBehaviour
    {
        const float RepathSeconds = 0.2f;        // 길을 다시 찾는 간격
        const float Acceleration = 40f;
        const float TurnDegreesPerSecond = 720f;
        const float MaxHeightDifference = 1.5f;  // 낮은 상자 위의 표적도 때릴 수 있다

        EnemyTuning _tuning;
        Damageable _target;
        NavMeshAgent _agent;
        Cooldown _attackGap;
        float _repathLeft;
        bool _dead;

        public Damageable Target => _target;
        public float MoveSpeed => _agent != null ? _agent.speed : 0f;
        public event Action<EnemyCharger> Died;   // 한 번만 발생. 그 뒤 오브젝트는 사라진다

        public void Init(EnemyTuning tuning, Damageable target)
        {
            _tuning = tuning;
            _target = target;
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = tuning.moveSpeed;
            _agent.acceleration = Acceleration;
            _agent.angularSpeed = TurnDegreesPerSecond;
            _agent.stoppingDistance = tuning.attackRange * 0.75f;
            _attackGap = new Cooldown(tuning.attackInterval);

            var body = GetComponent<Damageable>();
            body.Init(tuning.maxHealth);
            body.Health.Died += OnDied;
        }

        public void SetMoveSpeed(float speed)
        {
            _agent.speed = speed;
        }

        void Update()
        {
            if (_dead || _tuning == null || _target == null) return;
            float dt = Time.deltaTime;
            _attackGap.Tick(dt);
            if (_target.Health == null || _target.Health.IsDead) return;

            _repathLeft -= dt;
            if (_repathLeft <= 0f && _agent.isOnNavMesh)
            {
                _agent.SetDestination(_target.transform.position);
                _repathLeft = RepathSeconds;
            }

            Vector3 toTarget = _target.transform.position - transform.position;
            float height = Mathf.Abs(toTarget.y);
            toTarget.y = 0f;
            bool inRange = toTarget.magnitude <= _tuning.attackRange && height <= MaxHeightDifference;
            if (!inRange)
            {
                _attackGap.DropCredit();
                return;
            }
            if (_attackGap.TryStart()) _target.ApplyDamage(_tuning.contactDamage);
        }

        void OnDied()
        {
            if (_dead) return;
            _dead = true;
            Died?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
