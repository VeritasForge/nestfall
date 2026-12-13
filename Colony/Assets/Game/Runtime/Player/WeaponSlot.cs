using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 플레이어가 가진 무기 하나: 수치와 그 무기의 탄약.
    public sealed class WeaponSlot
    {
        public WeaponSlot(WeaponTuning tuning, float magazineMultiplier = 1f)
        {
            Tuning = tuning;
            Ammo = new WeaponAmmo(MagazineSize(tuning, magazineMultiplier), tuning.startReserve, tuning.reserveMax);
        }

        // 강화(확장 탄창)를 반영한 탄창 크기.
        public static int MagazineSize(WeaponTuning tuning, float multiplier)
        {
            return Mathf.Max(1, Mathf.RoundToInt(tuning.magazineSize * multiplier));
        }

        public WeaponTuning Tuning { get; }
        public WeaponAmmo Ammo { get; }
    }
}
