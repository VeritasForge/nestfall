using UnityEngine;
using UnityEngine.InputSystem;

namespace Colony.Game
{
    // 눈(카메라)에서 앞으로 Range 안에 보이는 단말기를 찾고, E를 누르면 쓴다.
    // 화면이 열려 있는 동안은 수송선이 꺼 둔다(Enabled). 플레이어 자신의 몸은 광선에서 뺀다.
    public sealed class Interactor : MonoBehaviour
    {
        public const float Range = 2f;

        Transform _eye;
        InputAction _use;
        int _mask = Physics.DefaultRaycastLayers;

        public bool Enabled { get; set; } = true;
        public Terminal Current => Find();

        void Awake()
        {
            _use = new InputAction("Use", InputActionType.Button, "<Keyboard>/e");
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) _mask &= ~(1 << playerLayer);
        }

        void OnEnable() => _use.Enable();
        void OnDisable() => _use.Disable();
        void OnDestroy() => _use?.Dispose();

        public void Init(Transform eye)
        {
            _eye = eye;
        }

        void Update()
        {
            if (Enabled && _use.WasPressedThisFrame()) Use();
        }

        // 바라보는 단말기를 쓴다. 꺼져 있거나 바라보는 단말기가 없으면 false.
        public bool Use()
        {
            if (!Enabled) return false;
            var terminal = Find();
            if (terminal == null) return false;
            terminal.Use();
            return true;
        }

        Terminal Find()
        {
            if (_eye == null) return null;
            if (!Physics.Raycast(_eye.position, _eye.forward, out RaycastHit hit, Range, _mask, QueryTriggerInteraction.Collide))
                return null;
            return hit.collider.GetComponentInParent<Terminal>();
        }
    }
}
