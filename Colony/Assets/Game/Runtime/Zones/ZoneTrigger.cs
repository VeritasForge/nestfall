using System;
using UnityEngine;

namespace Colony.Game
{
    // 플레이어가 이 상자 안에 들어오면 한 번 알린다(구역 전투 시작).
    // 물리 트리거 대신 매 프레임 위치를 확인하므로, 순간 이동해도 놓치지 않는다.
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ZoneTrigger : MonoBehaviour
    {
        const float ChestHeight = 0.9f;   // 발 위치가 아니라 몸 가운데로 판단한다

        BoxCollider _box;
        Transform _watched;
        bool _fired;

        public event Action PlayerEntered;

        void Awake()
        {
            _box = GetComponent<BoxCollider>();
            _box.isTrigger = true;
        }

        public void Watch(Transform player)
        {
            _watched = player;
        }

        void Update()
        {
            if (_fired || _watched == null) return;
            if (!_box.bounds.Contains(_watched.position + Vector3.up * ChestHeight)) return;
            _fired = true;
            PlayerEntered?.Invoke();
        }
    }
}
