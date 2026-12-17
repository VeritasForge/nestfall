using System.Collections.Generic;
using UnityEngine;

namespace Colony.Game
{
    // 손에 든 총 모델(화면 오른쪽 아래, 총 자리 "Gun"에 붙는다). 지금 든 무기(WeaponTuning.viewModel)의 모델만 켜고,
    // 총구 불꽃(MuzzleFlash)을 그 모델의 총구 자리("Muzzle" 자식)로 옮겨 붙인다. 모델은 무기마다 처음 들 때 한 번 만든다.
    // 매 프레임 끝에 지금 무기와 맞춰 보므로, 한 프레임에 여러 번 바꿔도 마지막 무기가 남는다.
    // 무장을 풀면(수송선) 총 자리 전체가 꺼지므로 모델도 보이지 않는다.
    public sealed class WeaponViews : MonoBehaviour
    {
        readonly Dictionary<WeaponTuning, GameObject> _views = new Dictionary<WeaponTuning, GameObject>();
        PlayerWeapon _weapon;
        MuzzleFlash _flash;
        Transform _home;              // 모델이 없을 때 총구 불꽃이 있을 자리(원래 자리)
        Vector3 _homePosition;
        WeaponTuning _shown;
        bool _synced;
        readonly Dictionary<GameObject, Vector3> _restPositions = new Dictionary<GameObject, Vector3>();
        readonly Dictionary<GameObject, float> _muzzleSide = new Dictionary<GameObject, float>();   // 제자리에서 총구가 총 자리의 옆으로 벗어난 거리
        bool _aiming;
        float _aimBlend;

        const float SwingSeconds = 0.2f;
        const float SwingYaw = -75f;       // 휘두를 때 왼쪽으로 도는 각도
        const float SwingRoll = 35f;
        float _swingLeft;
        readonly Dictionary<GameObject, Quaternion> _restRotations = new Dictionary<GameObject, Quaternion>();

        public bool Swinging => _swingLeft > 0f;

        void ApplySwing()
        {
            if (Current == null || !_restRotations.TryGetValue(Current, out Quaternion rest))
            {
                _swingLeft = 0f;                     // 보일 모델이 없으면 휘두르기를 쌓아 두지 않는다
                return;
            }
            if (_swingLeft <= 0f)
            {
                Current.transform.localRotation = rest;
                return;
            }
            _swingLeft = Mathf.Max(0f, _swingLeft - Time.deltaTime);
            float arc = Mathf.Sin((1f - _swingLeft / SwingSeconds) * Mathf.PI);   // 0 → 1 → 0
            Current.transform.localRotation = rest * Quaternion.Euler(0f, SwingYaw * arc, SwingRoll * arc);
        }

        const float AimSeconds = 0.15f;
        const float AimRaise = 0.035f;     // 조준 중 총을 이만큼 올린다
        const float AimPull = 0.03f;       // 조준 중 총을 이만큼 당긴다

        // 조준 모드: 지금 보이는 모델을 화면 가운데 아래로 옮긴다(부드럽게). 풀면 제자리.
        public void SetAiming(bool aiming) => _aiming = aiming;

        public GameObject Current { get; private set; }
        public Transform Muzzle { get; private set; }

        public void Bind(PlayerWeapon weapon)
        {
            if (_weapon != null) _weapon.Slashed -= Swing;
            _weapon = weapon;
            if (_weapon != null) _weapon.Slashed += Swing;
            _flash = GetComponentInChildren<MuzzleFlash>(true);
            if (_flash != null)
            {
                _home = _flash.transform.parent;
                _homePosition = _flash.transform.localPosition;
            }
            _synced = false;
            Sync();
        }

        void OnDestroy()
        {
            if (_weapon != null) _weapon.Slashed -= Swing;
        }

        // 칼로 벨 때: 지금 보이는 모델을 0.2초 동안 옆으로 휘둘렀다 돌아온다.
        void Swing() => _swingLeft = SwingSeconds;

        void LateUpdate()
        {
            Sync();
            ApplySwing();
            // 실제 시간으로 잰다: 조준한 채 시간이 멈추는 화면(보급품, 멈춤 메뉴)이 열려도 총이 제자리로 돌아온다.
            _aimBlend = Mathf.MoveTowards(_aimBlend, _aiming ? 1f : 0f, Time.unscaledDeltaTime / AimSeconds);
            if (Current == null || !_restPositions.TryGetValue(Current, out Vector3 rest)) return;
            // 총구가 화면 가운데(카메라 정면)의 바로 아래에 오게 옆으로 옮기고, 조금 올리고 당긴다.
            // 총 자리는 절반 크기(scale 0.5)라, 카메라 기준 거리를 이 오브젝트의 크기로 나눠 모델의 자리 값으로 바꾼다.
            _muzzleSide.TryGetValue(Current, out float muzzleSide);
            Vector3 scale = transform.localScale;
            var centered = rest + new Vector3(-(transform.localPosition.x / scale.x + muzzleSide), AimRaise / scale.y, -AimPull / scale.z);
            Current.transform.localPosition = Vector3.Lerp(rest, centered, _aimBlend);
        }

        void Sync()
        {
            if (_weapon == null) return;
            var tuning = _weapon.Current?.Tuning;
            if (_synced && tuning == _shown && (tuning == null || tuning.viewModel == null || Current != null)) return;
            Show(tuning);
        }

        void Show(WeaponTuning tuning)
        {
            _synced = true;
            _shown = tuning;
            if (Current != null)
            {
                // 휘두르던 모델은 제자세로 돌려 놓고 넣는다(다음에 꺼낼 때, 그리고 새로 든 총이 비틀리지 않게).
                if (_restRotations.TryGetValue(Current, out Quaternion rest)) Current.transform.localRotation = rest;
                Current.SetActive(false);
            }
            _swingLeft = 0f;
            Current = null;
            Muzzle = transform;
            if (tuning != null && tuning.viewModel != null)
            {
                if (!_views.TryGetValue(tuning, out var view) || view == null)
                {
                    view = Instantiate(tuning.viewModel, transform);
                    view.name = tuning.viewModel.name;
                    _views[tuning] = view;
                    _restPositions[view] = view.transform.localPosition;
                    _restRotations[view] = view.transform.localRotation;
                }
                view.SetActive(true);
                Current = view;
                var muzzle = view.transform.Find("Muzzle");
                if (muzzle != null) Muzzle = muzzle;
                if (!_muzzleSide.ContainsKey(view))
                {
                    view.transform.localPosition = _restPositions[view];
                    _muzzleSide[view] = transform.InverseTransformPoint(Muzzle.position).x;
                }
            }
            if (_flash == null) return;
            bool hasMuzzle = Current != null && Muzzle != transform;
            _flash.transform.SetParent(hasMuzzle ? Muzzle : _home, false);
            _flash.transform.localPosition = hasMuzzle ? Vector3.zero : _homePosition;
            _flash.transform.localRotation = Quaternion.identity;
        }
    }
}
