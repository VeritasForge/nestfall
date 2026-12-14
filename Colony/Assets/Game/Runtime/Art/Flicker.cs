using UnityEngine;

namespace Colony.Game
{
    // 비상등의 깜빡임: 기준 밝기에서 amount만큼 불규칙하게 흔들리고, 가끔 짧게 꺼질 듯 어두워진다.
    [RequireComponent(typeof(Light))]
    public sealed class Flicker : MonoBehaviour
    {
        Light _light;
        float _base;
        float _amount;
        float _seed;

        public void Set(float intensity, float amount)
        {
            if (_light == null) _light = GetComponent<Light>();
            _base = intensity;
            _amount = Mathf.Clamp01(amount);
            _seed = Random.value * 100f;
            _light.intensity = intensity;
            _light.enabled = intensity > 0f;
        }

        void Update()
        {
            if (_light == null || _amount <= 0f || !_light.enabled) return;
            float noise = Mathf.PerlinNoise(_seed, Time.time * 6f);
            float dip = Mathf.PerlinNoise(_seed + 7f, Time.time * 1.3f) > 0.78f ? 0.35f : 1f;
            _light.intensity = _base * (1f - _amount + _amount * noise) * dip;
        }
    }
}
