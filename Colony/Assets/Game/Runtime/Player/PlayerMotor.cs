using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 걷기, 점프, 대시. 입력을 직접 읽지 않고 밖에서 넘겨받는다(검사에서도 같은 방법으로 움직인다).
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        const float GroundStickVelocity = -2f;   // 땅에 붙어 있게 하는 작은 아래 방향 속도

        CharacterController _controller;
        PlayerTuning _tuning;
        PlayerStats _stats;
        int _baseDashBonus;   // 장비 해금(보조 추진기)으로 늘어난 대시. 판 안의 강화(추가 추진기)와 더한다
        Vector2 _move;
        bool _jumpRequested;
        float _verticalVelocity;
        float _dashTimeLeft;
        Vector3 _dashVelocity;

        public DashCharges Dash { get; private set; }
        public bool IsDashing => _dashTimeLeft > 0f;
        public event System.Action Dashed;
        public event System.Action AirJumped;       // 공중 점프(더블 점프)를 쓴 순간
        public int AirJumpsLeft { get; private set; }
        public float SpeedScale { get; set; } = 1f;         // 조준 중에 걷기에만 곱한다(대시 속도는 그대로)
        public bool IsGrounded => _controller != null && _controller.isGrounded;
        public float MoveSpeed => _tuning == null ? 0f : _tuning.moveSpeed * (_stats != null ? _stats.MoveSpeedMultiplier : 1f);

        public void Init(PlayerTuning tuning)
        {
            _tuning = tuning;
            _controller = GetComponent<CharacterController>();
            // 기본값(0.001m)이면 초당 화면 수가 매우 높을 때 한 프레임의 아래 방향 이동이 무시되어
            // 땅에 닿았는지가 깜빡인다. 0으로 두어 아주 작은 이동도 항상 처리하게 한다.
            _controller.minMoveDistance = 0f;
            Dash = new DashCharges(tuning.dashCharges, tuning.dashRechargeSeconds);
            AirJumpsLeft = tuning.airJumps;
        }

        // 고른 강화를 따른다(가벼운 장비, 추가 추진기, 빠른 충전). 강화가 바뀌면 대시 횟수와 충전 시간을 다시 계산한다.
        public void UseStats(PlayerStats stats)
        {
            if (_stats != null) _stats.Changed -= ApplyStats;
            _stats = stats;
            if (_stats != null) _stats.Changed += ApplyStats;
            ApplyStats();
        }

        // 판을 시작할 때 장비 해금이 주는 대시 수.
        public void SetBaseDashBonus(int charges)
        {
            _baseDashBonus = charges;
            ApplyStats();
        }

        void ApplyStats()
        {
            Dash.SetMax(_tuning.dashCharges + _baseDashBonus + (_stats != null ? _stats.ExtraDashCharges : 0));
            Dash.SetRechargeSeconds(_tuning.dashRechargeSeconds * (_stats != null ? _stats.DashRechargeMultiplier : 1f));
        }

        public void SetMoveInput(Vector2 move)
        {
            _move = Vector2.ClampMagnitude(move, 1f);
        }

        public void RequestJump()
        {
            _jumpRequested = true;
        }

        // 이동 입력 방향으로, 입력이 없으면 앞으로 짧게 돌진한다. 충전이 없거나 이미 대시 중이면 false.
        public bool RequestDash()
        {
            if (_tuning == null || _dashTimeLeft > 0f) return false;
            if (_tuning.dashDuration <= 0f || !Dash.TryUse()) return false;

            Vector3 direction = _move.sqrMagnitude > 0.01f
                ? (transform.right * _move.x + transform.forward * _move.y).normalized
                : transform.forward;
            _dashVelocity = direction * (_tuning.dashDistance / _tuning.dashDuration);
            _dashTimeLeft = _tuning.dashDuration;
            Dashed?.Invoke();
            _verticalVelocity = 0f;
            return true;
        }

        void Update()
        {
            if (_tuning == null) return;
            float dt = Time.deltaTime;
            Dash.Tick(dt);

            // 대시 중에는 중력 없이 대시 속도로만 움직인다. Move로 나눠 움직이므로 벽을 뚫지 않는다.
            if (_dashTimeLeft > 0f)
            {
                float step = Mathf.Min(dt, _dashTimeLeft);
                _controller.Move(_dashVelocity * step);
                _dashTimeLeft -= step;
                _jumpRequested = false;   // 대시 중에 누른 점프는 버린다(대시가 끝난 뒤 바닥에서 공중 점프로 쓰이지 않게)
                return;
            }

            bool grounded = _controller.isGrounded;
            if (grounded && _verticalVelocity < 0f) _verticalVelocity = GroundStickVelocity;
            if (grounded) AirJumpsLeft = _tuning.airJumps;
            if (_jumpRequested && grounded)
            {
                _verticalVelocity = Mathf.Sqrt(2f * _tuning.jumpHeight * -_tuning.gravity);
            }
            else if (_jumpRequested && AirJumpsLeft > 0)
            {
                // 공중 점프: 떨어지던 속도를 지우고 그 자리에서 다시 뛰어오른다. 이미 더 빠르게 오르는 중이면 깎지 않는다
                // (Space를 연달아 눌러도 한 번 누른 것보다 낮아지지 않게).
                AirJumpsLeft--;
                _verticalVelocity = Mathf.Max(_verticalVelocity, Mathf.Sqrt(2f * _tuning.airJumpHeight * -_tuning.gravity));
                AirJumped?.Invoke();
            }
            _jumpRequested = false;
            _verticalVelocity += _tuning.gravity * dt;

            Vector3 planar = (transform.right * _move.x + transform.forward * _move.y) * (MoveSpeed * SpeedScale);
            _controller.Move((planar + Vector3.up * _verticalVelocity) * dt);
        }
    }
}
