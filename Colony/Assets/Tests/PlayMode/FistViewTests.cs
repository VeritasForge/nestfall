using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 눈에 보이는 주먹: 근접 공격(F)을 하면 팔 모델이 나타나 자기의 길(SwingPath)을 따라 내질렀다 돌아오고 사라진다. 평소에는 보이지 않는다.
    // 왼손으로 치므로 오른손에 든 총·칼 모델은 그동안에도 그대로 보인다.
    public class FistViewTests
    {
        static readonly Vector3 Back = new Vector3(-0.3f, -0.3f, 0.2f), Out = new Vector3(-0.05f, -0.1f, 0.6f);
        GameObject _root;
        Player _player;
        FistView _fist;
        Transform _model;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            _player = TestRig.MakePlayer(_root.transform, Vector3.zero);
            var holder = new GameObject("FistView");
            holder.SetActive(false);
            holder.transform.SetParent(_player.GetComponentInChildren<Camera>().transform, false);
            _model = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            Object.Destroy(_model.GetComponent<Collider>());
            _model.SetParent(holder.transform, false);
            // 길: 물러난 자리 → 다 뻗은 자리(손목을 튼다) → 물러난 자리. 0.25초.
            _model.gameObject.AddComponent<SwingPath>().Set(0.25f,
                new[] { Back, Out, Back }, new[] { Quaternion.identity, Quaternion.Euler(0f, 0f, 60f), Quaternion.identity });
            _fist = holder.AddComponent<FistView>();
            TestRig.SetField(_fist, "model", _model);
            holder.SetActive(true);
            _fist.Bind(_player.Weapon);
        }

        [TearDown]
        public void TearDown() => Object.Destroy(_root);

        [UnityTest]
        public IEnumerator Fist_shows_on_melee_and_hides_after()
        {
            yield return null;
            Assert.IsFalse(_fist.Showing);
            Assert.IsFalse(_model.gameObject.activeSelf);
            _player.Weapon.RequestMelee();
            Assert.IsTrue(_fist.Showing);
            Assert.IsTrue(_model.gameObject.activeSelf);
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(_fist.Showing);
            Assert.IsFalse(_model.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Fist_follows_its_path_and_returns()
        {
            yield return null;
            _player.Weapon.RequestMelee();
            Assert.AreEqual(0f, Vector3.Distance(Back, _model.localPosition), 0.01f, "물러난 자리에서 시작");
            float nearest = float.MaxValue, mostTurned = 0f;
            float until = Time.time + 0.4f;
            while (Time.time < until)
            {
                if (_model.gameObject.activeSelf)
                {
                    nearest = Mathf.Min(nearest, Vector3.Distance(Out, _model.localPosition));
                    mostTurned = Mathf.Max(mostTurned, Quaternion.Angle(Quaternion.identity, _model.localRotation));
                }
                yield return null;
            }
            Assert.Less(nearest, 0.12f, "다 뻗은 자리 가까이까지 간다");
            Assert.Greater(mostTurned, 35f, "손목을 튼다");
            Assert.IsFalse(_fist.Showing);
            Assert.IsFalse(_model.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Held_weapon_stays_visible_while_punching()
        {
            var gun = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gun.transform.SetParent(_player.GetComponentInChildren<Camera>().transform, false);
            gun.AddComponent<WeaponViews>();
            _fist.Bind(_player.Weapon);                                 // 손에 든 모델이 생긴 뒤에 다시 잇는다
            yield return null;
            _player.Weapon.RequestMelee();
            yield return null;
            Assert.IsTrue(_fist.Showing);
            Assert.IsTrue(gun.GetComponent<Renderer>().enabled);
        }

        [UnityTest]
        public IEnumerator Second_punch_restarts_cleanly()
        {
            yield return null;
            _player.Weapon.RequestMelee();
            yield return new WaitForSeconds(0.1f);
            _player.Weapon.RequestMelee();                              // 쿨다운(0.6초) 안이라 무시된다
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(_fist.Showing);
            Assert.IsFalse(_model.gameObject.activeSelf);
        }
    }
}
