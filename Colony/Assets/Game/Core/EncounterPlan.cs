using System;
using System.Collections.Generic;

namespace Colony.Core
{
    // 웨이브 하나에 나올 적의 수.
    public struct WaveSpec
    {
        public int Swarmers, Spitters, Brutes;
        public int Total => Swarmers + Spitters + Brutes;
    }

    // 구역 깊이에 따라 적 구성을 정하는 수치. Default가 시작 수치다.
    public struct EncounterRules
    {
        public int WavesEarly;        // 깊이 LateFromDepth 전의 웨이브 수
        public int WavesLate;
        public int LateFromDepth;
        public int SwarmerBase;       // 웨이브마다 떼 생물 = SwarmerBase + 깊이
        public int SpitterFromDepth;  // 이 깊이부터 웨이브마다 점액 생물 1 + (깊이 - SpitterFromDepth) / SpitterEvery
        public int SpitterEvery;
        public int BruteFromDepth;    // 이 깊이부터 마지막 웨이브에만 큰 생물 1 + (깊이 - BruteFromDepth) / BruteEvery
        public int BruteEvery;

        public static EncounterRules Default => new EncounterRules
        {
            WavesEarly = 2, WavesLate = 3, LateFromDepth = 4,
            SwarmerBase = 5,
            SpitterFromDepth = 2, SpitterEvery = 3,
            BruteFromDepth = 4, BruteEvery = 3,
        };
    }

    // 구역 깊이(1~9) → 웨이브별 적 구성. 깊을수록 웨이브가 늘고, 점액 생물과 큰 생물이 섞인다.
    public static class EncounterPlan
    {
        public static IReadOnlyList<WaveSpec> Waves(int depth, EncounterRules rules)
        {
            depth = Math.Max(1, depth);
            int count = depth >= rules.LateFromDepth ? rules.WavesLate : rules.WavesEarly;
            int swarmers = rules.SwarmerBase + depth;
            int spitters = depth >= rules.SpitterFromDepth
                ? 1 + (depth - rules.SpitterFromDepth) / Math.Max(1, rules.SpitterEvery) : 0;
            int brutes = depth >= rules.BruteFromDepth
                ? 1 + (depth - rules.BruteFromDepth) / Math.Max(1, rules.BruteEvery) : 0;

            var waves = new WaveSpec[Math.Max(1, count)];
            for (int i = 0; i < waves.Length; i++)
            {
                waves[i] = new WaveSpec
                {
                    Swarmers = swarmers,
                    Spitters = spitters,
                    Brutes = i == waves.Length - 1 ? brutes : 0,
                };
            }
            return waves;
        }
    }
}
