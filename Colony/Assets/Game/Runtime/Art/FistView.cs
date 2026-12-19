using UnityEngine;

namespace Colony.Game
{
    // 눈에 보이는 주먹(F 근접 공격): 평소에는 보이지 않다가, 때릴 때 주먹 쥔 왼팔이 나타나 자기의 길(SwingPath)을 따라 내질렀다 돌아오고 사라진다.
    // 길(자리·방향·걸리는 시간)은 팔 모델(model)에 붙어 있다 — ArenaBuilder가 화면 왼쪽 아래에서 안쪽으로 휘어 들어가는 길을 넣는다.
    // 왼손으로 치므로 오른손에 든 총·칼 모델은 건드리지 않는다. 피해 계산은 PlayerWeapon이 한다.
    public sealed class FistView : MonoBehaviour
    {
        [SerializeField] Transform model;        // 팔 모델(휘두르는 길이 붙어 있다)

        PlayerWeapon _weapon;
        SwingPath _path;
        bool _ready;
        float _left;

        public bool Showing => _left > 0f;

        public void Bind(PlayerWeapon weapon)
        {
            if (_weapon != null) _weapon.MeleeSwung -= Punch;
            _weapon = weapon;
            if (_weapon != null) _weapon.MeleeSwung += Punch;
            Ensure();
        }

        void Awake() => Ensure();

        void OnDestroy()
        {
            if (_weapon != null) _weapon.MeleeSwung -= Punch;
        }

        // 길을 찾아 두고 모델을 숨긴다(한 번만).
        void Ensure()
        {
            if (_ready || model == null) return;
            _ready = true;
            _path = model.GetComponent<SwingPath>();
            model.gameObject.SetActive(false);
        }

        void Punch()
        {
            Ensure();
            if (_path == null || !_path.Ready) return;
            _left = _path.Seconds;
            model.gameObject.SetActive(true);
            Apply();
        }

        void Update()
        {
            if (_left <= 0f) return;
            _left = Mathf.Max(0f, _left - Time.deltaTime);
            Apply();
            if (_left <= 0f) model.gameObject.SetActive(false);
        }

        void Apply()
        {
            _path.Sample(1f - _left / _path.Seconds, out Vector3 position, out Quaternion rotation);
            model.localPosition = position;
            model.localRotation = rotation;
        }
    }
}
