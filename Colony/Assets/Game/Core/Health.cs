using System;

namespace Colony.Core
{
    // 체력. 0이 되면 죽고, 죽음은 한 번만 알린다.
    public sealed class Health
    {
        public Health(int max)
        {
            Max = Math.Max(1, max);
            Current = Max;
        }

        public int Max { get; }
        public int Current { get; private set; }
        public bool IsDead => Current <= 0;

        public event Action<int> Damaged;   // 실제로 깎인 양
        public event Action Died;

        public void Damage(int amount)
        {
            if (amount <= 0 || IsDead) return;
            int applied = Math.Min(amount, Current);
            Current -= applied;
            Damaged?.Invoke(applied);
            if (IsDead) Died?.Invoke();
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead) return;
            Current = Math.Min(Max, Current + amount);
        }
    }
}
