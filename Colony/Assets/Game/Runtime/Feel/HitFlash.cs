using UnityEngine;

namespace Colony.Game
{
    // 맞으면 몸(targets)을 잠깐 흰색으로 바꿨다가 원래 재질로 되돌린다.
    // 머리 위 체력 막대 같은 다른 부분은 건드리지 않도록 바꿀 대상을 직접 지정한다.
    [RequireComponent(typeof(Damageable))]
    public sealed class HitFlash : MonoBehaviour
    {
        [SerializeField] FeelTuning feel;
        [SerializeField] Material flashMaterial;
        [SerializeField] Renderer[] targets;

        Damageable _body;
        Material[] _originals;
        float _left;

        void Start()
        {
            _body = GetComponent<Damageable>();
            _body.Damaged += OnDamaged;
        }

        void OnDestroy()
        {
            if (_body != null) _body.Damaged -= OnDamaged;
        }

        void OnDamaged(int amount)
        {
            if (feel == null || flashMaterial == null || targets == null || feel.hitFlashSeconds <= 0f) return;
            if (_originals == null)
            {
                _originals = new Material[targets.Length];
                for (int i = 0; i < targets.Length; i++) _originals[i] = targets[i].sharedMaterial;
            }
            if (_left <= 0f)
                foreach (var renderer in targets) renderer.sharedMaterial = flashMaterial;
            _left = feel.hitFlashSeconds;   // 계속 맞으면 번쩍임이 이어진다
        }

        void Update()
        {
            if (_left <= 0f) return;
            _left -= Time.deltaTime;
            if (_left > 0f) return;
            for (int i = 0; i < targets.Length; i++) targets[i].sharedMaterial = _originals[i];
        }
    }
}
