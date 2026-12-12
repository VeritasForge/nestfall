using UnityEngine;

namespace Colony.Game
{
    // 맞으면 보이는 부분 전체를 잠깐 흰색으로 바꿨다가 원래 재질로 되돌린다.
    [RequireComponent(typeof(Damageable))]
    public sealed class HitFlash : MonoBehaviour
    {
        [SerializeField] FeelTuning feel;
        [SerializeField] Material flashMaterial;

        Damageable _body;
        Renderer[] _renderers;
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
            if (feel == null || flashMaterial == null || feel.hitFlashSeconds <= 0f) return;
            if (_renderers == null)
            {
                _renderers = GetComponentsInChildren<Renderer>();
                _originals = new Material[_renderers.Length];
                for (int i = 0; i < _renderers.Length; i++) _originals[i] = _renderers[i].sharedMaterial;
            }
            if (_left <= 0f)
                foreach (var renderer in _renderers) renderer.sharedMaterial = flashMaterial;
            _left = feel.hitFlashSeconds;   // 계속 맞으면 번쩍임이 이어진다
        }

        void Update()
        {
            if (_left <= 0f) return;
            _left -= Time.deltaTime;
            if (_left > 0f) return;
            for (int i = 0; i < _renderers.Length; i++) _renderers[i].sharedMaterial = _originals[i];
        }
    }
}
