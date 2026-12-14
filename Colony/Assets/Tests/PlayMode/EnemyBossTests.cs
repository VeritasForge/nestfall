using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 보스의 몸: 부채꼴로 점액 3발, 큰 생물과 같은 규칙의 내려찍기(벽 너머·높이 차이는 못 맞힘),
    // 3단계에서 빨라지고, 2단계부터 떼 생물 불러내기를 요청한다. 바닥은 40×40m(가장자리 ±20).
    public class EnemyBossTests
    {
        GameObject _root;
        Player _player;
        BossTuning _tuning;
        AcidGlob _globTemplate;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            TestRig.MakeNavFloor(_root.transform, 40f);
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, 12f));
            _player.SetControlEnabled(false);
            _tuning = ScriptableObject.CreateInstance<BossTuning>();
            _globTemplate = new GameObject("Glob Template").AddComponent<AcidGlob>();
            _globTemplate.transform.SetParent(_root.transform);
            _tuning.glob = _globTemplate;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            foreach (var glob in Object.FindObjectsByType<AcidGlob>(FindObjectsSortMode.None)) Object.Destroy(glob.gameObject);
            Object.Destroy(_tuning);
        }

        EnemyBoss Spawn(Vector3 position)
        {
            var body = new GameObject("Boss");
            body.transform.SetParent(_root.transform);
            body.transform.position = position;
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 2f, 0f);
            capsule.height = 4f;
            capsule.radius = 1.2f;
            var boss = body.AddComponent<EnemyBoss>();
            boss.Init(_tuning, _player.Body);
            return boss;
        }

        void MovePlayer(Vector3 position)
        {
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = position;
            controller.enabled = true;
        }

        List<AcidGlob> Flying()
        {
            var globs = new List<AcidGlob>(Object.FindObjectsByType<AcidGlob>(FindObjectsSortMode.None));
            globs.Remove(_globTemplate);
            return globs;
        }

        [UnityTest]
        public IEnumerator Volley_fires_three_globs_in_a_fan()
        {
            _tuning.moveSpeed = 0f;
            Spawn(Vector3.zero);
            float end = Time.time + 3f;
            while (Flying().Count < 3 && Time.time < end) yield return null;
            var globs = Flying();
            Assert.AreEqual(3, globs.Count);
            var before = globs.ConvertAll(g => g.transform.position);
            yield return null;
            var angles = new List<float>();
            for (int i = 0; i < globs.Count; i++)
            {
                Vector3 step = globs[i].transform.position - before[i];
                angles.Add(Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg);
            }
            angles.Sort();
            Assert.AreEqual(14f, angles[1] - angles[0], 1f);
            Assert.AreEqual(14f, angles[2] - angles[1], 1f);
            Assert.AreEqual(0f, angles[1], 1f);                            // 가운데 발은 플레이어 쪽
        }

        [UnityTest]
        public IEnumerator Slam_does_not_hit_through_a_wall()
        {
            _tuning.moveSpeed = 0f;
            _tuning.volleyRange = 0f;                                     // 연발은 빼고 내려찍기만
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(_root.transform);
            wall.transform.position = new Vector3(0f, 2f, 1.9f);
            wall.transform.localScale = new Vector3(6f, 4f, 0.4f);
            MovePlayer(new Vector3(0f, 0.1f, 3f));                         // 내려찍기 거리(4.5m) 안, 벽 너머
            Physics.SyncTransforms();
            Spawn(Vector3.zero);
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual(100, _player.Body.Health.Current);
        }

        [UnityTest]
        public IEnumerator Slam_hits_a_player_in_front()
        {
            _tuning.moveSpeed = 0f;
            MovePlayer(new Vector3(0f, 0.1f, 3f));
            Spawn(Vector3.zero);
            float end = Time.time + 2.5f;
            while (_player.Body.Health.Current == 100 && Time.time < end) yield return null;
            Assert.AreEqual(100 - _tuning.slamDamage, _player.Body.Health.Current);
        }

        [UnityTest]
        public IEnumerator Phase_three_moves_faster()
        {
            MovePlayer(new Vector3(0f, 0.1f, 18f));
            var boss = Spawn(new Vector3(0f, 0f, -18f));
            yield return null;
            Assert.AreEqual(_tuning.moveSpeed, boss.MoveSpeed, 0.01f);
            boss.GetComponent<Damageable>().ApplyDamage(Mathf.RoundToInt(_tuning.maxHealth * 0.75f));
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(3, boss.Phase);
            Assert.AreEqual(_tuning.moveSpeed * _tuning.phase3SpeedMultiplier, boss.MoveSpeed, 0.01f);
        }

        [UnityTest]
        public IEnumerator Summon_request_reports_the_count()
        {
            MovePlayer(new Vector3(0f, 0.1f, 18f));
            var boss = Spawn(new Vector3(0f, 0f, -18f));
            var requests = new List<int>();
            boss.SummonRequested += count => requests.Add(count);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, requests.Count);                           // 1단계에서는 불러내지 않는다
            boss.GetComponent<Damageable>().ApplyDamage(Mathf.RoundToInt(_tuning.maxHealth * 0.5f));
            yield return new WaitForSeconds(2f);                           // 단계가 바뀌는 예고 1.5초 뒤
            CollectionAssert.AreEqual(new[] { _tuning.summonCount }, requests);
        }
    }
}
