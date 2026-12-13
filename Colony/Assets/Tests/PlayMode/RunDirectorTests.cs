using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 한 판의 흐름: 구역에 들어가면 입구가 잠기고 전투가 시작되며, 정리하면 출구가 열리고 통로 끝에 다음 구역이 붙는다.
    // 다음 구역에 들어가면 뒤 문이 잠기고 앞 구역은 사라진다. 마지막 구역을 정리하면 결과가 뜨고, 클릭하면 새 판.
    // 검사에서는 구역 모양 3종으로 3구역짜리 짧은 판을 돈다(웨이브마다 떼 생물 깊이만큼).
    public class RunDirectorTests
    {
        const int Zones = 3;

        GameObject _root;
        Player _player;
        Hud _hud;
        GameLoop _loop;
        RunDirector _director;
        EncounterTuning _tuning;
        EnemyRoster _roster;
        EnemyTuning _swarmer;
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

            var holder = new GameObject("Run");
            holder.SetActive(false);
            holder.transform.SetParent(_root.transform);
            _director = holder.AddComponent<RunDirector>();
            TestRig.SetField(_director, "player", _player);
            TestRig.SetField(_director, "hud", _hud);
            TestRig.SetField(_director, "loop", _loop);
            TestRig.SetField(_director, "shapes", shapes);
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
            Object.Destroy(_tuning);
            Object.Destroy(_roster);
            Object.Destroy(_swarmer);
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

        IEnumerator ClearCurrentZone()
        {
            var encounter = _director.CurrentZone.Encounter;
            float end = Time.time + 5f;
            while (!encounter.IsCleared && Time.time < end)
            {
                foreach (var enemy in new List<Enemy>(encounter.Enemies)) enemy.GetComponent<Damageable>().ApplyDamage(100000);
                yield return null;
            }
            yield return null;
        }

        IEnumerator PlayWholeRun()
        {
            yield return Enter(_director.CurrentZone);
            yield return ClearCurrentZone();
            for (int depth = 2; depth <= Zones; depth++)
            {
                yield return Enter(_director.NextZone);
                yield return ClearCurrentZone();
            }
        }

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
        public IEnumerator Last_zone_completes_the_run_and_shows_the_time()
        {
            int completed = 0;
            _director.RunCompleted += () => completed++;
            _director.Begin(1);
            yield return null;
            yield return PlayWholeRun();

            Assert.IsTrue(_director.IsComplete);
            Assert.AreEqual(1, completed);
            Assert.AreEqual(Zones, _director.Depth);
            Assert.IsNull(_director.NextZone);                       // 마지막 구역 뒤에는 붙지 않는다
            Assert.IsFalse(_director.CurrentZone.ExitDoor.IsOpen);
            Assert.IsFalse(_player.ControlEnabled);
            Assert.AreEqual("구역 3 / 3", _hud.ZoneText);
            Assert.AreEqual(3, _hud.ZonePipsLit);
            Assert.IsTrue(_hud.RunCompleteVisible);
            float elapsed = _director.Elapsed;
            Assert.Greater(elapsed, 0.5f);
            Assert.AreEqual($"구역 3개 정리 — 걸린 시간 0:{(int)elapsed:00}", _hud.RunCompleteText);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(elapsed, _director.Elapsed);            // 끝난 뒤에는 시간이 멈춘다
        }

        [UnityTest]
        public IEnumerator Click_after_the_results_starts_a_new_run()
        {
            _director.Begin(1);
            yield return null;
            _director.StartNewRun();
            Assert.AreEqual(0, _restarts);                           // 판 도중에는 아무 일도 없다
            yield return PlayWholeRun();
            Assert.IsTrue(_director.IsComplete);
            _director.StartNewRun();
            Assert.AreEqual(0, _restarts);                           // 결과가 뜨자마자 누른 클릭(쏘던 손가락)은 무시
            yield return new WaitForSeconds(1.1f);
            _director.StartNewRun();
            Assert.AreEqual(1, _restarts);
            _director.StartNewRun();
            Assert.AreEqual(1, _restarts);
        }
    }
}
