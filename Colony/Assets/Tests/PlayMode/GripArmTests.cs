using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 총을 쥔 팔: 총으로 때리는(F) 동안에만 보이고, 그동안 손은 총의 손잡이에 붙어 다니며 팔은 팔꿈치 자리에서 뻗어 온다.
    public class GripArmTests
    {
        static readonly Vector3 Elbow = new Vector3(0.1f, -0.9f, -0.3f);       // 총 자리 기준
        static readonly Vector3 Palm = new Vector3(0.01f, -0.02f, -0.04f);     // 팔 기준
        static readonly Vector3 ThumbSide = new Vector3(-0.8f, 0.5f, 0.3f).normalized;

        GameObject _root;
        Player _player;
        WeaponViews _views;
        WeaponTuning _gun;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            _player = TestRig.MakePlayer(_root.transform, Vector3.zero, withMuzzle: true, withViews: true);
            _player.SetControlEnabled(false);
            _views = _player.GetComponentInChildren<WeaponViews>(true);
            _gun = (WeaponTuning)typeof(Player).GetField("weaponTuning",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(_player);

            // 모델 본(꺼 둔 오브젝트): 몸통, 손잡이(비스듬히 선 축), 팔(꺼 둔 채).
            var view = new GameObject("GunView");
            view.SetActive(false);
            view.transform.SetParent(_root.transform);
            GameObject.CreatePrimitive(PrimitiveType.Cube).transform.SetParent(view.transform, false);
            var grip = new GameObject("Grip").transform;
            grip.SetParent(view.transform, false);
            grip.localPosition = new Vector3(0f, -0.1f, -0.2f);
            grip.localRotation = Quaternion.Euler(25f, 0f, 0f);
            var arm = new GameObject("Arm");
            arm.transform.SetParent(view.transform, false);
            arm.transform.localScale = Vector3.one * 0.8f;
            arm.AddComponent<GripArm>().Set(grip, Elbow, Palm, ThumbSide);
            arm.SetActive(false);
            _gun.viewModel = view;
        }

        [TearDown]
        public void TearDown() => Object.Destroy(_root);

        [UnityTest]
        public IEnumerator Arm_shows_only_while_the_gun_strikes()
        {
            _player.SetArmed(true);
            yield return null;
            yield return null;
            var arm = _views.Current.transform.Find("Arm").gameObject;
            Assert.IsFalse(arm.activeSelf, "들고만 있을 때는 보이지 않는다");

            _player.Weapon.RequestMelee();
            yield return null;
            yield return null;
            Assert.IsTrue(_views.Swinging);
            Assert.IsTrue(arm.activeSelf, "때리는 동안 보인다");

            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(_views.Swinging);
            Assert.IsFalse(arm.activeSelf, "끝나면 다시 숨는다");
        }

        [UnityTest]
        public IEnumerator Hand_stays_on_the_grip_and_the_arm_reaches_from_the_elbow()
        {
            _player.SetArmed(true);
            yield return null;
            var view = _views.Current.transform;
            var arm = view.Find("Arm");
            var grip = view.Find("Grip");
            var restRotation = view.localRotation;
            _player.Weapon.RequestMelee();
            yield return null;
            yield return null;
            float mostTurned = 0f;
            int frames = 0;
            while (_views.Swinging)
            {
                mostTurned = Mathf.Max(mostTurned, Quaternion.Angle(restRotation, view.localRotation));
                Vector3 elbow = _views.transform.TransformPoint(Elbow);
                Vector3 forearm = grip.position - elbow;
                Assert.AreEqual(0f, Vector3.Distance(grip.position, arm.TransformPoint(Palm)), 0.001f, "쥔 자리가 손잡이에 있다");
                Assert.AreEqual(0f, Vector3.Angle(forearm, arm.forward), 0.5f, "팔은 팔꿈치에서 손잡이 쪽으로 뻗는다");
                Assert.AreEqual(0f, Vector3.Angle(Vector3.ProjectOnPlane(grip.up, forearm), Vector3.ProjectOnPlane(arm.TransformDirection(ThumbSide), forearm)), 0.5f,
                    "쥔 손이 손잡이 축을 감싼다");
                frames++;
                yield return null;
            }
            Assert.Greater(frames, 3);
            Assert.Greater(mostTurned, 30f, "총이 도는 동안에도 붙어 있었다");
        }
    }
}
