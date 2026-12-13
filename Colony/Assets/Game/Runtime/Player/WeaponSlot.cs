using Colony.Core;

namespace Colony.Game
{
    // 플레이어가 가진 무기 하나: 수치와 그 무기의 탄약.
    public sealed class WeaponSlot
    {
        public WeaponSlot(WeaponTuning tuning)
        {
            Tuning = tuning;
            Ammo = new WeaponAmmo(tuning.magazineSize, tuning.startReserve, tuning.reserveMax);
        }

        public WeaponTuning Tuning { get; }
        public WeaponAmmo Ammo { get; }
    }
}
