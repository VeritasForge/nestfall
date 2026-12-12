using UnityEngine;

namespace Colony.Game
{
    // 총구에 붙는다. 쏠 때 잠깐 빛을 내고 총을 뒤로 밀었다가 되돌린다.
    public sealed class MuzzleFlash : MonoBehaviour
    {
        [SerializeField] Light flashLight;
        [SerializeField] GameObject glow;
        [SerializeField] Transform gun;

        FeelTuning _feel;
        Vector3 _gunRest;
        float _left;

        public bool IsLit => _left > 0f;

        public void Init(FeelTuning feel)
        {
            _feel = feel;
            if (gun != null) _gunRest = gun.localPosition;
            SetLit(false);
        }

        public void Flash()
        {
            if (_feel == null || _feel.muzzleFlashSeconds <= 0f) return;
            _left = _feel.muzzleFlashSeconds;
            SetLit(true);
            SetGunKick(1f);
        }

        void Update()
        {
            if (_left <= 0f) return;
            _left -= Time.deltaTime;
            if (_left > 0f)
            {
                SetGunKick(_left / _feel.muzzleFlashSeconds);
                return;
            }
            _left = 0f;
            SetLit(false);
            SetGunKick(0f);
        }

        void SetLit(bool lit)
        {
            if (flashLight != null) flashLight.enabled = lit;
            if (glow != null) glow.SetActive(lit);
        }

        void SetGunKick(float amount)
        {
            if (gun != null) gun.localPosition = _gunRest + Vector3.back * (_feel.gunKickDistance * amount);
        }
    }
}
