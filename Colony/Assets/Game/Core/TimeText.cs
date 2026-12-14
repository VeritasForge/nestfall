using System;
using System.Collections.Generic;
using System.Text;

namespace Colony.Core
{
    // 시간 글자. 초 아래는 버린다.
    public static class TimeText
    {
        // "m:ss" (예: 725초 → "12:05"). 음수는 0으로 본다.
        public static string Clock(float seconds)
        {
            int whole = (int)Math.Floor(Math.Max(0f, seconds));
            return $"{whole / 60}:{whole % 60:00}";
        }

        // 엔딩의 판 기록: 걸린 시간, 그 아래 구역마다 걸린 시간. 마지막 칸은 둥지 중심(보스전)이다.
        public static string RunRecord(float total, IReadOnlyList<float> zoneSeconds)
        {
            var text = new StringBuilder();
            text.Append("이번 판의 기록\n\n걸린 시간  ").Append(Clock(total)).Append("\n\n");
            for (int i = 0; i < zoneSeconds.Count; i++)
            {
                bool nestCore = i == zoneSeconds.Count - 1;
                text.Append(nestCore ? "둥지 중심" : $"구역 {i + 1}").Append("  ").Append(Clock(zoneSeconds[i]));
                if (!nestCore) text.Append('\n');
            }
            return text.ToString();
        }
    }
}
