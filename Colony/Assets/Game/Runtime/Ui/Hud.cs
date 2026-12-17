using System.Collections.Generic;
using Colony.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // 전투 중 화면 표시: 구역 진행(구역 3 / 9와 칸), 웨이브, 레이더, 조준점, 대시, 체력, 가진 무기 칸과 지금 무기의 탄약, 전사 안내,
    // 잠깐 보이는 안내(감도, 무기 획득), 판을 끝냈을 때의 결과,
    // 그리고 손맛 효과인 명중 표시(조준점 둘레의 X)와 피격 시 붉어지는 화면 가장자리.
    // 화면 요소는 프리팹 없이 코드로 만든다. 기준 해상도는 1920×1080이다.
    // 글꼴은 프로젝트의 TextMesh Pro 기본 글꼴(한글 글꼴로 설정됨)을 쓴다.
    public sealed class Hud : MonoBehaviour
    {
        const string SlotSeparator = "   ";
        const string HealthLabel = "체력";
        const string ReloadingLabel = "재장전 중";
        const string NoAmmoLabel = "—";               // 칼을 들었을 때 탄창 자리
        const int NoAmmoShown = -2;
        const int KnifeKeyNumber = 4;
        const string GrenadeFormat = "수류탄 {0}";   // 탄약 판 왼쪽. 0개면 흐리게
        const string ReloadHint = "R 재장전";   // 탄창이 1/4 이하로 남고 여분 탄이 있을 때 탄약 판 아래에 띄운다
        const string WaveFormat = "웨이브 {0} / {1}";
        const string ZoneFormat = "구역 {0} / {1}";
        const string DeathMessage = "전사 — 다음 대원 투입 준비 중";
        const string SensitivityFormat = "마우스 감도 {0:0.00}";
        const string SamplesFormat = "샘플 {0}";
        const float NoticeSeconds = 1.5f;

        const float SpentPipAlpha = 0.25f;
        static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        static readonly Color TextColor = new Color(1f, 1f, 1f, 0.95f);
        static readonly Color DimTextColor = new Color(1f, 1f, 1f, 0.7f);
        static readonly Color HealthColor = new Color(1f, 0.42f, 0.29f);
        static readonly Color BossColor = new Color(0.62f, 0.35f, 0.85f);   // 보스 막대는 보라
        static readonly Color PlateColor = new Color(0f, 0f, 0f, 0.45f);
        static readonly Color BarBackColor = new Color(0f, 0f, 0f, 0.55f);
        static readonly Color KillMarkerColor = new Color(1f, 0.3f, 0.25f);
        static readonly Color VignetteColor = new Color(0.85f, 0.05f, 0.02f);
        static readonly Color CurrentZoneColor = new Color(1f, 0.78f, 0.3f);
        static readonly Color AheadZoneColor = new Color(1f, 1f, 1f, SpentPipAlpha);
        const float KillMarkerScale = 1.4f;

        // 레이더: 왼쪽 위의 둥근 판. 반경 20m 안의 적을 붉은 점으로 보이고, 밖의 적은 가장자리에 흐리게 붙인다.
        const float RadarRange = 20f;
        const float RadarSize = 240f;
        const float RadarMargin = 40f;
        const float RadarDotSize = 14f;
        static readonly Color ReloadHintColor = new Color(1f, 0.72f, 0.3f);
        static readonly Color RadarDotColor = new Color(1f, 0.25f, 0.2f);
        static readonly Color RadarFarDotColor = new Color(1f, 0.25f, 0.2f, 0.45f);
        static readonly Color RadarLineColor = new Color(1f, 1f, 1f, 0.35f);
        const float RadarMarkerSize = 18f;                 // 무기 상자 같은 표시는 적 점보다 크고 노랗다
        static readonly Color RadarMarkerColor = new Color(1f, 0.88f, 0.25f);
        static readonly Color RadarFarMarkerColor = new Color(1f, 0.88f, 0.25f, 0.5f);
        const float MapScale = RadarSize * 0.5f / RadarRange;     // 미니맵 1m가 몇 픽셀인지(레이더와 같은 축척)
        const float MapMinPixels = 2f;
        static readonly Vector2 MapExitSize = new Vector2(3.2f, 1.2f);
        static readonly Color MapWallColor = new Color(0.78f, 0.84f, 0.9f, 0.5f);
        static readonly Color MapExitClosedColor = new Color(1f, 0.55f, 0.15f, 0.95f);
        static readonly Color MapExitOpenColor = new Color(0.3f, 1f, 0.45f, 0.95f);
        static readonly Color RecordMarkerColor = new Color(0.4f, 0.85f, 1f);          // 기록 조각은 하늘색
        static readonly Color RecordFarMarkerColor = new Color(0.4f, 0.85f, 1f, 0.5f);

        Player _player;
        ZoneEncounter _encounter;
        GameLoop _loop;
        FeelTuning _feel;

        GameObject _zonePlate;
        TMP_Text _zone;
        RectTransform _zonePipRow;
        Image[] _zonePips = new Image[0];
        GameObject _wavePlate;
        TMP_Text _wave;
        TMP_Text _samples;
        GameObject _samplesPlate;
        GameObject _bossPlate;
        TMP_Text _bossName;
        RectTransform _bossFill;
        Health _bossHealth;
        TMP_Text _healthValue;
        TMP_Text _weaponName;
        TMP_Text _weaponSlots;
        RectTransform _weaponSlotsPlate;
        string _slotsPlain = "";
        TMP_Text _magazine;
        TMP_Text _reserve;
        TMP_Text _reloadHint;
        TMP_Text _grenades;
        int _shownGrenades = -1;
        TMP_Text _death;
        GameObject _deathPanel;
        GameObject _aim;
        RectTransform _healthFill;
        RectTransform _dashRow;
        Image[] _dashPips = new Image[0];
        RectTransform _marker;
        Image[] _markerBars;
        Image _vignette;
        RectTransform _radar;
        RectTransform _map;
        Image _mapExit;
        ZoneLayout _mapZone;
        int _mapVersion;
        readonly List<Image> _mapWalls = new List<Image>();
        readonly List<MapRect> _mapRects = new List<MapRect>();
        readonly List<Image> _radarDots = new List<Image>();
        readonly List<Vector2> _radarPoints = new List<Vector2>();
        readonly List<Image> _markerDots = new List<Image>();
        readonly List<Vector2> _markerPoints = new List<Vector2>();
        IReadOnlyList<Transform> _markers = new Transform[0];
        readonly List<Image> _recordDots = new List<Image>();
        readonly List<Vector2> _recordPoints = new List<Vector2>();
        IReadOnlyList<Transform> _recordMarkers = new Transform[0];
        Sprite _dotSprite;
        Sprite _roundSprite;                                // 둥근 기둥을 그리는 원
        GameObject _noticePlate;
        TMP_Text _notice;
        float _markerLeft;
        float _damageLeft;
        float _noticeLeft;

        // 값이 바뀔 때만 글자를 다시 만든다.
        int _shownHealth = -1;
        int _shownMaxHealth = -1;
        int _shownMagazine = -1;
        int _shownReserve = -1;
        int _shownWave = -1;
        bool _shownReloading;

        public string WaveText => _wave.text;
        public string HealthText => _healthValue.text;
        public float HealthFill => _healthFill.anchorMax.x;
        public string WeaponNameText => _weaponName.text;
        public string WeaponSlotsText => _slotsPlain;   // 예: "1 소총   2 산탄총" (화면에서는 지금 무기만 밝게)
        public string MagazineText => _magazine.text;
        public string ReserveText => _reserve.text;
        public string GrenadeText => _grenades != null ? _grenades.text : "";
        public bool GrenadeDimmed => _grenades != null && _grenades.color == DimTextColor;
        public bool ReloadHintVisible => _reloadHint != null && _reloadHint.gameObject.activeSelf;
        public string ReloadHintText => _reloadHint != null ? _reloadHint.text : "";
        public int DashPipCount => _dashPips.Length;
        public int DashPipsLit { get; private set; }
        public bool DeathMessageVisible => _deathPanel.activeSelf;
        public bool AimVisible => _aim.activeSelf;
        public string DeathMessageText => _death.text;
        public bool HitMarkerVisible => _markerLeft > 0f;
        public bool HitMarkerIsKill { get; private set; }
        public float DamageVignetteAlpha => _vignette.color.a;
        public bool NoticeVisible => _noticePlate.activeSelf;
        public string NoticeText => _notice.text;
        public bool SamplesVisible => _samplesPlate.activeSelf;
        public string SamplesText => _samples.text;
        public int RadarMarkerCount => _markerPoints.Count;
        public int RecordMarkerCount => _recordPoints.Count;
        public bool BossVisible => _bossPlate.activeSelf;
        public string BossName => _bossName.text;
        public float BossFill => _bossFill.anchorMax.x;
        public Vector2 RecordMarker(int index) => _recordPoints[index];   // 레이더 반경을 1로 잰 위치
        public Vector2 RadarMarker(int index) => _markerPoints[index];   // 레이더 반경을 1로 잰 위치
        public int MinimapWallCount => _mapRects.Count;
        public int MinimapRoundCount { get; private set; }
        public bool MinimapExitVisible => _mapExit != null && _mapExit.gameObject.activeSelf;
        public float MinimapRotation { get; private set; }   // 지도가 돈 각도(= 내가 보는 쪽, 도)

        // 미니맵(6단계): 이 구역의 벽·기둥·상자(둥근 것은 원)와 출구 문을 레이더 원 안에 그린다. null이면 지운다.
        public void SetMapZone(ZoneLayout zone)
        {
            Build();
            _mapZone = zone;
            _mapVersion = zone != null ? zone.ShapeVersion : 0;
            _mapRects.Clear();
            if (zone != null) _mapRects.AddRange(ZoneMap.Footprints(zone));
            var center = new Vector2(0.5f, 0.5f);
            MinimapRoundCount = 0;
            for (int i = 0; i < _mapRects.Count; i++)
            {
                if (i == _mapWalls.Count)
                    _mapWalls.Add(Box("Wall" + (i + 1), _map, center, center, Vector2.zero, Vector2.one, MapWallColor));
                PlaceOnMap(_mapWalls[i].rectTransform, _mapRects[i]);
                _mapWalls[i].sprite = _mapRects[i].Round ? _roundSprite : null;
                if (_mapRects[i].Round) MinimapRoundCount++;
                if (!_mapWalls[i].gameObject.activeSelf) _mapWalls[i].gameObject.SetActive(true);
            }
            HideUnused(_mapWalls, _mapRects.Count);
            var exit = zone != null ? zone.ExitDoor : null;
            _mapExit.gameObject.SetActive(exit != null);
            if (exit != null)
            {
                var spot = exit.transform.position;
                PlaceOnMap(_mapExit.rectTransform, new MapRect
                {
                    Center = new Vector2(spot.x, spot.z),
                    Size = MapExitSize,
                    Yaw = exit.transform.eulerAngles.y,
                });
                _mapExit.transform.SetAsLastSibling();
            }
            UpdateMinimap();
        }

        static void PlaceOnMap(RectTransform rect, MapRect place)
        {
            rect.anchoredPosition = place.Center * MapScale;
            rect.sizeDelta = Vector2.Max(place.Size * MapScale, new Vector2(MapMinPixels, MapMinPixels));
            rect.localEulerAngles = new Vector3(0f, 0f, -place.Yaw);   // 월드 y 회전은 위에서 보면 시계 방향
        }

        // 내 자리가 가운데, 내가 보는 쪽이 위가 되게 지도 전체를 옮기고 돌린다(레이더 점과 같은 축).
        void UpdateMinimap()
        {
            if (_player == null) return;
            float yaw = _player.transform.eulerAngles.y;
            MinimapRotation = yaw;
            if (_mapZone == null) return;
            if (_mapZone.ShapeVersion != _mapVersion)
            {
                SetMapZone(_mapZone);                      // 통로가 열리는 등 모양이 바뀌었다(SetMapZone이 여기를 다시 부른다)
                return;
            }
            var rotation = Quaternion.Euler(0f, 0f, yaw);
            var me = _player.transform.position;
            _map.localRotation = rotation;
            _map.anchoredPosition = -(Vector2)(rotation * new Vector3(me.x * MapScale, me.z * MapScale, 0f));
            var exit = _mapZone.ExitDoor;
            if (exit != null)
            {
                Color color = exit.IsOpen ? MapExitOpenColor : MapExitClosedColor;
                if (_mapExit.color != color) _mapExit.color = color;
            }
        }

        public int RadarDotCount => _radarPoints.Count;
        public Vector2 RadarDot(int index) => _radarPoints[index];   // 레이더 반경을 1로 잰 위치
        public Vector2 RadarDotPixels(int index) => _radarDots[index].rectTransform.anchoredPosition;
        public bool ZoneVisible => _zonePlate.activeSelf;
        public string ZoneText => _zone.text;
        public int ZonePipCount => _zonePips.Length;
        public int ZonePipsLit { get; private set; }     // 정리한 구역 수만큼 밝다

        void Awake()
        {
            Build();
        }

        public void Bind(Player player, GameLoop loop)
        {
            Build();
            _player = player;
            _loop = loop;
            _feel = player.Feel;
            player.Weapon.HitTarget += OnHitTarget;
            player.Weapon.Equipped += OnWeaponEquipped;
            ShowWeapons();
            player.Body.Damaged += OnPlayerDamaged;
            player.Look.SensitivityChanged += OnSensitivityChanged;
            _wavePlate.SetActive(_encounter != null);
            BuildDashPips(player.Motor.Dash.Max);
            Refresh();
        }

        void Update()
        {
            if (_player == null) return;
            Refresh();
            UpdateBossBar();
            UpdateMinimap();
            UpdateRadar();
            FadeEffects(Time.deltaTime);
        }

        void UpdateRadar()
        {
            Vector3 origin = _player.transform.position;
            float yaw = _player.transform.eulerAngles.y;
            _radarPoints.Clear();
            if (_encounter != null)
            {
                var enemies = _encounter.Enemies;
                for (int i = 0; i < enemies.Count; i++)
                {
                    if (enemies[i] == null) continue;
                    ShowRadarDot(_radarDots, _radarPoints, enemies[i].transform.position - origin, yaw,
                        RadarDotSize, RadarDotColor, RadarFarDotColor);
                }
            }
            HideUnused(_radarDots, _radarPoints.Count);

            _markerPoints.Clear();
            for (int i = 0; i < _markers.Count; i++)
            {
                if (_markers[i] == null) continue;          // 사라진 표시(주운 상자)는 건너뛴다
                ShowRadarDot(_markerDots, _markerPoints, _markers[i].position - origin, yaw,
                    RadarMarkerSize, RadarMarkerColor, RadarFarMarkerColor);
            }
            HideUnused(_markerDots, _markerPoints.Count);

            _recordPoints.Clear();
            for (int i = 0; i < _recordMarkers.Count; i++)
            {
                if (_recordMarkers[i] == null) continue;    // 주운 기록은 건너뛴다
                ShowRadarDot(_recordDots, _recordPoints, _recordMarkers[i].position - origin, yaw,
                    RadarMarkerSize, RecordMarkerColor, RecordFarMarkerColor);
            }
            HideUnused(_recordDots, _recordPoints.Count);
        }

        // 점 하나를 레이더에 놓는다. 반경 밖이면 가장자리에 흐리게 붙인다.
        void ShowRadarDot(List<Image> dots, List<Vector2> points, Vector3 offset, float yaw, float size, Color near, Color far)
        {
            bool inside = Radar.Project(offset.x, offset.z, yaw, RadarRange, out float x, out float y);
            var point = new Vector2(x, y);
            int index = points.Count;
            points.Add(point);
            if (index == dots.Count)
            {
                var center = new Vector2(0.5f, 0.5f);
                var dot = Box("Dot" + (index + 1), _radar, center, center, Vector2.zero, new Vector2(size, size), near);
                dot.sprite = _dotSprite;
                dots.Add(dot);
            }
            Image image = dots[index];
            // 미니맵과 같은 축척(반지름 = 레이더 반경)으로 놓아 점이 벽과 맞게 한다. 점이 원 밖으로 삐져나가지 않게 가장자리에서만 안으로 당긴다.
            Vector2 pixels = point * (RadarSize * 0.5f);
            float rim = RadarSize * 0.5f - size * 0.5f;
            if (pixels.magnitude > rim) pixels = pixels.normalized * rim;
            image.rectTransform.anchoredPosition = pixels;
            Color color = inside ? near : far;
            if (image.color != color) image.color = color;
            if (!image.gameObject.activeSelf) image.gameObject.SetActive(true);
        }

        static void HideUnused(List<Image> dots, int used)
        {
            for (int i = used; i < dots.Count; i++)
                if (dots[i].gameObject.activeSelf) dots[i].gameObject.SetActive(false);
        }

        // 레이더에 노란 점으로 보일 것들(쓰러진 대원 자리의 무기 상자). 사라진 것은 저절로 빠진다.
        public void SetMarkers(IReadOnlyList<Transform> markers)
        {
            _markers = markers ?? new Transform[0];
        }

        // 레이더에 하늘색 점으로 보일 기록 조각. 사라진 것은 저절로 빠진다.
        public void SetRecordMarkers(IReadOnlyList<Transform> markers)
        {
            _recordMarkers = markers ?? new Transform[0];
        }

        // 지금 구역의 전투. 웨이브 표시와 레이더 점이 이 전투의 적을 따른다. null이면 둘 다 비운다.
        public void SetEncounter(ZoneEncounter encounter)
        {
            _encounter = encounter;
            _shownWave = -1;
            _wavePlate.SetActive(encounter != null);
        }

        // 위 가운데의 구역 진행: "구역 3 / 9"와 구역마다 한 칸(정리한 구역은 밝게, 지금 구역은 주황, 앞으로 갈 구역은 흐리게).
        public void SetZone(int depth, int total, int cleared)
        {
            Build();
            _zonePlate.SetActive(true);
            _zone.text = string.Format(ZoneFormat, depth, total);
            if (_zonePips.Length != total) BuildZonePips(total);
            ZonePipsLit = Mathf.Clamp(cleared, 0, total);
            for (int i = 0; i < _zonePips.Length; i++)
                _zonePips[i].color = i < ZonePipsLit ? TextColor : i == depth - 1 ? CurrentZoneColor : AheadZoneColor;
        }

        // 보스전: 위 가운데의 구역 표시와 웨이브 판 자리에 보스 이름과 체력 막대를 보인다.
        public void ShowBoss(string name, Health health)
        {
            Build();
            _bossHealth = health;
            _bossName.text = name;
            _bossPlate.SetActive(true);
            _zonePlate.SetActive(false);
            _wavePlate.SetActive(false);
            UpdateBossBar();
        }

        void UpdateBossBar()
        {
            if (_bossHealth == null) return;
            float fill = _bossHealth.Max > 0 ? Mathf.Clamp01((float)_bossHealth.Current / _bossHealth.Max) : 0f;
            _bossFill.anchorMax = new Vector2(fill, 1f);
        }

        // 오른쪽 위: 이번 판에 모은 샘플. 판이 처음 알려 줄 때부터 보인다.
        public void SetSamples(int samples)
        {
            Build();
            _samples.text = string.Format(SamplesFormat, samples);
            _samplesPlate.SetActive(true);
        }

        void OnWeaponEquipped(WeaponSlot slot)
        {
            ShowWeapons();
        }

        // 지금 무기 이름과, 가진 무기 칸 목록(지금 무기만 밝게).
        void ShowWeapons()
        {
            var weapon = _player.Weapon;
            _weaponName.text = weapon.Current.Tuning.displayName;
            var plain = new System.Text.StringBuilder();
            var rich = new System.Text.StringBuilder();
            for (int i = 0; i < weapon.Slots.Count; i++)
            {
                string entry = (i + 1) + " " + weapon.Slots[i].Tuning.displayName;
                if (i > 0)
                {
                    plain.Append(SlotSeparator);
                    rich.Append(SlotSeparator);
                }
                plain.Append(entry);
                rich.Append(i == weapon.CurrentIndex && !weapon.KnifeOut ? entry : "<alpha=#99>" + entry + "<alpha=#FF>");
            }
            if (weapon.HasKnife)
            {
                string entry = KnifeKeyNumber + " " + weapon.KnifeName;
                plain.Append(SlotSeparator).Append(entry);
                rich.Append(SlotSeparator).Append(weapon.KnifeOut ? entry : "<alpha=#99>" + entry + "<alpha=#FF>");
            }
            _slotsPlain = plain.ToString();
            _weaponSlots.text = rich.ToString();
            // 밝은 벽 앞에서도 읽히게 글자 길이에 맞춘 받침 판을 깐다
            float width = _weaponSlots.GetPreferredValues(_weaponSlots.text).x + 28f;
            _weaponSlotsPlate.sizeDelta = new Vector2(width, _weaponSlotsPlate.sizeDelta.y);
        }

        void OnHitTarget(Damageable target, bool killed)
        {
            if (_feel == null || _feel.hitMarkerSeconds <= 0f) return;
            _markerLeft = _feel.hitMarkerSeconds;
            HitMarkerIsKill = killed;
            Color color = killed ? KillMarkerColor : TextColor;
            foreach (var bar in _markerBars) bar.color = color;
            _marker.localScale = Vector3.one * (killed ? KillMarkerScale : 1f);
            _marker.gameObject.SetActive(true);
        }

        void OnPlayerDamaged(int amount)
        {
            if (_feel == null || _feel.damageVignetteAlpha <= 0f || _feel.damageVignetteSeconds <= 0f) return;
            _damageLeft = _feel.damageVignetteSeconds;
            SetVignetteAlpha(_feel.damageVignetteAlpha);
        }

        void OnSensitivityChanged(float value)
        {
            ShowNotice(string.Format(SensitivityFormat, value));
        }

        // 위 가운데(웨이브 아래)에 짧은 안내를 1.5초 보인다. 감도를 바꿨을 때, 무기를 주웠을 때.
        public void ShowNotice(string text)
        {
            _notice.text = text;
            _noticePlate.SetActive(true);
            _noticeLeft = NoticeSeconds;
        }

        // 명중 표시는 짧게 보였다가 사라지고, 붉은 가장자리는 서서히 옅어진다. 감도 안내는 잠깐 보였다가 사라진다.
        void FadeEffects(float dt)
        {
            if (_markerLeft > 0f)
            {
                _markerLeft -= dt;
                if (_markerLeft <= 0f)
                {
                    _markerLeft = 0f;
                    _marker.gameObject.SetActive(false);
                }
            }
            if (_noticeLeft > 0f)
            {
                _noticeLeft -= dt;
                if (_noticeLeft <= 0f) _noticePlate.SetActive(false);
            }
            if (_damageLeft > 0f)
            {
                _damageLeft = Mathf.Max(0f, _damageLeft - dt);
                SetVignetteAlpha(_feel.damageVignetteAlpha * _damageLeft / _feel.damageVignetteSeconds);
            }
        }

        void SetVignetteAlpha(float alpha)
        {
            Color color = VignetteColor;
            color.a = alpha;
            _vignette.color = color;
        }

        void Refresh()
        {
            var health = _player.Body.Health;
            if (health.Current != _shownHealth || health.Max != _shownMaxHealth)
            {
                _shownHealth = health.Current;
                _shownMaxHealth = health.Max;
                _healthValue.text = health.Current.ToString();
                _healthFill.anchorMax = new Vector2(Mathf.Clamp01((float)health.Current / health.Max), 1f);
            }

            var weapon = _player.Weapon;
            bool melee = weapon.KnifeOut;                    // 칼: 탄약이 없다
            if (melee)
            {
                if (_shownMagazine != NoAmmoShown)
                {
                    _shownMagazine = NoAmmoShown;
                    _shownReserve = NoAmmoShown;
                    _magazine.text = NoAmmoLabel;
                    _reserve.text = "";
                }
            }
            else
            {
                if (weapon.Ammo.Loaded != _shownMagazine)
                {
                    _shownMagazine = weapon.Ammo.Loaded;
                    _magazine.text = weapon.Ammo.Loaded.ToString();
                }
                if (weapon.IsReloading != _shownReloading || weapon.Ammo.Reserve != _shownReserve)
                {
                    _shownReloading = weapon.IsReloading;
                    _shownReserve = weapon.Ammo.Reserve;
                    _reserve.text = weapon.IsReloading ? ReloadingLabel : "/ " + weapon.Ammo.Reserve;
                }
            }
            if (weapon.Grenades != _shownGrenades)
            {
                _shownGrenades = weapon.Grenades;
                _grenades.text = string.Format(GrenadeFormat, weapon.Grenades);
                _grenades.color = weapon.Grenades > 0 ? TextColor : DimTextColor;
            }
            bool hint = !melee && weapon.Ammo.IsLow && weapon.Ammo.Reserve > 0 && !weapon.IsReloading;
            if (hint != _reloadHint.gameObject.activeSelf) _reloadHint.gameObject.SetActive(hint);

            if (_dashPips.Length != _player.Motor.Dash.Max) BuildDashPips(_player.Motor.Dash.Max);   // 추가 추진기
            int available = _player.Motor.Dash.Available;
            if (available != DashPipsLit)
            {
                DashPipsLit = available;
                for (int i = 0; i < _dashPips.Length; i++)
                {
                    Color color = TextColor;
                    if (i >= available) color.a = SpentPipAlpha;
                    _dashPips[i].color = color;
                }
            }

            if (_encounter != null && _encounter.Wave != _shownWave)
            {
                _shownWave = _encounter.Wave;
                _wave.text = string.Format(WaveFormat, _encounter.Wave, _encounter.WaveCount);
            }

            bool dead = _loop != null && _loop.IsOver;
            if (_deathPanel.activeSelf != dead)
            {
                _deathPanel.SetActive(dead);
                _aim.SetActive(!dead);   // 조준점과 대시 막대가 안내 문구와 겹치지 않게 숨긴다
            }
        }

        void Build()
        {
            if (_wave != null) return;

            var canvasObject = new GameObject("HudCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = canvasObject.transform;

            // 맨 뒤: 피격 시 붉어지는 화면 가장자리 (평소에는 투명)
            _vignette = Box("DamageVignette", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, VignetteColor);
            _vignette.rectTransform.anchorMax = Vector2.one;
            _vignette.sprite = VignetteSprite(128);
            SetVignetteAlpha(0f);

            var topCenter = new Vector2(0.5f, 1f);
            var center = new Vector2(0.5f, 0.5f);
            var bottomLeft = Vector2.zero;
            var bottomRight = new Vector2(1f, 0f);

            // 위 가운데: 구역 진행, 그 아래 웨이브. 하늘처럼 밝은 배경 위에서도 읽히게 받침 판을 깐다.
            var zonePlate = Box("ZonePlate", root, topCenter, topCenter, new Vector2(0f, -20f), new Vector2(340f, 92f), PlateColor);
            _zonePlate = zonePlate.gameObject;
            _zone = Label("Zone", zonePlate.transform, topCenter, topCenter, new Vector2(0f, -6f), new Vector2(340f, 48f),
                36f, TextAlignmentOptions.Center, TextColor);
            _zonePipRow = Rect("ZonePips", zonePlate.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(340f, 10f));
            _zonePlate.SetActive(false);

            var bossPlate = Box("BossPlate", root, topCenter, topCenter, new Vector2(0f, -20f), new Vector2(760f, 92f), PlateColor);
            _bossPlate = bossPlate.gameObject;
            _bossName = Label("BossName", bossPlate.transform, topCenter, topCenter, new Vector2(0f, -4f), new Vector2(740f, 46f),
                34f, TextAlignmentOptions.Center, TextColor);
            var bossBar = Box("BossBar", bossPlate.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f),
                new Vector2(700f, 20f), BarBackColor);
            _bossFill = Box("Fill", bossBar.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, BossColor).rectTransform;
            _bossFill.anchorMin = Vector2.zero;
            _bossFill.anchorMax = Vector2.one;
            _bossFill.offsetMin = Vector2.zero;
            _bossFill.offsetMax = Vector2.zero;
            _bossPlate.SetActive(false);

            var wavePlate = Box("WavePlate", root, topCenter, topCenter, new Vector2(0f, -124f), new Vector2(240f, 56f), PlateColor);
            _wavePlate = wavePlate.gameObject;
            _wave = Label("Wave", wavePlate.transform, center, center, Vector2.zero, new Vector2(240f, 48f),
                32f, TextAlignmentOptions.Center, TextColor);

            // 왼쪽 위: 레이더. 점이 매 프레임 움직이므로 따로 캔버스를 두어 나머지 화면 표시를 다시 그리지 않게 한다.
            var radar = Box("Radar", root, new Vector2(0f, 1f), center,
                new Vector2(RadarMargin + RadarSize * 0.5f, -(RadarMargin + RadarSize * 0.5f)), new Vector2(RadarSize, RadarSize), PlateColor);
            radar.sprite = DiscSprite(128);
            radar.gameObject.AddComponent<Canvas>();
            _radar = radar.rectTransform;
            // 미니맵: 원 모양으로 가린 판 안에서 지도 전체가 돈다(점·테두리보다 아래).
            var mapView = Box("MapView", _radar, center, center, Vector2.zero, new Vector2(RadarSize, RadarSize), Color.white);
            mapView.sprite = DiscSprite(128);
            mapView.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            _map = Rect("Map", mapView.transform, center, center, Vector2.zero, Vector2.zero);
            _mapExit = Box("Exit", _map, center, center, Vector2.zero, Vector2.one, MapExitClosedColor);
            _mapExit.gameObject.SetActive(false);
            Box("Edge", _radar, center, center, Vector2.zero, new Vector2(RadarSize, RadarSize), RadarLineColor).sprite = RingSprite(128, 0.03f);
            Box("HalfRange", _radar, center, center, Vector2.zero, new Vector2(RadarSize * 0.5f, RadarSize * 0.5f), RadarLineColor).sprite = RingSprite(64, 0.05f);
            Box("Me", _radar, center, center, Vector2.zero, new Vector2(18f, 22f), TextColor).sprite = TriangleSprite(32);
            _dotSprite = DiscSprite(32);
            _roundSprite = DiscSprite(64);

            // 오른쪽 위: 샘플
            var topRight = new Vector2(1f, 1f);
            var samplesPlate = Box("SamplesPlate", root, topRight, topRight, new Vector2(-40f, -40f), new Vector2(220f, 56f), PlateColor);
            _samplesPlate = samplesPlate.gameObject;
            _samples = Label("Samples", samplesPlate.transform, center, center, Vector2.zero, new Vector2(200f, 48f),
                30f, TextAlignmentOptions.Center, TextColor);
            _samplesPlate.SetActive(false);

            // 웨이브 아래: 잠깐 보이는 안내(감도를 바꿨을 때, 무기를 주웠을 때)
            var noticePlate = Box("NoticePlate", root, topCenter, topCenter, new Vector2(0f, -192f), new Vector2(360f, 56f), PlateColor);
            _noticePlate = noticePlate.gameObject;
            _notice = Label("Notice", noticePlate.transform, center, center, Vector2.zero, new Vector2(360f, 48f),
                30f, TextAlignmentOptions.Center, TextColor);
            _noticePlate.SetActive(false);

            // 한가운데: 조준점과 대시. 전사하면 함께 숨긴다.
            var aim = Rect("Aim", root, center, center, Vector2.zero, new Vector2(200f, 100f));
            _aim = aim.gameObject;
            var crosshair = Box("Crosshair", aim, center, center, Vector2.zero, new Vector2(28f, 28f), TextColor);
            crosshair.sprite = RingSprite(64, 0.16f);
            _dashRow = Rect("DashRow", aim, center, center, new Vector2(0f, -34f), new Vector2(200f, 6f));

            // 조준점 둘레의 X: 맞히면 잠깐 보이고, 처치하면 붉고 크게 보인다.
            _marker = Rect("HitMarker", aim, center, center, Vector2.zero, new Vector2(60f, 60f));
            _markerBars = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                float angle = 45f + 90f * i;
                Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                _markerBars[i] = Box("Bar" + (i + 1), _marker, center, center, direction * 20f, new Vector2(4f, 14f), TextColor);
                _markerBars[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
            }
            _marker.gameObject.SetActive(false);

            // 왼쪽 아래: 체력
            Box("HealthPlate", root, bottomLeft, bottomLeft, new Vector2(40f, 40f), new Vector2(460f, 120f), PlateColor);
            Label("HealthLabel", root, bottomLeft, bottomLeft, new Vector2(60f, 100f), new Vector2(200f, 44f),
                32f, TextAlignmentOptions.Left, TextColor).text = HealthLabel;
            _healthValue = Label("HealthValue", root, bottomLeft, bottomLeft, new Vector2(60f, 100f),
                new Vector2(420f, 44f), 32f, TextAlignmentOptions.Right, TextColor);
            var barBack = Box("HealthBar", root, bottomLeft, bottomLeft, new Vector2(60f, 64f), new Vector2(420f, 24f), BarBackColor);
            var fill = Box("Fill", barBack.transform, bottomLeft, bottomLeft, Vector2.zero, Vector2.zero, HealthColor);
            _healthFill = fill.rectTransform;
            _healthFill.anchorMin = Vector2.zero;
            _healthFill.anchorMax = Vector2.one;
            _healthFill.offsetMin = Vector2.zero;
            _healthFill.offsetMax = Vector2.zero;

            // 오른쪽 아래: 가진 무기 칸(숫자 키), 지금 무기와 탄약
            _weaponSlotsPlate = Box("WeaponSlotsPlate", root, bottomRight, bottomRight, new Vector2(-40f, 248f),
                new Vector2(160f, 44f), PlateColor).rectTransform;
            _weaponSlots = Label("WeaponSlots", root, bottomRight, bottomRight, new Vector2(-54f, 252f),
                new Vector2(620f, 36f), 24f, TextAlignmentOptions.Right, TextColor);
            Box("AmmoPlate", root, bottomRight, bottomRight, new Vector2(-40f, 40f), new Vector2(300f, 200f), PlateColor);
            _weaponName = Label("WeaponName", root, bottomRight, bottomRight, new Vector2(-60f, 186f),
                new Vector2(260f, 44f), 32f, TextAlignmentOptions.Right, TextColor);
            _magazine = Label("Magazine", root, bottomRight, bottomRight, new Vector2(-60f, 86f),
                new Vector2(260f, 104f), 96f, TextAlignmentOptions.Right, TextColor);
            _reserve = Label("Reserve", root, bottomRight, bottomRight, new Vector2(-60f, 50f),
                new Vector2(260f, 40f), 30f, TextAlignmentOptions.Right, DimTextColor);
            _grenades = Label("Grenades", root, bottomRight, bottomRight, new Vector2(-356f, 50f),
                new Vector2(220f, 40f), 30f, TextAlignmentOptions.Right, TextColor);
            _reloadHint = Label("ReloadHint", root, bottomRight, bottomRight, new Vector2(-60f, 4f),
                new Vector2(260f, 34f), 26f, TextAlignmentOptions.Right, ReloadHintColor);
            _reloadHint.text = ReloadHint;
            _reloadHint.gameObject.SetActive(false);

            // 가운데 띠: 전사 안내 (전사했을 때만 보인다)
            var band = Box("DeathBand", root, center, center, Vector2.zero, new Vector2(0f, 140f), new Color(0f, 0f, 0f, 0.6f));
            band.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            band.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            _deathPanel = band.gameObject;
            _death = Label("DeathMessage", band.transform, center, center, Vector2.zero, new Vector2(1600f, 100f),
                56f, TextAlignmentOptions.Center, TextColor);
            _death.text = DeathMessage;
            _deathPanel.SetActive(false);
        }

        void BuildDashPips(int count)
        {
            foreach (var old in _dashPips) Destroy(old.gameObject);
            const float width = 44f, spacing = 8f;
            _dashPips = new Image[count];
            float total = count * width + (count - 1) * spacing;
            var middleLeft = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < count; i++)
            {
                float x = -total * 0.5f + width * 0.5f + i * (width + spacing);
                _dashPips[i] = Box("Pip" + (i + 1), _dashRow, middleLeft, middleLeft, new Vector2(x, 0f),
                    new Vector2(width, 6f), TextColor);
            }
            DashPipsLit = -1;
        }

        void BuildZonePips(int count)
        {
            foreach (var old in _zonePips) Destroy(old.gameObject);
            const float width = 26f, spacing = 8f;
            _zonePips = new Image[count];
            float total = count * width + (count - 1) * spacing;
            var middle = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < count; i++)
            {
                float x = -total * 0.5f + width * 0.5f + i * (width + spacing);
                _zonePips[i] = Box("Zone" + (i + 1), _zonePipRow, middle, middle, new Vector2(x, 0f), new Vector2(width, 10f), AheadZoneColor);
            }
        }

        // 가운데는 투명하고 가장자리로 갈수록 진해지는 그림. 화면 전체에 늘여 붙인다.
        static Sprite VignetteSprite(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                    float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.15f, distance));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        // 가장자리가 부드러운 꽉 찬 원.
        internal static Sprite DiscSprite(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius - distance));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        // 위를 가리키는 삼각형. 레이더 가운데의 '나'.
        internal static Sprite TriangleSprite(int size)
        {
            // 넓은 아랫줄이 위 끝으로 번져 보이지 않게 가장자리를 반복하지 않는다.
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float halfWidth = (size - y - 0.5f) * 0.5f;          // 아래가 넓고 위가 뾰족하다
                for (int x = 0; x < size; x++)
                {
                    float fromMiddle = Mathf.Abs(x + 0.5f - size * 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(halfWidth - fromMiddle + 0.5f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        // 조준점으로 쓰는 고리 모양 그림을 만든다. thickness는 반지름에 대한 선 굵기의 비율이다.
        static Sprite RingSprite(int size, float thickness)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float radius = size * 0.5f;
            float inner = radius * (1f - thickness);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                    float alpha = Mathf.Clamp01(radius - distance) * Mathf.Clamp01(distance - inner);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
