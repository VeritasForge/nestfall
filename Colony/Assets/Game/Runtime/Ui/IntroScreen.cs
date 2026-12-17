using System;
using Colony.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // 이야기 인트로(6단계): 처음 출동할 때와 시작 화면의 "인트로 다시 보기"에서 장면 네 장을 보인다.
    // 장면마다 별 하늘이 천천히 흐르고, 행성 원반의 크기·자리가 바뀌며(멀리 → 가까이 → 초록 빛 → 어둠 속 수송선 쪽), 글이 서서히 나타난다.
    // 클릭·Space → 다음 장(장마다 0.4초 뒤부터), 마지막 장에서 다음 → 끝. Esc → 전체 건너뛰기. 끝나면 한 번만 알린다.
    // 움직임은 실제 시간으로 잰다. 그림은 SpaceArt가 코드로 만든 별 하늘·행성 원반.
    public sealed class IntroScreen : MonoBehaviour
    {
        const float InputDelaySeconds = 0.4f;
        const float MoveSeconds = 1.2f;              // 장면이 바뀔 때 행성이 옮겨 가는 시간
        const float TextFadeSeconds = 0.7f;
        const float StarDrift = 0.004f;              // 별 하늘이 1초에 흐르는 정도(그림 너비 기준)
        const string Hint = "클릭하면 다음 · Esc 건너뛰기";
        static readonly Color TextColor = new Color(1f, 1f, 1f, 0.95f);
        static readonly Color HintColor = new Color(1f, 1f, 1f, 0.5f);
        static readonly Color TitleColor = new Color(1f, 0.72f, 0.3f, 1f);
        static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.55f);

        [SerializeField] Texture starfield;
        [SerializeField] Texture planet;

        GameObject _canvas;
        RawImage _stars;
        RawImage _planet;
        Image _shade;
        TMP_Text _title;
        TMP_Text _text;
        InputAction _next;
        InputAction _skip;
        Action _onDone;
        int _page;
        float _pageAt;
        Vector2 _fromPosition, _toPosition;
        float _fromSize, _toSize, _fromShade, _toShade;

        public bool IsOpen { get; private set; }
        public int PageIndex => _page;
        public int PageCount => Story.IntroPages.Count;
        public string PageText => _text != null ? _text.text : "";

        // 장면마다 행성의 자리·크기(화면 1920×1080 기준, 가운데가 0)와 어둡게 덮는 정도.
        static (Vector2 position, float size, float shade) Shot(IntroShot shot) => shot switch
        {
            IntroShot.FarPlanet => (new Vector2(380f, 170f), 300f, 0f),
            IntroShot.CloseUp => (new Vector2(0f, -760f), 1800f, 0f),
            IntroShot.Nest => (new Vector2(-260f, -60f), 980f, 0f),
            _ => (new Vector2(620f, -300f), 520f, 0.45f),
        };

        void Awake()
        {
            Build();
            _next = new InputAction("Intro Next", InputActionType.Button);
            _next.AddBinding("<Mouse>/leftButton");
            _next.AddBinding("<Keyboard>/space");
            _next.performed += _ => Press();
            _skip = new InputAction("Intro Skip", InputActionType.Button, "<Keyboard>/escape");
            _skip.performed += _ => PressSkip();
        }

        void OnDestroy()
        {
            _next?.Dispose();
            _skip?.Dispose();
        }

        public void Show(Action onDone)
        {
            Build();
            _onDone = onDone;
            IsOpen = true;
            _canvas.SetActive(true);
            _next.Enable();
            _skip.Enable();
            ShowPage(0, instant: true);
        }

        // 다음 장(마지막 장이면 끝). 입력 지연은 버튼 경로(Press)만 본다.
        public void Next()
        {
            if (!IsOpen) return;
            if (_page + 1 >= PageCount) Finish();
            else ShowPage(_page + 1, instant: false);
        }

        public void Skip()
        {
            if (IsOpen) Finish();
        }

        void Press()
        {
            if (IsOpen && Time.realtimeSinceStartup - _pageAt >= InputDelaySeconds) Next();
        }

        void PressSkip()
        {
            if (IsOpen && Time.realtimeSinceStartup - _pageAt >= InputDelaySeconds * 0.5f) Skip();
        }

        void Finish()
        {
            IsOpen = false;
            _next.Disable();
            _skip.Disable();
            _canvas.SetActive(false);
            var report = _onDone;
            _onDone = null;
            report?.Invoke();
        }

        void ShowPage(int index, bool instant)
        {
            _page = index;
            _pageAt = Time.realtimeSinceStartup;
            var page = Story.IntroPages[index];
            _text.text = page.Text;
            _title.gameObject.SetActive(index == 0);
            var (position, size, shade) = Shot(page.Shot);
            _fromPosition = instant ? position : _planet.rectTransform.anchoredPosition;
            _fromSize = instant ? size : _planet.rectTransform.sizeDelta.x;
            _fromShade = instant ? shade : _shade.color.a;
            _toPosition = position;
            _toSize = size;
            _toShade = shade;
            Apply(instant ? 1f : 0f);
        }

        void Update()
        {
            if (!IsOpen) return;
            float since = Time.realtimeSinceStartup - _pageAt;
            Apply(Mathf.Clamp01(since / MoveSeconds));
            var uv = _stars.uvRect;
            uv.x = (uv.x + StarDrift * Time.unscaledDeltaTime) % 1f;
            _stars.uvRect = uv;
            _text.alpha = Mathf.Clamp01(since / TextFadeSeconds) * TextColor.a;
        }

        void Apply(float t)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            _planet.rectTransform.anchoredPosition = Vector2.Lerp(_fromPosition, _toPosition, k);
            float size = Mathf.Lerp(_fromSize, _toSize, k);
            _planet.rectTransform.sizeDelta = new Vector2(size, size);
            var shade = _shade.color;
            shade.a = Mathf.Lerp(_fromShade, _toShade, k);
            _shade.color = shade;
        }

        void Build()
        {
            if (_canvas != null) return;
            _canvas = ScreenCanvas("IntroCanvas", transform, 30, clickable: false);
            Transform root = _canvas.transform;
            var center = new Vector2(0.5f, 0.5f);
            Fill("Backdrop", root, Color.black);
            _stars = Rect("Stars", root, center, center, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
            _stars.rectTransform.anchorMin = Vector2.zero;
            _stars.rectTransform.anchorMax = Vector2.one;
            _stars.texture = starfield;
            _stars.uvRect = new Rect(0f, 0.25f, 0.55f, 0.55f);       // 등장방형 그림의 가운데 띠만(별이 늘어나 보이지 않게)
            _stars.raycastTarget = false;
            _planet = Rect("Planet", root, center, center, Vector2.zero, new Vector2(300f, 300f)).gameObject.AddComponent<RawImage>();
            _planet.texture = planet;
            _planet.raycastTarget = false;
            if (planet == null) _planet.color = Color.clear;
            _shade = Fill("Shade", root, new Color(0f, 0f, 0f, 0f));
            var bottom = new Vector2(0.5f, 0f);
            var panel = Box("TextPanel", root, bottom, bottom, new Vector2(0f, 70f), new Vector2(1500f, 190f), PanelColor).transform;
            _title = Label("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(1500f, 70f),
                46f, TextAlignmentOptions.Center, TitleColor);
            _title.text = Story.BriefingTitle;
            _title.fontStyle = FontStyles.Bold;
            _text = Label("Text", panel, center, center, new Vector2(0f, 8f), new Vector2(1400f, 120f), 36f,
                TextAlignmentOptions.Center, TextColor);
            Label("Hint", panel, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 10f), new Vector2(600f, 36f), 24f,
                TextAlignmentOptions.Right, HintColor).text = Hint;
            _canvas.SetActive(false);
        }
    }
}
