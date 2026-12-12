using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    public class PlayerMotorTests
    {
        GameObject _root;
        PlayerMotor _motor;
        PlayerTuning _tuning;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            MakeBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(30f, 1f, 30f));
            // 벽의 앞면은 z = 2.75
            MakeBox("Wall", new Vector3(0f, 2f, 3f), new Vector3(10f, 4f, 0.5f));

            var body = new GameObject("Body");
            body.transform.SetParent(_root.transform);
            body.transform.position = new Vector3(0f, 0.1f, 0f);
            var cc = body.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            _motor = body.AddComponent<PlayerMotor>();
            _tuning = ScriptableObject.CreateInstance<PlayerTuning>();
            _motor.Init(_tuning);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_tuning);
        }

        void MakeBox(string name, Vector3 position, Vector3 scale)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(_root.transform);
            box.transform.position = position;
            box.transform.localScale = scale;
        }

        IEnumerator WaitUntilGrounded()
        {
            float deadline = Time.time + 1f;
            while (!_motor.IsGrounded && Time.time < deadline) yield return null;
            Assert.IsTrue(_motor.IsGrounded, "1초 안에 땅에 닿지 않았다");
        }

        [UnityTest]
        public IEnumerator Move_input_moves_the_body_at_move_speed()
        {
            yield return WaitUntilGrounded();
            _motor.SetMoveInput(new Vector2(0f, -1f));   // 뒤로: 벽이 없는 쪽
            yield return new WaitForSeconds(0.5f);
            float z = _motor.transform.position.z;        // moveSpeed 8 → 약 -4m
            Assert.Less(z, -3f);
            Assert.Greater(z, -5.5f);
        }

        [UnityTest]
        public IEnumerator Jump_leaves_the_ground_and_lands_again()
        {
            yield return WaitUntilGrounded();
            _motor.RequestJump();
            yield return new WaitForSeconds(0.15f);
            Assert.Greater(_motor.transform.position.y, 0.4f);
            yield return new WaitForSeconds(1f);
            Assert.Less(_motor.transform.position.y, 0.15f);
            Assert.IsTrue(_motor.IsGrounded);
        }

        [UnityTest]
        public IEnumerator Jump_request_in_the_air_is_ignored()
        {
            yield return WaitUntilGrounded();
            _motor.RequestJump();
            yield return new WaitForSeconds(0.15f);
            float before = _motor.transform.position.y;
            _motor.RequestJump();                         // 공중에서 다시 요청
            yield return new WaitForSeconds(0.6f);
            Assert.Less(_motor.transform.position.y, before);   // 더 올라가지 않고 내려오는 중이거나 착지
        }

        [UnityTest]
        public IEnumerator Wall_blocks_movement()
        {
            yield return WaitUntilGrounded();
            _motor.SetMoveInput(new Vector2(0f, 1f));    // 앞으로: 벽 쪽
            yield return new WaitForSeconds(1.5f);
            float z = _motor.transform.position.z;
            Assert.Greater(z, 1.5f);                      // 벽까지는 갔다
            Assert.Less(z, 2.6f);                         // 벽의 앞면(2.75)을 넘지 못했다
        }
    }
}
