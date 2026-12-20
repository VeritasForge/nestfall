using System;
using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 분위기 하나의 수치. 색은 sRGB(셰이더에는 선형으로 바뀌어 훨씬 어둡게 들어간다: 0.1 → 0.01).
    // 주변 밝기(ambientColor)는 빛이 닿지 않는 벽·천장의 밝기다. 2026-12-20 꼬마: 화면이 조금 더 밝았으면 — 넷 모두 1.3배로 올렸다.
    // 조명 밝기는 URP 기준(거리 제곱으로 약해짐): 작업등은 천장 6m에서 바닥까지, 비상등은 벽에서 0.6m 앞.
    [Serializable]
    public sealed class AtmosphereProfile
    {
        public Color emergencyColor = new Color(1f, 0.12f, 0.05f);
        public float emergencyIntensity = 10f;
        [Range(0f, 1f)] public float flickerAmount = 0.35f;   // 비상등이 흔들리는 정도
        public float workLightIntensity = 60f;                // 흰 작업등(0이면 꺼짐)
        [Range(0f, 1f)] public float nestCoverage;            // 둥지 덮개가 켜지는 비율(입구에서 먼 것부터)
        public Color nestGlowColor = new Color(0.15f, 0.9f, 0.8f);
        public Color fogColor = new Color(0.18f, 0.07f, 0.05f);
        public float fogDensity = 0.025f;
        public Color ambientColor = new Color(0.585f, 0.429f, 0.416f);
        public float bloomIntensity = 0.6f;
        public float vignetteIntensity = 0.3f;
    }

    // 깊이별 분위기 넷의 수치(시작값, 플레이로 고친다). 비상등 → 번짐 → 둥지 → 둥지 중심으로 갈수록 비상등은 꺼지고 둥지가 덮으며 빛난다.
    [CreateAssetMenu(menuName = "Colony/Atmosphere Tuning")]
    public sealed class AtmosphereTuning : ScriptableObject
    {
        public AtmosphereProfile emergency = new AtmosphereProfile();
        public AtmosphereProfile spreading = new AtmosphereProfile
        {
            emergencyColor = new Color(1f, 0.15f, 0.08f), emergencyIntensity = 7f, flickerAmount = 0.5f, workLightIntensity = 30f,
            nestCoverage = 0.4f, nestGlowColor = new Color(0.1f, 0.9f, 0.8f),
            fogColor = new Color(0.1f, 0.08f, 0.1f), fogDensity = 0.03f, ambientColor = new Color(0.494f, 0.494f, 0.585f),
            bloomIntensity = 0.9f, vignetteIntensity = 0.35f,
        };
        public AtmosphereProfile nest = new AtmosphereProfile
        {
            emergencyColor = new Color(1f, 0.15f, 0.1f), emergencyIntensity = 3f, flickerAmount = 0.7f, workLightIntensity = 0f,
            nestCoverage = 0.85f, nestGlowColor = new Color(0.45f, 0.25f, 0.95f),
            fogColor = new Color(0.05f, 0.08f, 0.12f), fogDensity = 0.035f, ambientColor = new Color(0.52f, 0.585f, 0.78f),
            bloomIntensity = 1.2f, vignetteIntensity = 0.4f,
        };
        public AtmosphereProfile core = new AtmosphereProfile
        {
            emergencyIntensity = 0f, flickerAmount = 0f, workLightIntensity = 0f,
            nestCoverage = 1f, nestGlowColor = new Color(0.7f, 0.25f, 1f),
            fogColor = new Color(0.08f, 0.03f, 0.12f), fogDensity = 0.04f, ambientColor = new Color(0.546f, 0.416f, 0.754f),
            bloomIntensity = 1.4f, vignetteIntensity = 0.45f,
        };

        public AtmosphereProfile Profile(AtmosphereKind kind)
        {
            switch (kind)
            {
                case AtmosphereKind.Spreading: return spreading;
                case AtmosphereKind.Nest: return nest;
                case AtmosphereKind.Core: return core;
                default: return emergency;
            }
        }
    }
}
