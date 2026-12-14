using UnityEngine;

namespace Colony.Game
{
    // 둥지의 빛 맥동: 빛나는 색을 천천히 밝아졌다 어두워지게 한다(재질은 나눠 쓰고 렌더러마다 속성만 바꾼다).
    public sealed class Pulse : MonoBehaviour
    {
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        Color _color = Color.black;
        float _phase;

        public void SetColor(Color color)
        {
            if (_renderers == null)
            {
                _renderers = GetComponentsInChildren<Renderer>(true);
                _block = new MaterialPropertyBlock();
                _phase = Random.value * 6.28f;
            }
            _color = color;
        }

        void Update()
        {
            if (_renderers == null) return;
            float glow = 1.2f + 0.8f * Mathf.Sin(Time.time * 1.6f + _phase);
            _block.SetColor(EmissionColor, _color * glow);
            foreach (var renderer in _renderers) renderer.SetPropertyBlock(_block);
        }
    }
}
