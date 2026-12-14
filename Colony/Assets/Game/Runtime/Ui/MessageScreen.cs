using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // 글 한 장을 보여 주는 화면(출동 안내, 깨어남 글, 준비 중 안내). 클릭·E·Esc·스페이스로 닫는다.
    // 뜨자마자 누른 입력(쏘던 클릭, 단말기를 연 E)은 무시한다. 닫힘은 한 번만 알린다.
    public sealed class MessageScreen : MonoBehaviour
    {
        const float InputDelaySeconds = 0.4f;
        const string Hint = "클릭하거나 E를 누르면 닫힙니다";
        static readonly Vector2 PanelSize = new Vector2(1100f, 600f);
        static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.6f);
        static readonly Color PanelColor = new Color(0.07f, 0.08f, 0.09f, 0.95f);
        static readonly Color TextColor = new Color(1f, 1f, 1f, 0.95f);
        static readonly Color HintColor = new Color(1f, 1f, 1f, 0.6f);

        GameObject _canvas;
        TMP_Text _title;
        TMP_Text _body;
        InputAction _close;
        float _openedAt;
        Action _onClosed;

        public bool IsOpen { get; private set; }
        public string TitleText => _title != null ? _title.text : "";
        public string BodyText => _body != null ? _body.text : "";

        void Awake()
        {
            Build();
            _close = new InputAction("Close Message", InputActionType.Button);
            _close.AddBinding("<Mouse>/leftButton");
            _close.AddBinding("<Keyboard>/e");
            _close.AddBinding("<Keyboard>/escape");
            _close.AddBinding("<Keyboard>/space");
            _close.performed += _ => Press();
        }

        void OnDestroy()
        {
            _close?.Dispose();
        }

        public void Show(string title, string body, Action onClosed)
        {
            Build();
            _title.text = title;
            _body.text = body;
            _onClosed = onClosed;
            _openedAt = Time.realtimeSinceStartup;
            _canvas.SetActive(true);
            IsOpen = true;
            _close.Enable();
        }

        // 입력 지연 없이 바로 닫는다. 열려 있지 않으면 아무 일도 하지 않는다.
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _close.Disable();
            _canvas.SetActive(false);
            var report = _onClosed;
            _onClosed = null;
            report?.Invoke();
        }

        void Press()
        {
            if (!IsOpen || Time.realtimeSinceStartup - _openedAt < InputDelaySeconds) return;
            Close();
        }

        void Build()
        {
            if (_canvas != null) return;
            _canvas = ScreenCanvas("MessageCanvas", transform, 20, clickable: false);
            Transform root = _canvas.transform;
            var center = new Vector2(0.5f, 0.5f);
            Fill("Backdrop", root, BackdropColor);
            var panel = Box("Panel", root, center, center, Vector2.zero, PanelSize, PanelColor).transform;
            _title = Label("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f),
                new Vector2(PanelSize.x - 80f, 70f), 48f, TextAlignmentOptions.Center, TextColor);
            _body = Label("Body", panel, center, center, new Vector2(0f, -10f), new Vector2(PanelSize.x - 140f, 380f),
                32f, TextAlignmentOptions.Center, TextColor);
            _body.lineSpacing = 12f;
            Label("Hint", panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f),
                new Vector2(PanelSize.x - 80f, 44f), 26f, TextAlignmentOptions.Center, HintColor).text = Hint;
            _canvas.SetActive(false);
        }
    }
}
