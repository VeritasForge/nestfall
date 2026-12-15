using TMPro;
using UnityEngine;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // 수송선의 화면 표시: 가운데 작은 조준점, 단말기를 바라볼 때 아래 가운데의 안내("E  기록 읽기"), 오른쪽 위의 가진 샘플.
    public sealed class ShipHud : MonoBehaviour
    {
        const string PromptFormat = "E  {0}";
        const string SamplesFormat = "샘플 {0}";
        static readonly Color PlateColor = new Color(0f, 0f, 0f, 0.45f);
        static readonly Color TextColor = new Color(1f, 1f, 1f, 0.95f);

        GameObject _promptPlate;
        TMP_Text _prompt;
        TMP_Text _samples;

        public bool PromptVisible => _promptPlate != null && _promptPlate.activeSelf;
        public string PromptText => _prompt != null ? _prompt.text : "";
        public string SamplesText => _samples != null ? _samples.text : "";

        void Awake()
        {
            Build();
        }

        // 바라보는 단말기의 안내. null이면 숨긴다.
        public void SetPrompt(string prompt)
        {
            Build();
            bool visible = !string.IsNullOrEmpty(prompt);
            if (visible) _prompt.text = string.Format(PromptFormat, prompt);
            if (_promptPlate.activeSelf != visible) _promptPlate.SetActive(visible);
        }

        public void SetSamples(int samples)
        {
            Build();
            _samples.text = string.Format(SamplesFormat, samples);
        }

        void Build()
        {
            if (_prompt != null) return;
            Transform root = ScreenCanvas("ShipHudCanvas", transform, 0, clickable: false).transform;
            var center = new Vector2(0.5f, 0.5f);
            Box("Crosshair", root, center, center, Vector2.zero, new Vector2(6f, 6f), TextColor);

            var bottom = new Vector2(0.5f, 0f);
            var promptPlate = Box("PromptPlate", root, bottom, bottom, new Vector2(0f, 220f), new Vector2(420f, 64f), PlateColor);
            _promptPlate = promptPlate.gameObject;
            _prompt = Label("Prompt", promptPlate.transform, center, center, Vector2.zero, new Vector2(400f, 56f),
                32f, TextAlignmentOptions.Center, TextColor);
            _promptPlate.SetActive(false);

            var topRight = new Vector2(1f, 1f);
            var samplesPlate = Box("SamplesPlate", root, topRight, topRight, new Vector2(-40f, -40f), new Vector2(220f, 56f), PlateColor);
            _samples = Label("Samples", samplesPlate.transform, center, center, Vector2.zero, new Vector2(200f, 48f),
                30f, TextAlignmentOptions.Center, TextColor);
        }
    }
}
