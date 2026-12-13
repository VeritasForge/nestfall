using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 폭발: 거리에 따라 줄어드는 피해, 벽 가림, 쏜 사람 제외, 유탄의 비행과 충돌.
    public class ExplosionTests
    {
        GameObject _root;
        WeaponTuning _launcher;
        static readonly LayerMask Everything = ~0;
        static readonly LayerMask Walls = 1;      // Default 레이어

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            _launcher = ScriptableObject.CreateInstance<WeaponTuning>();
            _launcher.kind = WeaponKind.Grenade;
            _launcher.explosionRadius = 3f;
            _launcher.explosionDamage = 50;
            _launcher.projectileGravity = -12f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_launcher);
        }

        Damageable Box(string name, Vector3 position, Vector3 size, int health)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(_root.transform);
            box.transform.position = position;
            box.transform.localScale = size;
            if (health <= 0) return null;
            var body = box.AddComponent<Damageable>();
            body.Init(health);
            return body;
        }

        Grenade Throw(Vector3 from, Vector3 velocity, Damageable owner = null)
        {
            var grenade = new GameObject("Grenade").AddComponent<Grenade>();
            grenade.transform.SetParent(_root.transform);
            grenade.Launch(from, velocity, _launcher, Everything, Walls, owner, null);
            return grenade;
        }

        [UnityTest]
        public IEnumerator Explosion_damage_falls_off_with_distance()
        {
            var near = Box("Near", Vector3.zero, Vector3.one * 0.5f, 1000);
            var far = Box("Far", new Vector3(4.0f, 0f, 0f), Vector3.one * 0.2f, 1000);   // 가장 가까운 면이 3.9m
            Physics.SyncTransforms();
            yield return null;
            int hits = Explosion.Detonate(Vector3.zero, 4f, 100, Walls, null, null);
            Assert.AreEqual(2, hits);
            Assert.AreEqual(900, near.Health.Current);                 // 중심: 100 전부
            Assert.AreEqual(1000 - 32, far.Health.Current, 1);         // 100 × lerp(1, 0.3, 3.9/4) ≈ 32
        }

        [UnityTest]
        public IEnumerator Explosion_does_not_hit_through_walls_or_hurt_the_shooter()
        {
            Box("Wall", new Vector3(1f, 0f, 0f), new Vector3(0.2f, 3f, 3f), 0);
            var hidden = Box("Behind wall", new Vector3(2f, 0f, 0f), Vector3.one * 0.5f, 1000);
            var open = Box("In the open", new Vector3(0f, 0f, 2f), Vector3.one * 0.5f, 1000);
            var shooter = Box("Shooter", new Vector3(-1.5f, 0f, 0f), Vector3.one * 0.5f, 1000);
            Physics.SyncTransforms();
            yield return null;
            int reported = 0;
            Explosion.Detonate(Vector3.zero, 3f, 100, Walls, shooter, (target, killed) => reported++);
            Assert.AreEqual(1000, hidden.Health.Current);
            Assert.AreEqual(1000, shooter.Health.Current);
            Assert.Less(open.Health.Current, 1000);
            Assert.AreEqual(1, reported);
        }

        [UnityTest]
        public IEnumerator Grenade_explodes_on_contact_with_the_floor()
        {
            Box("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f), 0);
            var target = Box("Target", new Vector3(0f, 0.25f, 3f), Vector3.one * 0.5f, 1000);
            Physics.SyncTransforms();
            yield return null;
            var grenade = Throw(new Vector3(0f, 1f, 0f), new Vector3(0f, -2f, 6f));
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(grenade == null);                            // 터지고 사라졌다
            Assert.Less(target.Health.Current, 1000);
        }

        [UnityTest]
        public IEnumerator Fast_grenade_does_not_pass_through_a_thin_wall()
        {
            _launcher.projectileGravity = 0f;
            Box("Thin wall", new Vector3(0f, 1f, 3f), new Vector3(4f, 4f, 0.1f), 0);
            var front = Box("In front", new Vector3(1.2f, 1f, 2.5f), Vector3.one * 0.4f, 1000);
            var behind = Box("Behind", new Vector3(0f, 1f, 4f), Vector3.one * 0.4f, 1000);
            Physics.SyncTransforms();
            yield return null;
            Throw(new Vector3(0f, 1f, 0f), new Vector3(0f, 0f, 60f));   // 한 프레임에 1m 넘게 날아간다
            yield return new WaitForSeconds(0.3f);
            Assert.Less(front.Health.Current, 1000);                   // 벽 앞에서 터졌다
            Assert.AreEqual(1000, behind.Health.Current);              // 벽을 지나지도, 벽 너머를 맞히지도 않았다
        }
    }
}
