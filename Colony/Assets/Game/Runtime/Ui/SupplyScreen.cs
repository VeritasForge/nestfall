using System;
using System.Collections.Generic;
using Colony.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // "보급품 도착" 화면: 강화 카드 3장 중 하나를 클릭하거나 1·2·3 키로 고른다. 열려 있는 동안 게임 시간을 멈춘다.
    // 화면 요소는 Hud처럼 프리팹 없이 코드로 만든다(기준 해상도 1920×1080).
    // 카드를 클릭하려면 장면에 EventSystem이 있어야 해서, 없으면 이 화면 아래에 만든다.
    // 다시 뽑기(재보급 요청 해금)가 남았으면 R 키나 아래 버튼으로 한 번 다시 뽑는다. 다시 뽑기는 화면을 닫지 않고 알리기만 하며,
    // 알린 쪽이 새 카드로 Show를 다시 부른다.
    public sealed class SupplyScreen : MonoBehaviour
    {
        const string Heading = "보급품 도착";
        const string Hint = "카드를 클릭하거나 1 · 2 · 3 키로 고르세요";
        const string RerollFormat = "R  다시 뽑기 ({0})";
        const int MaxCards = 3;
        const float InputDelaySeconds = 0.4f;
        const float CardSpacing = 48f;
        static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        static readonly Vector2 CardSize = new Vector2(440f, 320f);
        static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.72f);
        static readonly Color CardColor = new Color(0.22f, 0.24f, 0.28f, 0.97f);   // 마우스를 올리면 이 색, 평소엔 60%
        static readonly Color TextColor = new Color(1f, 1f, 1f, 0.95f);
        static readonly Color DimTextColor = new Color(1f, 1f, 1f, 0.72f);
        static readonly Color BandTextColor = new Color(0.06f, 0.06f, 0.08f, 1f);
        static readonly Color KeyPlateColor = new Color(1f, 1f, 1f, 0.14f);

        sealed class Card
        {
            public GameObject Root;
            public Image Band;
            public TMP_Text Group, Title, Description;
        }

        GameObject _canvas;
        readonly Card[] _cards = new Card[MaxCards];
        readonly InputAction[] _keys = new InputAction[MaxCards];
        IReadOnlyList<UpgradeDef> _options = Array.Empty<UpgradeDef>();
        Action<UpgradeDef> _onChosen;
        Action _onReroll;
        InputAction _rerollKey;
        GameObject _rerollButton;
        TMP_Text _rerollLabel;
        float _openedAt;

        public bool IsOpen { get; private set; }
        public bool RerollVisible => IsOpen && _onReroll != null;
        public int OptionCount => Mathf.Min(_options.Count, MaxCards);
        public string OptionTitle(int index) => _options[index].Title;

        void Awake()
        {
            Build();
            for (int i = 0; i < MaxCards; i++)
            {
                int index = i;
                _keys[i] = new InputAction("Card " + (i + 1), InputActionType.Button, "<Keyboard>/" + (i + 1));
                _keys[i].performed += _ => Press(index);
            }
            _rerollKey = new InputAction("Reroll", InputActionType.Button, "<Keyboard>/r");
            _rerollKey.performed += _ => Reroll();
        }

        void OnDestroy()
        {
            foreach (var key in _keys) key?.Dispose();
            _rerollKey?.Dispose();
            if (IsOpen) Time.timeScale = 1f;
        }

        public event Action Opened;   // 닫혀 있다가 열릴 때
        public event Action Chose;    // 카드를 골랐을 때

        public void Show(IReadOnlyList<UpgradeDef> options, Action<UpgradeDef> onChosen) => Show(options, onChosen, null, 0);

        // onReroll은 다시 뽑기가 남았을 때(rerollsLeft > 0)만 보인다. 열린 채 다시 부르면 카드를 바꾸고 입력 지연을 새로 건다.
        public void Show(IReadOnlyList<UpgradeDef> options, Action<UpgradeDef> onChosen, Action onReroll, int rerollsLeft)
        {
            Build();
            _options = options;
            _onChosen = onChosen;
            int count = OptionCount;
            float total = count * CardSize.x + (count - 1) * CardSpacing;
            for (int i = 0; i < MaxCards; i++)
            {
                var card = _cards[i];
                card.Root.SetActive(i < count);
                if (i >= count) continue;
                var upgrade = options[i];
                ((RectTransform)card.Root.transform).anchoredPosition =
                    new Vector2(-total * 0.5f + CardSize.x * 0.5f + i * (CardSize.x + CardSpacing), -10f);
                card.Band.color = GroupColor(upgrade.Group);
                card.Group.text = GroupName(upgrade.Group);
                card.Title.text = upgrade.Title;
                card.Description.text = upgrade.Description;
            }
            _canvas.SetActive(true);
            bool wasOpen = IsOpen;
            IsOpen = true;
            _openedAt = Time.realtimeSinceStartup;
            Time.timeScale = 0f;
            foreach (var key in _keys) key.Enable();
            _onReroll = rerollsLeft > 0 ? onReroll : null;
            _rerollLabel.text = string.Format(RerollFormat, rerollsLeft);
            _rerollButton.SetActive(RerollVisible);
            _rerollKey.Enable();
            if (wasOpen) return;   // 다시 뽑기로 카드만 바뀜
            Opened?.Invoke();
            SoundBoard.Play2D(SoundCue.SupplyOpen);
        }

        // R 키·버튼: 입력 지연이 지났고 다시 뽑기가 남았으면 한 번 알린다. 다시 보일 때까지 숨는다.
        public void Reroll()
        {
            if (!RerollVisible || Time.realtimeSinceStartup - _openedAt < InputDelaySeconds) return;
            var report = _onReroll;
            _onReroll = null;
            _rerollButton.SetActive(false);
            SoundBoard.Play2D(SoundCue.UiClick);
            report.Invoke();
        }

        // 키나 클릭으로 고른다. 화면이 뜨고 InputDelaySeconds 동안은 무시한다:
        // 쏘던 클릭이나 무기를 바꾸려던 숫자 키가 카드를 고르지 않게. 시간이 멈춰 있으므로 실제 시간으로 잰다.
        void Press(int index)
        {
            if (Time.realtimeSinceStartup - _openedAt < InputDelaySeconds) return;
            Choose(index);
        }

        // 카드 하나를 고른다. 닫혀 있거나 없는 카드면 무시하고, 고르면 한 번만 알린다.
        public void Choose(int index)
        {
            if (!IsOpen || index < 0 || index >= OptionCount) return;
            var report = _onChosen;
            Close();
            Chose?.Invoke();
            SoundBoard.Play2D(SoundCue.CardPick);
            report?.Invoke(_options[index]);
        }

        // 고르지 않고 닫는다(전사). 알림은 보내지 않는다.
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _onChosen = null;
            foreach (var key in _keys) key.Disable();
            _rerollKey.Disable();
            _onReroll = null;
            _canvas.SetActive(false);
            Time.timeScale = 1f;
        }

        static Color GroupColor(UpgradeGroup group)
        {
            switch (group)
            {
                case UpgradeGroup.Firepower: return new Color(1f, 0.52f, 0.3f);
                case UpgradeGroup.Movement: return new Color(0.38f, 0.78f, 1f);
                default: return new Color(0.48f, 0.88f, 0.52f);
            }
        }

        static string GroupName(UpgradeGroup group)
        {
            switch (group)
            {
                case UpgradeGroup.Firepower: return "화력";
                case UpgradeGroup.Movement: return "움직임";
                default: return "생존";
            }
        }

        void Build()
        {
            if (_canvas != null) return;
            EnsureEventSystem();

            _canvas = new GameObject("SupplyCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas.transform.SetParent(transform, false);
            var canvas = _canvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;                           // 전투 화면 표시 위
            var scaler = _canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = _canvas.transform;
            var center = new Vector2(0.5f, 0.5f);

            var backdrop = Box("Backdrop", root, center, center, Vector2.zero, Vector2.zero, BackdropColor);
            backdrop.rectTransform.anchorMin = Vector2.zero;
            backdrop.rectTransform.anchorMax = Vector2.one;
            backdrop.raycastTarget = true;                      // 뒤의 게임 화면으로 클릭이 새지 않게
            Label("Heading", root, center, center, new Vector2(0f, 270f), new Vector2(1200f, 90f),
                64f, TextAlignmentOptions.Center, TextColor).text = Heading;
            for (int i = 0; i < MaxCards; i++) _cards[i] = MakeCard(root, i);
            Label("Hint", root, center, center, new Vector2(0f, -250f), new Vector2(1200f, 50f),
                28f, TextAlignmentOptions.Center, DimTextColor).text = Hint;
            var reroll = Box("Reroll", root, center, center, new Vector2(0f, -330f), new Vector2(360f, 60f), CardColor);
            reroll.raycastTarget = true;
            var rerollButton = reroll.gameObject.AddComponent<Button>();
            rerollButton.targetGraphic = reroll;
            rerollButton.navigation = new Navigation { mode = Navigation.Mode.None };
            rerollButton.onClick.AddListener(Reroll);
            _rerollButton = reroll.gameObject;
            _rerollLabel = Label("Label", reroll.transform, center, center, Vector2.zero, new Vector2(340f, 52f),
                28f, TextAlignmentOptions.Center, TextColor);
            _rerollButton.SetActive(false);
            _canvas.SetActive(false);
        }

        Card MakeCard(Transform parent, int index)
        {
            var center = new Vector2(0.5f, 0.5f);
            var top = new Vector2(0.5f, 1f);
            var bottom = new Vector2(0.5f, 0f);
            var background = Box("Card" + (index + 1), parent, center, center, Vector2.zero, CardSize, CardColor);
            background.raycastTarget = true;
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };   // 방향키로 카드가 골라지지 않게
            var tint = button.colors;
            tint.normalColor = new Color(0.6f, 0.6f, 0.6f, 1f);
            tint.highlightedColor = Color.white;
            tint.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            tint.selectedColor = tint.normalColor;
            tint.fadeDuration = 0f;                             // 시간이 멈춰 있어도 바로 바뀌게
            button.colors = tint;
            button.onClick.AddListener(() => Press(index));
            Transform card = background.transform;

            var band = Box("Band", card, top, top, Vector2.zero, new Vector2(CardSize.x, 52f), Color.white);
            var group = Label("Group", band.transform, center, center, Vector2.zero, new Vector2(CardSize.x - 32f, 44f),
                26f, TextAlignmentOptions.Center, BandTextColor);
            var title = Label("Title", card, top, top, new Vector2(0f, -78f), new Vector2(CardSize.x - 40f, 60f),
                42f, TextAlignmentOptions.Center, TextColor);
            var description = Label("Description", card, top, top, new Vector2(0f, -150f), new Vector2(CardSize.x - 60f, 100f),
                28f, TextAlignmentOptions.Top, DimTextColor);
            var keyPlate = Box("KeyPlate", card, bottom, bottom, new Vector2(0f, 22f), new Vector2(60f, 52f), KeyPlateColor);
            Label("Key", keyPlate.transform, center, center, Vector2.zero, new Vector2(60f, 52f),
                34f, TextAlignmentOptions.Center, TextColor).text = (index + 1).ToString();
            return new Card { Root = background.gameObject, Band = band, Group = group, Title = title, Description = description };
        }

        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var system = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            system.transform.SetParent(transform, false);
        }
    }
}
