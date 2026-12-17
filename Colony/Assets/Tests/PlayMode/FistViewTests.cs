using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 눈에 보이는 주먹: 근접 공격(F)을 하면 팔 모델이 나타나 0.25초 동안 앞으로 내질렀다 돌아오고 사라진다. 평소에는 보이지 않는다.
    public class FistViewTests
    {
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
            _model.localPosition = new Vector3(0.1f, -0.05f, 0.5f);     // 다 뻗은 자리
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
        public IEnumerator Fist_moves_forward_then_returns()
        {
            yield return null;
            _player.Weapon.RequestMelee();
            float start = _model.localPosition.z;
            yield return new WaitForSeconds(0.11f);
            Assert.Greater(_model.localPosition.z, start + 0.15f);
            Assert.LessOrEqual(_model.localPosition.z, 0.5f + 0.001f);   // 뻗은 자리를 넘지 않는다
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(start, _model.localPosition.z, 0.001f);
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
