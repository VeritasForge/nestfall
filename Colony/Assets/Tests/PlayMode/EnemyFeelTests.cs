using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 적 쪽 손맛: 맞으면 번쩍임, 밀려남, 죽으면 조각으로 흩어짐.
    public class EnemyFeelTests
    {
        GameObject _root;
        FeelTuning _feel;
        Material _flash;
        Material _skin;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            _feel = ScriptableObject.CreateInstance<FeelTuning>();
            _flash = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            _skin = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_feel);
            Object.Destroy(_flash);
            Object.Destroy(_skin);
            foreach (var burst in Object.FindObjectsByType<DebrisBurst>(FindObjectsSortMode.None)) Object.Destroy(burst.gameObject);
        }

        // 몸(Damageable)과 보이는 부분(자식 상자 하나)을 가진 대상.
        Damageable MakeBody(out Renderer visual)
        {
            var go = new GameObject("Body");
            go.transform.SetParent(_root.transform);
            var body = go.AddComponent<Damageable>();
            body.Init(100);
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(go.transform, false);
            visual = cube.GetComponent<Renderer>();
            visual.sharedMaterial = _skin;
            return body;
        }

        [UnityTest]
        public IEnumerator Hit_flashes_white_and_returns_to_its_own_color()
        {
            var body = MakeBody(out Renderer visual);
            var flash = body.gameObject.AddComponent<HitFlash>();
            TestRig.SetField(flash, "feel", _feel);
            TestRig.SetField(flash, "flashMaterial", _flash);
            TestRig.SetField(flash, "targets", new[] { visual });
            yield return null;
            body.ApplyDamage(10);
            Assert.AreEqual(_flash, visual.sharedMaterial);
            yield return new WaitForSeconds(0.2f);           // hitFlashSeconds 0.06
            Assert.AreEqual(_skin, visual.sharedMaterial);
        }

        [UnityTest]
        public IEnumerator Hit_flash_leaves_parts_outside_its_targets_alone()
        {
            var body = MakeBody(out Renderer visual);
            var bar = GameObject.CreatePrimitive(PrimitiveType.Quad).GetComponent<Renderer>();   // 머리 위 체력 막대 같은 부분
            bar.transform.SetParent(body.transform, false);
            var barMaterial = new Material(_flash);
            bar.sharedMaterial = barMaterial;
            var flash = body.gameObject.AddComponent<HitFlash>();
            TestRig.SetField(flash, "feel", _feel);
            TestRig.SetField(flash, "flashMaterial", _flash);
            TestRig.SetField(flash, "targets", new[] { visual });
            yield return null;
            body.ApplyDamage(10);
            Assert.AreEqual(_flash, visual.sharedMaterial);
            Assert.AreEqual(barMaterial, bar.sharedMaterial);
            Object.Destroy(barMaterial);
        }

        [UnityTest]
        public IEnumerator Zero_seconds_turns_the_hit_flash_off()
        {
            _feel.hitFlashSeconds = 0f;
            var body = MakeBody(out Renderer visual);
            var flash = body.gameObject.AddComponent<HitFlash>();
            TestRig.SetField(flash, "feel", _feel);
            TestRig.SetField(flash, "flashMaterial", _flash);
            TestRig.SetField(flash, "targets", new[] { visual });
            yield return null;
            body.ApplyDamage(10);
            Assert.AreEqual(_skin, visual.sharedMaterial);
        }

        [UnityTest]
        public IEnumerator Death_bursts_into_pieces_that_disappear()
        {
            var body = MakeBody(out Renderer visual);
            var burst = body.gameObject.AddComponent<DeathBurst>();
            TestRig.SetField(burst, "feel", _feel);
            TestRig.SetField(burst, "debrisMaterial", _skin);
            yield return null;
            body.ApplyDamage(1000);
            var bursts = Object.FindObjectsByType<DebrisBurst>(FindObjectsSortMode.None);
            Assert.AreEqual(1, bursts.Length);
            Assert.AreEqual(8, bursts[0].PieceCount);         // debrisPieces 8
            yield return new WaitForSeconds(1.4f);           // debrisSeconds 1.2
            Assert.AreEqual(0, Object.FindObjectsByType<DebrisBurst>(FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator Zero_pieces_turns_the_death_burst_off()
        {
            _feel.debrisPieces = 0;
            var body = MakeBody(out Renderer visual);
            var burst = body.gameObject.AddComponent<DeathBurst>();
            TestRig.SetField(burst, "feel", _feel);
            TestRig.SetField(burst, "debrisMaterial", _skin);
            yield return null;
            body.ApplyDamage(1000);
            Assert.AreEqual(0, Object.FindObjectsByType<DebrisBurst>(FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator Debris_pieces_stay_above_the_floor_where_the_body_stood()
        {
            var body = MakeBody(out Renderer visual);
            body.transform.position = new Vector3(0f, 2f, 0f);   // 높이 2m 바닥 위에 서 있던 대상
            var burst = body.gameObject.AddComponent<DeathBurst>();
            TestRig.SetField(burst, "feel", _feel);
            TestRig.SetField(burst, "debrisMaterial", _skin);
            yield return null;
            body.ApplyDamage(1000);
            var debris = Object.FindAnyObjectByType<DebrisBurst>().transform;
            float lowest = float.MaxValue;
            float end = Time.time + 1f;
            while (Time.time < end)
            {
                foreach (Transform piece in debris) lowest = Mathf.Min(lowest, piece.position.y);
                yield return null;
            }
            Assert.GreaterOrEqual(lowest, 1.99f);
        }

        [UnityTest]
        public IEnumerator Knockback_pushes_the_charger_away_from_its_target()
        {
            TestRig.MakeNavFloor(_root.transform, 30f);
            var target = new GameObject("Target").AddComponent<Damageable>();
            target.transform.SetParent(_root.transform);
            target.transform.position = new Vector3(0f, 0f, 8f);
            target.Init(100);
            var tuning = ScriptableObject.CreateInstance<EnemyTuning>();
            tuning.moveSpeed = 0f;                            // 밀려나는 것만 보이게 멈춰 둔다
            var enemy = new GameObject("Charger");
            enemy.transform.SetParent(_root.transform);
            var knockback = enemy.AddComponent<Knockback>();
            TestRig.SetField(knockback, "feel", _feel);
            var charger = enemy.AddComponent<EnemyCharger>();
            charger.Init(tuning, target);
            yield return null;
            float before = enemy.transform.position.z;
            enemy.GetComponent<Damageable>().ApplyDamage(10);
            yield return null;
            Assert.AreEqual(before - 0.3f, enemy.transform.position.z, 0.05f);   // knockbackDistance 0.3
            Object.Destroy(tuning);
        }

        [UnityTest]
        public IEnumerator Knockback_is_scaled_by_the_enemy_tuning()
        {
            TestRig.MakeNavFloor(_root.transform, 30f);
            var target = new GameObject("Target").AddComponent<Damageable>();
            target.transform.SetParent(_root.transform);
            target.transform.position = new Vector3(0f, 0f, 8f);
            target.Init(100);
            var tuning = ScriptableObject.CreateInstance<EnemyTuning>();
            tuning.moveSpeed = 0f;
            tuning.knockbackScale = 0.2f;                     // 큰 생물처럼 잘 밀리지 않는 적
            var enemy = new GameObject("Heavy");
            enemy.transform.SetParent(_root.transform);
            var knockback = enemy.AddComponent<Knockback>();
            TestRig.SetField(knockback, "feel", _feel);
            enemy.AddComponent<EnemyCharger>().Init(tuning, target);
            yield return null;
            float before = enemy.transform.position.z;
            enemy.GetComponent<Damageable>().ApplyDamage(10);
            yield return null;
            Assert.AreEqual(before - 0.06f, enemy.transform.position.z, 0.02f);   // 0.3 × 0.2
            Object.Destroy(tuning);
        }
    }
}
