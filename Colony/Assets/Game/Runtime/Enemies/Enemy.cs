using System;
using UnityEngine;
using UnityEngine.AI;

namespace Colony.Game
{
    // 모든 적의 공통 바탕: 길 찾기 설정, 체력, 죽음 알림, 표적 추격, 끼임 복구.
    // 종류마다 다른 행동은 Think에서 한다. Think는 살아 있고 표적도 살아 있을 때만 불린다.
    // 길 찾기 지도 밖에 2초 넘게 있거나 처음 높이보다 5m 아래로 떨어지면 가까운 지도 위로 옮기고,
    // 6m 안에 지도가 없으면 죽은 것으로 친다(구역이 영원히 안 끝나는 일이 없게).
    [RequireComponent(typeof(NavMeshAgent), typeof(Damageable))]
    public abstract class Enemy : MonoBehaviour
    {
        const float RepathSeconds = 0.2f;        // 길을 다시 찾는 간격
        const float Acceleration = 40f;
        const float TurnDegreesPerSecond = 720f;
        const float StuckSeconds = 2f;
        const float RecoverSearchRadius = 6f;
        const float FallDepth = 5f;

        float _repathLeft;
        float _stuckSeconds;
        float _startHeight;

        protected EnemyTuning Tuning { get; private set; }
        protected NavMeshAgent Agent { get; private set; }

        public Damageable Target { get; private set; }
        public float MoveSpeed => Agent != null ? Agent.speed : 0f;
        public float KnockbackScale => Tuning != null ? Tuning.knockbackScale : 1f;
        public float DropChance => Tuning != null ? Tuning.ammoDropChance : 0f;
        public int SampleValue => Tuning != null ? Tuning.sampleValue : 0;
        public bool IsDead { get; private set; }
        public event Action<Enemy> Died;   // 한 번만 발생. 그 뒤 오브젝트는 사라진다

        public virtual void Init(EnemyTuning tuning, Damageable target)
        {
            Tuning = tuning;
            Target = target;
            Agent = GetComponent<NavMeshAgent>();
            Agent.speed = tuning.moveSpeed;
            Agent.acceleration = Acceleration;
            Agent.angularSpeed = TurnDegreesPerSecond;
            Agent.stoppingDistance = tuning.attackRange * 0.75f;
            _startHeight = transform.position.y;

            var body = GetComponent<Damageable>();
            body.Init(tuning.maxHealth);
            body.Health.Died += OnDied;
        }

        public void SetMoveSpeed(float speed)
        {
            Agent.speed = speed;
        }

        protected abstract void Think(float dt);

        // 표적 위치로 길을 RepathSeconds마다 다시 찾는다.
        protected void Chase(float dt)
        {
            _repathLeft -= dt;
            if (_repathLeft > 0f || !Agent.isOnNavMesh) return;
            Agent.SetDestination(Target.transform.position);
            _repathLeft = RepathSeconds;
        }

        void Update()
        {
            if (IsDead || Tuning == null) return;
            RecoverIfStuck(Time.deltaTime);
            if (IsDead || Target == null) return;
            if (Target.Health == null || Target.Health.IsDead) return;
            Think(Time.deltaTime);
        }

        void RecoverIfStuck(float dt)
        {
            bool stuck = !Agent.isOnNavMesh || transform.position.y < _startHeight - FallDepth;
            if (!stuck)
            {
                _stuckSeconds = 0f;
                return;
            }
            _stuckSeconds += dt;
            if (_stuckSeconds < StuckSeconds) return;
            _stuckSeconds = 0f;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, RecoverSearchRadius, NavMesh.AllAreas)
                && Agent.Warp(hit.position))
                return;
            GetComponent<Damageable>().ApplyDamage(int.MaxValue);
        }

        void OnDied()
        {
            if (IsDead) return;
            IsDead = true;
            Died?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
