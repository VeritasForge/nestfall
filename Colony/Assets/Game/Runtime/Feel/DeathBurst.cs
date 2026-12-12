using UnityEngine;

namespace Colony.Game
{
    // 죽으면 그 자리에서 작은 조각들로 흩어진다(조각은 DebrisBurst가 움직이고 치운다).
    [RequireComponent(typeof(Damageable))]
    public sealed class DeathBurst : MonoBehaviour
    {
        [SerializeField] FeelTuning feel;
        [SerializeField] Material debrisMaterial;

        Damageable _body;

        void Start()
        {
            _body = GetComponent<Damageable>();
            _body.Died += OnDied;
        }

        void OnDestroy()
        {
            if (_body != null) _body.Died -= OnDied;
        }

        void OnDied()
        {
            if (feel == null || feel.debrisPieces <= 0 || feel.debrisSeconds <= 0f) return;
            DebrisBurst.Spawn(transform.position, debrisMaterial, feel);
        }
    }
}
