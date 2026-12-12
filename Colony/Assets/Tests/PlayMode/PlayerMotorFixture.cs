using System.Collections;
using NUnit.Framework;
using UnityEngine;

namespace Colony.Game.Tests
{
    // 바닥, 벽(앞면 z = 2.75), 원점의 플레이어 몸통으로 이뤄진 검사용 장면.
    public abstract class PlayerMotorFixture
    {
        protected GameObject _root;
        protected PlayerMotor _motor;
        protected PlayerTuning _tuning;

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

        protected IEnumerator WaitUntilGrounded()
        {
            float deadline = Time.time + 1f;
            while (!_motor.IsGrounded && Time.time < deadline) yield return null;
            Assert.IsTrue(_motor.IsGrounded, "1초 안에 땅에 닿지 않았다");
        }
    }
}
