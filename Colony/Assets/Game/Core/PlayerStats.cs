using System;
using System.Collections.Generic;

namespace Colony.Core
{
    // 고른 강화를 모은 값. 퍼센트로 오르내리는 강화는 겹칠 때마다 곱해지고(고속탄 2번 = 1.15 × 1.15),
    // 정해진 양을 더하는 강화(체력, 대시 횟수, 회복량, 탄약 확률)는 더해진다.
    // 무기·이동·체력 부품은 Changed에 맞춰 값을 다시 계산한다.
    public sealed class PlayerStats
    {
        readonly Dictionary<UpgradeId, int> _owned = new Dictionary<UpgradeId, int>();

        public IReadOnlyDictionary<UpgradeId, int> Owned => _owned;
        public event Action Changed;

        public int Count(UpgradeId id) => _owned.TryGetValue(id, out int stacks) ? stacks : 0;

        public void Apply(UpgradeId id)
        {
            _owned[id] = Count(id) + 1;
            Changed?.Invoke();
        }

        public float DamageMultiplier => Compound(UpgradeId.HighVelocityRounds, 1.15f);
        public float FireRateMultiplier => Compound(UpgradeId.QuickBolt, 1.15f);
        public float MagazineMultiplier => Compound(UpgradeId.ExtendedMagazine, 1.3f);
        public float ReloadTimeMultiplier => Compound(UpgradeId.PracticedReload, 0.75f);
        public float MoveSpeedMultiplier => Compound(UpgradeId.LightGear, 1.1f);
        public int ExtraDashCharges => Count(UpgradeId.ExtraThruster);
        public float DashRechargeMultiplier => Compound(UpgradeId.FastRecharge, 0.75f);
        public int MaxHealthBonus => 25 * Count(UpgradeId.Exoskeleton);
        public float DamageTakenMultiplier => Compound(UpgradeId.ArmorPlate, 0.85f);
        public int HealOnKill => 2 * Count(UpgradeId.Leech);
        public float HealOnClearFraction => 0.3f * Count(UpgradeId.FirstAid);
        public float AmmoDropBonus => 0.2f * Count(UpgradeId.Scavenger);
        public float MeleeDamageMultiplier => Compound(UpgradeId.MeleeBoost, 1.6f);
        public float MeleeRangeMultiplier => Compound(UpgradeId.MeleeBoost, 1.3f);
        public bool KillBlast => Count(UpgradeId.KillBlast) > 0;
        public bool DashInvulnerable => Count(UpgradeId.EvasiveDash) > 0;

        float Compound(UpgradeId id, float perStack) => (float)Math.Pow(perStack, Count(id));
    }
}
