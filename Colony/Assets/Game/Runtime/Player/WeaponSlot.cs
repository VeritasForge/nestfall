using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 플레이어가 가진 무기 하나: 수치, 그 무기의 탄약, 그 무기의 연사 간격.
    // 연사 간격을 무기마다 따로 두어, 다른 무기로 바꿨다가 돌아와도 간격이 처음부터 다시 시작되지 않는다.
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
        public Cooldown FireGap { get; } = new Cooldown(0f);   // 길이는 PlayerWeapon이 강화에 맞춰 정한다
    }
}
