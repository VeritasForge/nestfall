using UnityEngine;

namespace Colony.Game
{
    // 바닥에 떨어진 탄약. 플레이어가 닿으면 가진 무기마다 정해진 양을 예비 탄약에 채우고 사라진다.
    // 모든 무기의 예비 탄약이 가득이면 줍지 않고 남는다.
    public sealed class AmmoPickup : MonoBehaviour
    {
        PlayerWeapon _weapon;

        public void Init(PlayerWeapon weapon)
        {
            _weapon = weapon;
        }

        // 가득일 때 밟고 서 있다가 탄약을 쓰면 그때 줍도록, 닿아 있는 동안 계속 확인한다.
        void OnTriggerStay(Collider other)
        {
            if (_weapon == null || other.GetComponentInParent<PlayerWeapon>() != _weapon) return;
            if (_weapon.AddPickupAmmo() <= 0) return;
            SoundBoard.Play(SoundCue.Pickup, transform.position);
            Destroy(gameObject);
        }
    }
}
