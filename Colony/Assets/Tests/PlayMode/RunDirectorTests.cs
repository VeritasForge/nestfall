using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 한 판의 흐름: 구역에 들어가면 입구가 잠기고 전투가 시작되며, 정리하면 출구가 열린다.
    public class RunDirectorTests
    {
        GameObject _root;
        Player _player;
        RunDirector _director;
        EncounterTuning _tuning;
        EnemyRoster _roster;
        EnemyTuning _swarmer;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, -50f));
            _player.SetControlEnabled(false);
            var zone = TestRig.MakeZone(_root.transform);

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
            _tuning.swarmerBase = 0;                         // 깊이 1의 웨이브마다 떼 1마리
            _tuning.minSpawnDistance = 0f;

            var holder = new GameObject("Run");
            holder.SetActive(false);
            holder.transform.SetParent(_root.transform);
            _director = holder.AddComponent<RunDirector>();
            TestRig.SetField(_director, "player", _player);
            TestRig.SetField(_director, "shapes", new[] { zone });
            TestRig.SetField(_director, "encounterTuning", _tuning);
            TestRig.SetField(_director, "roster", _roster);
            TestRig.SetField(_director, "autoStart", false);
            holder.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (_director != null && _director.CurrentZone != null) Object.Destroy(_director.CurrentZone.gameObject);
            Object.Destroy(_root);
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

        IEnumerator ClearCurrentZone()
        {
            var encounter = _director.CurrentZone.Encounter;
            float end = Time.time + 5f;
            while (!encounter.IsCleared && Time.time < end)
            {
                foreach (var enemy in new List<Enemy>(encounter.Enemies)) enemy.GetComponent<Damageable>().ApplyDamage(100000);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator First_zone_is_placed_and_the_player_starts_inside_its_entry()
        {
            _director.Begin(1);
            yield return null;
            var zone = _director.CurrentZone;
            Assert.IsNotNull(zone);
            Assert.AreEqual(1, _director.Depth);
            Assert.Less(Vector3.Distance(_player.transform.position, zone.PlayerStart.position), 0.2f);
        }

        [UnityTest]
        public IEnumerator Entry_door_closes_only_after_the_player_is_inside()
        {
            _director.Begin(1);
            yield return new WaitForSeconds(0.2f);
            var zone = _director.CurrentZone;
            Assert.IsTrue(zone.EntryDoor.IsOpen);                      // 시작 자리(입구 안 1.5m)에서는 아직
            Assert.AreEqual(0, zone.Encounter.Wave);
            MovePlayer(zone.Entry.position + new Vector3(0f, 0.1f, 4f)); // 시작 감지 상자(3~5m) 안
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(zone.EntryDoor.IsOpen);
            Assert.AreEqual(1, zone.Encounter.Wave);
        }

        [UnityTest]
        public IEnumerator Clearing_the_zone_opens_the_exit_door()
        {
            int cleared = 0;
            _director.ZoneCleared += depth => cleared++;
            _director.Begin(1);
            yield return null;
            var zone = _director.CurrentZone;
            MovePlayer(zone.Entry.position + new Vector3(0f, 0.1f, 4f));
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(zone.ExitDoor.IsOpen);
            yield return ClearCurrentZone();
            yield return null;
            Assert.IsTrue(zone.Encounter.IsCleared);
            Assert.IsTrue(zone.ExitDoor.IsOpen);
            Assert.AreEqual(1, cleared);
        }
    }
}
