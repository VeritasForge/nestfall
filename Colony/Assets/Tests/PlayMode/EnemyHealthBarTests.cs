using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 맞은 적의 머리 위 체력 막대.
    public class EnemyHealthBarTests
    {
        const float FullWidth = 0.66f;
        GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("TestRoot");

        [TearDown]
        public void TearDown() => Object.Destroy(_root);

        // 체력 50의 적, 그 위의 막대(바탕 부모 + 채움 자식).
        EnemyHealthBar MakeEnemy(out Damageable body, out Transform bar, out Transform fill)
        {
            var enemy = new GameObject("Enemy");
            enemy.transform.SetParent(_root.transform);
            body = enemy.AddComponent<Damageable>();
            body.Init(50);
            bar = new GameObject("HealthBar").transform;
            bar.SetParent(enemy.transform, false);
            bar.localPosition = new Vector3(0f, 1.3f, 0f);
            fill = new GameObject("Fill").transform;
            fill.SetParent(bar, false);
            fill.localScale = new Vector3(FullWidth, 0.06f, 1f);
            var healthBar = enemy.AddComponent<EnemyHealthBar>();
            TestRig.SetField(healthBar, "bar", bar);
            TestRig.SetField(healthBar, "fill", fill);
            return healthBar;
        }

        [UnityTest]
        public IEnumerator Bar_is_hidden_until_the_enemy_is_hit()
        {
            var healthBar = MakeEnemy(out _, out Transform bar, out _);
            yield return null;
            Assert.IsFalse(healthBar.Visible);
            Assert.IsFalse(bar.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Hit_shows_the_bar_filled_to_the_health_left()
        {
            var healthBar = MakeEnemy(out Damageable body, out _, out Transform fill);
            yield return null;
            body.ApplyDamage(20);                                  // 50 중 30이 남는다
            Assert.IsTrue(healthBar.Visible);
            Assert.AreEqual(0.6f, healthBar.Fill, 1e-4f);
            Assert.AreEqual(FullWidth * 0.6f, fill.localScale.x, 1e-4f);
            float leftEdge = fill.localPosition.x - fill.localScale.x * 0.5f;
            Assert.AreEqual(-FullWidth * 0.5f, leftEdge, 1e-4f);  // 왼쪽 끝은 그대로 두고 줄어든다
        }

        [UnityTest]
        public IEnumerator Bar_turns_to_face_the_camera()
        {
            var camera = new GameObject("Camera", typeof(Camera));
            camera.tag = "MainCamera";
            camera.transform.SetParent(_root.transform);
            camera.transform.rotation = Quaternion.Euler(20f, 135f, 0f);
            MakeEnemy(out Damageable body, out Transform bar, out _);
            yield return null;
            body.ApplyDamage(10);
            yield return null;
            Assert.Less(Quaternion.Angle(bar.rotation, camera.transform.rotation), 0.01f);
        }
    }
}
