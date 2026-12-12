using UnityEngine;

namespace Colony.Game
{
    // 걷기와 점프. 입력을 직접 읽지 않고 밖에서 넘겨받는다(검사에서도 같은 방법으로 움직인다).
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        const float GroundStickVelocity = -2f;   // 땅에 붙어 있게 하는 작은 아래 방향 속도

        CharacterController _controller;
        PlayerTuning _tuning;
        Vector2 _move;
        bool _jumpRequested;
        float _verticalVelocity;

        public bool IsGrounded => _controller != null && _controller.isGrounded;

        public void Init(PlayerTuning tuning)
        {
            _tuning = tuning;
            _controller = GetComponent<CharacterController>();
            // 기본값(0.001m)이면 초당 화면 수가 매우 높을 때 한 프레임의 아래 방향 이동이 무시되어
            // 땅에 닿았는지가 깜빡인다. 0으로 두어 아주 작은 이동도 항상 처리하게 한다.
            _controller.minMoveDistance = 0f;
        }

        public void SetMoveInput(Vector2 move)
        {
            _move = Vector2.ClampMagnitude(move, 1f);
        }

        public void RequestJump()
        {
            _jumpRequested = true;
        }

        void Update()
        {
            if (_tuning == null) return;
            float dt = Time.deltaTime;

            bool grounded = _controller.isGrounded;
            if (grounded && _verticalVelocity < 0f) _verticalVelocity = GroundStickVelocity;
            if (_jumpRequested && grounded)
                _verticalVelocity = Mathf.Sqrt(2f * _tuning.jumpHeight * -_tuning.gravity);
            _jumpRequested = false;
            _verticalVelocity += _tuning.gravity * dt;

            Vector3 planar = (transform.right * _move.x + transform.forward * _move.y) * _tuning.moveSpeed;
            _controller.Move((planar + Vector3.up * _verticalVelocity) * dt);
        }
    }
}
