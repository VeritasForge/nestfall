using System;
using Colony.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // 장비 단말기 화면: 해금 6종을 한 줄씩(이름과 효과, 지금 단계, 다음 비용) 보이고, 시료가 충분한 줄을 누르면 해금한다.
    // 살 수 있는 줄은 밝고, 모자라면 흐리며, 다 올린 줄은 "완료". 위에 가진 시료. E·Esc로 닫는다(뜨자마자 누른 키는 무시).
    public sealed class ArmoryScreen : MonoBehaviour
    {
        const float InputDelaySeconds = 0.4f;
        const string Heading = "장비 해금";
        const string Hint = "줄을 클릭하면 해금합니다   ·   E 또는 Esc로 닫기";
        const string SamplesFormat = "시료 {0}";
        const string LevelFormat = "{0}/{1}";
        const string CostFormat = "다음 {0}";
        const string Done = "완료";
        static readonly Vector2 PanelSize = new Vector2(1200f, 820f);
        static readonly Vector2 RowSize = new Vector2(1100f, 92f);
        static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.6f);
        static readonly Color PanelColor = new Color(0.07f, 0.08f, 0.09f, 0.96f);
        static readonly Color AffordableColor = new Color(0.25f, 0.27f, 0.3f, 1f);
        static readonly Color LockedColor = new Color(0.13f, 0.14f, 0.15f, 1f);
        static readonly Color TextColor = new Color(1f, 1f, 1f, 0.95f);
        static readonly Color DimTextColor = new Color(1f, 1f, 1f, 0.5f);
        static readonly Color CostColor = new Color(1f, 0.72f, 0.3f);

        sealed class Row
        {
            public Image Background;
            public TMP_Text Title, Description, Level, Cost;
        }

        GameObject _canvas;
        TMP_Text _samples;
        Row[] _rows;
        InputAction _close;
        Progress _progress;
        Action<UnlockId> _onUnlocked;
        Action _onClosed;
        float _openedAt;

        public bool IsOpen { get; private set; }
        public int RowCount => UnlockCatalog.All.Count;
        public string SamplesText => _samples != null ? _samples.text : "";

        public string RowText(int index)
        {
            var unlock = UnlockCatalog.All[index];
            return $"{unlock.Title}  {LevelText(unlock)}  {CostText(unlock)}";
        }

        void Awake()
        {
            Build();
            _close = new InputAction("Close Armory", InputActionType.Button);
            _close.AddBinding("<Keyboard>/e");
            _close.AddBinding("<Keyboard>/escape");
            _close.performed += _ => Press();
        }

        void OnDestroy()
        {
            _close?.Dispose();
        }

        public void Show(Progress progress, Action<UnlockId> onUnlocked, Action onClosed)
        {
            Build();
            _progress = progress;
            _onUnlocked = onUnlocked;
            _onClosed = onClosed;
            _openedAt = Time.realtimeSinceStartup;
            Refresh();
            _canvas.SetActive(true);
            IsOpen = true;
            _close.Enable();
        }

        // 줄 하나를 누른다: 시료가 충분하면 해금하고 알린다. 모자라거나 다 올렸으면 아무 일도 하지 않는다.
        public void Click(int index)
        {
            if (!IsOpen || index < 0 || index >= RowCount) return;
            var id = UnlockCatalog.All[index].Id;
            if (!_progress.TryUnlock(id)) return;
            Refresh();
            _onUnlocked?.Invoke(id);
        }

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

        string LevelText(UnlockDef unlock) => string.Format(LevelFormat, Level(unlock), unlock.MaxLevel);

        string CostText(UnlockDef unlock)
        {
            int cost = _progress != null ? _progress.NextCost(unlock.Id) : unlock.Costs[0];
            return cost < 0 ? Done : string.Format(CostFormat, cost);
        }

        int Level(UnlockDef unlock) => _progress != null ? _progress.Level(unlock.Id) : 0;

        void Refresh()
        {
            _samples.text = string.Format(SamplesFormat, _progress.Samples);
            for (int i = 0; i < _rows.Length; i++)
            {
                var unlock = UnlockCatalog.All[i];
                int cost = _progress.NextCost(unlock.Id);
                bool affordable = cost >= 0 && _progress.Samples >= cost;
                var row = _rows[i];
                row.Background.color = affordable ? AffordableColor : LockedColor;
                row.Level.text = LevelText(unlock);
                row.Cost.text = CostText(unlock);
                row.Cost.color = affordable ? CostColor : DimTextColor;
                row.Title.color = cost < 0 || affordable ? TextColor : DimTextColor;
            }
        }

        void Build()
        {
            if (_canvas != null) return;
            _canvas = ScreenCanvas("ArmoryCanvas", transform, 20, clickable: true);
            Transform root = _canvas.transform;
            var center = new Vector2(0.5f, 0.5f);
            var top = new Vector2(0.5f, 1f);
            var left = new Vector2(0f, 0.5f);
            var right = new Vector2(1f, 0.5f);
            Fill("Backdrop", root, BackdropColor).raycastTarget = true;
            var panel = Box("Panel", root, center, center, Vector2.zero, PanelSize, PanelColor).transform;
            Label("Heading", panel, top, top, new Vector2(0f, -30f), new Vector2(600f, 70f),
                48f, TextAlignmentOptions.Center, TextColor).text = Heading;
            _samples = Label("Samples", panel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-50f, -40f),
                new Vector2(300f, 50f), 32f, TextAlignmentOptions.Right, CostColor);

            _rows = new Row[UnlockCatalog.All.Count];
            for (int i = 0; i < _rows.Length; i++)
            {
                var unlock = UnlockCatalog.All[i];
                var background = Box("Row" + (i + 1), panel, top, top, new Vector2(0f, -120f - i * (RowSize.y + 12f)), RowSize, LockedColor);
                background.raycastTarget = true;
                var button = background.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                int index = i;
                button.onClick.AddListener(() => Click(index));
                Transform row = background.transform;
                var title = Label("Title", row, left, left, new Vector2(30f, 16f), new Vector2(560f, 44f),
                    34f, TextAlignmentOptions.Left, TextColor);
                title.text = unlock.Title;
                var description = Label("Description", row, left, left, new Vector2(30f, -22f), new Vector2(700f, 36f),
                    24f, TextAlignmentOptions.Left, DimTextColor);
                description.text = unlock.Description;
                var level = Label("Level", row, right, right, new Vector2(-260f, 0f), new Vector2(120f, 50f),
                    32f, TextAlignmentOptions.Right, TextColor);
                var cost = Label("Cost", row, right, right, new Vector2(-30f, 0f), new Vector2(200f, 50f),
                    32f, TextAlignmentOptions.Right, CostColor);
                _rows[i] = new Row { Background = background, Title = title, Description = description, Level = level, Cost = cost };
            }
            Label("Hint", panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f),
                new Vector2(PanelSize.x - 80f, 40f), 24f, TextAlignmentOptions.Center, DimTextColor).text = Hint;
            _canvas.SetActive(false);
        }
    }
}
