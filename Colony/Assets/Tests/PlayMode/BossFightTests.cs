using System.Collections;
using System.Collections.Generic;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 둥지 중심의 보스전: 보스를 만들어 구역 전투에 맡기고, 보스가 불러내면 둥지 구멍에서 떼 생물을 만든다(동시에 최대 8).
    // 보스가 쓰러지면 불러낸 것도 함께 쓰러지고 구역이 정리된다. 바닥 40×40m, 구멍 넷, 떼 생물은 움직이지 않게 했다.
    public class BossFightTests
    {
        GameObject _root;
        Player _player;
        ZoneEncounter _encounter;
        EncounterTuning _encounterTuning;
        EnemyRoster _roster;
        EnemyTuning _swarmer;
        BossTuning _bossTuning;
        BossFight _fight;
        Transform[] _holes;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            TestRig.MakeNavFloor(_root.transform, 40f);
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, -15f));
            _player.SetControlEnabled(false);
            _swarmer = ScriptableObject.CreateInstance<EnemyTuning>();
            _swarmer.ammoDropChance = 0f;
            var template = new GameObject("Swarmer Template");
            template.SetActive(false);
            template.transform.SetParent(_root.transform);
            template.AddComponent<CapsuleCollider>().center = new Vector3(0f, 0.5f, 0f);
            _roster = ScriptableObject.CreateInstance<EnemyRoster>();
            _roster.swarmer = template.AddComponent<EnemyCharger>();
            _roster.swarmerTuning = _swarmer;
            _encounterTuning = ScriptableObject.CreateInstance<EncounterTuning>();
            _encounterTuning.swarmerFirstSpeed = 0f;            // 불러낸 떼 생물이 구멍 자리에 머물게
            _encounterTuning.swarmerSpeedPerDepth = 0f;
            _holes = new[] { Point(-12f, 12f), Point(12f, 12f), Point(-12f, 0f), Point(12f, 0f) };
            _encounter = new GameObject("Encounter").AddComponent<ZoneEncounter>();
            _encounter.transform.SetParent(_root.transform);
            _encounter.Configure(_encounterTuning, _roster, null, _holes);

            _bossTuning = ScriptableObject.CreateInstance<BossTuning>();
            _bossTuning.maxHealth = 1000;
            _bossTuning.moveSpeed = 0f;
            _bossTuning.slamRange = 0f;
            _bossTuning.volleyRange = 0f;
            _bossTuning.summonInterval2 = 0.2f;
            var bossTemplate = new GameObject("Boss Template");
            bossTemplate.SetActive(false);
            bossTemplate.transform.SetParent(_root.transform);
            var capsule = bossTemplate.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 2f, 0f);
            capsule.height = 4f;
            capsule.radius = 1.2f;
            var boss = bossTemplate.AddComponent<EnemyBoss>();

            var holder = new GameObject("Fight");
            holder.SetActive(false);
            holder.transform.SetParent(_root.transform);
            _fight = holder.AddComponent<BossFight>();
            TestRig.SetField(_fight, "bossPrefab", boss);
            TestRig.SetField(_fight, "tuning", _bossTuning);
            TestRig.SetField(_fight, "bossSpawn", Point(0f, 10f));
            TestRig.SetField(_fight, "nestHoles", _holes);
            holder.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            foreach (var asset in new Object[] { _encounterTuning, _roster, _swarmer, _bossTuning }) Object.Destroy(asset);
        }

        Transform Point(float x, float z)
        {
            var point = new GameObject("Point").transform;
            point.SetParent(_root.transform);
            point.position = new Vector3(x, 0f, z);
            return point;
        }

        IEnumerator BeginAndAnger()
        {
            _fight.Begin(_encounter, _player.Body, _player.Weapon, null);
            yield return null;
            Assert.IsNotNull(_fight.Boss);
            Assert.AreEqual(1, _encounter.Alive);
            _fight.Boss.GetComponent<Damageable>().ApplyDamage(500);   // 2단계
            yield return new WaitForSeconds(3f);
        }

        [UnityTest]
        public IEnumerator Summons_come_from_the_nest_holes_up_to_the_cap()
        {
            yield return BeginAndAnger();
            Assert.AreEqual(8, _fight.SummonedAlive);
            Assert.AreEqual(9, _encounter.Alive);                     // 보스 + 8
            foreach (var enemy in _encounter.Enemies)
            {
                if (enemy == _fight.Boss) continue;
                float nearest = float.MaxValue;
                foreach (var hole in _holes) nearest = Mathf.Min(nearest, Vector3.Distance(enemy.transform.position, hole.position));
                Assert.Less(nearest, 0.5f);
            }
        }

        [UnityTest]
        public IEnumerator Boss_death_takes_the_summoned_with_it()
        {
            int defeated = 0;
            _fight.Defeated += () => defeated++;
            yield return BeginAndAnger();
            Assert.Greater(_fight.SummonedAlive, 0);
            _fight.Boss.GetComponent<Damageable>().ApplyDamage(100000);
            yield return null;
            Assert.IsTrue(_fight.IsDefeated);
            Assert.AreEqual(1, defeated);
            Assert.AreEqual(0, _fight.SummonedAlive);
            Assert.AreEqual(0, _encounter.Alive);
            yield return null;
            Assert.IsTrue(_encounter.IsCleared);
        }
    }
}
