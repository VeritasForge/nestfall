using System;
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
        public float DamageTakenMultiplier { get; set; } = 1f;   // 받는 피해 배율(방탄판). 플레이어 몸에만 쓴다
        public Func<bool> IgnoreDamageWhen { get; set; }         // 참이면 피해를 받지 않는다(회피 기동의 대시 중, 판을 끝낸 뒤)
        public event Action<int> Damaged;   // 실제로 깎인 양
        public event Action Died;           // 한 번만 발생

        void Awake()
        {
            if (Health == null && startingHealth > 0) Init(startingHealth);
        }

        public void Init(int maxHealth)
        {
            Health = new Health(maxHealth);
            Health.Died += OnDied;
            Health.Damaged += OnDamaged;
        }

        // 받는 피해 배율은 반올림한다(10 × 0.85 = 8.5 → 9).
        public void ApplyDamage(int amount)
        {
            if (Health == null || amount <= 0) return;
            if (IgnoreDamageWhen != null && IgnoreDamageWhen()) return;
            if (DamageTakenMultiplier != 1f) amount = Mathf.FloorToInt(amount * DamageTakenMultiplier + 0.5f);
            Health.Damage(amount);
        }

        void OnDamaged(int amount)
        {
            Damaged?.Invoke(amount);
        }

        void OnDied()
        {
            Died?.Invoke();
            if (destroyOnDeath) Destroy(gameObject);
        }
    }
}
