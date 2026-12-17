using Colony.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Colony.Game
{
    // 플레이어의 뿌리. 입력을 읽어 각 부품에 넘기고, 고른 강화(Stats)를 무기·이동·체력 부품에 이어 준다.
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerLook), typeof(PlayerWeapon))]
    [RequireComponent(typeof(Damageable))]
    public sealed class Player : MonoBehaviour
    {
        [SerializeField] PlayerTuning tuning;
        [SerializeField] WeaponTuning weaponTuning;
        [SerializeField] FeelTuning feel;
        [SerializeField] Transform cameraPivot;
        [SerializeField] GameObject gunView;          // 화면 오른쪽 아래의 총 모형. 수송선에서는 숨긴다
        [Tooltip("비어 있지 않으면 키로 바꾼 마우스 감도를 이 이름으로 저장해 다음에도 쓴다.")]
        [SerializeField] string sensitivityKey;

        PlayerControls _controls;
        PlayerLook _look;
        ViewKick _view;
        MuzzleFlash _muzzle;
        WeaponViews _views;
        readonly FireGate _fireGate = new FireGate();
        bool _controlEnabled = true;
        bool _menuOpen;
        bool _armed = true;
        int _baseHealthBonus;   // 장비 해금(강화 방탄복)으로 늘어난 기본 최대 체력
        int _menuClosedFrame = -1;

        public PlayerMotor Motor { get; private set; }
        public PlayerLook Look => _look;
        public PlayerWeapon Weapon { get; private set; }
        public Damageable Body { get; private set; }
        public bool ControlEnabled => _controlEnabled;
        public FeelTuning Feel => feel;
        public PlayerStats Stats { get; private set; }
        public bool Invulnerable { get; set; }   // 켜져 있으면 피해를 받지 않는다(보스를 쓰러뜨린 뒤)
        public bool Armed => _armed;             // 총을 쓰는지(수송선에서는 꺼짐)
        public bool IsAiming { get; private set; } // 조준 모드(오른쪽 버튼을 누르는 동안): 시야가 좁아지고 마우스·걷기가 느려진다
        public bool MapHeld => _armed && _controlEnabled && !_menuOpen && _controls != null && _controls.MapHeld;   // 판에서 M을 누르는 동안(전체 지도)
        public bool MenuOpen => _menuOpen;       // 마우스로 고르는 화면(안내 글, 장비, 보급품, 시작 화면, 멈춤 메뉴)이 열려 있다
        public bool MenuClosedThisFrame => Time.frameCount == _menuClosedFrame;   // 이번 프레임에 화면이 닫혔다(닫은 Esc를 다시 읽지 않게)

        void Awake()
        {
            Stats = new PlayerStats();
            Motor = GetComponent<PlayerMotor>();
            _look = GetComponent<PlayerLook>();
            Motor.Init(tuning);
            Motor.UseStats(Stats);
            _look.Init(tuning, cameraPivot);
            if (!string.IsNullOrEmpty(sensitivityKey) && PlayerPrefs.HasKey(sensitivityKey))
                _look.SetSensitivity(PlayerPrefs.GetFloat(sensitivityKey));
            _look.SensitivityChanged += SaveSensitivity;
            Body = GetComponent<Damageable>();
            Body.Init(tuning.maxHealth);
            Weapon = GetComponent<PlayerWeapon>();
            var aimCamera = cameraPivot.GetComponentInChildren<Camera>();
            Weapon.Init(tuning, weaponTuning, aimCamera);
            Weapon.UseStats(Stats);
            Weapon.HitTarget += OnHitTarget;
            Stats.Changed += ApplyBodyStats;
            Body.IgnoreDamageWhen = () => Invulnerable || (Stats.DashInvulnerable && Motor.IsDashing);

            _view = cameraPivot.GetComponentInChildren<ViewKick>();
            if (_view != null) _view.Init(feel, aimCamera, Motor);
            _muzzle = GetComponentInChildren<MuzzleFlash>(true);
            if (_muzzle != null) _muzzle.Init(feel);
            _views = gunView != null ? gunView.GetComponent<WeaponViews>() : null;
            if (_views != null) _views.Bind(Weapon);   // 손에 든 총 모델이 지금 무기를 따라 바뀐다
            Weapon.AimSpreadScale = feel != null ? feel.aimSpreadScale : 0.5f;
            var fist = GetComponentInChildren<FistView>(true);
            if (fist != null) fist.Bind(Weapon);       // F를 누르면 주먹이 보인다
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
            if (_muzzle != null) _muzzle.Flash(Weapon.Current != null ? Weapon.Current.Tuning.muzzleScale : 1f);
        }

        const int KnifeKey = 4;                       // 1·2·3은 총, 4는 칼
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

        // 흡혈: 처치할 때마다 체력을 조금 회복한다(사격·근접·폭발 모두).
        void OnHitTarget(Damageable target, bool killed)
        {
            if (killed && Stats.HealOnKill > 0) Body.Health.Heal(Stats.HealOnKill);
        }

        // 판을 시작할 때 장비 해금을 따른다: 기본 최대 체력과 대시가 늘고, 체력을 가득 채운다.
        public void ApplyLoadout(Loadout loadout)
        {
            _baseHealthBonus = loadout.MaxHealthBonus;
            Motor.SetBaseDashBonus(loadout.ExtraDashCharges);
            ApplyBodyStats();
            Body.Health.Heal(Body.Health.Max);
        }

        // 강화 외골격: 최대 체력이 늘어난 만큼 바로 회복한다. 방탄판: 받는 피해를 줄인다.
        void ApplyBodyStats()
        {
            Body.DamageTakenMultiplier = Stats.DamageTakenMultiplier;
            int max = tuning.maxHealth + _baseHealthBonus + Stats.MaxHealthBonus;
            int gained = max - Body.Health.Max;
            if (gained != 0) Body.Health.SetMax(max, gained);
        }

        // 보급품 화면처럼 마우스로 고르는 화면이 열려 있는 동안: 조작을 끄고 마우스를 풀며, 클릭이 마우스를 다시 잠그지 않게 한다.
        // 닫히면 조작을 켜고 마우스를 잠근다. 닫힌 프레임의 키(카드를 고른 1·2·3)는 무기 바꾸기로 읽지 않고,
        // 카드를 고른 클릭은 뗄 때까지 사격으로 치지 않는다.
        public void SetMenuOpen(bool open)
        {
            _menuOpen = open;
            SetControlEnabled(!open);
            SetCursorLocked(!open);
            if (open) return;
            _menuClosedFrame = Time.frameCount;
            HoldFireUntilReleased();
        }

        // 지금 누르고 있는 사격 버튼은 뗄 때까지 사격으로 치지 않는다(화면을 넘긴 클릭이 그대로 총을 쏘지 않게).
        public void HoldFireUntilReleased() => _fireGate.Allow(false, true, true);

        // 총을 쓰는지. 수송선에서는 끈다: 총 모형을 숨기고 사격·재장전·근접·무기 키를 듣지 않는다.
        public void SetArmed(bool armed)
        {
            _armed = armed;
            if (gunView != null) gunView.SetActive(armed);
            if (!armed) Weapon.SetFireHeld(false);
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

        // 조준 모드: 총을 쓰고, 조작이 켜져 있고, 오른쪽 버튼을 누르고 있고, 조준할 수 있는 무기 상태일 때.
        // 화면이 열리거나 재장전을 시작하면 바로 풀려 시야·감도·걷기가 평소로 돌아온다.
        void UpdateAim()
        {
            bool aiming = _armed && _controlEnabled && _controls.AimHeld && Weapon.CanAim;
            if (aiming == IsAiming) return;
            IsAiming = aiming;
            _look.SensitivityScale = aiming && feel != null ? feel.aimSensitivityScale : 1f;
            Motor.SpeedScale = aiming && feel != null ? feel.aimMoveScale : 1f;
            Weapon.Aiming = aiming;
            if (_view != null) _view.SetAim(aiming);
            if (_views != null) _views.SetAiming(aiming);
        }

        void Update()
        {
            bool lockedThisFrame = UpdateCursorLock();
            UpdateAim();
            if (!_controlEnabled || Time.frameCount == _menuClosedFrame) return;

            Motor.SetMoveInput(_controls.Move);
            if (Cursor.lockState == CursorLockMode.Locked) _look.AddLook(_controls.LookDelta);
            if (_controls.JumpPressed) Motor.RequestJump();
            if (_controls.DashPressed) Motor.RequestDash();

            if (_armed)
            {
                bool aiming = Cursor.lockState == CursorLockMode.Locked;
                Weapon.SetFireHeld(_fireGate.Allow(aiming, _controls.FireHeld, lockedThisFrame));
                if (_controls.ReloadPressed) Weapon.RequestReload();
                if (_controls.MeleePressed) Weapon.RequestMelee();
                int weaponKey = _controls.WeaponKeyPressed;
                if (weaponKey == KnifeKey) Weapon.EquipKnife();
                else if (weaponKey > 0) Weapon.Equip(weaponKey - 1);
                if (_controls.GrenadePressed) Weapon.ThrowGrenade();
            }
            if (_controls.SensitivityDownPressed) _look.AdjustSensitivity(-1);
            if (_controls.SensitivityUpPressed) _look.AdjustSensitivity(+1);
        }

        // 풀린 마우스(다른 창으로 갔다 옴)는 화면을 클릭하면 다시 잠근다. 이번 프레임에 잠갔으면 true.
        // Esc는 멈춤 메뉴(PauseMenu)가 듣는다 — 메뉴가 열리면 마우스가 풀린다.
        bool UpdateCursorLock()
        {
            if (_menuOpen || Time.frameCount == _menuClosedFrame) return false;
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
