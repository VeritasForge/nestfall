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

        // 제자리 휘두르기(총으로 때리기, 그리고 길이 없는 모델의 베기): 총을 살짝 뒤로 빼며 돌리기 시작해(StrikeWindUntil까지),
        // 크게 돌리며 앞·안쪽으로 내질러 개머리판이 조준점 쪽을 치고(StrikeHitUntil까지), 제자리로 돌아온다.
        // 옮기는 양은 총 자리 기준, 돌리는 각도는 모델의 제자세 기준(x 숙임, y 좌우, z 기울임).
        const float StrikeSeconds = 0.36f;
        const float StrikeWindUntil = 0.25f, StrikeHitUntil = 0.5f;   // 전체 시간에서 뒤로 빼기·내지르기가 끝나는 때(0~1)
        static readonly Vector3 StrikeWindMove = new Vector3(0.05f, 0f, -0.05f), StrikeWindTurn = new Vector3(0f, 35f, 0f);
        static readonly Vector3 StrikeHitMove = new Vector3(-0.27f, 0.05f, 0.22f), StrikeHitTurn = new Vector3(10f, 130f, 0f);
        static readonly Vector3 StrikeReturnPush = new Vector3(0f, 0f, 0.14f);   // 돌아오는 도중 이만큼 앞으로 내민다(개머리판이 눈앞을 가리지 않게)
        float _swingLeft;
        float _swingSeconds = StrikeSeconds;
        bool _followPath;                  // 이번 휘두르기는 모델의 길(SwingPath)을 따른다
        bool _onPath;                      // 휘두르는 길을 따라가는 중(자리도 길에서 받는다)
        Vector3 _pathPosition;
        Vector3 _strikeMove;               // 제자리 휘두르기로 제자리에서 벗어난 만큼
        readonly Dictionary<GameObject, Quaternion> _restRotations = new Dictionary<GameObject, Quaternion>();
        readonly Dictionary<GameObject, SwingPath> _paths = new Dictionary<GameObject, SwingPath>();
        readonly Dictionary<GameObject, GripArm> _arms = new Dictionary<GameObject, GripArm>();   // 총을 쥔 팔(총으로 때리는 동안만 보인다)

        public bool Swinging => _swingLeft > 0f;

        // 휘두르기: 칼로 벨 때 모델에 휘두르는 길(SwingPath)이 있으면 그 길을 따라 자리와 방향을 함께 옮긴다(칼을 쥔 팔).
        // 그 밖에는(총으로 때리기) 제자리 휘두르기 — 이때는 모델에 달린 팔(GripArm)이 나와 총을 쥔다.
        void ApplySwing()
        {
            _onPath = false;
            _strikeMove = Vector3.zero;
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
            float progress = 1f - _swingLeft / _swingSeconds;
            if (_followPath && _paths.TryGetValue(Current, out SwingPath path) && path != null && path.Ready)
            {
                path.Sample(progress, out _pathPosition, out Quaternion turned);
                Current.transform.localRotation = turned;
                _onPath = _swingLeft > 0f;
                if (!_onPath) Current.transform.localRotation = rest;
                return;
            }
            if (_swingLeft <= 0f)
            {
                Current.transform.localRotation = rest;
                return;
            }
            Vector3 turn;
            if (progress < StrikeWindUntil)
            {
                float s = Mathf.SmoothStep(0f, 1f, progress / StrikeWindUntil);
                _strikeMove = StrikeWindMove * s;
                turn = StrikeWindTurn * s;
            }
            else if (progress < StrikeHitUntil)
            {
                float s = 1f - Mathf.Pow(1f - (progress - StrikeWindUntil) / (StrikeHitUntil - StrikeWindUntil), 3f);   // 빠르게 나가 멎는다
                _strikeMove = Vector3.Lerp(StrikeWindMove, StrikeHitMove, s);
                turn = Vector3.Lerp(StrikeWindTurn, StrikeHitTurn, s);
            }
            else
            {
                float s = Mathf.SmoothStep(0f, 1f, (progress - StrikeHitUntil) / (1f - StrikeHitUntil));
                _strikeMove = Vector3.Lerp(StrikeHitMove, Vector3.zero, s) + StrikeReturnPush * Mathf.Sin(s * Mathf.PI);
                turn = Vector3.Lerp(StrikeHitTurn, Vector3.zero, s);
            }
            Current.transform.localRotation = rest * Quaternion.Euler(turn);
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
            Unbind();
            _weapon = weapon;
            if (_weapon != null)
            {
                _weapon.Slashed += Swing;
                _weapon.MeleeSwung += Strike;
            }
            _flash = GetComponentInChildren<MuzzleFlash>(true);
            if (_flash != null)
            {
                _home = _flash.transform.parent;
                _homePosition = _flash.transform.localPosition;
            }
            _synced = false;
            Sync();
        }

        void OnDestroy() => Unbind();

        void Unbind()
        {
            if (_weapon == null) return;
            _weapon.Slashed -= Swing;
            _weapon.MeleeSwung -= Strike;
        }

        // 칼로 벨 때: 지금 보이는 모델을 휘두른다(모델에 길이 있으면 그 길을 따라, 없으면 제자리 휘두르기).
        void Swing()
        {
            _followPath = Current != null && _paths.TryGetValue(Current, out SwingPath path) && path != null && path.Ready;
            _swingSeconds = _followPath ? _paths[Current].Seconds : StrikeSeconds;
            _swingLeft = _swingSeconds;
        }

        // 총으로 때릴 때(F): 지금 보이는 모델을 제자리 휘두르기로 휘두른다.
        void Strike()
        {
            _followPath = false;
            _swingSeconds = StrikeSeconds;
            _swingLeft = _swingSeconds;
        }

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
            Current.transform.localPosition = _onPath ? _pathPosition : Vector3.Lerp(rest, centered, _aimBlend) + _strikeMove;
            if (_arms.TryGetValue(Current, out GripArm arm) && arm != null) arm.Hold(Swinging && !_followPath);   // 총을 옮긴 뒤에 손을 붙인다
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
                // 휘두르던 모델은 제자세·제자리로 돌려 놓고 넣는다(다음에 꺼낼 때, 그리고 새로 든 총이 비틀리지 않게).
                if (_restRotations.TryGetValue(Current, out Quaternion rest)) Current.transform.localRotation = rest;
                if (_restPositions.TryGetValue(Current, out Vector3 home)) Current.transform.localPosition = home;
                Current.SetActive(false);
            }
            _swingLeft = 0f;
            _onPath = false;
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
                    _paths[view] = view.GetComponent<SwingPath>();
                    _arms[view] = view.GetComponentInChildren<GripArm>(true);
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
