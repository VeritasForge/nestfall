using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 점액 생물: 거리를 두고 예고 뒤에 점액을 뱉는다. 점액은 곧게 날아가 옆으로 비키면 빗나간다.
    public class EnemySpitterTests
    {
        GameObject _root;
        Player _player;
        SpitterTuning _tuning;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            TestRig.MakeNavFloor(_root.transform, 50f);
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, 0f));
            _player.SetControlEnabled(false);
            var template = new GameObject("Glob Template").AddComponent<AcidGlob>();   // 날리기 전에는 아무것도 안 한다
            template.transform.SetParent(_root.transform);
            _tuning = ScriptableObject.CreateInstance<SpitterTuning>();
            _tuning.moveSpeed = 3.5f;
            _tuning.glob = template;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_tuning);
            foreach (var glob in Object.FindObjectsByType<AcidGlob>(FindObjectsSortMode.None)) Object.Destroy(glob.gameObject);
        }

        EnemySpitter Spawn(Vector3 position)
        {
            var body = new GameObject("Spitter");
            body.transform.SetParent(_root.transform);
            body.transform.position = position;
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.8f, 0f);
            capsule.height = 1.6f;
            capsule.radius = 0.45f;
            var spitter = body.AddComponent<EnemySpitter>();
            spitter.Init(_tuning, _player.Body);
            return spitter;
        }

        float FlatDistance(Component enemy)
        {
            Vector3 d = enemy.transform.position - _player.transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        int Globs() => Object.FindObjectsByType<AcidGlob>(FindObjectsSortMode.None).Length - 1;   // 견본 빼고

        [UnityTest]
        public IEnumerator Spitter_keeps_its_distance_and_hits_a_still_player()
        {
            var spitter = Spawn(new Vector3(0f, 0f, 15f));
            float closest = float.MaxValue;
            float end = Time.time + 6f;
            while (_player.Body.Health.Current == 100 && Time.time < end)
            {
                closest = Mathf.Min(closest, FlatDistance(spitter));
                yield return null;
            }
            Assert.Less(_player.Body.Health.Current, 100);
            Assert.GreaterOrEqual(closest, 6f);
        }

        [UnityTest]
        public IEnumerator Glob_misses_a_player_who_sidesteps()
        {
            Spawn(new Vector3(0f, 0f, 12f));
            float end = Time.time + 3f;
            while (Globs() == 0 && Time.time < end) yield return null;
            Assert.AreEqual(1, Globs());
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = new Vector3(3f, 0.1f, 0f);    // 점액이 날아오는 동안 옆으로 3m
            controller.enabled = true;
            yield return new WaitForSeconds(1.5f);                     // 다음 점액(2.2초 간격) 전
            Assert.AreEqual(100, _player.Body.Health.Current);
        }

        [UnityTest]
        public IEnumerator Spitter_backs_away_when_the_player_is_close()
        {
            var spitter = Spawn(new Vector3(0f, 0f, 3f));
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(FlatDistance(spitter), 4.5f);
        }
    }
}
