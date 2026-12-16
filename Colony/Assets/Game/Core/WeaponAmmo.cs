using System;

namespace Colony.Core
{
    // 탄창과 예비 탄약.
    public sealed class WeaponAmmo
    {
        public WeaponAmmo(int magazineSize, int reserve, int reserveMax)
        {
            MagazineSize = Math.Max(1, magazineSize);
            ReserveMax = Math.Max(0, reserveMax);
            Reserve = Math.Min(Math.Max(0, reserve), ReserveMax);
            Loaded = MagazineSize;
        }

        public int MagazineSize { get; private set; }
        public int Loaded { get; private set; }
        public int Reserve { get; private set; }
        public int ReserveMax { get; }
        public bool IsEmpty => Loaded == 0 && Reserve == 0;
        public bool IsLow => Loaded * 4 <= MagazineSize;   // 탄창이 1/4 이하로 남았다(화면의 재장전 알림)

        public bool TryConsume()
        {
            if (Loaded <= 0) return false;
            Loaded--;
            return true;
        }

        // 예비 탄약에서 탄창의 빈 만큼만 옮기고, 옮긴 수를 돌려준다.
        public int Reload()
        {
            int moved = Math.Min(MagazineSize - Loaded, Reserve);
            Loaded += moved;
            Reserve -= moved;
            return moved;
        }

        // 탄창 크기를 바꾼다(확장 탄창). 줄면 넘친 탄은 예비로 옮기고, 늘면 다음 재장전에 채운다.
        public void SetMagazineSize(int size)
        {
            MagazineSize = Math.Max(1, size);
            if (Loaded <= MagazineSize) return;
            Reserve += Loaded - MagazineSize;
            Loaded = MagazineSize;
        }

        // 실제로 늘어난 양을 돌려준다.
        public int AddReserve(int amount)
        {
            if (amount <= 0) return 0;
            int added = Math.Min(amount, ReserveMax - Reserve);
            Reserve += added;
            return added;
        }
    }
}
