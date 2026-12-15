using System;
using Colony.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // 멈춤 메뉴: 수송선과 판에서 Esc로 연다. 연 동안 시간이 멈추고(timeScale 0) 마우스가 풀리며 조작이 꺼진다.
    // 다시 Esc나 "계속"으로 닫으면 시간과 조작이 돌아오고, 닫은 클릭은 뗄 때까지 사격으로 치지 않는다(Player.SetMenuOpen).
    // 다른 화면이 떠 있거나(Player.MenuOpen) 조작이 꺼진 동안(전사 뒤, 엔딩), 다른 화면을 닫은 그 프레임의 Esc로는 열리지 않는다.
    // 설정·조작법을 보는 동안 메뉴는 숨고, 그 화면을 닫은 Esc는 메뉴를 닫지 않는다.
    // "수송선으로(이번 판 포기)"는 판에서만 보인다. "게임 끄기"는 판이면 포기처럼 저장한 뒤 끈다.
    public sealed class PauseMenu : MonoBehaviour
    {
        public enum Choice { Resume, Settings, Controls, Abandon, Quit }

        const float InputDelaySeconds = 0.4f;
        const string Heading = "멈춤";
        static readonly string[] Labels = { "계속", "설정", "조작법", "수송선으로 (이번 판 포기)", "게임 끄기" };
        static readonly Vector2 PanelSize = new Vector2(640f, 640f);
        static readonly Vector2 ButtonSize = new Vector2(520f, 76f);
        static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.6f);
        static readonly Color PanelColor = new Color(0.07f, 0.08f, 0.09f, 0.96f);
        static readonly Color ButtonColor = new Color(0.25f, 0.27f, 0.3f, 1f);
        static readonly Color DangerColor = new Color(0.42f, 0.14f, 0.12f, 1f);
        static readonly Color TextColor = new Color(1f, 1f, 1f, 0.95f);

        [SerializeField] Player player;
        [SerializeField] SettingsScreen settings;
        [SerializeField] MessageScreen controls;
        [SerializeField] RunDirector run;                 // 수송선에서는 비어 있다(포기 버튼 없음)
        [SerializeField] ShipDirector ship;               // 판에서는 비어 있다(처음부터 다시 없음)

        GameObject _canvas;
        GameObject _abandonButton;
        RectTransform _quitButton;
        RectTransform _panel;
        GameSettings _settings;
        bool _subOpen;
        int _subClosedFrame = -1;
        float _openedAt;
        float _savedTimeScale = 1f;

        public bool IsOpen { get; private set; }
        public bool Visible => IsOpen && _canvas != null && _canvas.activeSelf;
        public bool AbandonVisible => run != null;
        public Action QuitAction { get; set; } = GameExit.Quit;

        public GameSettings Settings
        {
            get => _settings ??= GameSettings.Default;
            set => _settings = value;
        }

        bool CanOpen => player != null && player.ControlEnabled && !player.MenuOpen && !player.MenuClosedThisFrame;

        void Awake()
        {
            Build();
        }

        void OnDestroy()
        {
            if (IsOpen) Time.timeScale = _savedTimeScale;       // 장면이 바뀌어도 시간이 멈춘 채 남지 않게
        }

        void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (IsOpen)
            {
                if (!_subOpen && Time.frameCount != _subClosedFrame && Ready()) Close();
            }
            else if (CanOpen)
            {
                Open();
            }
        }

        public void Open()
        {
            if (IsOpen) return;
            Build();
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _openedAt = Time.realtimeSinceStartup;
            _abandonButton.SetActive(run != null);
            _quitButton.anchoredPosition = SlotPosition(run != null ? (int)Choice.Quit : (int)Choice.Abandon);   // 포기 칸이 없으면 끄기를 올린다
            _panel.sizeDelta = new Vector2(PanelSize.x, run != null ? PanelSize.y : PanelSize.y - (ButtonSize.y + 18f));
            _canvas.SetActive(true);
            IsOpen = true;
            if (player != null) player.SetMenuOpen(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _canvas.SetActive(false);
            Time.timeScale = _savedTimeScale;
            if (player != null) player.SetMenuOpen(false);
        }

        public void Choose(Choice choice)
        {
            if (!IsOpen || _subOpen) return;
            switch (choice)
            {
                case Choice.Resume:
                    Close();
                    break;
                case Choice.Settings:
                    if (settings == null) return;
                    ShowSub();
                    settings.Show(Settings, player != null ? player.Look : null, ship != null ? StartOver : null, SubClosed);
                    break;
                case Choice.Controls:
                    if (controls == null) return;
                    ShowSub();
                    controls.Show(ControlsText.Title, ControlsText.Body, SubClosed);
                    break;
                case Choice.Abandon:
                    if (run == null) return;
                    Close();
                    run.Abandon();
                    break;
                case Choice.Quit:
                    Close();
                    if (run != null) run.SaveAsAbandoned();
                    QuitAction?.Invoke();
                    break;
            }
        }

        // 처음부터 다시(수송선의 설정): 시간을 되돌린 뒤 수송선이 진행을 새로 시작하고 장면을 다시 연다.
        void StartOver()
        {
            settings.Close();
            Close();
            ship.StartOver();
        }

        void ShowSub()
        {
            _subOpen = true;
            _canvas.SetActive(false);
        }

        void SubClosed()
        {
            _subOpen = false;
            _subClosedFrame = Time.frameCount;
            if (!IsOpen) return;
            _canvas.SetActive(true);
            _openedAt = Time.realtimeSinceStartup;   // 다시 보인 메뉴도 0.4초를 잰다: 조작법을 닫은 클릭(누를 때 닫힘)이 밑의 버튼을 누르지 않게
        }

        static Vector2 SlotPosition(int slot) => new Vector2(0f, -130f - slot * (ButtonSize.y + 18f));

        bool Ready() => Time.realtimeSinceStartup - _openedAt >= InputDelaySeconds;

        // 버튼 클릭: 메뉴가 (다시) 보인 지 0.4초 안이면 무시한다.
        public void Press(Choice choice)
        {
            if (Ready()) Choose(choice);
        }

        void Build()
        {
            if (_canvas != null) return;
            _canvas = ScreenCanvas("PauseCanvas", transform, 50, clickable: true);
            Transform root = _canvas.transform;
            var center = new Vector2(0.5f, 0.5f);
            var top = new Vector2(0.5f, 1f);
            Fill("Backdrop", root, BackdropColor).raycastTarget = true;
            var panel = Box("Panel", root, center, center, Vector2.zero, PanelSize, PanelColor).transform;
            _panel = (RectTransform)panel;
            Label("Heading", panel, top, top, new Vector2(0f, -30f), new Vector2(500f, 70f),
                48f, TextAlignmentOptions.Center, TextColor).text = Heading;
            for (int i = 0; i < Labels.Length; i++)
            {
                var choice = (Choice)i;
                var color = choice == Choice.Abandon ? DangerColor : ButtonColor;
                var background = Box(choice.ToString(), panel, top, top, SlotPosition(i), ButtonSize, color);
                background.raycastTarget = true;
                var button = background.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => Press(choice));
                Label("Text", background.transform, center, center, Vector2.zero, ButtonSize, 32f,
                    TextAlignmentOptions.Center, TextColor).text = Labels[i];
                if (choice == Choice.Abandon) _abandonButton = background.gameObject;
                if (choice == Choice.Quit) _quitButton = background.rectTransform;
            }
            _canvas.SetActive(false);
        }
    }
}
