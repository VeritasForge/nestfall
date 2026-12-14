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

        public GameObject Current { get; private set; }
        public Transform Muzzle { get; private set; }

        public void Bind(PlayerWeapon weapon)
        {
            _weapon = weapon;
            _flash = GetComponentInChildren<MuzzleFlash>(true);
            if (_flash != null)
            {
                _home = _flash.transform.parent;
                _homePosition = _flash.transform.localPosition;
            }
            _synced = false;
            Sync();
        }

        void LateUpdate() => Sync();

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
            if (Current != null) Current.SetActive(false);
            Current = null;
            Muzzle = transform;
            if (tuning != null && tuning.viewModel != null)
            {
                if (!_views.TryGetValue(tuning, out var view) || view == null)
                {
                    view = Instantiate(tuning.viewModel, transform);
                    view.name = tuning.viewModel.name;
                    _views[tuning] = view;
                }
                view.SetActive(true);
                Current = view;
                var muzzle = view.transform.Find("Muzzle");
                if (muzzle != null) Muzzle = muzzle;
            }
            if (_flash == null) return;
            bool hasMuzzle = Current != null && Muzzle != transform;
            _flash.transform.SetParent(hasMuzzle ? Muzzle : _home, false);
            _flash.transform.localPosition = hasMuzzle ? Vector3.zero : _homePosition;
            _flash.transform.localRotation = Quaternion.identity;
        }
    }
}
