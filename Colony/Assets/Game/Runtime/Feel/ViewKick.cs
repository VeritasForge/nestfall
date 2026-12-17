using UnityEngine;

namespace Colony.Game
{
    // 카메라에 붙는 흔들림 전용 층. 사격 반동, 피격 흔들림, 대시할 때 넓어지는 시야를 맡는다.
    // 시점(마우스) 회전은 부모(CameraPivot)가 맡으므로 서로 덮어쓰지 않는다.
    public sealed class ViewKick : MonoBehaviour
    {
        const float RecoilCap = 2f;               // 연사할 때 반동이 쌓이는 한도(한 발 반동의 배수)
        const float FovChangeSeconds = 0.1f;      // 시야가 넓어지거나 돌아오는 데 걸리는 시간

        FeelTuning _feel;
        Camera _camera;
        PlayerMotor _motor;
        float _baseFov;
        bool _aiming;
        float _aimFovNow;       // 조준에 따른 시야(평소 ↔ 조준 시야, 실제 시간으로 움직인다)
        float _dashFovNow;      // 대시로 넓어진 만큼(게임 시간으로 움직인다)
        float _recoil;
        float _shakeLeft;
        Vector2 _shake;

        public void Init(FeelTuning feel, Camera camera, PlayerMotor motor)
        {
            _feel = feel;
            _camera = camera;
            _motor = motor;
            if (camera != null) _baseFov = camera.fieldOfView;
            _aimFovNow = _baseFov;
            _dashFovNow = 0f;
        }

        // 조준 모드: 시야를 FeelTuning.aimFov로 좁힌다(확대). 풀면 원래 시야로 돌아온다.
        public void SetAim(bool aiming) => _aiming = aiming;

        public void Kick()
        {
            if (_feel == null || _feel.recoilDegrees <= 0f) return;
            _recoil = Mathf.Min(_recoil + _feel.recoilDegrees, _feel.recoilDegrees * RecoilCap);
            ApplyRotation();
        }

        public void Shake()
        {
            if (_feel == null || _feel.damageShakeDegrees <= 0f || _feel.damageShakeSeconds <= 0f) return;
            _shakeLeft = _feel.damageShakeSeconds;
        }

        void LateUpdate()
        {
            if (_feel == null) return;
            float dt = Time.deltaTime;

            if (_recoil > 0f)
            {
                float rate = _feel.recoilReturnSeconds > 0f ? _feel.recoilDegrees / _feel.recoilReturnSeconds : float.MaxValue;
                _recoil = Mathf.MoveTowards(_recoil, 0f, rate * dt);
            }

            _shake = Vector2.zero;
            if (_shakeLeft > 0f)
            {
                _shakeLeft = Mathf.Max(0f, _shakeLeft - dt);
                _shake = Random.insideUnitCircle * (_feel.damageShakeDegrees * _shakeLeft / _feel.damageShakeSeconds);
            }
            ApplyRotation();

            if (_camera != null && _motor != null)
            {
                // 조준과 대시를 따로 움직여 더한다: 대시의 넓어짐은 전처럼 0.1초, 조준은 aimSeconds.
                // 조준은 실제 시간으로 — 조준한 채 시간이 멈추는 화면이 열려도 시야가 평소로 돌아온다.
                float dashRate = Mathf.Max(Mathf.Abs(_feel.dashFovBoost), 0.01f) / FovChangeSeconds;
                float aimRate = Mathf.Abs(_baseFov - _feel.aimFov) / Mathf.Max(0.01f, _feel.aimSeconds);
                _dashFovNow = Mathf.MoveTowards(_dashFovNow, _motor.IsDashing ? _feel.dashFovBoost : 0f, dashRate * dt);
                _aimFovNow = Mathf.MoveTowards(_aimFovNow, _aiming ? _feel.aimFov : _baseFov, aimRate * Time.unscaledDeltaTime);
                _camera.fieldOfView = _aimFovNow + _dashFovNow;
            }
        }

        void ApplyRotation()
        {
            transform.localRotation = Quaternion.Euler(-_recoil + _shake.y, _shake.x, 0f);
        }
    }
}
