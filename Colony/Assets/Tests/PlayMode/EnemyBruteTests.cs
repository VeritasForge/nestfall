using System.Collections;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 큰 생물: 예고 뒤 앞을 내리찍고, 중간 거리에서 곧게 돌진하며, 잘 밀리지 않는다. 바닥은 20×20m(가장자리 ±10).
    public class EnemyBruteTests
    {
        GameObject _root;
        Player _player;
        BruteTuning _tuning;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            TestRig.MakeNavFloor(_root.transform, 20f);
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, 0f));
            _player.SetControlEnabled(false);
            _tuning = ScriptableObject.CreateInstance<BruteTuning>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_tuning);
        }

        EnemyBrute Spawn(Vector3 position)
        {
            var body = new GameObject("Brute");
            body.transform.SetParent(_root.transform);
            body.transform.position = position;
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.2f, 0f);
            capsule.height = 2.4f;
            capsule.radius = 0.8f;
            var brute = body.AddComponent<EnemyBrute>();
            brute.Init(_tuning, _player.Body);
            return brute;
        }

        void MovePlayer(Vector3 position)
        {
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = position;
            controller.enabled = true;
        }

        [UnityTest]
        public IEnumerator Slam_hurts_a_player_in_front()
        {
            MovePlayer(new Vector3(0f, 0.1f, 2f));
            Spawn(Vector3.zero);
            float end = Time.time + 2f;
            while (_player.Body.Health.Current == 100 && Time.time < end) yield return null;
            Assert.AreEqual(100 - 30, _player.Body.Health.Current);
        }

        [UnityTest]
        public IEnumerator Slam_misses_a_player_who_dodges_behind_during_the_wind_up()
        {
            MovePlayer(new Vector3(0f, 0.1f, 2f));
            var brute = Spawn(Vector3.zero);
            float end = Time.time + 1f;
            while (brute.Action != BruteAction.SlamWindUp && Time.time < end) yield return null;
            Assert.AreEqual(BruteAction.SlamWindUp, brute.Action);
            MovePlayer(new Vector3(0f, 0.1f, -2f));                     // 예고 중에 등 뒤로
            yield return new WaitForSeconds(1f);                       // 준비 0.7초, 다음 내리찍기는 숨 고르기 뒤
            Assert.AreEqual(100, _player.Body.Health.Current);
        }

        [UnityTest]
        public IEnumerator Charge_hits_once_and_stops_at_the_edge()
        {
            MovePlayer(new Vector3(0f, 0.1f, 9f));
            var brute = Spawn(new Vector3(0f, 0f, 4f));
            yield return new WaitForSeconds(1.8f);                     // 예고 0.8 + 돌진 0.6 + 여유
            Assert.AreEqual(100 - 25, _player.Body.Health.Current);    // 지나가며 한 번
            Assert.LessOrEqual(brute.transform.position.z, 10f);       // 바닥 끝을 넘지 않는다
            Assert.Greater(brute.transform.position.z, 8f);            // 실제로 돌진했다
        }

        [UnityTest]
        public IEnumerator Brute_barely_moves_when_shot()
        {
            _tuning.moveSpeed = 0f;                                    // 밀려나는 것만 보이게
            MovePlayer(new Vector3(0f, 0.1f, -8f));
            var brute = Spawn(Vector3.zero);
            var feel = ScriptableObject.CreateInstance<FeelTuning>();
            TestRig.SetField(brute.gameObject.AddComponent<Knockback>(), "feel", feel);
            yield return null;
            float before = brute.transform.position.z;
            brute.GetComponent<Damageable>().ApplyDamage(10);
            yield return null;
            Assert.AreEqual(before + 0.3f * 0.2f, brute.transform.position.z, 0.03f);   // 기본 밀려남 0.3 × 0.2
            Object.Destroy(feel);
        }

        [UnityTest]
        public IEnumerator Slam_does_not_hit_through_a_wall()
        {
            _tuning.moveSpeed = 0f;                                    // 제자리에서(길 찾기 지도에 없는 벽을 뚫고 오지 않게)
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(_root.transform);
            wall.transform.position = new Vector3(0f, 1.5f, 1.2f);
            wall.transform.localScale = new Vector3(4f, 3f, 0.4f);
            MovePlayer(new Vector3(0f, 0.1f, 2.3f));                    // 내리찍기 거리(2.8m) 안, 벽 너머
            Physics.SyncTransforms();
            Spawn(Vector3.zero);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(100, _player.Body.Health.Current);
        }

        [UnityTest]
        public IEnumerator Slam_does_not_hit_a_player_on_a_ledge_above()
        {
            _tuning.moveSpeed = 0f;
            var ledge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ledge.transform.SetParent(_root.transform);
            ledge.transform.position = new Vector3(0f, 1f, 2.5f);
            ledge.transform.localScale = new Vector3(2f, 2f, 2f);      // 윗면 높이 2m
            MovePlayer(new Vector3(0f, 2.1f, 2.2f));                    // 가로 거리 2.2m, 2m 위
            Physics.SyncTransforms();
            Spawn(Vector3.zero);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(100, _player.Body.Health.Current);
        }
    }
}
