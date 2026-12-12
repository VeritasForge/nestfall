using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    public class PlayerMotorDashTests : PlayerMotorFixture
    {
        [UnityTest]
        public IEnumerator Dash_into_wall_does_not_pass_through()
        {
            yield return WaitUntilGrounded();
            Assert.IsTrue(_motor.RequestDash());          // 입력이 없으면 앞(z+)으로
            yield return new WaitForSeconds(0.5f);
            Assert.Less(_motor.transform.position.z, 2.75f);    // 벽의 앞면보다 앞에 있다
            Assert.Greater(_motor.transform.position.z, 1.0f);  // 실제로 움직였다
        }

        [UnityTest]
        public IEnumerator Dash_covers_about_the_dash_distance_in_the_move_direction()
        {
            yield return WaitUntilGrounded();
            _motor.SetMoveInput(new Vector2(0f, -1f));    // 뒤로
            Assert.IsTrue(_motor.RequestDash());
            _motor.SetMoveInput(Vector2.zero);
            yield return new WaitForSeconds(0.5f);
            float z = _motor.transform.position.z;        // dashDistance 6 → 약 -6m
            Assert.Less(z, -5f);
            Assert.Greater(z, -7f);
        }

        [UnityTest]
        public IEnumerator Dash_spends_charges_and_refuses_when_empty_or_already_dashing()
        {
            yield return WaitUntilGrounded();
            _motor.transform.Rotate(0f, 180f, 0f);        // 벽 반대쪽을 보게 한다
            Assert.IsTrue(_motor.RequestDash());
            Assert.IsFalse(_motor.RequestDash());         // 대시 중에는 거절하고 충전도 쓰지 않는다
            Assert.AreEqual(1, _motor.Dash.Available);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(_motor.RequestDash());
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(_motor.RequestDash());         // 충전이 없다
            Assert.AreEqual(0, _motor.Dash.Available);
        }

        [UnityTest]
        public IEnumerator Dash_charge_comes_back_after_the_recharge_time()
        {
            yield return WaitUntilGrounded();
            _motor.transform.Rotate(0f, 180f, 0f);
            Assert.IsTrue(_motor.RequestDash());
            Assert.AreEqual(1, _motor.Dash.Available);
            yield return new WaitForSeconds(1.7f);        // dashRechargeSeconds 1.5
            Assert.AreEqual(2, _motor.Dash.Available);
        }

        [UnityTest]
        public IEnumerator Is_dashing_only_during_the_dash()
        {
            yield return WaitUntilGrounded();
            _motor.transform.Rotate(0f, 180f, 0f);
            Assert.IsFalse(_motor.IsDashing);
            Assert.IsTrue(_motor.RequestDash());
            Assert.IsTrue(_motor.IsDashing);
            yield return new WaitForSeconds(0.3f);       // dashDuration 0.15
            Assert.IsFalse(_motor.IsDashing);
        }

        [UnityTest]
        public IEnumerator Dash_widens_the_view_and_then_returns()
        {
            var view = new GameObject("View");
            view.transform.SetParent(_motor.transform, false);
            var camera = view.AddComponent<Camera>();
            float baseFov = camera.fieldOfView;
            var feel = ScriptableObject.CreateInstance<FeelTuning>();
            view.AddComponent<ViewKick>().Init(feel, camera, _motor);
            yield return WaitUntilGrounded();
            _motor.transform.Rotate(0f, 180f, 0f);
            Assert.IsTrue(_motor.RequestDash());
            yield return new WaitForSeconds(0.1f);
            Assert.Greater(camera.fieldOfView, baseFov + 3f);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(baseFov, camera.fieldOfView, 0.01f);
            Object.Destroy(feel);
        }
    }
}
