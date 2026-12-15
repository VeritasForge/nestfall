using System;
using System.Collections.Generic;

namespace Colony.Core
{
    public enum UnlockId { ArmoredVest, AuxThruster, CarryShotgun, CarryLauncher, AdvanceSupply, Resupply }

    // 수송선의 장비 단말기에서 샘플로 영구히 해금하는 항목 하나. 단계마다 비용이 있다.
    public sealed class UnlockDef
    {
        public UnlockId Id;
        public string Title;
        public string Description;
        public int[] Costs;   // 단계별 비용. 길이가 최고 단계
        public int MaxLevel => Costs.Length;
    }

    // 장비 해금 6종. 효과의 크기는 Progress.Loadout에 있다.
    // 비용은 5단계 첫 조정값(전부 1,000, 방탄복 1단계 + 보조 추진기 200): 처음 두세 번의 도전으로 핵심 해금을 사고
    // 5~8번째 도전에 엔딩에 닿게. Jay의 판 기록(runs.log)을 보고 다시 고친다.
    public static class UnlockCatalog
    {
        public const int HealthPerArmoredVest = 20;

        // 순서는 UnlockId와 같다(저장 파일의 단계 배열이 이 순서를 따른다).
        public static readonly IReadOnlyList<UnlockDef> All = new[]
        {
            Def(UnlockId.ArmoredVest, "강화 방탄복", "기본 최대 체력 +20", 50, 100, 150),
            Def(UnlockId.AuxThruster, "보조 추진기", "대시 +1", 150),
            Def(UnlockId.CarryShotgun, "산탄총 휴대", "판을 산탄총을 들고 시작", 100),
            Def(UnlockId.CarryLauncher, "유탄 발사기 휴대", "판을 유탄 발사기를 들고 시작", 200),
            Def(UnlockId.AdvanceSupply, "선발 보급", "첫 구역에 들어가기 전에 보급품 카드 1장", 150),
            Def(UnlockId.Resupply, "재보급 요청", "판마다 한 번, 보급품 카드를 다시 뽑는다", 100),
        };

        public static UnlockDef Get(UnlockId id)
        {
            foreach (var unlock in All)
                if (unlock.Id == id) return unlock;
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        static UnlockDef Def(UnlockId id, string title, string description, params int[] costs)
        {
            return new UnlockDef { Id = id, Title = title, Description = description, Costs = costs };
        }
    }
}
