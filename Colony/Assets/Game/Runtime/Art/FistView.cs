using UnityEngine;

namespace Colony.Game
{
    // 눈에 보이는 주먹(F 근접 공격): 평소에는 보이지 않다가, 때릴 때 팔 모델이 나타나 0.25초 동안 앞으로 내질렀다 돌아오고 사라진다.
    // 모델(model)은 "다 뻗은 자리"에 놓여 있고, 내지르기 전·후에는 retract만큼 물러난 자리에 있다.
    // 내지르는 동안에는 손에 든 총·칼 모델을 잠깐 숨긴다(팔과 겹쳐 보이지 않게). 피해 계산은 PlayerWeapon이 한다.
    public sealed class FistView : MonoBehaviour
    {
        public const float PunchSeconds = 0.25f;

        [SerializeField] Transform model;                                       // 팔 모델(뻗은 자리에 둔다)
        [SerializeField] Vector3 retract = new Vector3(0.06f, -0.12f, -0.3f);   // 뻗은 자리에서 물러난 자리까지

        PlayerWeapon _weapon;
        WeaponViews _views;
        Renderer[] _hidden;
        Vector3 _extended;
        bool _ready;
        float _left;

        public bool Showing => _left > 0f;

        public void Bind(PlayerWeapon weapon)
        {
            if (_weapon != null) _weapon.MeleeSwung -= Punch;
            _weapon = weapon;
            if (_weapon != null) _weapon.MeleeSwung += Punch;
            var player = GetComponentInParent<Player>();
            _views = player != null ? player.GetComponentInChildren<WeaponViews>(true) : null;
            Ensure();
        }

        void Awake() => Ensure();

        void OnDestroy()
        {
            if (_weapon != null) _weapon.MeleeSwung -= Punch;
        }

        // 뻗은 자리를 기억하고 모델을 숨긴다(한 번만).
        void Ensure()
        {
            if (_ready || model == null) return;
            _ready = true;
            _extended = model.localPosition;
            model.localPosition = _extended + retract;
            model.gameObject.SetActive(false);
        }

        void Punch()
        {
            Ensure();
            if (!_ready) return;
            _left = PunchSeconds;
            model.gameObject.SetActive(true);
            HideGun(true);
            Apply();
        }

        void Update()
        {
            if (_left <= 0f) return;
            _left = Mathf.Max(0f, _left - Time.deltaTime);
            Apply();
            if (_left > 0f) return;
            model.gameObject.SetActive(false);
            HideGun(false);
        }

        void Apply()
        {
            float arc = Mathf.Sin((1f - _left / PunchSeconds) * Mathf.PI);   // 0 → 1(다 뻗음) → 0
            model.localPosition = _extended + retract * (1f - arc);
        }

        void HideGun(bool hide)
        {
            if (hide)
            {
                if (_views == null) return;
                _hidden = _views.GetComponentsInChildren<Renderer>();
                foreach (var renderer in _hidden) renderer.enabled = false;
            }
            else if (_hidden != null)
            {
                foreach (var renderer in _hidden)
                    if (renderer != null) renderer.enabled = true;
                _hidden = null;
            }
        }
    }
}
