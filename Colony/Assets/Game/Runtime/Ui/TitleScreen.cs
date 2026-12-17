using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // 시작 화면: 수송선 장면 위에 어두운 막과 제목 NESTFALL, 버튼 시작·설정·인트로 다시 보기·나가기. 앱을 켤 때(에디터에서는 ▶) 한 번만 뜬다.
    // 클릭으로 고르고, 뜬 지 0.4초 안의 클릭은 무시한다. 고르면 닫고 한 번만 알린다(설정에서 돌아오면 수송선이 다시 띄운다).
    public sealed class TitleScreen : MonoBehaviour
    {
        public enum Choice { Start, Settings, Quit, Intro }

        const float InputDelaySeconds = 0.4f;
        const string Heading = "N E S T F A L L";   // 글자 사이를 띄운 제목(글꼴의 자간 조정 때문에 간격을 공백으로 준다)
        static readonly string[] Labels = { "시작", "설정", "나가기", "인트로 다시 보기" };   // Choice 순서
        static readonly Choice[] Order = { Choice.Start, Choice.Settings, Choice.Intro, Choice.Quit };   // 화면 위에서 아래로
        static readonly Vector2 ButtonSize = new Vector2(420f, 80f);
        static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.75f);
        static readonly Color ButtonColor = new Color(0.25f, 0.27f, 0.3f, 1f);
        static readonly Color HeadingColor = new Color(1f, 0.72f, 0.3f, 1f);
        static readonly Color TextColor = new Color(1f, 1f, 1f, 0.95f);

        GameObject _canvas;
        Action<Choice> _onChoose;
        float _openedAt;

        public static bool ShownThisLaunch { get; private set; }
        public bool IsOpen { get; private set; }

        // 도메인 다시 읽기가 꺼져 있어 재생마다 되돌린다(재생할 때마다 시작 화면이 한 번 뜨게).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetOnPlay()
        {
            ShownThisLaunch = false;
        }

        public string ButtonText(Choice choice) => Labels[(int)choice];

        void Awake()
        {
            Build();
        }

        public void Show(Action<Choice> onChoose)
        {
            Build();
            _onChoose = onChoose;
            _openedAt = Time.realtimeSinceStartup;
            ShownThisLaunch = true;
            _canvas.SetActive(true);
            IsOpen = true;
        }

        // 바로 고른다(확인 스크립트·검사). 열려 있지 않으면 아무 일도 하지 않는다.
        public void Choose(Choice choice)
        {
            if (!IsOpen) return;
            IsOpen = false;
            _canvas.SetActive(false);
            var report = _onChoose;
            _onChoose = null;
            report?.Invoke(choice);
        }

        // 버튼 클릭: 뜨자마자 누른 것은 무시한다.
        public void Press(Choice choice)
        {
            if (!IsOpen || Time.realtimeSinceStartup - _openedAt < InputDelaySeconds) return;
            Choose(choice);
        }

        void Build()
        {
            if (_canvas != null) return;
            _canvas = ScreenCanvas("TitleCanvas", transform, 40, clickable: true);
            Transform root = _canvas.transform;
            var center = new Vector2(0.5f, 0.5f);
            Fill("Backdrop", root, BackdropColor).raycastTarget = true;
            var heading = Label("Heading", root, center, center, new Vector2(0f, 220f), new Vector2(1700f, 200f),
                130f, TextAlignmentOptions.Center, HeadingColor);
            heading.text = Heading;
            heading.fontStyle = FontStyles.Bold;
            for (int i = 0; i < Order.Length; i++)
            {
                var choice = Order[i];
                var background = Box(Labels[(int)choice], root, center, center, new Vector2(0f, -40f - i * (ButtonSize.y + 24f)), ButtonSize, ButtonColor);
                background.raycastTarget = true;
                var button = background.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => Press(choice));
                var text = Label("Text", background.transform, center, center, Vector2.zero, ButtonSize, 40f,
                    TextAlignmentOptions.Center, TextColor);
                text.text = Labels[(int)choice];
            }
            _canvas.SetActive(false);
        }
    }
}
