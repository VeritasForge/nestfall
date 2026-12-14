using System;
using UnityEngine;

namespace Colony.Game
{
    // 쓰러진 대원 자리의 무기 상자. 플레이어가 닿으면 무기를 한 번 주고(처음 얻으면 그 무기로 바로 바뀐다) 사라진다.
    // 감지 상자와 움직이지 않는 물리 몸체(탄약 상자와 같은 짜임)는 프리팹에 있다.
    public sealed class WeaponCache : MonoBehaviour
    {
        WeaponTuning _weapon;
        PlayerWeapon _player;
        bool _taken;

        public event Action<WeaponTuning> Taken;   // 한 번만

        public void Init(WeaponTuning weapon, PlayerWeapon player)
        {
            _weapon = weapon;
            _player = player;
        }

        void OnTriggerStay(Collider other)
        {
            if (_taken || _player == null || other.GetComponentInParent<PlayerWeapon>() != _player) return;
            _taken = true;
            _player.Give(_weapon);
            Taken?.Invoke(_weapon);
            SoundBoard.Play(SoundCue.Pickup, transform.position);
            Destroy(gameObject);
        }
    }
}
