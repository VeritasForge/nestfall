using System.Collections;
using System.Collections.Generic;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 한 판의 흐름: 구역에 들어가면 입구가 잠기고 전투가 시작되며, 정리하면 출구가 열리고 통로 끝에 다음 구역이 붙는다.
    // 정리하면 보급품 카드 3장이 뜨고, 고르면 출구가 열린다(마지막 구역 뒤에도 카드, 그다음은 둥지 중심).
    // 다음 구역에 들어가면 뒤 문이 잠기고 앞 구역은 사라진다. 둥지 중심의 보스를 쓰러뜨리면 엔딩, 끝까지 넘기면 수송선.
    // 검사에서는 구역 모양 3종으로 3구역짜리 짧은 판을 돈다(웨이브마다 떼 생물 깊이만큼).
    public class RunDirectorTests
    {
        const int Zones = 3;

        GameObject _root;
        Player _player;
        Hud _hud;
        GameLoop _loop;
        SupplyScreen _supplies;
        EndingScreen _ending;
        WeaponTuning _shotgun;
        RunDirector _director;
        EncounterTuning _tuning;
        EnemyRoster _roster;
        EnemyTuning _swarmer;
        BossTuning _bossTuning;
        int _restarts;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, -50f));
            var shapes = new ZoneLayout[3];
            for (int i = 0; i < shapes.Length; i++)
            {
                shapes[i] = TestRig.MakeZone(_root.transform);
                shapes[i].name = "Shape " + i;
            }

            _swarmer = ScriptableObject.CreateInstance<EnemyTuning>();
            _swarmer.moveSpeed = 0.2f;
            _swarmer.ammoDropChance = 0f;
            var template = new GameObject("Swarmer Template");
            template.transform.SetParent(_root.transform);
            template.transform.position = new Vector3(900f, 0f, 900f);
            template.AddComponent<CapsuleCollider>().center = new Vector3(0f, 0.5f, 0f);
            _roster = ScriptableObject.CreateInstance<EnemyRoster>();
            _roster.swarmer = template.AddComponent<EnemyCharger>();
            _roster.swarmerTuning = _swarmer;
            _tuning = ScriptableObject.CreateInstance<EncounterTuning>();
            _tuning.spawnInterval = 0.02f;
            _tuning.secondsBetweenWaves = 0.1f;
            _tuning.swarmerBase = 0;                         // 웨이브마다 떼 생물 = 깊이
            _tuning.spitterFromDepth = 99;                   // 검사의 짧은 판에는 떼 생물만
            _tuning.bruteFromDepth = 99;
            _tuning.minSpawnDistance = 0f;

            _hud = new GameObject("Hud").AddComponent<Hud>();
            _hud.transform.SetParent(_root.transform);
            _loop = new GameObject("Game").AddComponent<GameLoop>();
            _loop.transform.SetParent(_root.transform);
            _restarts = 0;
            _loop.RestartAction = () => _restarts++;
            _loop.Begin(_player, _hud);
            _supplies = new GameObject("Supplies").AddComponent<SupplyScreen>();
            _supplies.transform.SetParent(_root.transform);
            _ending = new GameObject("Ending").AddComponent<EndingScreen>();
            _ending.transform.SetParent(_root.transform);
            _shotgun = ScriptableObject.CreateInstance<WeaponTuning>();
            _shotgun.displayName = "산탄총";
            var cacheTemplate = WeaponCacheTests.MakeCache(_root.transform, new Vector3(900f, 0f, -900f));
            cacheTemplate.gameObject.SetActive(false);
            var recordTemplate = MakeRecordTemplate(_root.transform);
            _bossTuning = ScriptableObject.CreateInstance<BossTuning>();
            _bossTuning.maxHealth = 50;
            _bossTuning.moveSpeed = 0f;
            _bossTuning.slamRange = 0f;                      // 검사의 보스는 공격하지 않는다
            _bossTuning.volleyRange = 0f;
            _bossTuning.sampleValue = 50;
            var nestCore = MakeNestCore(_root.transform, _bossTuning);

            var holder = new GameObject("Run");
            holder.SetActive(false);
            holder.transform.SetParent(_root.transform);
            _director = holder.AddComponent<RunDirector>();
            TestRig.SetField(_director, "player", _player);
            TestRig.SetField(_director, "hud", _hud);
            TestRig.SetField(_director, "loop", _loop);
            TestRig.SetField(_director, "supplies", _supplies);
            TestRig.SetField(_director, "ending", _ending);
            TestRig.SetField(_director, "shotgun", _shotgun);
            TestRig.SetField(_director, "cachePrefab", cacheTemplate);
            TestRig.SetField(_director, "recordPrefab", recordTemplate);
            TestRig.SetField(_director, "shapes", shapes);
            TestRig.SetField(_director, "nestCore", nestCore);
            TestRig.SetField(_director, "encounterTuning", _tuning);
            TestRig.SetField(_director, "roster", _roster);
            TestRig.SetField(_director, "zonesPerRun", Zones);
            TestRig.SetField(_director, "autoStart", false);
            holder.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);   // 판이 만든 구역은 RunDirector 아래에 있어 함께 사라진다
            Time.timeScale = 1f;
            Object.Destroy(_tuning);
            Object.Destroy(_roster);
            Object.Destroy(_swarmer);
            Object.Destroy(_shotgun);
            Object.Destroy(_bossTuning);
            RunHandoff.LastResult = null;
        }

        void MovePlayer(Vector3 position)
        {
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = position;
            controller.enabled = true;
        }

        // 구역의 시작 감지 상자(입구 안 3~5m)로 옮긴다.
        IEnumerator Enter(ZoneLayout zone)
        {
            MovePlayer(zone.Entry.position + new Vector3(0f, 0.1f, 4f));
            yield return new WaitForSeconds(0.2f);
        }

        // 적을 모두 처치하고, 보급품 카드가 뜨면 chooseSupply일 때 첫 카드를 고른다.
        IEnumerator ClearCurrentZone(bool chooseSupply = true)
        {
            var encounter = _director.CurrentZone.Encounter;
            float end = Time.realtimeSinceStartup + 5f;
            while (!encounter.IsCleared && Time.realtimeSinceStartup < end)
            {
                foreach (var enemy in new List<Enemy>(encounter.Enemies)) enemy.GetComponent<Damageable>().ApplyDamage(100000);
                yield return null;
            }
            yield return null;
            if (chooseSupply && _supplies.IsOpen) _supplies.Choose(0);
        }

        IEnumerator PlayZones()
        {
            yield return Enter(_director.CurrentZone);
            yield return ClearCurrentZone();
            for (int depth = 2; depth <= Zones; depth++)
            {
                yield return Enter(_director.NextZone);
                yield return ClearCurrentZone();
            }
        }

        // 구역을 모두 정리하고 둥지 중심에 들어가 보스를 쓰러뜨린다.
        IEnumerator PlayWholeRun()
        {
            yield return PlayZones();
            yield return Enter(_director.NextZone);
            yield return KillBoss();
        }

        IEnumerator KillBoss()
        {
            var fight = _director.CurrentZone.GetComponent<BossFight>();
            float end = Time.realtimeSinceStartup + 5f;
            while (fight.Boss == null && Time.realtimeSinceStartup < end) yield return null;
            fight.Boss.GetComponent<Damageable>().ApplyDamage(100000);
            while (!_director.IsComplete && Time.realtimeSinceStartup < end) yield return null;
        }

        // 검사용 둥지 중심: 검사 구역에 보스전(체력이 적고 공격하지 않는 보스, 출현 지점이 둥지 구멍)을 붙인 것.
        internal static ZoneLayout MakeNestCore(Transform parent, BossTuning tuning)
        {
            var core = TestRig.MakeZone(parent);
            core.name = "Nest Core";
            var bossTemplate = new GameObject("Boss Template");
            bossTemplate.SetActive(false);
            bossTemplate.transform.SetParent(parent);
            bossTemplate.transform.position = new Vector3(-900f, 0f, -900f);
            var capsule = bossTemplate.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 2f, 0f);
            capsule.height = 4f;
            capsule.radius = 1.2f;
            var boss = bossTemplate.AddComponent<EnemyBoss>();
            var spawn = new GameObject("Boss Spawn").transform;
            spawn.SetParent(core.transform, false);
            spawn.localPosition = new Vector3(0f, 0f, 20f);
            var fight = core.gameObject.AddComponent<BossFight>();
            TestRig.SetField(fight, "bossPrefab", boss);
            TestRig.SetField(fight, "tuning", tuning);
            TestRig.SetField(fight, "bossSpawn", spawn);
            TestRig.SetField(fight, "nestHoles", core.SpawnPoints);
            return core;
        }

        // 3구역짜리 판에서 산탄총 상자가 2번째 구역에 놓이는 시드.
        static int SeedWithShotgunAt(int depth)
        {
            for (int seed = 1; ; seed++)
                if (RunPlan.Create(seed, 3, Zones).ShotgunDepth == depth) return seed;
        }

        static WeaponCache[] Caches(ZoneLayout zone) => zone.GetComponentsInChildren<WeaponCache>();

        static string ShapeName(ZoneLayout zone) => zone.name.Replace("(Clone)", "");

        [UnityTest]
        public IEnumerator First_zone_is_placed_and_the_player_starts_inside_its_entry()
        {
            _director.Begin(1);
            yield return new WaitForSeconds(0.5f);
            var zone = _director.CurrentZone;
            Assert.IsNotNull(zone);
            Assert.AreEqual(1, _director.Depth);
            Assert.AreEqual("Shape " + _director.Plan.ZoneOrder[0], ShapeName(zone));
            Assert.Less(Vector3.Distance(_player.transform.position, zone.PlayerStart.position), 0.2f);
            Assert.IsFalse(zone.EntryDoor.IsOpen);                 // 첫 구역의 등 뒤는 막혀 있다(밖으로 떨어지지 않게)
            Assert.AreEqual(0, zone.Encounter.Wave);                // 안쪽으로 걸어 들어가야 시작한다
            Assert.AreEqual("구역 1 / 3", _hud.ZoneText);
            Assert.AreEqual(0, _hud.ZonePipsLit);
        }

        [UnityTest]
        public IEnumerator Clearing_a_zone_opens_the_exit_and_attaches_the_next_zone()
        {
            var cleared = new List<int>();
            _director.ZoneCleared += depth => cleared.Add(depth);
            _director.Begin(1);
            yield return null;
            var zone = _director.CurrentZone;
            yield return Enter(zone);
            Assert.AreEqual(1, zone.Encounter.Wave);
            Assert.IsFalse(zone.ExitDoor.IsOpen);
            Assert.IsNull(_director.NextZone);
            yield return ClearCurrentZone();

            Assert.IsTrue(zone.ExitDoor.IsOpen);
            CollectionAssert.AreEqual(new[] { 1 }, cleared);
            var next = _director.NextZone;
            Assert.IsNotNull(next);
            Assert.AreEqual("Shape " + _director.Plan.ZoneOrder[1], ShapeName(next));
            Assert.Less(Vector3.Distance(next.Entry.position, zone.Exit.position), 0.01f);   // 통로 끝에 입구를 맞춘다
            Assert.IsFalse(zone.transform.Find("Corridor Cap").gameObject.activeSelf);       // 통로 끝이 뚫린다
            Assert.IsTrue(next.EntryDoor.IsOpen);
            Assert.IsTrue(NavMesh.SamplePosition(next.SpawnPoints[0].position, out _, 1f, NavMesh.AllAreas));   // 새 자리에 지도가 있다
            Assert.AreEqual(1, _director.Depth);
            Assert.AreEqual(1, _hud.ZonePipsLit);
        }

        // 미니맵은 판 시작에 첫 구역을, 다음 구역에 들어가면 그 구역을 그린다.
        [UnityTest]
        public IEnumerator Minimap_follows_the_current_zone()
        {
            _director.Begin(1);
            yield return null;
            var first = _director.CurrentZone;
            Assert.AreEqual(ZoneMap.Footprints(first).Count, _hud.MinimapWallCount);
            yield return Enter(first);
            yield return ClearCurrentZone();
            var next = _director.NextZone;
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);       // 다음 구역만 기둥이 하나 더 있다
            pillar.transform.SetParent(next.transform, false);
            pillar.transform.localPosition = new Vector3(3f, 1.5f, 6f);
            pillar.transform.localScale = new Vector3(1f, 3f, 1f);
            int nextWalls = ZoneMap.Footprints(next).Count;
            Assert.AreNotEqual(nextWalls, _hud.MinimapWallCount);
            yield return Enter(next);
            Assert.AreEqual(nextWalls, _hud.MinimapWallCount);
        }

        [UnityTest]
        public IEnumerator Entering_the_next_zone_locks_behind_and_removes_the_previous()
        {
            var started = new List<int>();
            _director.ZoneStarted += depth => started.Add(depth);
            _director.Begin(1);
            yield return null;
            var first = _director.CurrentZone;
            yield return Enter(first);
            yield return ClearCurrentZone();
            var next = _director.NextZone;

            // 문턱을 막 넘은 자리(입구 안 1m)에서는 아직 닫히지 않는다(문에 끼지 않게)
            MovePlayer(next.Entry.position + new Vector3(0f, 0.1f, 1f));
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(next.EntryDoor.IsOpen);
            Assert.AreEqual(1, _director.Depth);

            yield return Enter(next);
            Assert.AreSame(next, _director.CurrentZone);
            Assert.IsNull(_director.NextZone);
            Assert.AreEqual(2, _director.Depth);
            Assert.IsFalse(next.EntryDoor.IsOpen);
            Assert.AreEqual(1, next.Encounter.Wave);
            CollectionAssert.AreEqual(new[] { 1, 2 }, started);
            Assert.AreEqual("구역 2 / 3", _hud.ZoneText);
            Assert.AreEqual(1, _hud.ZonePipsLit);
            yield return new WaitForSeconds(0.6f);                  // 뒤 문이 다 닫힌 뒤 앞 구역이 사라진다
            Assert.IsTrue(first == null);
        }

        [UnityTest]
        public IEnumerator Killing_the_boss_completes_the_run_and_keeps_the_time()
        {
            int completed = 0;
            _director.RunCompleted += () => completed++;
            _director.Begin(1);
            yield return null;
            yield return PlayWholeRun();

            Assert.IsTrue(_director.IsComplete);
            Assert.AreEqual(1, completed);
            Assert.AreEqual(Zones + 1, _director.Depth);             // 둥지 중심
            Assert.IsNull(_director.NextZone);                       // 둥지 중심 뒤에는 붙지 않는다
            Assert.IsFalse(_director.CurrentZone.ExitDoor.IsOpen);
            Assert.IsFalse(_player.ControlEnabled);
            Assert.AreEqual("구역 3 / 3", _hud.ZoneText);
            Assert.AreEqual(3, _hud.ZonePipsLit);
            float elapsed = _director.Elapsed;
            Assert.Greater(elapsed, 0.5f);
            Assert.AreEqual(Zones + 1, _director.ZoneSeconds.Count);         // 앞 구역을 정리한 때부터 이번 구역을 정리한 때까지(둥지 중심 포함)
            float sum = 0f;
            foreach (float seconds in _director.ZoneSeconds) { Assert.Greater(seconds, 0f); sum += seconds; }
            Assert.AreEqual(elapsed, sum, 0.01f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(elapsed, _director.Elapsed);            // 끝난 뒤에는 시간이 멈춘다
        }

        [UnityTest]
        public IEnumerator Clearing_a_zone_offers_supplies_and_choosing_opens_the_exit()
        {
            _director.Begin(1);
            yield return null;
            var zone = _director.CurrentZone;
            yield return Enter(zone);
            yield return ClearCurrentZone(chooseSupply: false);

            Assert.IsTrue(_supplies.IsOpen);
            Assert.AreEqual(3, _supplies.OptionCount);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsFalse(_player.ControlEnabled);
            Assert.IsFalse(zone.ExitDoor.IsOpen);                    // 고르기 전에는 닫혀 있다
            Assert.IsNotNull(_director.NextZone);

            string title = _supplies.OptionTitle(1);
            _supplies.Choose(1);
            var chosen = UpgradeCatalog.All[0];
            foreach (var upgrade in UpgradeCatalog.All) if (upgrade.Title == title) chosen = upgrade;
            Assert.AreEqual(1, _player.Stats.Count(chosen.Id));
            Assert.IsTrue(zone.ExitDoor.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(_player.ControlEnabled);
        }

        [UnityTest]
        public IEnumerator First_aid_heals_when_the_zone_is_cleared()
        {
            _director.Begin(1);
            yield return null;
            _player.Stats.Apply(UpgradeId.FirstAid);
            _player.Body.ApplyDamage(60);
            yield return Enter(_director.CurrentZone);
            yield return ClearCurrentZone(chooseSupply: false);
            Assert.AreEqual(70, _player.Body.Health.Current);        // 40 + 최대 체력 100의 30%
        }

        [UnityTest]
        public IEnumerator Zone_cleared_after_death_does_not_open_supplies()
        {
            _director.Begin(1);
            yield return null;
            var zone = _director.CurrentZone;
            yield return Enter(zone);
            _player.Body.ApplyDamage(100000);                         // 마지막 적과 함께 쓰러짐
            yield return ClearCurrentZone(chooseSupply: false);       // 쓰러진 뒤에는 구역 전투가 멈춰 정리되지 않는다
            Assert.IsFalse(_supplies.IsOpen);
            Assert.IsFalse(zone.ExitDoor.IsOpen);
            Assert.IsNull(_director.NextZone);
            Assert.AreEqual(1f, Time.timeScale);
            yield return new WaitForSeconds(2.2f);
            Assert.AreEqual(1, _restarts);                           // 다시 시작만 한 번
        }

        [UnityTest]
        public IEnumerator Death_while_choosing_closes_the_supplies_and_restarts_once()
        {
            _director.Begin(1);
            yield return null;
            var zone = _director.CurrentZone;
            yield return Enter(zone);
            yield return ClearCurrentZone(chooseSupply: false);
            Assert.IsTrue(_supplies.IsOpen);
            _player.Body.ApplyDamage(100000);                         // 카드가 뜬 프레임에 날아오던 점액에 맞음
            Assert.IsFalse(_supplies.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(zone.ExitDoor.IsOpen);
            Assert.AreEqual(0, _player.Stats.Owned.Count);
            yield return new WaitForSeconds(2.2f);
            Assert.AreEqual(1, _restarts);
            Assert.IsFalse(_player.ControlEnabled);
        }

        [UnityTest]
        public IEnumerator Cache_is_placed_in_the_planned_zone_only()
        {
            _director.Begin(SeedWithShotgunAt(2));
            yield return null;
            Assert.AreEqual(0, Caches(_director.CurrentZone).Length);    // 1번째 구역에는 없다
            Assert.AreEqual(0, _hud.RadarMarkerCount);
            yield return Enter(_director.CurrentZone);
            yield return ClearCurrentZone();

            var next = _director.NextZone;
            var caches = Caches(next);
            Assert.AreEqual(1, caches.Length);
            var spot = next.WeaponSpots[_director.Plan.WeaponSpotPick(2, next.WeaponSpots.Length)];
            Assert.Less(Vector3.Distance(caches[0].transform.position, spot.position), 0.01f);
            yield return null;
            Assert.AreEqual(1, _hud.RadarMarkerCount);

            MovePlayer(spot.position + new Vector3(0f, 0.1f, 0f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(2, _player.Weapon.Slots.Count);
            Assert.AreSame(_shotgun, _player.Weapon.Current.Tuning);
            Assert.IsTrue(_hud.NoticeVisible);
            Assert.AreEqual("산탄총 획득", _hud.NoticeText);
            Assert.AreEqual(0, _hud.RadarMarkerCount);
        }

        [UnityTest]
        public IEnumerator No_cache_for_a_weapon_already_owned()
        {
            _player.Weapon.Give(_shotgun);
            _director.Begin(SeedWithShotgunAt(2));
            yield return null;
            yield return Enter(_director.CurrentZone);
            yield return ClearCurrentZone();
            Assert.AreEqual(0, Caches(_director.NextZone).Length);
        }

        [UnityTest]
        public IEnumerator Damage_after_the_run_is_complete_does_not_end_it()
        {
            _director.Begin(1);
            yield return null;
            yield return PlayWholeRun();
            Assert.IsTrue(_director.IsComplete);
            int health = _player.Body.Health.Current;
            _player.Body.ApplyDamage(100000);                         // 마지막 점액 생물이 죽기 전에 뱉은 점액
            Assert.AreEqual(health, _player.Body.Health.Current);
            yield return new WaitForSeconds(2.2f);
            Assert.AreEqual(0, _restarts);                           // 엔딩이 이어진다(수송선으로 바로 가지 않는다)
            Assert.IsTrue(_director.IsComplete);
            Assert.IsFalse(_hud.DeathMessageVisible);
        }

        // ── 3단계: 샘플과 판의 결과 ──

        [UnityTest]
        public IEnumerator Kills_and_clears_add_samples()
        {
            _swarmer.sampleValue = 1;
            _tuning.zoneClearSamples = 5;
            _director.Begin(1);
            yield return null;
            Assert.AreEqual(0, _director.Samples);
            int kills = 0;
            _director.CurrentZone.Encounter.EnemyKilled += _ => kills++;
            yield return Enter(_director.CurrentZone);
            yield return ClearCurrentZone();
            Assert.Greater(kills, 0);
            Assert.AreEqual(kills * 1 + 5, _director.Samples);
            Assert.AreEqual("샘플 " + _director.Samples, _hud.SamplesText);
        }

        [UnityTest]
        public IEnumerator Death_records_the_run_once()
        {
            var finished = new List<RunResult>();
            _director.RunFinished += result => finished.Add(result);
            _director.Begin(1);
            yield return null;
            yield return Enter(_director.CurrentZone);
            _player.Body.ApplyDamage(100000);
            yield return null;
            Assert.AreEqual(1, finished.Count);
            var result = _director.Result;
            Assert.AreSame(result, finished[0]);
            Assert.IsFalse(result.Won);
            Assert.AreEqual(1, result.Depth);
            Assert.AreEqual(_director.Samples, result.Samples);
            Assert.AreEqual(1, _director.Progress.Sorties);
            Assert.AreEqual(_director.Samples, _director.Progress.Samples);
            Assert.AreSame(result, RunHandoff.LastResult);
            _player.Body.ApplyDamage(100000);
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(1, finished.Count);
            Assert.AreEqual(1, _director.Progress.Sorties);
        }

        [UnityTest]
        public IEnumerator Clearing_the_last_zone_is_not_yet_a_win()
        {
            _director.Begin(1);
            yield return null;
            yield return Enter(_director.CurrentZone);
            yield return ClearCurrentZone();
            for (int depth = 2; depth <= Zones; depth++)
            {
                yield return Enter(_director.NextZone);
                yield return ClearCurrentZone(chooseSupply: depth < Zones);
            }
            Assert.IsNull(_director.Result);
            Assert.IsFalse(_director.IsComplete);
            Assert.IsTrue(_supplies.IsOpen);                         // 마지막 구역 뒤에도 카드를 고른다
        }

        // 판이 도는 동안 다른 쪽(에디터의 ▶ ↔ 만든 앱)이 장비를 사서 저장했으면, 판이 끝나며 그 구매를 지우지 않는다(2026-12-20).
        [UnityTest]
        public IEnumerator Run_end_keeps_what_was_bought_elsewhere_during_the_run()
        {
            string folder = System.IO.Path.Combine(Application.temporaryCachePath, "run-merge-" + System.Guid.NewGuid().ToString("N"));
            string path = System.IO.Path.Combine(folder, SaveStore.FileName);
            try
            {
                var store = new SaveStore(path);
                store.Save(Progress.FromData(new ProgressData { samples = 300, sorties = 5 }));
                _director.Store = store;
                _director.Begin(1, store.Load());
                yield return null;
                var elsewhere = new SaveStore(path);
                var theirs = elsewhere.Load();
                Assert.IsTrue(theirs.TryUnlock(UnlockId.CarryShotgun));
                elsewhere.SaveChanges(theirs);

                _player.Body.ApplyDamage(100000);
                yield return null;
                var saved = new SaveStore(path).Load();
                Assert.AreEqual(1, saved.Level(UnlockId.CarryShotgun), "판 도중에 다른 쪽에서 산 장비가 남는다");
                Assert.AreEqual(6, saved.Sorties);
            }
            finally
            {
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Run_with_a_store_saves_the_result()
        {
            Assert.IsNull(_director.Store);                          // 검사의 판은 Jay의 저장 파일을 쓰지 않는다
            string folder = System.IO.Path.Combine(Application.temporaryCachePath, "run-save-" + System.Guid.NewGuid().ToString("N"));
            string path = System.IO.Path.Combine(folder, SaveStore.FileName);
            try
            {
                _director.Store = new SaveStore(path);
                _director.Begin(1);
                yield return null;
                _player.Body.ApplyDamage(100000);
                yield return null;
                Assert.IsTrue(System.IO.File.Exists(path));
                Assert.AreEqual(1, new SaveStore(path).Load().Sorties);
            }
            finally
            {
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        // 멈춤 메뉴의 "수송선으로(이번 판 포기)": 전사와 같게 결과를 남기고(철수로 표시) 수송선으로 간다.
        [UnityTest]
        public IEnumerator Abandon_counts_as_a_retreat()
        {
            _director.Begin(1);
            yield return null;
            _director.Abandon();
            Assert.IsNotNull(_director.Result);
            Assert.IsTrue(_director.Result.Abandoned);
            Assert.IsFalse(_director.Result.Won);
            Assert.AreEqual(1, _director.Progress.Sorties);
            Assert.AreEqual(1, _restarts);
        }

        [UnityTest]
        public IEnumerator Abandon_twice_records_once()
        {
            int finished = 0;
            _director.RunFinished += _ => finished++;
            _director.Begin(1);
            yield return null;
            _director.Abandon();
            _director.Abandon();
            Assert.AreEqual(1, _director.Progress.Sorties);
            Assert.AreEqual(1, finished);
        }

        // 전사 직후(수송선으로 넘어가기 전) 게임을 꺼도 판이 두 번 기록되지 않는다.
        [UnityTest]
        public IEnumerator Quit_after_the_run_ended_records_nothing_more()
        {
            _director.Begin(1);
            yield return null;
            _player.Body.ApplyDamage(100000);
            yield return null;
            _director.SaveAsAbandoned();
            Assert.IsFalse(_director.Result.Abandoned);
            Assert.AreEqual(1, _director.Progress.Sorties);
        }

        [Test]
        public void Quit_before_the_run_began_does_nothing()
        {
            _director.SaveAsAbandoned();
            Assert.IsNull(_director.Result);
        }

        // 판이 끝나면 저장 파일 옆의 runs.log에 한 줄을 덧붙인다.
        [UnityTest]
        public IEnumerator Run_end_appends_one_log_line()
        {
            string folder = System.IO.Path.Combine(Application.temporaryCachePath, "run-log-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                _director.Store = new SaveStore(System.IO.Path.Combine(folder, SaveStore.FileName));
                _director.Begin(1);
                yield return null;
                _player.Body.ApplyDamage(100000);
                yield return null;
                var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(folder, RunLog.FileName));
                Assert.AreEqual(1, lines.Length);
                StringAssert.Contains("\t전사\t구역 1\t", lines[0]);
            }
            finally
            {
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        // 멈춤 메뉴에서 수송선으로: 시간을 되돌린 뒤 철수로 끝내고 수송선으로 간다.
        [UnityTest]
        public IEnumerator Abandon_from_pause_restores_time_and_retreats()
        {
            var pause = PauseMenuTests.MakePause(_root.transform, _player, null, null, _director, null);
            _director.Begin(1);
            yield return null;
            pause.Open();
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(pause.AbandonVisible);
            pause.Choose(PauseMenu.Choice.Abandon);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(_director.Result.Abandoned);
            Assert.AreEqual(1, _restarts);
        }

        [UnityTest]
        public IEnumerator Quit_in_a_run_saves_first()
        {
            var pause = PauseMenuTests.MakePause(_root.transform, _player, null, null, _director, null);
            int quits = 0;
            pause.QuitAction = () => quits++;
            _director.Begin(1);
            yield return null;
            pause.Open();
            pause.Choose(PauseMenu.Choice.Quit);
            Assert.IsTrue(_director.Result.Abandoned);
            Assert.AreEqual(1, quits);
            Assert.AreEqual(0, _restarts);
        }

        // 구역을 정리할 때마다 수류탄 하나를 받는다(최대 4개).
        [UnityTest]
        public IEnumerator Clearing_a_zone_adds_a_grenade()
        {
            _director.Begin(1);
            yield return null;
            _player.Weapon.AddGrenades(-1);
            Assert.AreEqual(1, _player.Weapon.Grenades);
            yield return Enter(_director.CurrentZone);
            yield return ClearCurrentZone();
            Assert.AreEqual(2, _player.Weapon.Grenades);
        }

        // 칼을 든 채 판이 끝나도 판 기록은 지금처럼 나오고, 무기 칸에는 총만 적힌다.
        [UnityTest]
        public IEnumerator Run_log_lists_guns_only()
        {
            var knife = ScriptableObject.CreateInstance<WeaponTuning>();
            knife.name = "Knife";
            knife.kind = WeaponKind.Melee;
            TestRig.SetField(_player.Weapon, "knife", knife);
            string folder = System.IO.Path.Combine(Application.temporaryCachePath, "run-log-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                _director.Store = new SaveStore(System.IO.Path.Combine(folder, SaveStore.FileName));
                _director.Begin(1);
                yield return null;
                _player.Weapon.EquipKnife();
                yield return null;
                _player.Body.ApplyDamage(100000);
                yield return null;
                var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(folder, RunLog.FileName));
                Assert.AreEqual(1, lines.Length);
                StringAssert.DoesNotContain("Knife", lines[0]);
                StringAssert.Contains("\t무기 ", lines[0]);
            }
            finally
            {
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
                Object.Destroy(knife);
            }
        }

        [Test]
        public void Last_result_is_reset_when_play_starts()
        {
            RunHandoff.LastResult = new RunResult();
            RunHandoff.ResetOnPlay();
            Assert.IsNull(RunHandoff.LastResult);
        }

        // ── 3단계: 장비 해금이 판에 주는 것 ──

        static Progress WithUnlocks(params UnlockId[] unlocks)
        {
            var levels = new int[UnlockCatalog.All.Count];
            foreach (var id in unlocks) levels[(int)id]++;
            return Progress.FromData(new ProgressData { unlockLevels = levels });
        }

        [UnityTest]
        public IEnumerator Loadout_raises_health_and_dash()
        {
            _director.Begin(1, WithUnlocks(UnlockId.ArmoredVest, UnlockId.ArmoredVest, UnlockId.AuxThruster));
            yield return null;
            Assert.AreEqual(140, _player.Body.Health.Max);
            Assert.AreEqual(140, _player.Body.Health.Current);
            Assert.AreEqual(3, _player.Motor.Dash.Max);
            Assert.AreEqual(3, _player.Motor.Dash.Available);
            _player.Stats.Apply(UpgradeId.Exoskeleton);              // 판 안의 강화와 더한다
            Assert.AreEqual(165, _player.Body.Health.Max);
            _player.Stats.Apply(UpgradeId.ExtraThruster);
            Assert.AreEqual(4, _player.Motor.Dash.Max);
        }

        [UnityTest]
        public IEnumerator Carried_weapons_start_in_hand_and_get_no_cache()
        {
            _director.Begin(SeedWithShotgunAt(2), WithUnlocks(UnlockId.CarryShotgun));
            yield return null;
            Assert.AreEqual(2, _player.Weapon.Slots.Count);
            Assert.AreSame(_shotgun, _player.Weapon.Slots[1].Tuning);
            Assert.AreEqual(0, _player.Weapon.CurrentIndex);          // 소총을 손에 들고 시작
            yield return Enter(_director.CurrentZone);
            yield return ClearCurrentZone();
            Assert.AreEqual(0, Caches(_director.NextZone).Length);   // 산탄총 구역이어도 상자가 없다
        }

        [UnityTest]
        public IEnumerator Advance_supply_offers_cards_before_the_first_zone()
        {
            _director.Begin(1, WithUnlocks(UnlockId.AdvanceSupply));
            yield return null;
            Assert.IsTrue(_supplies.IsOpen);
            Assert.IsFalse(_player.ControlEnabled);
            _supplies.Choose(0);
            yield return null;
            Assert.AreEqual(1, _player.Stats.Owned.Count);
            Assert.IsTrue(_player.ControlEnabled);
            Assert.IsFalse(_director.CurrentZone.EntryDoor.IsOpen);
            Assert.IsFalse(_director.CurrentZone.ExitDoor.IsOpen);
            Assert.IsNull(_director.NextZone);
        }

        // 강하 장면이 있으면 선발 보급 카드는 장면이 끝난 뒤에 뜬다(장면을 넘기는 클릭·숫자 키가 보이지 않는 카드를 고르지 않게).
        [UnityTest]
        public IEnumerator Advance_supply_waits_for_the_drop()
        {
            var holder = new GameObject("Drop");
            holder.SetActive(false);
            holder.transform.SetParent(_root.transform);
            var drop = holder.AddComponent<DropSequence>();
            TestRig.SetField(drop, "player", _player);
            holder.SetActive(true);
            TestRig.SetField(_director, "drop", drop);
            _director.Begin(1, WithUnlocks(UnlockId.AdvanceSupply));
            yield return null;
            Assert.IsTrue(drop.Playing);
            Assert.IsFalse(_supplies.IsOpen);
            drop.Skip();
            float end = Time.realtimeSinceStartup + 1f;
            while (drop.Playing && Time.realtimeSinceStartup < end) yield return null;
            yield return null;
            Assert.IsFalse(drop.Playing);
            Assert.IsTrue(_supplies.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsFalse(_player.ControlEnabled);
            _supplies.Choose(0);
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(_player.ControlEnabled);
        }

        [UnityTest]
        public IEnumerator Reroll_draws_new_cards_once()
        {
            _director.Begin(1, WithUnlocks(UnlockId.Resupply));
            yield return null;
            yield return Enter(_director.CurrentZone);
            yield return ClearCurrentZone(chooseSupply: false);
            Assert.IsTrue(_supplies.IsOpen);
            Assert.IsTrue(_supplies.RerollVisible);
            var before = new List<string>();
            for (int i = 0; i < _supplies.OptionCount; i++) before.Add(_supplies.OptionTitle(i));
            yield return new WaitForSecondsRealtime(0.5f);
            _supplies.Reroll();
            Assert.IsTrue(_supplies.IsOpen);
            Assert.AreEqual(3, _supplies.OptionCount);
            for (int i = 0; i < _supplies.OptionCount; i++) CollectionAssert.DoesNotContain(before, _supplies.OptionTitle(i));
            Assert.IsFalse(_supplies.RerollVisible);
            var after = _supplies.OptionTitle(0);
            yield return new WaitForSecondsRealtime(0.5f);
            _supplies.Reroll();
            Assert.AreEqual(after, _supplies.OptionTitle(0));        // 판마다 한 번
            _supplies.Choose(0);
            Assert.IsTrue(_director.CurrentZone.ExitDoor.IsOpen);
        }

        // ── 3단계: 기록 조각 ──

        internal static RecordPickup MakeRecordTemplate(Transform parent)
        {
            var record = new GameObject("Record Template");
            record.transform.SetParent(parent);
            record.transform.position = new Vector3(-900f, 0f, 900f);
            var box = record.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.6f, 2f, 1.6f);
            box.center = new Vector3(0f, 1f, 0f);
            record.AddComponent<Rigidbody>().isKinematic = true;
            var pickup = record.AddComponent<RecordPickup>();
            record.SetActive(false);
            return pickup;
        }

        // 3구역짜리 판에서 첫 구역에 기록이 놓이는 시드.
        static int SeedWithRecordAtFirstZone()
        {
            for (int seed = 1; seed <= 1000; seed++)
            {
                var depths = RunPlan.Create(seed, 3, Zones).RecordDepths(2);
                if (depths.Count > 0 && depths[0] == 1) return seed;
            }
            Assert.Fail("첫 구역에 기록이 놓이는 시드가 없다");
            return 0;
        }

        [UnityTest]
        public IEnumerator Records_are_placed_picked_and_saved_when_the_run_ends()
        {
            _director.Begin(SeedWithRecordAtFirstZone());
            yield return null;
            var pickups = _director.CurrentZone.GetComponentsInChildren<RecordPickup>();
            Assert.AreEqual(1, pickups.Length);
            Assert.AreEqual(1, pickups[0].RecordId);                  // 얕은 깊이에 번호가 앞선 기록
            yield return null;
            Assert.AreEqual(1, _hud.RecordMarkerCount);
            MovePlayer(pickups[0].transform.position + Vector3.up * 0.1f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(pickups[0] == null);
            Assert.AreEqual("기록 발견: " + Story.Records[0].Title, _hud.NoticeText);
            Assert.AreEqual(0, _hud.RecordMarkerCount);
            Assert.AreEqual(0, _director.Progress.FoundRecords.Count);   // 판 도중에는 진행에 더하지 않는다
            _player.Body.ApplyDamage(100000);
            yield return null;
            CollectionAssert.AreEqual(new[] { 1 }, _director.Result.Records);
            CollectionAssert.Contains(_director.Progress.FoundRecords, 1);
        }

        [UnityTest]
        public IEnumerator No_records_once_all_are_found()
        {
            var all = Progress.FromData(new ProgressData { foundRecords = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 } });
            _director.Begin(SeedWithRecordAtFirstZone(), all);
            yield return null;
            Assert.AreEqual(0, _director.CurrentZone.GetComponentsInChildren<RecordPickup>().Length);
        }

        // ── 3단계: 둥지 중심과 보스전 ──

        [UnityTest]
        public IEnumerator After_the_last_zone_a_card_then_the_nest_core()
        {
            _director.Begin(1);
            yield return null;
            yield return Enter(_director.CurrentZone);
            yield return ClearCurrentZone();
            for (int depth = 2; depth <= Zones; depth++)
            {
                yield return Enter(_director.NextZone);
                yield return ClearCurrentZone(chooseSupply: depth < Zones);
            }
            Assert.IsTrue(_supplies.IsOpen);
            Assert.IsNotNull(_director.NextZone);
            Assert.IsNotNull(_director.NextZone.GetComponent<BossFight>());
            Assert.IsFalse(_director.CurrentZone.ExitDoor.IsOpen);
            _supplies.Choose(0);
            Assert.IsTrue(_director.CurrentZone.ExitDoor.IsOpen);
        }

        [UnityTest]
        public IEnumerator Entering_the_nest_core_starts_the_boss_fight()
        {
            _director.Begin(1);
            yield return null;
            yield return PlayZones();
            var core = _director.NextZone;
            Assert.IsFalse(_director.InBossFight);
            yield return Enter(core);
            Assert.AreSame(core, _director.CurrentZone);
            Assert.AreEqual(Zones + 1, _director.Depth);
            Assert.IsFalse(core.EntryDoor.IsOpen);
            Assert.IsTrue(_director.InBossFight);
            Assert.IsNotNull(core.GetComponent<BossFight>().Boss);
            Assert.IsTrue(_hud.BossVisible);
            Assert.AreEqual("둥지 여왕", _hud.BossName);
            Assert.AreEqual(1f, _hud.BossFill, 0.01f);
            Assert.IsFalse(_hud.ZoneVisible);
        }

        [UnityTest]
        public IEnumerator Killing_the_boss_wins_the_run()
        {
            _director.Begin(1);
            yield return null;
            yield return PlayZones();
            yield return Enter(_director.NextZone);
            int before = _director.Samples;
            yield return KillBoss();
            Assert.IsNotNull(_director.Result);
            Assert.IsTrue(_director.Result.Won);
            Assert.IsTrue(_director.Result.AtNestCore);
            Assert.AreEqual(Zones + 1, _director.Result.Depth);
            Assert.AreEqual(before + 50 + 5, _director.Samples);    // 보스 50 + 둥지 중심 정리 5
        }

        [UnityTest]
        public IEnumerator Boss_and_player_dying_together_finish_once()
        {
            int finished = 0;
            _director.RunFinished += _ => finished++;
            _director.Begin(1);
            yield return null;
            yield return PlayZones();
            yield return Enter(_director.NextZone);
            var fight = _director.CurrentZone.GetComponent<BossFight>();
            fight.Boss.GetComponent<Damageable>().ApplyDamage(100000);
            _player.Body.ApplyDamage(100000);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, finished);
        }

        // ── 3단계: 엔딩 ──

        [UnityTest]
        public IEnumerator Winning_shows_the_ending_then_goes_to_the_ship()
        {
            _director.Begin(1);
            yield return null;
            yield return PlayWholeRun();
            Assert.IsTrue(_director.Progress.EndingSeen);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(_ending.IsOpen);                          // 쓰러뜨린 뒤 2초 정적
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(_ending.IsOpen);
            Assert.AreEqual(Story.EndingPages.Count + Story.CreditPages.Count + 1, _ending.PageCount);   // 엔딩 글 + 제작진 두 장 + 판 기록
            Assert.AreEqual(Story.EndingPages[0], _ending.PageText);
            for (int page = 0; page < _ending.PageCount; page++)
            {
                yield return new WaitForSecondsRealtime(1.1f);
                if (page == _ending.PageCount - 1) StringAssert.Contains("둥지 중심", _ending.PageText);   // 마지막 장은 판 기록
                _ending.Advance();
            }
            Assert.IsFalse(_ending.IsOpen);
            Assert.AreEqual(1, _restarts);                           // 수송선으로
        }

        [UnityTest]
        public IEnumerator Run_plays_combat_and_the_ending_switches()
        {
            MusicTests.MakeMusic();
            try
            {
                _director.Begin(1);
                yield return null;
                Assert.AreEqual(MusicTrack.Combat, MusicPlayer.Current);
                yield return PlayWholeRun();
                Assert.AreEqual(MusicTrack.None, MusicPlayer.Current);              // 쓰러뜨린 뒤 2초 정적: 음악도 멎는다
                yield return new WaitForSeconds(2.2f);
                Assert.IsTrue(_ending.IsOpen);
                Assert.AreEqual(MusicTrack.Ending, MusicPlayer.Current);
            }
            finally
            {
                MusicTests.ClearMusic();
            }
        }

        // ── 3단계 최종 검토에서 고친 것 ──

        [UnityTest]
        public IEnumerator Damage_right_after_the_boss_falls_is_ignored()
        {
            _director.Begin(1);
            yield return null;
            yield return PlayZones();
            yield return Enter(_director.NextZone);
            var fight = _director.CurrentZone.GetComponent<BossFight>();
            fight.Boss.GetComponent<Damageable>().ApplyDamage(100000);
            _player.Body.ApplyDamage(100000);                          // 보스가 쓰러지기 전에 뱉어 둔 점액이 같은 프레임에 닿음
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(_player.Body.Health.IsDead);
            Assert.IsNotNull(_director.Result);
            Assert.IsTrue(_director.Result.Won);
        }

        // ── 4단계: 깊이별 분위기 ──

        [UnityTest]
        public IEnumerator Run_applies_the_atmosphere_by_depth()
        {
            var atmosphere = ScriptableObject.CreateInstance<AtmosphereTuning>();
            TestRig.SetField(_director, "atmosphere", atmosphere);
            try
            {
                RenderSettings.fogColor = Color.white;
                _director.Begin(1);
                yield return null;
                Assert.AreEqual(AtmosphereKind.Emergency, _director.CurrentZone.GetComponent<ZoneDressing>().Kind);
                Assert.AreEqual(atmosphere.Profile(AtmosphereKind.Emergency).fogColor, RenderSettings.fogColor);   // 들어서기 전(시작 자리)부터
                yield return Enter(_director.CurrentZone);
                Assert.AreEqual(atmosphere.Profile(AtmosphereKind.Emergency).fogColor, RenderSettings.fogColor);
                yield return ClearCurrentZone();
                Assert.AreEqual(AtmosphereKind.Spreading, _director.NextZone.GetComponent<ZoneDressing>().Kind);
                yield return Enter(_director.NextZone);
                Assert.AreEqual(atmosphere.Profile(AtmosphereKind.Spreading).fogColor, RenderSettings.fogColor);
                Assert.AreEqual(atmosphere.Profile(AtmosphereKind.Spreading).ambientColor, RenderSettings.ambientLight);
                yield return ClearCurrentZone();
                yield return Enter(_director.NextZone);
                yield return ClearCurrentZone();
                Assert.AreEqual(AtmosphereKind.Core, _director.NextZone.GetComponent<ZoneDressing>().Kind);
            }
            finally
            {
                Object.Destroy(atmosphere);
                RenderSettings.fog = false;
            }
        }
    }
}
