using System;
using System.Collections.Generic;

namespace Colony.Core
{
    public enum UpgradeGroup { Firepower, Movement, Survival }

    public enum UpgradeId
    {
        HighVelocityRounds, QuickBolt, ExtendedMagazine, PracticedReload, KillBlast,
        LightGear, ExtraThruster, FastRecharge, EvasiveDash, MeleeBoost,
        Exoskeleton, Leech, FirstAid, ArmorPlate, Scavenger,
    }

    // 강화 하나의 이름표: 보급품 카드에 보이는 제목과 설명, 몇 번까지 겹쳐 고를 수 있는지.
    public sealed class UpgradeDef
    {
        public UpgradeId Id;
        public UpgradeGroup Group;
        public string Title;
        public string Description;
        public int MaxStacks;
    }

    // 강화 15종. 효과의 크기는 PlayerStats에 있다.
    public static class UpgradeCatalog
    {
        public static readonly IReadOnlyList<UpgradeDef> All = new[]
        {
            Def(UpgradeId.HighVelocityRounds, UpgradeGroup.Firepower, "고속탄", "모든 무기 피해 +15%", 3),
            Def(UpgradeId.QuickBolt, UpgradeGroup.Firepower, "빠른 노리쇠", "연사 속도 +15%", 3),
            Def(UpgradeId.ExtendedMagazine, UpgradeGroup.Firepower, "확장 탄창", "탄창 +30%", 2),
            Def(UpgradeId.PracticedReload, UpgradeGroup.Firepower, "손에 익은 장전", "재장전 시간 -25%", 2),
            Def(UpgradeId.KillBlast, UpgradeGroup.Firepower, "처치 폭발", "적이 죽은 자리에서 작은 폭발(반경 2.5m, 피해 20)", 1),
            Def(UpgradeId.LightGear, UpgradeGroup.Movement, "가벼운 장비", "이동 속도 +10%", 3),
            Def(UpgradeId.ExtraThruster, UpgradeGroup.Movement, "추가 추진기", "대시 +1회", 2),
            Def(UpgradeId.FastRecharge, UpgradeGroup.Movement, "빠른 충전", "대시 충전 시간 -25%", 2),
            Def(UpgradeId.EvasiveDash, UpgradeGroup.Movement, "회피 기동", "대시 중 피해를 받지 않음", 1),
            Def(UpgradeId.MeleeBoost, UpgradeGroup.Movement, "근접 강화", "근접 피해 +60%, 거리 +30%", 2),
            Def(UpgradeId.Exoskeleton, UpgradeGroup.Survival, "강화 외골격", "최대 체력 +25, 바로 25 회복", 3),
            Def(UpgradeId.Leech, UpgradeGroup.Survival, "흡혈", "처치마다 체력 +2", 3),
            Def(UpgradeId.FirstAid, UpgradeGroup.Survival, "응급 처치", "구역을 정리할 때마다 최대 체력의 30% 회복", 2),
            Def(UpgradeId.ArmorPlate, UpgradeGroup.Survival, "방탄판", "받는 피해 -15%", 2),
            Def(UpgradeId.Scavenger, UpgradeGroup.Survival, "청소부", "탄약이 떨어질 확률 +20%p", 2),
        };

        // 지금 카드에 나오는 강화. 효과를 아직 연결하지 않은 7종은 빠진다(Task 12에서 모두로 바꾼다).
        public static readonly IReadOnlyList<UpgradeDef> Available = new[]
        {
            Get(UpgradeId.HighVelocityRounds), Get(UpgradeId.QuickBolt), Get(UpgradeId.ExtendedMagazine),
            Get(UpgradeId.LightGear), Get(UpgradeId.ExtraThruster),
            Get(UpgradeId.Exoskeleton), Get(UpgradeId.Leech), Get(UpgradeId.FirstAid),
        };

        public static UpgradeDef Get(UpgradeId id)
        {
            foreach (var upgrade in All)
                if (upgrade.Id == id) return upgrade;
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        static UpgradeDef Def(UpgradeId id, UpgradeGroup group, string title, string description, int maxStacks)
        {
            return new UpgradeDef { Id = id, Group = group, Title = title, Description = description, MaxStacks = maxStacks };
        }
    }
}
