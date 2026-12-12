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
            Assert.AreEqual(0f, Vector3.Angle(view.forward, Vector3.forward), 0.05f);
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
