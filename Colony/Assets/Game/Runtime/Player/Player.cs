using Colony.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Colony.Game
{
    // 플레이어의 뿌리. 입력을 읽어 각 부품에 넘긴다.
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerLook), typeof(PlayerWeapon))]
    [RequireComponent(typeof(Damageable))]
    public sealed class Player : MonoBehaviour
    {
        [SerializeField] PlayerTuning tuning;
        [SerializeField] WeaponTuning weaponTuning;
        [SerializeField] FeelTuning feel;
        [SerializeField] Transform cameraPivot;
        [Tooltip("비어 있지 않으면 키로 바꾼 마우스 감도를 이 이름으로 저장해 다음에도 쓴다.")]
        [SerializeField] string sensitivityKey;

        PlayerControls _controls;
        PlayerLook _look;
        ViewKick _view;
        MuzzleFlash _muzzle;
        readonly FireGate _fireGate = new FireGate();
        bool _controlEnabled = true;

        public PlayerMotor Motor { get; private set; }
        public PlayerLook Look => _look;
        public PlayerWeapon Weapon { get; private set; }
        public Damageable Body { get; private set; }
        public bool ControlEnabled => _controlEnabled;
        public FeelTuning Feel => feel;

        void Awake()
        {
            Motor = GetComponent<PlayerMotor>();
            _look = GetComponent<PlayerLook>();
            Motor.Init(tuning);
            _look.Init(tuning, cameraPivot);
            if (!string.IsNullOrEmpty(sensitivityKey) && PlayerPrefs.HasKey(sensitivityKey))
                _look.SetSensitivity(PlayerPrefs.GetFloat(sensitivityKey));
            _look.SensitivityChanged += SaveSensitivity;
            Body = GetComponent<Damageable>();
            Body.Init(tuning.maxHealth);
            Weapon = GetComponent<PlayerWeapon>();
            var aimCamera = cameraPivot.GetComponentInChildren<Camera>();
            Weapon.Init(tuning, weaponTuning, aimCamera);

            _view = cameraPivot.GetComponentInChildren<ViewKick>();
            if (_view != null) _view.Init(feel, aimCamera, Motor);
            _muzzle = GetComponentInChildren<MuzzleFlash>(true);
            if (_muzzle != null) _muzzle.Init(feel);
            Weapon.Fired += OnFired;
            Body.Damaged += OnDamaged;
            Explosion.Detonated += OnExplosion;
            _controls = new PlayerControls();
        }

        void OnEnable()
        {
            _controls.Enable();
            SetCursorLocked(true);
        }

        void OnDisable()
        {
            _controls.Disable();
            SetCursorLocked(false);
        }

        void OnDestroy()
        {
            Explosion.Detonated -= OnExplosion;
            _controls.Dispose();
        }

        void OnFired()
        {
            if (_view != null) _view.Kick();
            if (_muzzle != null) _muzzle.Flash();
        }

        const float ExplosionShakeRangeFactor = 3f;   // 폭발 반경의 3배 안이면 화면이 흔들린다

        void OnExplosion(Vector3 center, float radius)
        {
            if (_view == null) return;
            if ((center - transform.position).sqrMagnitude <= Mathf.Pow(radius * ExplosionShakeRangeFactor, 2f)) _view.Shake();
        }

        void SaveSensitivity(float value)
        {
            if (string.IsNullOrEmpty(sensitivityKey)) return;
            PlayerPrefs.SetFloat(sensitivityKey, value);
            PlayerPrefs.Save();
        }

        void OnDamaged(int amount)
        {
            if (_view != null) _view.Shake();
        }

        public void SetControlEnabled(bool enabled)
        {
            _controlEnabled = enabled;
            if (!enabled)
            {
                Motor.SetMoveInput(Vector2.zero);
                Weapon.SetFireHeld(false);
            }
        }

        void Update()
        {
            bool lockedThisFrame = UpdateCursorLock();
            if (!_controlEnabled) return;

            Motor.SetMoveInput(_controls.Move);
            if (Cursor.lockState == CursorLockMode.Locked) _look.AddLook(_controls.LookDelta);
            if (_controls.JumpPressed) Motor.RequestJump();
            if (_controls.DashPressed) Motor.RequestDash();

            bool aiming = Cursor.lockState == CursorLockMode.Locked;
            Weapon.SetFireHeld(_fireGate.Allow(aiming, _controls.FireHeld, lockedThisFrame));
            if (_controls.ReloadPressed) Weapon.RequestReload();
            if (_controls.MeleePressed) Weapon.RequestMelee();
            int weaponKey = _controls.WeaponKeyPressed;
            if (weaponKey > 0) Weapon.Equip(weaponKey - 1);
            if (_controls.SensitivityDownPressed) _look.AdjustSensitivity(-1);
            if (_controls.SensitivityUpPressed) _look.AdjustSensitivity(+1);
        }

        // Esc로 마우스를 풀고, 화면을 클릭하면 다시 잠근다. 이번 프레임에 잠갔으면 true.
        bool UpdateCursorLock()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
                return false;
            }
            if (Cursor.lockState != CursorLockMode.Locked
                && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                SetCursorLocked(true);
                return true;
            }
            return false;
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
