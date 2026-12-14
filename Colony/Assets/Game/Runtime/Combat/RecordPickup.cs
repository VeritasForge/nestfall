using System;
using UnityEngine;

namespace Colony.Game
{
    // 구역 바닥의 기록 조각(자료판과 하늘색 빛기둥). 플레이어가 닿으면 한 번 알리고 사라진다.
    // 감지 상자와 움직이지 않는 물리 몸체는 프리팹에 있다(무기 상자와 같은 짜임).
    public sealed class RecordPickup : MonoBehaviour
    {
        Player _player;
        bool _taken;

        public int RecordId { get; private set; }
        public event Action<int> Taken;   // 한 번만

        public void Init(int recordId, Player player)
        {
            RecordId = recordId;
            _player = player;
        }

        void OnTriggerStay(Collider other)
        {
            if (_taken || _player == null || other.GetComponentInParent<Player>() != _player) return;
            _taken = true;
            Taken?.Invoke(RecordId);
            SoundBoard.Play(SoundCue.Pickup, transform.position);
            Destroy(gameObject);
        }
    }
}
