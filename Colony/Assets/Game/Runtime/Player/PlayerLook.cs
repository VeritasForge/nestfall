using System;
using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 마우스로 시점을 돌린다. 좌우는 몸통을, 상하는 카메라 축을 돌린다.
    public sealed class PlayerLook : MonoBehaviour
    {
        const float PitchLimit = 85f;

        PlayerTuning _tuning;
        Transform _cameraPivot;
        float _pitch;

        public float Sensitivity { get; private set; }
        public float SensitivityScale { get; set; } = 1f;   // 조준 중에 시선에만 곱한다(저장되는 감도는 그대로)
        public event Action<float> SensitivityChanged;   // 키로 바꿨을 때만 발생

        public void Init(PlayerTuning tuning, Transform cameraPivot)
        {
            _tuning = tuning;
            _cameraPivot = cameraPivot;
            Sensitivity = tuning.mouseSensitivity;
        }

        // 저장해 둔 값을 불러올 때 쓴다.
        public void SetSensitivity(float value)
        {
            Sensitivity = MouseSensitivity.Clamp(value);
        }

        // steps만큼 10%씩 올리거나(+) 내린다(-).
        public void AdjustSensitivity(int steps)
        {
            Sensitivity = MouseSensitivity.Step(Sensitivity, steps);
            SensitivityChanged?.Invoke(Sensitivity);
        }

        public void AddLook(Vector2 delta)
        {
            if (_tuning == null) return;
            float sensitivity = Sensitivity * SensitivityScale;
            transform.Rotate(0f, delta.x * sensitivity, 0f, Space.Self);
            _pitch = Mathf.Clamp(_pitch - delta.y * sensitivity, -PitchLimit, PitchLimit);
            if (_cameraPivot != null)
                _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }
    }
}
