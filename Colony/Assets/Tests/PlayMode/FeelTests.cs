using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 플레이어 쪽 손맛: 피해 알림, 반동, 피격 흔들림, 총구 섬광.
    public class FeelTests
    {
        GameObject _root;
        FeelTuning _feel;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            _feel = ScriptableObject.CreateInstance<FeelTuning>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_feel);
        }

        ViewKick MakeView(out Transform view)
        {
            var go = new GameObject("View");
            go.transform.SetParent(_root.transform, false);
            var camera = go.AddComponent<Camera>();
            var kick = go.AddComponent<ViewKick>();
            kick.Init(_feel, camera, null);
            view = go.transform;
            return kick;
        }

        [UnityTest]
        public IEnumerator Damageable_reports_the_damage_actually_taken()
        {
            var body = _root.AddComponent<Damageable>();
            body.Init(100);
            int total = 0;
            body.Damaged += amount => total += amount;
            body.ApplyDamage(30);
            body.ApplyDamage(500);
            yield return null;
            Assert.AreEqual(100, total);                    // 30 + 남은 70
        }

        [UnityTest]
        public IEnumerator Kick_tilts_the_view_up_and_it_comes_back()
        {
            var kick = MakeView(out Transform view);
            yield return null;
            kick.Kick();
            Assert.Greater(view.forward.y, 0.005f);         // 요청 즉시 위로 튄다
            yield return new WaitForSeconds(0.4f);          // recoilReturnSeconds 0.12
            yield return null;   // ViewKick은 LateUpdate에서 움직이므로 그 프레임이 끝난 뒤에 본다
            Assert.AreEqual(0f, Vector3.Angle(view.forward, Vector3.forward), 0.05f);
        }

        [UnityTest]
        public IEnumerator First_shot_lands_where_the_view_pointed_before_the_recoil()
        {
            var player = TestRig.MakePlayer(_root.transform, Vector3.zero);
            player.SetControlEnabled(false);
            var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.transform.SetParent(_root.transform);
            target.transform.position = new Vector3(0f, 1.6f, 20f);    // 눈높이, 20m 앞
            target.transform.localScale = Vector3.one * 0.2f;            // 반동 0.8°면 20m에서 0.28m 위로 빗나간다
            var body = target.AddComponent<Damageable>();
            body.Init(100);
            Physics.SyncTransforms();
            yield return null;

            player.Weapon.SetFireHeld(true);
            yield return null;
            player.Weapon.SetFireHeld(false);
            Assert.Less(body.Health.Current, 100);
        }

        [UnityTest]
        public IEnumerator Nearby_explosion_shakes_the_view_but_a_far_one_does_not()
        {
            var player = TestRig.MakePlayer(_root.transform, Vector3.zero);
            player.SetControlEnabled(false);
            var view = player.GetComponentInChildren<Camera>().transform;
            yield return null;
            Explosion.Detonate(new Vector3(0f, 0f, 40f), 3.5f, 90, 1, null, null);   // 멀리(반경 × 3 밖)
            yield return null;
            Assert.AreEqual(0f, Vector3.Angle(view.forward, player.transform.forward), 0.01f);
            Explosion.Detonate(new Vector3(0f, 0f, 6f), 3.5f, 90, 1, null, null);    // 가까이
            yield return null;
            Assert.Greater(Vector3.Angle(view.forward, player.transform.forward), 0.01f);
        }

        [UnityTest]
        public IEnumerator Zero_recoil_turns_the_kick_off()
        {
            _feel.recoilDegrees = 0f;
            var kick = MakeView(out Transform view);
            yield return null;
            kick.Kick();
            Assert.AreEqual(0f, Vector3.Angle(view.forward, Vector3.forward), 0.001f);
        }

        [UnityTest]
        public IEnumerator Shake_moves_the_view_briefly()
        {
            var kick = MakeView(out Transform view);
            yield return null;
            kick.Shake();
            float maxAngle = 0f;
            for (int i = 0; i < 5; i++)
            {
                yield return null;
                maxAngle = Mathf.Max(maxAngle, Vector3.Angle(view.forward, Vector3.forward));
            }
            Assert.Greater(maxAngle, 0.05f);
            yield return new WaitForSeconds(0.4f);          // damageShakeSeconds 0.2
            yield return null;   // WaitForSeconds는 Update 단계에서 돌아오므로, 그 프레임의 LateUpdate가 시간을 반영한 뒤에 본다
            Assert.AreEqual(0f, Vector3.Angle(view.forward, Vector3.forward), 0.05f);
        }

        MuzzleFlash MakeMuzzle(out Light light, out GameObject glow, out Transform gun)
        {
            gun = new GameObject("Gun").transform;
            gun.SetParent(_root.transform, false);
            var muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(gun, false);
            light = muzzle.AddComponent<Light>();
            glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.transform.SetParent(muzzle.transform, false);
            var flash = muzzle.AddComponent<MuzzleFlash>();
            TestRig.SetField(flash, "flashLight", light);
            TestRig.SetField(flash, "glow", glow);
            TestRig.SetField(flash, "gun", gun);
            flash.Init(_feel);
            return flash;
        }

        [UnityTest]
        public IEnumerator Muzzle_flash_lights_up_briefly_and_kicks_the_gun_back()
        {
            var flash = MakeMuzzle(out Light light, out GameObject glow, out Transform gun);
            yield return null;
            Assert.IsFalse(light.enabled);
            Assert.IsFalse(glow.activeSelf);
            flash.Flash();
            Assert.IsTrue(light.enabled);
            Assert.IsTrue(glow.activeSelf);
            Assert.Less(gun.localPosition.z, 0f);           // 요청 즉시 뒤로 밀린다
            yield return new WaitForSeconds(0.25f);         // muzzleFlashSeconds 0.05
            Assert.IsFalse(light.enabled);
            Assert.IsFalse(glow.activeSelf);
            Assert.AreEqual(0f, gun.localPosition.z, 0.001f);
        }

        [UnityTest]
        public IEnumerator Zero_seconds_turns_the_muzzle_flash_off()
        {
            _feel.muzzleFlashSeconds = 0f;
            var flash = MakeMuzzle(out Light light, out GameObject glow, out Transform gun);
            yield return null;
            flash.Flash();
            Assert.IsFalse(light.enabled);
            Assert.IsFalse(glow.activeSelf);
        }
    }
}
