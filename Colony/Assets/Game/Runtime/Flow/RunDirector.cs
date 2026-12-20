using System;
using System.Collections;
using System.Collections.Generic;
using Colony.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Colony.Game
{
    // 한 판의 흐름: 계획(RunPlan)의 순서대로 구역을 하나씩 잇고, 마지막 구역 다음에 둥지 중심(보스전)을 잇는다.
    //   구역 안쪽으로 들어오면 입구를 잠그고 전투 → 정리하면 통로 끝에 다음 구역을 붙이고 보급품 카드 3장
    //   → 하나 고르면 강화를 적용하고 출구를 엶 → 다음 구역에 들어오면 뒤 문을 잠그고 앞 구역을 없앰
    //   → 마지막 구역을 정리해도 카드를 고르고, 통로 끝에 둥지 중심이 붙는다 → 들어가면 보스전(화면 위에 보스 막대)
    //   → 보스와 불러낸 것을 모두 쓰러뜨리면 승리. 2초 정적 뒤 엔딩(마지막 진실, 제작진, 판 기록), 끝까지 넘기면 수송선.
    // 판마다 정해진 구역(산탄총 2~4, 유탄 발사기 5~7)에 쓰러진 대원과 무기 상자를 놓는다(이미 가진 무기면 놓지 않는다).
    // 무기 상자가 없는 두 구역에는 아직 못 찾은 기록 조각을 번호 순서대로 놓는다(얕은 구역에 앞 번호). 주운 기록은 판이 끝날 때 저장된다.
    // 화면에는 지금 구역과 다음 구역만 있다. 구역은 이 오브젝트 아래에 만들어 판과 함께 사라진다.
    // 전사하면 GameLoop가 수송선으로 돌아가고, 다음 판은 새 시드(시계)로 시작한다.
    // 판을 시작할 때 장비 해금을 따른다: 체력·대시, 들고 시작하는 무기(그 무기의 상자는 나오지 않음), 첫 구역 전 보급품(선발 보급),
    // 보급품 다시 뽑기 횟수(재보급 요청).
    // 적을 처치하고 구역을 정리하면 샘플이 모이고, 판이 끝나면(전사, 승리) 결과를 진행에 더해 저장한다(판 도중에는 저장하지 않는다).
    public sealed class RunDirector : MonoBehaviour
    {
        const float RemovePreviousAfterSeconds = 0.5f;   // 뒤 문(0.4초)이 다 닫힌 뒤 앞 구역을 없앤다
        const float EndingSilenceSeconds = 2f;           // 보스가 쓰러진 뒤 엔딩까지의 정적
        const int GrenadesPerZone = 1;
        const int MaxRecordsPerRun = 2;
        const string RecordFoundFormat = "기록 발견: {0}";
        const string BossName = "둥지 여왕";

        [SerializeField] Player player;
        [SerializeField] Hud hud;
        [SerializeField] GameLoop loop;
        [SerializeField] SupplyScreen supplies;
        [SerializeField] EndingScreen ending;
        [SerializeField] WeaponTuning shotgun;
        [SerializeField] WeaponTuning launcher;
        [SerializeField] WeaponCache cachePrefab;
        [SerializeField] RecordPickup recordPrefab;
        [SerializeField] ZoneLayout[] shapes;            // 구역 모양 프리팹들
        [SerializeField] ZoneLayout nestCore;            // 마지막 구역 다음의 둥지 중심(BossFight가 붙은 구역)
        [SerializeField] AtmosphereTuning atmosphere;    // 깊이별 분위기(없으면 바꾸지 않는다)
        [SerializeField] Volume volume;                  // 빛 번짐·가장자리 어둡게(분위기가 바꾼다)
        [SerializeField] EncounterTuning encounterTuning;
        [SerializeField] EnemyRoster roster;
        [SerializeField] AmmoPickup ammoPickup;
        [SerializeField] int zonesPerRun = 9;
        [SerializeField] bool autoStart = true;          // 검사에서는 끄고 Begin을 직접 부른다

        UpgradeDeck _deck;
        readonly List<Transform> _markers = new List<Transform>();
        readonly List<float> _zoneSeconds = new List<float>();
        float _lastClearAt;   // 레이더의 노란 점(아직 줍지 않은 무기 상자)
        bool _running;
        int _rerollsLeft;
        IReadOnlyList<UpgradeDef> _offered;
        IReadOnlyList<int> _recordIds = Array.Empty<int>();      // 이번 판에 놓을 기록(번호 오름차순)
        IReadOnlyList<int> _recordDepths = Array.Empty<int>();   // 그 기록을 놓을 깊이(오름차순, 같은 순서로 짝)
        readonly List<int> _foundThisRun = new List<int>();
        readonly List<Transform> _recordMarkers = new List<Transform>();
        Action _afterSupply;

        public RunPlan Plan { get; private set; }
        public int Depth { get; private set; }           // 1부터. 둥지 중심은 구역 수 + 1
        [SerializeField] DropSequence drop;                  // 없으면(검사) 강하 장면 없이 시작한다
        public ZoneLayout CurrentZone { get; private set; }
        public IReadOnlyList<Transform> Markers => _markers;             // 지금 있는 무기 상자 표시(전체 지도가 읽는다)
        public IReadOnlyList<Transform> RecordMarkers => _recordMarkers; // 아직 줍지 않은 기록 표시
        public ZoneLayout NextZone { get; private set; } // 지금 구역을 정리한 뒤 통로 끝에 붙은 구역
        public float Elapsed { get; private set; }       // 판을 시작한 뒤 흐른 시간(멈춘 시간 제외)
        public bool IsComplete { get; private set; }
        public IReadOnlyList<float> ZoneSeconds => _zoneSeconds;   // 구역마다: 앞 구역을 정리한 때(처음은 판 시작)부터 이 구역을 정리한 때까지
        public event Action<int> ZoneStarted;
        public event Action<int> ZoneCleared;
        public event Action RunCompleted;
        public SaveStore Store { get; set; }             // 판의 끝을 저장할 곳. null이면 파일에 쓰지 않는다(검사)
        public Progress Progress { get; private set; }   // 판을 시작할 때 읽은 진행. 판이 끝나면 결과를 더한다
        public int Samples { get; private set; }         // 이번 판에 모은 샘플
        public RunResult Result { get; private set; }    // 판이 끝나면(전사, 승리, 포기) 채워진다
        public event Action<RunResult> RunFinished;      // 한 번만
        public bool InBossFight { get; private set; }

        int ZoneCount => Plan.ZoneOrder.Count;

        void Start()
        {
            if (!autoStart) return;
            Store = SaveStore.Default;
            GameSettings.Default.Apply();                    // 판 장면을 바로 열어도 소리 크기·화면 밝기가 맞게
            Begin(Environment.TickCount, Store.Load());
        }

        public void Begin(int seed) => Begin(seed, new Progress());

        public void Begin(int seed, Progress progress)
        {
            Progress = progress;
            MusicPlayer.Play(MusicTrack.Combat);
            Samples = 0;
            Result = null;
            if (hud != null) hud.SetSamples(0);
            Plan = RunPlan.Create(seed, shapes.Length, zonesPerRun);
            _deck = new UpgradeDeck(UpgradeCatalog.Available, unchecked(seed * 31 + 7));   // 구역 순서와 다른 흐름
            _recordIds = RecordPicker.Pick(progress.FoundRecords, Story.RecordCount, MaxRecordsPerRun);
            _recordDepths = Plan.RecordDepths(_recordIds.Count);
            _foundThisRun.Clear();
            _recordMarkers.Clear();
            Depth = 1;
            Elapsed = 0f;
            IsComplete = false;
            _zoneSeconds.Clear();
            _lastClearAt = 0f;
            _running = true;
            player.Body.Died += OnPlayerDied;
            var loadout = progress.Loadout;
            ApplyLoadout(loadout);
            if (hud != null)
            {
                hud.SetMarkers(_markers);
                hud.SetRecordMarkers(_recordMarkers);
            }
            CurrentZone = Spawn(1, Vector3.zero);
            CurrentZone.EntryDoor.Close();               // 첫 구역의 입구 밖은 허공이다
            PlacePlayer(CurrentZone.PlayerStart);
            ApplyAtmosphere(Atmosphere.For(1, ZoneCount));   // 시작 자리도 첫 구역 안이다
            Prepare(CurrentZone);
            if (hud != null) hud.SetMapZone(CurrentZone);
            ShowZone(cleared: 0);
            // 강하 장면 뒤에 선발 보급 카드(첫 구역에 들어가기 전에 한 장). 카드를 장면 아래에 먼저 띄우면
            // 장면을 넘기는 클릭·숫자 키가 보이지 않는 카드를 골라 버린다.
            Action supply = loadout.AdvanceSupply ? () => OfferSupplies(null) : (Action)null;
            if (drop != null) drop.Play(supply);
            else supply?.Invoke();
        }

        // 체력·대시를 늘리고, 들고 시작하는 무기를 준 뒤 소총을 손에 든다. 첫 구역(무기 상자)을 만들기 전에 불러야 한다.
        void ApplyLoadout(Loadout loadout)
        {
            player.ApplyLoadout(loadout);
            if (loadout.StartWithShotgun && shotgun != null) player.Weapon.Give(shotgun);
            if (loadout.StartWithLauncher && launcher != null) player.Weapon.Give(launcher);
            player.Weapon.Equip(0);
            _rerollsLeft = loadout.Rerolls;
        }

        void Update()
        {
            if (_running && !IsComplete) Elapsed += Time.deltaTime;
        }

        ZoneLayout ShapeAt(int depth) => depth > ZoneCount ? nestCore : shapes[Plan.ZoneOrder[depth - 1]];

        // 구역은 꺼진 상태의 견본일 수도 있으므로 만든 뒤 켠다. 길 찾기 지도는 켜지는 순간의 위치에 놓이므로
        // 만든 다음에 옮기지 않고 처음부터 제자리에 만든다.
        ZoneLayout Spawn(int depth, Vector3 position)
        {
            var zone = Instantiate(ShapeAt(depth), position, Quaternion.identity, transform);
            zone.gameObject.SetActive(true);
            DressFor(zone, depth);
            PlaceCache(zone, depth);
            PlaceRecord(zone, depth);
            return zone;
        }

        // 이 깊이가 무기 상자 구역이면 구역의 무기 자리 중 계획이 고른 곳에 놓는다. 이미 가진 무기면 놓지 않는다.
        void PlaceCache(ZoneLayout zone, int depth)
        {
            WeaponTuning weapon = depth == Plan.ShotgunDepth ? shotgun : depth == Plan.LauncherDepth ? launcher : null;
            if (weapon == null || cachePrefab == null || Owns(weapon)) return;
            int pick = Plan.WeaponSpotPick(depth, zone.WeaponSpots.Length);
            if (pick < 0) return;
            Transform spot = zone.WeaponSpots[pick];
            var cache = Instantiate(cachePrefab, spot.position, spot.rotation, zone.transform);
            cache.gameObject.SetActive(true);
            cache.Init(weapon, player.Weapon);
            cache.Taken += taken => OnCacheTaken(cache.transform, taken);
            _markers.Add(cache.transform);
        }

        // 이 깊이가 기록 구역이면 구역의 무기 자리 중 계획이 고른 곳에 기록을 놓는다(기록 구역에는 무기 상자가 없다).
        void PlaceRecord(ZoneLayout zone, int depth)
        {
            int slot = -1;
            for (int i = 0; i < _recordDepths.Count; i++)
                if (_recordDepths[i] == depth) slot = i;
            if (slot < 0 || recordPrefab == null) return;
            int pick = Plan.WeaponSpotPick(depth, zone.WeaponSpots.Length);
            if (pick < 0) return;
            Transform spot = zone.WeaponSpots[pick];
            var record = Instantiate(recordPrefab, spot.position, spot.rotation, zone.transform);
            record.gameObject.SetActive(true);
            record.Init(_recordIds[slot], player);
            record.Taken += id => OnRecordTaken(record.transform, id);
            _recordMarkers.Add(record.transform);
        }

        void OnRecordTaken(Transform record, int id)
        {
            _recordMarkers.Remove(record);
            _foundThisRun.Add(id);
            if (hud != null) hud.ShowNotice(string.Format(RecordFoundFormat, Story.Get(id).Title));
        }

        // 구역을 만들 때 그 깊이의 분위기로 꾸민다(조명, 둥지 덮개, 증기).
        void DressFor(ZoneLayout zone, int depth)
        {
            if (atmosphere == null) return;
            var dressing = zone.GetComponent<ZoneDressing>();
            if (dressing == null) return;
            var kind = Atmosphere.For(depth, ZoneCount);
            dressing.Apply(kind, atmosphere.Profile(kind));
        }

        // 구역에 들어서면 화면 전체의 분위기(안개, 주변광, 빛 번짐, 가장자리 어둡게)를 그 구역의 것으로.
        void ApplyAtmosphere(AtmosphereKind kind)
        {
            if (atmosphere == null) return;
            var profile = atmosphere.Profile(kind);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = profile.fogColor;
            RenderSettings.fogDensity = profile.fogDensity;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = profile.ambientColor;   // sRGB 색: 셰이더에는 선형으로 바뀌어 훨씬 어둡게 들어간다(0.1 → 0.01)
            if (volume == null || volume.profile == null) return;
            if (volume.profile.TryGet(out Bloom bloom)) bloom.intensity.Override(profile.bloomIntensity);
            if (volume.profile.TryGet(out Vignette vignette)) vignette.intensity.Override(profile.vignetteIntensity);
        }

        bool Owns(WeaponTuning weapon)
        {
            foreach (var slot in player.Weapon.Slots)
                if (slot.Tuning == weapon) return true;
            return false;
        }

        void OnCacheTaken(Transform cache, WeaponTuning weapon)
        {
            _markers.Remove(cache);
            if (hud != null) hud.ShowNotice(weapon.displayName + " 획득");
        }

        void PlacePlayer(Transform spot)
        {
            var controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            player.transform.SetPositionAndRotation(spot.position, spot.rotation);
            if (controller != null) controller.enabled = true;
        }

        void Prepare(ZoneLayout zone)
        {
            zone.Encounter.Configure(encounterTuning, roster, ammoPickup, zone.SpawnPoints);
            zone.StartTrigger.Watch(player.transform);
            zone.StartTrigger.PlayerEntered += () => OnZoneEntered(zone);
            zone.Encounter.EnemyKilled += enemy => AddSamples(enemy.SampleValue);
        }

        void AddSamples(int amount)
        {
            if (amount <= 0) return;
            Samples += amount;
            if (hud != null) hud.SetSamples(Samples);
        }

        void OnZoneEntered(ZoneLayout zone)
        {
            if (zone == NextZone)
            {
                var previous = CurrentZone;
                CurrentZone = zone;
                NextZone = null;
                Depth++;
                Destroy(previous.gameObject, RemovePreviousAfterSeconds);
                _markers.RemoveAll(marker => marker == null || marker.IsChildOf(previous.transform));   // 두고 온 상자
                _recordMarkers.RemoveAll(marker => marker == null || marker.IsChildOf(previous.transform));
            }
            zone.EntryDoor.Close();
            zone.Encounter.ZoneCleared += OnZoneCleared;
            if (hud != null)
            {
                hud.SetEncounter(zone.Encounter);
                hud.SetMapZone(zone);
            }
            ApplyAtmosphere(Atmosphere.For(Depth, ZoneCount));
            if (Depth > ZoneCount)
            {
                BeginBossFight(zone);
            }
            else
            {
                ShowZone(cleared: Depth - 1);
                zone.Encounter.Begin(player.Body, player.Weapon, player.Stats, Depth);
            }
            ZoneStarted?.Invoke(Depth);
        }

        void BeginBossFight(ZoneLayout zone)
        {
            InBossFight = true;
            var fight = zone.GetComponent<BossFight>();
            fight.Defeated += () => player.Invulnerable = true;   // 쓰러뜨린 그 순간부터: 이미 날아오던 점액이 이긴 판을 패배로 바꾸지 않게
            fight.Begin(zone.Encounter, player.Body, player.Weapon, player.Stats);
            if (hud != null) hud.ShowBoss(BossName, fight.Boss.GetComponent<Damageable>().Health);
        }

        void OnZoneCleared()
        {
            _zoneSeconds.Add(Elapsed - _lastClearAt);
            _lastClearAt = Elapsed;
            if (Depth <= ZoneCount) ShowZone(cleared: Depth);
            AddSamples(encounterTuning.zoneClearSamples);
            HealOnClear();
            player.Weapon.AddGrenades(GrenadesPerZone);       // 구역을 정리할 때마다 수류탄 하나(최대까지)
            ZoneCleared?.Invoke(Depth);
            if (Depth > ZoneCount)
            {
                CompleteRun();                           // 둥지 중심을 정리했다(보스 처치)
                return;
            }
            AttachNextZone();
            var zone = CurrentZone;
            if (!OfferSupplies(() => zone.ExitDoor.Open())) zone.ExitDoor.Open();   // 고를 강화가 남지 않았으면 바로 연다
        }

        // 보급품 카드 3장을 띄운다. 고르면 강화를 적용하고 afterChosen을 부른다. 고를 강화가 없으면 false.
        bool OfferSupplies(Action afterChosen)
        {
            _offered = _deck.Draw(3, player.Stats.Owned);
            if (_offered.Count == 0) return false;
            _afterSupply = afterChosen;
            player.SetMenuOpen(true);
            ShowSupplies();
            return true;
        }

        void ShowSupplies()
        {
            supplies.Show(_offered, OnSupplyChosen, Reroll, _rerollsLeft);
        }

        // 다시 뽑기: 지금 카드가 아닌 것으로 3장을 새로 뽑는다. 판마다 해금 단계만큼.
        void Reroll()
        {
            if (_rerollsLeft <= 0) return;
            _rerollsLeft--;
            _offered = _deck.Draw(3, player.Stats.Owned, _offered);
            ShowSupplies();
        }

        // 카드가 뜬 프레임에 쓰러지면 강화 없이 닫는다(시간이 다시 흘러야 GameLoop가 다시 시작한다).
        // 쓰러진 뒤에는 구역 전투가 멈추므로 카드가 새로 뜨지는 않는다.
        void OnPlayerDied()
        {
            if (supplies != null) supplies.Close();
            Finish(won: false);
        }

        // 판의 끝: 결과를 진행에 더하고 저장하고 판 기록(runs.log)에 한 줄을 남긴 뒤 수송선에 넘긴다. 한 번만(먼저 일어난 쪽).
        // 저장에 실패해도 판의 흐름은 멈추지 않는다(오류를 남기고 수송선으로 간다).
        void Finish(bool won, bool abandoned = false)
        {
            if (Result != null) return;
            Result = new RunResult
            {
                Samples = Samples,
                Records = _foundThisRun.ToArray(),
                Won = won,
                Seconds = Elapsed,
                Depth = Depth,
                AtNestCore = Depth > ZoneCount,
                Abandoned = abandoned,
            };
            Progress.RecordRun(Result);
            try
            {
                Store?.SaveChanges(Progress);
            }
            catch (Exception e)
            {
                Debug.LogError("진행을 저장하지 못했다: " + e.Message);
            }
            RunLog.Append(Store, RunLogLine.Format(DateTime.Now, Result, Snapshot()));
            RunHandoff.LastResult = Result;
            RunFinished?.Invoke(Result);
        }

        // 멈춤 메뉴의 "수송선으로(이번 판 포기)": 전사와 같게 결과를 남기고(철수로 표시) 수송선으로 간다. 판이 진행 중일 때만.
        public void Abandon()
        {
            if (!_running || Result != null) return;
            SaveAsAbandoned();
            if (loop != null) loop.Restart();
        }

        // 판 도중에 게임을 끌 때(멈춤 메뉴의 게임 끄기, Cmd+Q, 창 닫기, 에디터의 재생 멈춤): 포기와 같게 결과만 남긴다.
        // 시작 전이거나 이미 끝난 판(전사·승리 직후)이면 아무것도 하지 않는다(두 번 세지 않게).
        public void SaveAsAbandoned()
        {
            if (!_running || Result != null) return;
            if (supplies != null) supplies.Close();
            Finish(won: false, abandoned: true);
        }

        void OnApplicationQuit()
        {
            SaveAsAbandoned();
        }

        // 판 기록에 남길 플레이어의 모습: 구역별 시간, 고른 강화, 가진 무기, 체력, 탄약.
        RunSnapshot Snapshot()
        {
            var upgrades = new List<string>();
            foreach (var owned in player.Stats.Owned)
                upgrades.Add(owned.Value > 1 ? $"{owned.Key}×{owned.Value}" : owned.Key.ToString());
            var weapons = new List<string>();
            var ammo = new List<string>();
            foreach (var slot in player.Weapon.Slots)
            {
                string name = slot.Tuning != null ? slot.Tuning.name : "?";
                weapons.Add(name);
                ammo.Add($"{name} {slot.Ammo.Loaded}+{slot.Ammo.Reserve}");
            }
            var health = player.Body.Health;
            return new RunSnapshot
            {
                ZoneSeconds = _zoneSeconds.ToArray(),
                Upgrades = upgrades,
                Weapons = weapons,
                Health = Mathf.Max(0, health.Current),
                MaxHealth = health.Max,
                Ammo = ammo,
            };
        }

        void OnSupplyChosen(UpgradeDef choice)
        {
            player.Stats.Apply(choice.Id);
            player.SetMenuOpen(false);
            var after = _afterSupply;
            _afterSupply = null;
            after?.Invoke();
        }

        // 응급 처치: 구역을 정리할 때마다 최대 체력의 일정 비율을 회복한다.
        void HealOnClear()
        {
            var health = player.Body.Health;
            health.Heal(Mathf.RoundToInt(health.Max * player.Stats.HealOnClearFraction));
        }

        // 다음 구역의 입구 기준점을 지금 구역의 출구 기준점(통로 끝)에 맞춰 붙이고, 통로 끝을 뚫는다.
        void AttachNextZone()
        {
            var shape = ShapeAt(Depth + 1);
            Vector3 entryOffset = shape.Entry.position - shape.transform.position;
            NextZone = Spawn(Depth + 1, CurrentZone.Exit.position - entryOffset);
            Prepare(NextZone);
            CurrentZone.OpenCorridor();
        }

        // 승리: 조작을 끄고 피해를 받지 않게 한 뒤 결과를 저장하고, 잠깐의 정적 뒤 엔딩을 보인다. 엔딩을 다 넘기면 수송선으로.
        void CompleteRun()
        {
            IsComplete = true;
            player.SetControlEnabled(false);
            player.Invulnerable = true;                   // 남은 적탄이 엔딩을 막지 않게
            Finish(won: true);
            RunCompleted?.Invoke();
            MusicPlayer.Play(MusicTrack.None);            // 쓰러뜨린 뒤의 정적(음악도 1초에 걸쳐 멎는다)
            StartCoroutine(ShowEndingAfterSilence());
        }

        IEnumerator ShowEndingAfterSilence()
        {
            yield return new WaitForSeconds(EndingSilenceSeconds);
            if (ending == null) yield break;
            MusicPlayer.Play(MusicTrack.Ending);
            var pages = new List<string>(Story.EndingPages);
            pages.AddRange(Story.CreditPages);
            pages.Add(TimeText.RunRecord(Elapsed, ZoneSeconds));
            ending.Show(pages, () =>
            {
                if (loop != null) loop.Restart();
            });
        }

        void ShowZone(int cleared)
        {
            if (hud != null) hud.SetZone(Depth, ZoneCount, cleared);
        }
    }
}
