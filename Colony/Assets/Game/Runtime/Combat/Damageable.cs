using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 피해를 받을 수 있는 것(플레이어, 적, 표적)에 붙인다.
    public sealed class Damageable : MonoBehaviour
    {
        [SerializeField] int startingHealth;      // 0보다 크면 시작할 때 이 값으로 체력을 만든다
        [SerializeField] bool destroyOnDeath;

        public Health Health { get; private set; }

        void Awake()
        {
            if (Health == null && startingHealth > 0) Init(startingHealth);
        }

        public void Init(int maxHealth)
        {
            Health = new Health(maxHealth);
            Health.Died += OnDied;
        }

        public void ApplyDamage(int amount)
        {
            Health?.Damage(amount);
        }

        void OnDied()
        {
            if (destroyOnDeath) Destroy(gameObject);
        }
    }
}
