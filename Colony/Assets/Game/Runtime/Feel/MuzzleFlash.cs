using UnityEngine;

namespace Colony.Game
{
    // 총구에 붙는다. 쏠 때 총구에서 불꽃 효과(파티클)를 내고 총을 뒤로 밀었다가 되돌린다. 빛(Light)은 있으면 잠깐 켠다.
    public sealed class MuzzleFlash : MonoBehaviour
    {
        [SerializeField] Light flashLight;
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

        // scale: 무기마다의 불꽃 크기(WeaponTuning.muzzleScale).
        public void Flash(float scale = 1f)
        {
            if (_feel == null || _feel.muzzleFlashSeconds <= 0f) return;
            _left = _feel.muzzleFlashSeconds;
            Effects.Play(EffectKind.Muzzle, transform.position, transform.forward, scale, transform);   // 총구를 따라감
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
        }

        void SetGunKick(float amount)
        {
            if (gun != null) gun.localPosition = _gunRest + Vector3.back * (_feel.gunKickDistance * amount);
        }
    }
}
