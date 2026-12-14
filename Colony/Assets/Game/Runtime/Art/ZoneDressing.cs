using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 구역의 겉모습 손잡이(구역 프리팹에 붙는다. DressingBuilder가 채운다). 분위기를 받으면:
    //   비상등의 색·밝기·깜빡임, 흰 작업등의 밝기(0이면 끔), 둥지 덮개를 앞에서부터 비율만큼 켜고 빛 색을 맞추며, 증기는 비상등 구역에서만.
    // 둥지 덮개는 문에서 먼 순서로 놓여 있어, 덮임이 적을 때는 구석부터 번진 것처럼 보인다.
    public sealed class ZoneDressing : MonoBehaviour
    {
        [SerializeField] Light[] emergencyLights = new Light[0];
        [SerializeField] Light[] workLights = new Light[0];
        [SerializeField] GameObject[] nestGrowth = new GameObject[0];
        [SerializeField] ParticleSystem[] steam = new ParticleSystem[0];

        public AtmosphereKind Kind { get; private set; }
        public int NestShown { get; private set; }

        float _nextHiss;

        public void Apply(AtmosphereKind kind, AtmosphereProfile profile)
        {
            Kind = kind;
            foreach (var light in emergencyLights)
            {
                if (light == null) continue;
                light.color = profile.emergencyColor;
                var flicker = light.GetComponent<Flicker>();
                if (flicker == null) flicker = light.gameObject.AddComponent<Flicker>();
                flicker.Set(profile.emergencyIntensity, profile.flickerAmount);
            }
            foreach (var light in workLights)
            {
                if (light == null) continue;
                light.intensity = profile.workLightIntensity;
                light.enabled = profile.workLightIntensity > 0f;
            }
            NestShown = Mathf.RoundToInt(Mathf.Clamp01(profile.nestCoverage) * nestGrowth.Length);
            for (int i = 0; i < nestGrowth.Length; i++)
            {
                if (nestGrowth[i] == null) continue;
                bool shown = i < NestShown;
                nestGrowth[i].SetActive(shown);
                if (!shown) continue;
                var pulse = nestGrowth[i].GetComponent<Pulse>();
                if (pulse == null) pulse = nestGrowth[i].AddComponent<Pulse>();
                pulse.SetColor(profile.nestGlowColor);
                foreach (var glow in nestGrowth[i].GetComponentsInChildren<Light>(true)) glow.color = profile.nestGlowColor;
            }
            foreach (var cloud in steam)
                if (cloud != null) cloud.gameObject.SetActive(kind == AtmosphereKind.Emergency);
            _nextHiss = Time.time + Random.Range(1f, 4f);
        }

        // 증기가 오르는 구역에서는 3~7초마다 환기구 하나가 쉭 소리를 낸다.
        void Update()
        {
            if (Kind != AtmosphereKind.Emergency || steam.Length == 0 || Time.time < _nextHiss) return;
            _nextHiss = Time.time + Random.Range(3f, 7f);
            var cloud = steam[Random.Range(0, steam.Length)];
            if (cloud != null && cloud.gameObject.activeInHierarchy) SoundBoard.Play(SoundCue.Steam, cloud.transform.position);
        }
    }
}
