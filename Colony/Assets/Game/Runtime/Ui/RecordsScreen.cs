using System;
using System.Collections.Generic;
using Colony.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // 기록 단말기 화면: 왼쪽에 기록 12칸("01 제목", 못 찾은 것은 "01 ???"), 오른쪽에 고른 기록의 제목·글쓴이·본문.
    // 찾은 것 중 첫 기록을 펼친 채 연다. 못 찾은 칸을 고르거나 하나도 못 찾았으면 글 대신 찾는 법을 보인다. E·Esc로 닫는다(뜨자마자 누른 키는 무시).
    public sealed class RecordsScreen : MonoBehaviour
    {
        const float InputDelaySeconds = 0.4f;
        const string Heading = "기록";
        const string Unknown = "???";
        const string EmptyHint = "아직 찾지 못한 기록입니다.\n구역 바닥의 하늘색 빛기둥을 찾아보세요.";
        const string Hint = "기록을 클릭하면 펼칩니다   ·   E 또는 Esc로 닫기";
        static readonly Vector2 PanelSize = new Vector2(1600f, 880f);
        static readonly Vector2 RowSize = new Vector2(440f, 54f);
        static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.6f);
        static readonly Color PanelColor = new Color(0.07f, 0.08f, 0.09f, 0.96f);
        static readonly Color RowColor = new Color(0.16f, 0.18f, 0.2f, 1f);
        static readonly Color SelectedColor = new Color(0.25f, 0.45f, 0.55f, 1f);
        static readonly Color TextColor = new Color(1f, 1f, 1f, 0.95f);
        static readonly Color DimTextColor = new Color(1f, 1f, 1f, 0.45f);
        static readonly Color AccentColor = new Color(0.4f, 0.85f, 1f);

        GameObject _canvas;
        Image[] _rows;
        TMP_Text[] _rowLabels;
        TMP_Text _title, _author, _body;
        InputAction _close;
        readonly HashSet<int> _found = new HashSet<int>();
        Action _onClosed;
        float _openedAt;

        public bool IsOpen { get; private set; }
        public string BodyText => _body != null ? _body.text : "";
        public string TitleText => _title != null ? _title.text : "";

        public string RowText(int index)
        {
            var record = Story.Records[index];
            return $"{record.Id:00} {(_found.Contains(record.Id) ? record.Title : Unknown)}";
        }

        void Awake()
        {
            Build();
            _close = new InputAction("Close Records", InputActionType.Button);
            _close.AddBinding("<Keyboard>/e");
            _close.AddBinding("<Keyboard>/escape");
            _close.performed += _ => Press();
        }

        void OnDestroy()
        {
            _close?.Dispose();
        }

        public void Show(IReadOnlyCollection<int> found, Action onClosed)
        {
            Build();
            _found.Clear();
            foreach (int id in found) _found.Add(id);
            _onClosed = onClosed;
            _openedAt = Time.realtimeSinceStartup;
            for (int i = 0; i < _rowLabels.Length; i++)
            {
                _rowLabels[i].text = RowText(i);
                _rowLabels[i].color = _found.Contains(Story.Records[i].Id) ? TextColor : DimTextColor;
            }
            int first = -1;
            for (int i = 0; i < Story.Records.Count && first < 0; i++)
                if (_found.Contains(Story.Records[i].Id)) first = i;
            Select(first);
            _canvas.SetActive(true);
            IsOpen = true;
            _close.Enable();
        }

        // 칸 하나를 펼친다. 못 찾은 칸이거나 범위 밖이면 글을 비우고 안내를 보인다.
        public void Select(int index)
        {
            bool known = index >= 0 && index < Story.Records.Count && _found.Contains(Story.Records[index].Id);
            for (int i = 0; i < _rows.Length; i++) _rows[i].color = i == index ? SelectedColor : RowColor;
            if (!known)
            {
                _title.text = EmptyHint;                    // 못 찾은 칸을 골랐거나 아직 하나도 못 찾았을 때 찾는 법
                _author.text = "";
                _body.text = "";
                return;
            }
            var record = Story.Records[index];
            _title.text = record.Title;
            _author.text = record.Author;
            _body.text = record.Body;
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

        void Build()
        {
            if (_canvas != null) return;
            _canvas = ScreenCanvas("RecordsCanvas", transform, 20, clickable: true);
            Transform root = _canvas.transform;
            var center = new Vector2(0.5f, 0.5f);
            var topLeft = new Vector2(0f, 1f);
            Fill("Backdrop", root, BackdropColor).raycastTarget = true;
            var panel = Box("Panel", root, center, center, Vector2.zero, PanelSize, PanelColor).transform;
            Label("Heading", panel, topLeft, topLeft, new Vector2(60f, -30f), new Vector2(400f, 64f),
                44f, TextAlignmentOptions.Left, TextColor).text = Heading;

            int count = Story.Records.Count;
            _rows = new Image[count];
            _rowLabels = new TMP_Text[count];
            for (int i = 0; i < count; i++)
            {
                var row = Box("Row" + (i + 1), panel, topLeft, topLeft, new Vector2(50f, -110f - i * (RowSize.y + 4f)), RowSize, RowColor);
                row.raycastTarget = true;
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = row;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                int index = i;
                button.onClick.AddListener(() => Select(index));
                _rows[i] = row;
                _rowLabels[i] = Label("Label", row.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f),
                    new Vector2(RowSize.x - 30f, RowSize.y), 28f, TextAlignmentOptions.Left, TextColor);
            }

            float textLeft = 50f + RowSize.x + 60f;
            float textWidth = PanelSize.x - textLeft - 60f;
            _title = Label("Title", panel, topLeft, topLeft, new Vector2(textLeft, -110f), new Vector2(textWidth, 60f),
                40f, TextAlignmentOptions.Left, TextColor);
            _author = Label("Author", panel, topLeft, topLeft, new Vector2(textLeft, -172f), new Vector2(textWidth, 40f),
                26f, TextAlignmentOptions.Left, AccentColor);
            _body = Label("Body", panel, topLeft, topLeft, new Vector2(textLeft, -236f), new Vector2(textWidth, 520f),
                30f, TextAlignmentOptions.TopLeft, TextColor);
            _body.lineSpacing = 18f;
            Label("Hint", panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f),
                new Vector2(PanelSize.x - 80f, 40f), 24f, TextAlignmentOptions.Center, DimTextColor).text = Hint;
            _canvas.SetActive(false);
        }
    }
}
