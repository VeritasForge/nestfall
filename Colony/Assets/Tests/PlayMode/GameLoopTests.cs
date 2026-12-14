using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    public class GameLoopTests
    {
        GameObject _root;
        Player _player;
        GameLoop _loop;
        int _deaths;
        int _restarts;

        void Build(bool withFloor)
        {
            _root = new GameObject("TestRoot");
            if (withFloor)
            {
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.transform.SetParent(_root.transform);
                floor.transform.position = new Vector3(0f, -0.5f, 0f);
                floor.transform.localScale = new Vector3(30f, 1f, 30f);
                Physics.SyncTransforms();
            }
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, 0f));
            var loopObject = new GameObject("Game");
            loopObject.transform.SetParent(_root.transform);
            _loop = loopObject.AddComponent<GameLoop>();
            _deaths = 0;
            _restarts = 0;
            _loop.PlayerDied += () => _deaths++;
            _loop.RestartAction = () => _restarts++;
            _loop.Begin(_player);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
        }

        [Test]
        public void Default_restart_goes_to_the_ship()
        {
            _root = new GameObject("TestRoot");
            var loop = _root.AddComponent<GameLoop>();
            Assert.AreEqual(new System.Action(SceneFlow.LoadShip), loop.RestartAction);   // 다시 시작 = 수송선에서 다음 대원이
        }

        [UnityTest]
        public IEnumerator Lethal_damage_ends_the_run_once_and_restarts_once_after_two_seconds()
        {
            Build(withFloor: true);
            yield return null;
            Assert.AreEqual(100, _player.Body.Health.Current);
            _player.Body.ApplyDamage(60);
            _player.Body.ApplyDamage(60);
            _player.Body.ApplyDamage(60);
            Assert.AreEqual(1, _deaths);
            Assert.IsTrue(_loop.IsOver);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0, _restarts);                  // 2초가 되기 전에는 다시 시작하지 않는다
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(1, _restarts);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, _restarts);
        }

        [UnityTest]
        public IEnumerator Death_turns_player_control_off()
        {
            Build(withFloor: true);
            yield return null;
            Assert.IsTrue(_player.ControlEnabled);
            _player.Body.ApplyDamage(1000);
            Assert.IsFalse(_player.ControlEnabled);
        }

        [UnityTest]
        public IEnumerator Falling_below_the_floor_counts_as_death()
        {
            Build(withFloor: false);                        // 바닥이 없어 계속 떨어진다
            float deadline = Time.time + 3f;
            while (!_loop.IsOver && Time.time < deadline) yield return null;
            Assert.IsTrue(_loop.IsOver);
            Assert.AreEqual(1, _deaths);
            Assert.Less(_player.transform.position.y, -10f);
        }
    }
}
