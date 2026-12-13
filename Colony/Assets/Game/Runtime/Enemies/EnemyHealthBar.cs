using UnityEngine;

namespace Colony.Game
{
    // 맞은 적의 머리 위에 작은 체력 막대를 띄운다. 맞기 전에는 숨긴다(20마리 모두에게 띄우면 화면이 막대로 덮인다).
    // 막대는 바탕과 채움, 두 장의 사각형이고 늘 카메라를 향한다. 채움은 왼쪽 끝을 그대로 두고 줄어든다.
    [RequireComponent(typeof(Damageable))]
    public sealed class EnemyHealthBar : MonoBehaviour
    {
        [SerializeField] Transform bar;    // 바탕과 채움을 담은 부모
        [SerializeField] Transform fill;   // 체력이 가득일 때의 크기와 자리를 기준으로 줄인다

        Damageable _body;
        Vector3 _fullScale;
        Vector3 _fullPosition;

        public bool Visible => bar != null && bar.gameObject.activeSelf;
        public float Fill { get; private set; } = 1f;

        void Start()
        {
            _body = GetComponent<Damageable>();
            _fullScale = fill.localScale;
            _fullPosition = fill.localPosition;
            bar.gameObject.SetActive(false);
            _body.Damaged += OnDamaged;
        }

        void OnDestroy()
        {
            if (_body != null) _body.Damaged -= OnDamaged;
        }

        void OnDamaged(int amount)
        {
            var health = _body.Health;
            Fill = Mathf.Clamp01((float)health.Current / health.Max);
            float width = _fullScale.x * Fill;
            fill.localScale = new Vector3(width, _fullScale.y, _fullScale.z);
            fill.localPosition = _fullPosition - new Vector3((_fullScale.x - width) * 0.5f, 0f, 0f);
            bar.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (!Visible) return;
            Camera view = Camera.main;
            if (view != null) bar.rotation = view.transform.rotation;
        }
    }
}
