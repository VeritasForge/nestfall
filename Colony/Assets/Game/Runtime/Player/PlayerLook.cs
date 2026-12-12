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

        public void Init(PlayerTuning tuning, Transform cameraPivot)
        {
            _tuning = tuning;
            _cameraPivot = cameraPivot;
        }

        public void AddLook(Vector2 delta)
        {
            if (_tuning == null) return;
            transform.Rotate(0f, delta.x * _tuning.mouseSensitivity, 0f, Space.Self);
            _pitch = Mathf.Clamp(_pitch - delta.y * _tuning.mouseSensitivity, -PitchLimit, PitchLimit);
            if (_cameraPivot != null)
                _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }
    }
}
