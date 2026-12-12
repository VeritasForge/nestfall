using UnityEngine;
using UnityEngine.AI;

namespace Colony.Game
{
    // 맞으면 표적 반대쪽으로 조금 밀려난다. 길 찾기 영역 안에서만 움직이므로 벽을 넘지 않는다.
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class Knockback : MonoBehaviour
    {
        [SerializeField] FeelTuning feel;

        NavMeshAgent _agent;
        EnemyCharger _charger;
        Damageable _body;

        void Start()
        {
            _agent = GetComponent<NavMeshAgent>();
            _charger = GetComponent<EnemyCharger>();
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
            if (_charger == null || _charger.Target == null || !_agent.isOnNavMesh) return;
            Vector3 away = transform.position - _charger.Target.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) away = -transform.forward;
            _agent.Move(away.normalized * feel.knockbackDistance);
        }
    }
}
