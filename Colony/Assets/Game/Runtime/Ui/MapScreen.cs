using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // 전체 지도(6단계): 판에서 M을 누르는 동안만 화면 위에 뜬다(메뉴가 열리거나 쓰러지면 닫힌다). 시간은 멈추지 않는다.
    // 위: 구역 칸 줄("1✓ 2✓ 3● 4 … 9 둥지 중심" — 지나온 구역은 흐리게 ✓, 지금은 밝게 ●, 남은 구역은 숫자만).
    // 아래: 지금 구역 전체를 북쪽이 위로, 화면에 맞춘 축척으로 — 벽·기둥·상자(ZoneMap, 둥근 것은 원), 출구 문(닫힘 주황, 열림 초록),
    // 나(화살표, 보는 쪽), 적(빨강), 무기 상자(노랑), 기록(하늘색), 바닥의 탄약(연두).
    // 글꼴(Noto Sans KR)에 굵은 체크(✔)가 없어 ✓를 쓴다.
    public sealed class MapScreen : MonoBehaviour
    {
        const string NestLabel = "둥지 중심";
        const string Past = "✓", Current = "●";
        const float AreaPadding = 0.9f;                              // 구역이 지도 칸의 90%를 채운다
        static readonly Vector2 AreaSize = new Vector2(1500f, 680f);
        static readonly Color ShadeColor = new Color(0f, 0f, 0f, 0.72f);
        static readonly Color AreaColor = new Color(0.08f, 0.1f, 0.12f, 0.85f);
        static readonly Color WallColor = new Color(0.78f, 0.84f, 0.9f, 0.85f);
        static readonly Color ExitClosedColor = new Color(1f, 0.55f, 0.15f, 1f);
        static readonly Color ExitOpenColor = new Color(0.3f, 1f, 0.45f, 1f);
        static readonly Color MeColor = Color.white;
        static readonly Color EnemyColor = new Color(1f, 0.25f, 0.2f);
        static readonly Color MarkerColor = new Color(1f, 0.88f, 0.25f);
        static readonly Color RecordColor = new Color(0.45f, 0.85f, 1f);
        static readonly Color AmmoColor = new Color(0.55f, 1f, 0.55f);
        static readonly Vector2 ExitSize = new Vector2(3.2f, 1.2f);   // 미터
        const float MeSize = 30f, EnemySize = 16f, MarkerSize = 20f, AmmoSize = 12f;

        [SerializeField] Player player;
        [SerializeField] RunDirector run;

        GameObject _canvas;
        TMP_Text _strip;
        RectTransform _content;
        Image _exit;
        Image _me;
        Sprite _dot;
        Sprite _round;
        readonly List<Image> _walls = new List<Image>();
        readonly List<Image> _enemies = new List<Image>();
        readonly List<Image> _markers = new List<Image>();
        readonly List<Image> _records = new List<Image>();
        readonly List<Image> _ammo = new List<Image>();
        ZoneLayout _drawn;
        int _drawnDepth;
        int _drawnVersion;
        int _wallCount;
        int _roundCount;
        Vector2 _origin;
        float _scale = 1f;

        public bool Showing { get; private set; }
        public string StripText { get; private set; } = "";
        public int WallCount => _wallCount;
        public int RoundCount => _roundCount;
        public int AmmoCount { get; private set; }

        // 구역 칸 줄(글자만). depth는 1부터, zoneCount보다 크면 둥지 중심에 있다.
        public static string Strip(int depth, int zoneCount)
        {
            var text = new StringBuilder();
            for (int i = 1; i <= zoneCount; i++)
                text.Append(i).Append(i < depth ? Past : i == depth ? Current : "").Append(' ');
            return text.Append(NestLabel).Append(depth > zoneCount ? Current : "").ToString();
        }

        // 화면에 보이는 칸 줄: 지나온 칸은 흐리게, 지금 칸은 주황으로 밝게, 남은 칸은 보통.
        static string StripRich(int depth, int zoneCount)
        {
            var text = new StringBuilder();
            for (int i = 1; i <= zoneCount; i++)
            {
                if (i < depth) text.Append("<color=#FFFFFF66>").Append(i).Append(Past).Append("</color>");
                else if (i == depth) text.Append("<color=#FFB84D><b>").Append(i).Append(Current).Append("</b></color>");
                else text.Append("<color=#FFFFFFCC>").Append(i).Append("</color>");
                text.Append("   ");
            }
            if (depth > zoneCount) text.Append("<color=#FFB84D><b>").Append(NestLabel).Append(Current).Append("</b></color>");
            else text.Append("<color=#FFFFFFCC>").Append(NestLabel).Append("</color>");
            return text.ToString();
        }

        void Awake() => Build();

        void Update()
        {
            bool show = player != null && run != null && run.CurrentZone != null && player.MapHeld;
            if (show != Showing)
            {
                Showing = show;
                _canvas.SetActive(show);
            }
            if (!show) return;
            if (run.CurrentZone != _drawn || run.Depth != _drawnDepth || _drawn.ShapeVersion != _drawnVersion) Redraw();
            UpdateMoving();
        }

        void Redraw()
        {
            var zone = run.CurrentZone;
            _drawn = zone;
            _drawnDepth = run.Depth;
            _drawnVersion = zone.ShapeVersion;
            int zoneCount = run.Plan.ZoneOrder.Count;
            StripText = Strip(run.Depth, zoneCount);
            _strip.text = StripRich(run.Depth, zoneCount);

            var rects = ZoneMap.Footprints(zone);
            _wallCount = rects.Count;
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var rect in rects)
            {
                // 돌린 사각형의 네 모서리를 넣어 구역 전체의 범위를 잰다.
                var half = rect.Size * 0.5f;
                for (int c = 0; c < 4; c++)
                {
                    var corner = new Vector3((c & 1) == 0 ? -half.x : half.x, 0f, (c & 2) == 0 ? -half.y : half.y);
                    var world = Quaternion.Euler(0f, rect.Yaw, 0f) * corner;
                    var point = rect.Center + new Vector2(world.x, world.z);
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            }
            if (_wallCount == 0)
            {
                var spot = zone.transform.position;
                min = new Vector2(spot.x - 10f, spot.z - 10f);
                max = new Vector2(spot.x + 10f, spot.z + 10f);
            }
            var extent = Vector2.Max(max - min, Vector2.one);
            _origin = (min + max) * 0.5f;
            _scale = Mathf.Min(AreaSize.x / extent.x, AreaSize.y / extent.y) * AreaPadding;

            var center = new Vector2(0.5f, 0.5f);
            _roundCount = 0;
            for (int i = 0; i < rects.Count; i++)
            {
                if (i == _walls.Count) _walls.Add(Box("Wall" + (i + 1), _content, center, center, Vector2.zero, Vector2.one, WallColor));
                Place(_walls[i].rectTransform, rects[i].Center, rects[i].Size * _scale, rects[i].Yaw);
                _walls[i].sprite = rects[i].Round ? _round : null;
                if (rects[i].Round) _roundCount++;
                _walls[i].gameObject.SetActive(true);
            }
            for (int i = rects.Count; i < _walls.Count; i++) _walls[i].gameObject.SetActive(false);

            var exit = zone.ExitDoor;
            _exit.gameObject.SetActive(exit != null);
            if (exit != null)
            {
                var spot = exit.transform.position;
                Place(_exit.rectTransform, new Vector2(spot.x, spot.z), ExitSize * _scale, exit.transform.eulerAngles.y);
                _exit.transform.SetAsLastSibling();
            }
            _me.transform.SetAsLastSibling();
        }

        void Place(RectTransform rect, Vector2 world, Vector2 size, float yaw)
        {
            rect.anchoredPosition = (world - _origin) * _scale;
            rect.sizeDelta = Vector2.Max(size, new Vector2(2f, 2f));
            rect.localEulerAngles = new Vector3(0f, 0f, -yaw);      // 월드 y 회전은 위에서 보면 시계 방향
        }

        Vector2 ToMap(Vector3 world) => (new Vector2(world.x, world.z) - _origin) * _scale;

        // 매 프레임 움직이는 것: 나, 적, 출구 문 색, 무기 상자·기록·탄약.
        void UpdateMoving()
        {
            var me = player.transform;
            _me.rectTransform.anchoredPosition = ToMap(me.position);
            _me.rectTransform.localEulerAngles = new Vector3(0f, 0f, -me.eulerAngles.y);
            var exit = _drawn.ExitDoor;
            if (exit != null) _exit.color = exit.IsOpen ? ExitOpenColor : ExitClosedColor;

            // 목록은 인터페이스(IReadOnlyList)라 foreach가 매 프레임 쓰레기를 만든다 — 번호로 돈다.
            int used = 0;
            var encounter = _drawn.Encounter;
            if (encounter != null)
            {
                var pickups = encounter.Pickups;
                for (int i = 0; i < pickups.Count; i++) Dot(_ammo, used++, pickups[i].transform.position, AmmoSize, AmmoColor);
            }
            Hide(_ammo, used);
            AmmoCount = used;
            used = 0;
            if (encounter != null)
            {
                var enemies = encounter.Enemies;
                for (int i = 0; i < enemies.Count; i++)
                    if (enemies[i] != null) Dot(_enemies, used++, enemies[i].transform.position, EnemySize, EnemyColor);
            }
            Hide(_enemies, used);
            used = 0;
            var markers = run.Markers;
            for (int i = 0; i < markers.Count; i++)
                if (markers[i] != null) Dot(_markers, used++, markers[i].position, MarkerSize, MarkerColor);
            Hide(_markers, used);
            used = 0;
            var records = run.RecordMarkers;
            for (int i = 0; i < records.Count; i++)
                if (records[i] != null) Dot(_records, used++, records[i].position, MarkerSize, RecordColor);
            Hide(_records, used);
        }

        void Dot(List<Image> dots, int index, Vector3 world, float size, Color color)
        {
            if (index == dots.Count)
            {
                var center = new Vector2(0.5f, 0.5f);
                var dot = Box("Dot", _content, center, center, Vector2.zero, new Vector2(size, size), color);
                dot.sprite = _dot;
                dots.Add(dot);
            }
            dots[index].rectTransform.anchoredPosition = ToMap(world);
            if (!dots[index].gameObject.activeSelf) dots[index].gameObject.SetActive(true);
        }

        static void Hide(List<Image> dots, int used)
        {
            for (int i = used; i < dots.Count; i++)
                if (dots[i].gameObject.activeSelf) dots[i].gameObject.SetActive(false);
        }

        void Build()
        {
            if (_canvas != null) return;
            _canvas = ScreenCanvas("MapCanvas", transform, 15, clickable: false);
            Transform root = _canvas.transform;
            var center = new Vector2(0.5f, 0.5f);
            var top = new Vector2(0.5f, 1f);
            Fill("Shade", root, ShadeColor);
            _strip = Label("Strip", root, top, top, new Vector2(0f, -170f), new Vector2(1700f, 64f), 40f,
                TextAlignmentOptions.Center, Color.white);
            _strip.richText = true;
            var area = Box("Area", root, center, center, new Vector2(0f, -110f), AreaSize + new Vector2(60f, 60f), AreaColor);
            area.gameObject.AddComponent<RectMask2D>();
            _content = Rect("Content", area.transform, center, center, Vector2.zero, Vector2.zero);
            _exit = Box("Exit", _content, center, center, Vector2.zero, Vector2.one, ExitClosedColor);
            _me = Box("Me", _content, center, center, Vector2.zero, new Vector2(MeSize * 0.8f, MeSize), MeColor);
            _me.sprite = Hud.TriangleSprite(32);
            _dot = Hud.DiscSprite(32);
            _round = Hud.DiscSprite(64);
            _canvas.SetActive(false);
        }
    }
}
