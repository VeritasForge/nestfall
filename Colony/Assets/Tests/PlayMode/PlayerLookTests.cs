using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    public class PlayerLookTests
    {
        const string TestKey = "Colony.Tests.MouseSensitivity";
        GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            PlayerPrefs.DeleteKey(TestKey);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            PlayerPrefs.DeleteKey(TestKey);
        }

        [UnityTest]
        public IEnumerator Raising_the_sensitivity_turns_the_view_further()
        {
            var player = TestRig.MakePlayer(_root.transform, Vector3.zero);
            player.SetControlEnabled(false);
            yield return null;

            float start = player.transform.eulerAngles.y;
            player.Look.AddLook(new Vector2(10f, 0f));
            Assert.AreEqual(3f, Mathf.DeltaAngle(start, player.transform.eulerAngles.y), 1e-3f);    // 0.3 × 10

            float reported = 0f;
            player.Look.SensitivityChanged += value => reported = value;
            player.Look.AdjustSensitivity(+1);
            Assert.AreEqual(0.33f, player.Look.Sensitivity, 1e-5f);
            Assert.AreEqual(0.33f, reported, 1e-5f);

            float before = player.transform.eulerAngles.y;
            player.Look.AddLook(new Vector2(10f, 0f));
            Assert.AreEqual(3.3f, Mathf.DeltaAngle(before, player.transform.eulerAngles.y), 1e-3f);
        }

        [UnityTest]
        public IEnumerator Changed_sensitivity_is_remembered_for_the_next_player()
        {
            var first = TestRig.MakePlayer(_root.transform, Vector3.zero, sensitivityKey: TestKey);
            yield return null;
            first.Look.AdjustSensitivity(+2);                     // 0.3 → 0.33 → 0.36
            Object.Destroy(first.gameObject);
            yield return null;

            var next = TestRig.MakePlayer(_root.transform, Vector3.zero, sensitivityKey: TestKey);
            yield return null;
            Assert.AreEqual(0.36f, next.Look.Sensitivity, 1e-5f);
        }

        [UnityTest]
        public IEnumerator Player_without_a_key_ignores_saved_values()
        {
            PlayerPrefs.SetFloat(TestKey, 1.5f);
            var player = TestRig.MakePlayer(_root.transform, Vector3.zero);
            yield return null;
            Assert.AreEqual(0.3f, player.Look.Sensitivity, 1e-5f);
        }
    }
}
