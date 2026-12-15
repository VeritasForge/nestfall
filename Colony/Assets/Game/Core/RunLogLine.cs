using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Colony.Core
{
    // 판이 끝날 때의 플레이어 모습(판 기록 파일에 남길 것).
    public sealed class RunSnapshot
    {
        public IReadOnlyList<float> ZoneSeconds { get; set; }   // 구역마다 걸린 시간
        public IReadOnlyList<string> Upgrades { get; set; }     // 고른 강화("QuickBolt×2", 하나면 "LightGear")
        public IReadOnlyList<string> Weapons { get; set; }      // 가진 무기
        public int Health { get; set; }
        public int MaxHealth { get; set; }
        public IReadOnlyList<string> Ammo { get; set; }         // 무기마다 "이름 탄창+여분"
    }

    // 판 기록 파일(runs.log)의 한 줄. Jay가 결과를 하나하나 말해 주지 않아도 도우미가 이 줄을 읽고 난이도를 맞춘다.
    // 칸은 탭으로 나눈다: 날짜, 결과(전사·승리·철수), 도달(구역 N·둥지 중심), 전체 시간, 구역별 시간, 샘플, 강화, 무기, 체력, 탄약.
    public static class RunLogLine
    {
        const string None = "없음";

        public static string Format(DateTime at, RunResult result, RunSnapshot snapshot)
        {
            var cells = new[]
            {
                Stamp(at),
                result.Won ? "승리" : result.Abandoned ? "철수" : "전사",
                result.AtNestCore ? "둥지 중심" : $"구역 {result.Depth}",
                TimeText.Clock(result.Seconds),
                "구역별 " + List(snapshot.ZoneSeconds?.Select(TimeText.Clock).ToList()),
                $"샘플 {result.Samples}",
                "강화 " + List(snapshot.Upgrades),
                "무기 " + List(snapshot.Weapons),
                $"체력 {snapshot.Health}/{snapshot.MaxHealth}",
                "탄약 " + List(snapshot.Ammo),
            };
            return string.Join("\t", cells);
        }

        // "처음부터 다시"로 진행을 새로 시작했다는 줄(앞뒤 판을 구별하려고).
        public static string StartOver(DateTime at) => Stamp(at) + "\t새로 시작";

        static string Stamp(DateTime at) => at.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        static string List(IReadOnlyList<string> items) =>
            items == null || items.Count == 0 ? None : string.Join(",", items);
    }
}
