using System;
using Colony.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // 설정 화면: 효과음 크기, 음악 크기, 마우스 감도, 화면 밝기 막대와 화면 모드(전체 화면 | 창). 바꾸면 그 자리에서 반영되고 저장된다.
    // "처음부터 다시"는 처리할 곳을 받았을 때만 보이고(수송선에서만), 누르면 한 번 더 묻는다.
    // Esc는 질문이 떠 있으면 질문을 닫고(아니요), 아니면 화면을 닫는다. 뜬 지 0.4초 안의 입력은 무시한다. 닫힘은 한 번만 알린다.
    public sealed class SettingsScreen : MonoBehaviour
    {
        const float InputDelaySeconds = 0.4f;
        const float PreviewGapSeconds = 0.15f;   // 효과음 막대를 끄는 동안 딸깍 소리 사이의 최소 간격
        const string Heading = "설정";
        const string SfxLabel = "효과음 크기";
        const string MusicLabel = "음악 크기";
        const string SensitivityLabel = "마우스 감도";
        const string BrightnessLabel = "화면 밝기";
        const string ScreenLabel = "화면";
        const string FullscreenText = "전체 화면";
        const string WindowText = "창";
        const string StartOverText = "처음부터 다시";
        const string BackText = "돌아가기";
        const string Question = "지금까지의 진행(샘플·해금·기록)을 백업하고\n처음부터 시작할까요?";
        const string YesText = "예";
        const string NoText = "아니요";
        const string PercentFormat = "{0}%";
        const string SensitivityFormat = "0.00";
        static readonly Vector2 PanelSize = new Vector2(1100f, 820f);
        static readonly Vector2 SliderSize = new Vector2(520f, 28f);
        static readonly Vector2 ChoiceSize = new Vector2(250f, 64f);
        static readonly Vector2 ButtonSize = new Vector2(300f, 72f);
        static readonly Vector2 QuestionSize = new Vector2(900f, 380f);
        static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.6f);
        static readonly Color PanelColor = new Color(0.07f, 0.08f, 0.09f, 0.96f);
        static readonly Color TrackColor = new Color(0.18f, 0.19f, 0.21f, 1f);
        static readonly Color FillColor = new Color(1f, 0.72f, 0.3f, 0.9f);
        static readonly Color HandleColor = new Color(1f, 1f, 1f, 0.95f);
        static readonly Color ButtonColor = new Color(0.25f, 0.27f, 0.3f, 1f);
        static readonly Color SelectedColor = new Color(0.55f, 0.42f, 0.2f, 1f);
        static readonly Color DangerColor = new Color(0.42f, 0.14f, 0.12f, 1f);
        static readonly Color TextColor = new Color(1f, 1f, 1f, 0.95f);
        static readonly Color DimTextColor = new Color(1f, 1f, 1f, 0.6f);

        GameObject _canvas;
        GameObject _question;
        GameObject _startOverButton;
        Slider _sfx, _music, _sensitivity, _brightness;
        TMP_Text _sfxText, _musicText, _sensitivityText, _brightnessText;
        Image _fullscreenButton, _windowButton;
        InputAction _back;
        GameSettings _settings;
        PlayerLook _look;
        Action _onStartOver;
        Action _onClosed;
        float _openedAt;
        float _askedAt;
        float _previewAt = -1f;

        public bool IsOpen { get; private set; }
        public bool StartOverVisible => IsOpen && _startOverButton != null && _startOverButton.activeSelf;
        public bool ConfirmOpen => _question != null && _question.activeSelf;
        public float SfxValue => _sfx != null ? _sfx.value : 0f;
        public float MusicValue => _music != null ? _music.value : 0f;
        public float SensitivityValue => _sensitivity != null ? _sensitivity.value : 0f;
        public bool FullscreenSelected { get; private set; }
        public float BrightnessValue => _brightness != null ? _brightness.value : 0f;

        void Awake()
        {
            Build();
            _back = new InputAction("Settings Back", InputActionType.Button, "<Keyboard>/escape");
            _back.performed += _ => PressBack();
        }

        void OnDestroy()
        {
            _back?.Dispose();
        }

        // onStartOver가 null이면 "처음부터 다시"를 숨긴다(판 도중).
        public void Show(GameSettings settings, PlayerLook look, Action onStartOver, Action onClosed)
        {
            Build();
            _settings = settings;
            _look = look;
            _onStartOver = onStartOver;
            _onClosed = onClosed;
            _openedAt = Time.realtimeSinceStartup;
            _startOverButton.SetActive(onStartOver != null);
            _question.SetActive(false);
            ShowSfx(settings.SfxPercent);
            ShowMusic(settings.MusicPercent);
            ShowSensitivity(look != null ? look.Sensitivity : 1f);
            ShowBrightness(settings.BrightnessPercent);
            ShowFullscreen(settings.Fullscreen);
            _canvas.SetActive(true);
            IsOpen = true;
            _back.Enable();
        }

        public void SetSfx(float value)
        {
            if (_settings == null) return;
            _settings.SfxPercent = value;
            ShowSfx(_settings.SfxPercent);
            PreviewSfx();
        }

        // 바꾼 효과음 크기를 바로 들려준다(멈춘 시간에도 들린다). 막대를 끄는 동안은 0.15초에 한 번.
        void PreviewSfx()
        {
            float now = Time.realtimeSinceStartup;
            if (_previewAt >= 0f && now - _previewAt < PreviewGapSeconds) return;
            _previewAt = now;
            SoundBoard.Play2D(SoundCue.UiClick);
        }

        public void SetMusic(float value)
        {
            if (_settings == null) return;
            _settings.MusicPercent = value;
            ShowMusic(_settings.MusicPercent);
        }

        // 감도는 플레이어의 시선에 넣고(범위는 시선이 자른다), 잘린 값을 저장한다. -/= 키로 바꾼 값과 같은 값이다.
        public void SetSensitivity(float value)
        {
            if (_settings == null || _look == null) return;
            _look.SetSensitivity(value);
            _settings.SaveSensitivity(_look.Sensitivity);
            ShowSensitivity(_look.Sensitivity);
        }

        public void SetBrightness(float value)
        {
            if (_settings == null) return;
            _settings.BrightnessPercent = value;
            ShowBrightness(_settings.BrightnessPercent);
        }

        public void SetFullscreen(bool fullscreen)
        {
            if (_settings == null) return;
            _settings.Fullscreen = fullscreen;
            _settings.ApplyScreen();
            ShowFullscreen(fullscreen);
        }

        public void AskStartOver()
        {
            if (!IsOpen || _onStartOver == null) return;
            _askedAt = Time.realtimeSinceStartup;
            _question.SetActive(true);
        }

        // 예면 질문을 닫고 처리할 곳을 한 번 부른다. 아니요면 질문만 닫는다.
        public void AnswerStartOver(bool yes)
        {
            if (!ConfirmOpen) return;
            _question.SetActive(false);
            if (yes) _onStartOver?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _back.Disable();
            _question.SetActive(false);
            _canvas.SetActive(false);
            var report = _onClosed;
            _onClosed = null;
            report?.Invoke();
        }

        void PressBack()
        {
            if (!IsOpen || Time.realtimeSinceStartup - _openedAt < InputDelaySeconds) return;
            if (ConfirmOpen) AnswerStartOver(false);
            else Close();
        }

        bool Ready(float since) => IsOpen && Time.realtimeSinceStartup - since >= InputDelaySeconds;

        void ShowSfx(float value)
        {
            _sfx.SetValueWithoutNotify(value);
            _sfxText.text = string.Format(PercentFormat, Mathf.RoundToInt(value * 100f));
        }

        void ShowMusic(float value)
        {
            _music.SetValueWithoutNotify(value);
            _musicText.text = string.Format(PercentFormat, Mathf.RoundToInt(value * 100f));
        }

        void ShowSensitivity(float value)
        {
            _sensitivity.SetValueWithoutNotify(value);
            _sensitivityText.text = value.ToString(SensitivityFormat);
        }

        void ShowBrightness(float value)
        {
            _brightness.SetValueWithoutNotify(value);
            _brightnessText.text = string.Format(PercentFormat, Mathf.RoundToInt(value * 100f));
        }

        void ShowFullscreen(bool fullscreen)
        {
            FullscreenSelected = fullscreen;
            _fullscreenButton.color = fullscreen ? SelectedColor : ButtonColor;
            _windowButton.color = fullscreen ? ButtonColor : SelectedColor;
        }

        void Build()
        {
            if (_canvas != null) return;
            _canvas = ScreenCanvas("SettingsCanvas", transform, 60, clickable: true);
            Transform root = _canvas.transform;
            var center = new Vector2(0.5f, 0.5f);
            var top = new Vector2(0.5f, 1f);
            Fill("Backdrop", root, BackdropColor).raycastTarget = true;
            var panel = Box("Panel", root, center, center, Vector2.zero, PanelSize, PanelColor).transform;
            Label("Heading", panel, top, top, new Vector2(0f, -30f), new Vector2(600f, 70f),
                48f, TextAlignmentOptions.Center, TextColor).text = Heading;

            _sfx = SliderRow("Sfx", panel, -150f, SfxLabel, 0f, 1f, SetSfx, out _sfxText);
            _music = SliderRow("Music", panel, -250f, MusicLabel, 0f, 1f, SetMusic, out _musicText);
            _sensitivity = SliderRow("Sensitivity", panel, -350f, SensitivityLabel,
                MouseSensitivity.Min, MouseSensitivity.Max, SetSensitivity, out _sensitivityText);

            _brightness = SliderRow("Brightness", panel, -450f, BrightnessLabel, 0f, 1f, SetBrightness, out _brightnessText);

            RowLabel("ScreenLabel", panel, -550f, ScreenLabel);
            _fullscreenButton = MakeButton("Fullscreen", panel, new Vector2(-20f, -550f), ChoiceSize, FullscreenText,
                ButtonColor, () => SetFullscreen(true));
            _windowButton = MakeButton("Window", panel, new Vector2(250f, -550f), ChoiceSize, WindowText,
                ButtonColor, () => SetFullscreen(false));

            _startOverButton = MakeButton("StartOver", panel, new Vector2(-200f, -700f), ButtonSize, StartOverText,
                DangerColor, AskStartOver).gameObject;
            MakeButton("Back", panel, new Vector2(200f, -700f), ButtonSize, BackText, ButtonColor, Close);

            _question = Box("Question", root, center, center, Vector2.zero, QuestionSize, PanelColor).gameObject;
            var question = _question.transform;
            question.GetComponent<Image>().raycastTarget = true;
            Label("Text", question, top, top, new Vector2(0f, -50f), new Vector2(QuestionSize.x - 80f, 160f),
                34f, TextAlignmentOptions.Center, TextColor).text = Question;
            MakeConfirmButton("Yes", question, new Vector2(-170f, -270f), YesText, DangerColor, true);
            MakeConfirmButton("No", question, new Vector2(170f, -270f), NoText, ButtonColor, false);
            _question.SetActive(false);
            _canvas.SetActive(false);
        }

        void RowLabel(string name, Transform panel, float y, string text)
        {
            var top = new Vector2(0.5f, 1f);
            Label(name, panel, top, top, new Vector2(-360f, y), new Vector2(260f, 50f),
                32f, TextAlignmentOptions.Left, TextColor).text = text;
        }

        Slider SliderRow(string name, Transform panel, float y, string label, float min, float max,
            Action<float> onChange, out TMP_Text valueText)
        {
            var top = new Vector2(0.5f, 1f);
            RowLabel(name + "Label", panel, y, label);
            var track = Box(name, panel, top, top, new Vector2(110f, y), SliderSize, TrackColor);
            track.raycastTarget = true;
            var fillArea = Stretch(Rect("Fill Area", track.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero));
            var fill = Box("Fill", fillArea, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, FillColor);
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            var handleArea = Stretch(Rect("Handle Slide Area", track.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero));
            handleArea.offsetMin = new Vector2(12f, 0f);
            handleArea.offsetMax = new Vector2(-12f, 0f);
            var handle = Box("Handle", handleArea, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 20f), HandleColor);
            handle.raycastTarget = true;
            var slider = track.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.onValueChanged.AddListener(value => onChange(value));
            valueText = Label(name + "Value", panel, top, top, new Vector2(440f, y), new Vector2(120f, 50f),
                30f, TextAlignmentOptions.Right, DimTextColor);
            return slider;
        }

        static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        Image MakeButton(string name, Transform parent, Vector2 position, Vector2 size, string text, Color color, Action onClick)
        {
            var top = new Vector2(0.5f, 1f);
            var background = Box(name, parent, top, top, position, size, color);
            background.raycastTarget = true;
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                if (Ready(_openedAt)) onClick();
            });
            Stretch((RectTransform)Label("Text", background.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, 30f, TextAlignmentOptions.Center, TextColor).transform);
            background.GetComponentInChildren<TMP_Text>().text = text;
            return background;
        }

        void MakeConfirmButton(string name, Transform parent, Vector2 position, string text, Color color, bool yes)
        {
            var image = MakeButton(name, parent, position, ButtonSize, text, color, () => { });
            var button = image.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                if (Ready(_askedAt)) AnswerStartOver(yes);
            });
        }
    }
}
