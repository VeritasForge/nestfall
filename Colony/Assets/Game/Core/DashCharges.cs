using System;

namespace Colony.Core
{
    // 대시 충전. 쓰면 한 칸 줄고, 일정 시간마다 한 칸씩 다시 찬다.
    public sealed class DashCharges
    {
        readonly float _rechargeSeconds;
        float _progress;

        public DashCharges(int max, float rechargeSeconds)
        {
            Max = Math.Max(0, max);
            _rechargeSeconds = rechargeSeconds;
            Available = Max;
        }

        public int Max { get; }
        public int Available { get; private set; }

        public bool TryUse()
        {
            if (Available <= 0) return false;
            Available--;
            return true;
        }

        public void Tick(float dt)
        {
            if (Available >= Max) { _progress = 0f; return; }
            if (_rechargeSeconds <= 0f) { Available = Max; return; }

            _progress += dt;
            while (Available < Max && _progress >= _rechargeSeconds)
            {
                _progress -= _rechargeSeconds;   // 남는 시간은 다음 칸으로 넘긴다
                Available++;
            }
            if (Available >= Max) _progress = 0f;
        }
    }
}
