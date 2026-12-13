using UnityEngine;
using UnityEngine.AI;

namespace Colony.Game
{
    // 맞으면 표적 반대쪽으로 조금 밀려난다. 길 찾기 영역 안에서만 움직이므로 벽을 넘지 않는다.
    // 밀려나는 거리는 적마다 다르다(Enemy.KnockbackScale).
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class Knockback : MonoBehaviour
    {
        [SerializeField] FeelTuning feel;

        NavMeshAgent _agent;
        Enemy _enemy;
        Damageable _body;

        void Start()
        {
            _agent = GetComponent<NavMeshAgent>();
            _enemy = GetComponent<Enemy>();
            _body = GetComponent<Damageable>();
            if (_body != null) _body.Damaged += OnDamaged;
        }

        void OnDestroy()
        {
            if (_body != null) _body.Damaged -= OnDamaged;
        }

        void OnDamaged(int amount)
        {
            if (feel == null || feel.knockbackDistance <= 0f) return;
            if (_enemy == null || _enemy.Target == null || !_agent.isOnNavMesh) return;
            Vector3 away = transform.position - _enemy.Target.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) away = -transform.forward;
            _agent.Move(away.normalized * (feel.knockbackDistance * _enemy.KnockbackScale));
        }
    }
}
