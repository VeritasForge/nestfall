using UnityEngine;

namespace Colony.Game
{
    // 열고 닫히는 문. 문짝(panel)이 0.4초 동안 위로 미끄러져 열리고, 닫히면 플레이어가 지나가지 못한다.
    // 적은 구역의 길 찾기 지도를 문이 닫힌 채로 굽기 때문에 문이 열려도 문 밖으로 나가지 않는다.
    public sealed class Door : MonoBehaviour
    {
        const float MoveSeconds = 0.4f;

        [SerializeField] Transform panel;
        [SerializeField] float openHeight = 4.2f;
        [SerializeField] bool startOpen;

        Vector3 _closedPosition;
        float _openness;   // 0 닫힘 ~ 1 열림

        public bool IsOpen { get; private set; }

        void Awake()
        {
            _closedPosition = panel.localPosition;
            IsOpen = startOpen;
            _openness = startOpen ? 1f : 0f;
            Apply();
        }

        public void Open() => IsOpen = true;

        public void Close() => IsOpen = false;

        void Update()
        {
            float target = IsOpen ? 1f : 0f;
            if (Mathf.Approximately(_openness, target)) return;
            _openness = Mathf.MoveTowards(_openness, target, Time.deltaTime / MoveSeconds);
            Apply();
        }

        void Apply()
        {
            panel.localPosition = _closedPosition + Vector3.up * (openHeight * _openness);
        }
    }
}
