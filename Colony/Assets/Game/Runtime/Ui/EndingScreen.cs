using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // 엔딩 화면: 1초 동안 검게 어두워진 뒤 글을 한 장씩 보여 준다. 클릭·스페이스·E로 넘기고, 마지막 장 다음에 한 번 끝을 알린다.
    // 첫 장은 어두워지는 동안, 그 뒤 장은 넘긴 뒤 0.6초 동안 넘기지 않는다(쏘던 클릭이나 연타로 글을 건너뛰지 않게).
    public sealed class EndingScreen : MonoBehaviour
    {
        const float FadeSeconds = 1f;
        const float PageDelaySeconds = 0.6f;
        const string Hint = "클릭하면 넘어갑니다";
        static readonly Color TextColor = new Color(1f, 1f, 1f, 0.95f);
        static readonly Color HintColor = new Color(1f, 1f, 1f, 0.45f);

        GameObject _canvas;
        CanvasGroup _group;
        TMP_Text _text;
        InputAction _next;
        IReadOnlyList<string> _pages = Array.Empty<string>();
        Action _onFinished;
        float _shownAt;
        float _readyAt;

        public bool IsOpen { get; private set; }
        public int PageIndex { get; private set; }
        public int PageCount => _pages.Count;
        public string PageText => _text != null ? _text.text : "";

        void Awake()
        {
            Build();
            _next = new InputAction("Next Page", InputActionType.Button);
            _next.AddBinding("<Mouse>/leftButton");
            _next.AddBinding("<Keyboard>/space");
            _next.AddBinding("<Keyboard>/e");
            _next.performed += _ => Advance();
        }

        void OnDestroy()
        {
            _next?.Dispose();
        }

        public void Show(IReadOnlyList<string> pages, Action onFinished)
        {
            Build();
            _pages = pages;
            _onFinished = onFinished;
            PageIndex = 0;
            _text.text = pages.Count > 0 ? pages[0] : "";
            _shownAt = Time.realtimeSinceStartup;
            _readyAt = _shownAt + FadeSeconds;
            _group.alpha = 0f;
            _canvas.SetActive(true);
            IsOpen = true;
            _next.Enable();
        }

        // 다음 장으로. 마지막 장이었으면 닫고 끝을 알린다. 넘길 수 없는 때(어두워지는 중, 넘긴 직후)면 무시한다.
        public void Advance()
        {
            if (!IsOpen || Time.realtimeSinceStartup < _readyAt) return;
            if (PageIndex + 1 < _pages.Count)
            {
                PageIndex++;
                _text.text = _pages[PageIndex];
                _readyAt = Time.realtimeSinceStartup + PageDelaySeconds;
                return;
            }
            IsOpen = false;
            _next.Disable();
            _canvas.SetActive(false);
            var report = _onFinished;
            _onFinished = null;
            report?.Invoke();
        }

        void Update()
        {
            if (IsOpen && _group.alpha < 1f)
                _group.alpha = Mathf.Clamp01((Time.realtimeSinceStartup - _shownAt) / FadeSeconds);
        }

        void Build()
        {
            if (_canvas != null) return;
            _canvas = ScreenCanvas("EndingCanvas", transform, 30, clickable: false);
            _group = _canvas.AddComponent<CanvasGroup>();
            Transform root = _canvas.transform;
            var center = new Vector2(0.5f, 0.5f);
            Fill("Black", root, Color.black);
            _text = Label("Page", root, center, center, new Vector2(0f, 30f), new Vector2(1400f, 760f),
                38f, TextAlignmentOptions.Center, TextColor);
            _text.lineSpacing = 20f;
            _text.enableAutoSizing = true;                      // 제작진 장처럼 긴 장은 글자를 줄여 한 화면에
            _text.fontSizeMin = 20f;
            _text.fontSizeMax = 38f;
            Label("Hint", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(800f, 44f),
                26f, TextAlignmentOptions.Center, HintColor).text = Hint;
            _canvas.SetActive(false);
        }
    }
}
