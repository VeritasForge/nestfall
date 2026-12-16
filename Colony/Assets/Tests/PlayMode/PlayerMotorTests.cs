using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    public class PlayerMotorTests : PlayerMotorFixture
    {
        [UnityTest]
        public IEnumerator Move_input_moves_the_body_at_move_speed()
        {
            yield return WaitUntilGrounded();
            _motor.SetMoveInput(new Vector2(0f, -1f));   // 뒤로: 벽이 없는 쪽
            yield return new WaitForSeconds(0.5f);
            float z = _motor.transform.position.z;        // moveSpeed 8 → 약 -4m
            Assert.Less(z, -3f);
            Assert.Greater(z, -5.5f);
        }

        [UnityTest]
        public IEnumerator Jump_leaves_the_ground_and_lands_again()
        {
            yield return WaitUntilGrounded();
            _motor.RequestJump();
            yield return new WaitForSeconds(0.15f);
            Assert.Greater(_motor.transform.position.y, 0.4f);
            yield return new WaitForSeconds(1f);
            Assert.Less(_motor.transform.position.y, 0.15f);
            Assert.IsTrue(_motor.IsGrounded);
        }

        // 더블 점프: 공중에서 한 번 더 뛰어오른다(1.0m). 땅에 닿기 전에는 한 번뿐이고, 닿으면 다시 찬다.
        [UnityTest]
        public IEnumerator Air_jump_rises_again()
        {
            int airJumps = 0;
            _motor.AirJumped += () => airJumps++;
            yield return WaitUntilGrounded();
            _motor.RequestJump();
            yield return new WaitForSeconds(0.45f);          // 꼭대기를 지나 떨어지는 중
            float before = _motor.transform.position.y;
            _motor.RequestJump();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1, airJumps);
            Assert.Greater(_motor.transform.position.y, before + 0.5f);
        }

        [UnityTest]
        public IEnumerator Air_jump_works_once_until_landing()
        {
            int airJumps = 0;
            _motor.AirJumped += () => airJumps++;
            yield return WaitUntilGrounded();
            _motor.RequestJump();
            yield return new WaitForSeconds(0.15f);
            _motor.RequestJump();
            yield return new WaitForSeconds(0.1f);
            _motor.RequestJump();                            // 세 번째는 안 된다
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(1, airJumps);
            Assert.AreEqual(0, _motor.AirJumpsLeft);
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(_motor.IsGrounded);
            Assert.AreEqual(1, _motor.AirJumpsLeft);
        }

        // 뛰지 않고 떨어지는 중에도 공중 점프 한 번은 쓸 수 있다.
        [UnityTest]
        public IEnumerator Falling_off_a_ledge_still_allows_one_air_jump()
        {
            int airJumps = 0;
            _motor.AirJumped += () => airJumps++;
            yield return WaitUntilGrounded();
            var controller = _motor.GetComponent<CharacterController>();
            controller.enabled = false;
            _motor.transform.position = new Vector3(0f, 3f, -5f);   // 공중에 놓는다(턱에서 떨어진 것처럼)
            controller.enabled = true;
            yield return new WaitForSeconds(0.1f);
            Assert.IsFalse(_motor.IsGrounded);
            _motor.RequestJump();
            yield return null;
            yield return null;
            Assert.AreEqual(1, airJumps);
            _motor.RequestJump();
            yield return null;
            yield return null;
            Assert.AreEqual(1, airJumps);
        }

        [UnityTest]
        public IEnumerator Ground_jump_does_not_use_the_air_jump()
        {
            yield return WaitUntilGrounded();
            _motor.RequestJump();
            yield return null;
            yield return null;
            Assert.AreEqual(1, _motor.AirJumpsLeft);
        }

        [UnityTest]
        public IEnumerator Wall_blocks_movement()
        {
            yield return WaitUntilGrounded();
            _motor.SetMoveInput(new Vector2(0f, 1f));    // 앞으로: 벽 쪽
            yield return new WaitForSeconds(1.5f);
            float z = _motor.transform.position.z;
            Assert.Greater(z, 1.5f);                      // 벽까지는 갔다
            Assert.Less(z, 2.6f);                         // 벽의 앞면(2.75)을 넘지 못했다
        }
    }
}
