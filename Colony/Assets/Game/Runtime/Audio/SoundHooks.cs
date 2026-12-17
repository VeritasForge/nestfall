using UnityEngine;

namespace Colony.Game
{
    // 플레이어 쪽 사건을 소리로 바꾼다(플레이어에 붙는다): 사격(무기마다), 재장전, 빈 탄창, 근접, 대시, 피격.
    // 같은 오브젝트의 PlayerWeapon·Damageable·PlayerMotor를 찾아 듣는다(없는 것은 건너뜀).
    public sealed class SoundHooks : MonoBehaviour
    {
        const float HurtGapSeconds = 0.2f;   // 여러 마리에게 한꺼번에 맞아도 신음은 한 번

        PlayerWeapon _weapon;
        Damageable _body;
        PlayerMotor _motor;
        float _lastHurt = -1f;

        void Start()
        {
            _weapon = GetComponent<PlayerWeapon>();
            _body = GetComponent<Damageable>();
            _motor = GetComponent<PlayerMotor>();
            if (_weapon != null)
            {
                _weapon.Fired += OnFired;
                _weapon.ReloadStarted += OnReload;
                _weapon.DryFired += OnDryFire;
                _weapon.MeleeSwung += OnMelee;
                _weapon.GrenadeThrown += OnThrow;
                _weapon.Slashed += OnSlash;
            }
            if (_body != null) _body.Damaged += OnHurt;
            if (_motor != null)
            {
                _motor.Dashed += OnDash;
                _motor.AirJumped += OnAirJump;
            }
        }

        void OnDestroy()
        {
            if (_weapon != null)
            {
                _weapon.Fired -= OnFired;
                _weapon.ReloadStarted -= OnReload;
                _weapon.DryFired -= OnDryFire;
                _weapon.MeleeSwung -= OnMelee;
                _weapon.GrenadeThrown -= OnThrow;
                _weapon.Slashed -= OnSlash;
            }
            if (_body != null) _body.Damaged -= OnHurt;
            if (_motor != null)
            {
                _motor.Dashed -= OnDash;
                _motor.AirJumped -= OnAirJump;
            }
        }

        void OnFired()
        {
            var tuning = _weapon.Current?.Tuning;
            if (tuning == null) return;
            switch (tuning.kind)
            {
                case WeaponKind.Pellets: SoundBoard.Play2D(SoundCue.ShotgunShot); break;
                case WeaponKind.Grenade: SoundBoard.Play2D(SoundCue.LauncherShot); break;
                default: SoundBoard.Play2D(SoundCue.RifleShot); break;
            }
        }

        static void OnReload() => SoundBoard.Play2D(SoundCue.Reload);
        static void OnDryFire() => SoundBoard.Play2D(SoundCue.DryFire);
        static void OnMelee() => SoundBoard.Play2D(SoundCue.Melee);
        static void OnDash() => SoundBoard.Play2D(SoundCue.Dash);
        static void OnThrow() => SoundBoard.Play2D(SoundCue.Throw);
        static void OnSlash() => SoundBoard.Play2D(SoundCue.KnifeSlash);

        // 공중 점프: 발밑에 작은 추진 불꽃과 추진 소리(대시와 같은 소리).
        void OnAirJump()
        {
            Effects.Play(EffectKind.Spark, transform.position, Vector3.down);
            SoundBoard.Play2D(SoundCue.Dash);
        }

        void OnHurt(int amount)
        {
            if (Time.time - _lastHurt < HurtGapSeconds && _lastHurt >= 0f) return;
            _lastHurt = Time.time;
            SoundBoard.Play2D(SoundCue.PlayerHurt);
        }
    }
}
