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

        public int Max { get; private set; }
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

        // 최대 체력을 바꾸고 healBy만큼 회복한다(강화 외골격). 줄면 지금 체력도 넘지 않게 깎는다. 죽은 뒤에는 회복하지 않는다.
        public void SetMax(int max, int healBy)
        {
            Max = Math.Max(1, max);
            if (IsDead) return;
            Current = Math.Min(Max, Current + Math.Max(0, healBy));
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead) return;
            Current = Math.Min(Max, Current + amount);
        }
    }
}
