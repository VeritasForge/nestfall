using System;

namespace Colony.Core
{
    // 대시 충전. 쓰면 한 칸 줄고, 일정 시간마다 한 칸씩 다시 찬다.
    public sealed class DashCharges
    {
        float _rechargeSeconds;
        float _progress;

        public DashCharges(int max, float rechargeSeconds)
        {
            Max = Math.Max(0, max);
            _rechargeSeconds = rechargeSeconds;
            Available = Max;
        }

        public int Max { get; private set; }
        public int Available { get; private set; }

        // 대시 횟수를 바꾼다(추가 추진기). 늘어난 칸은 바로 쓸 수 있고, 줄면 남은 칸도 넘지 않게 깎는다.
        public void SetMax(int max)
        {
            max = Math.Max(0, max);
            if (max > Max) Available += max - Max;
            Max = max;
            Available = Math.Min(Available, Max);
        }

        public float RechargeSeconds => _rechargeSeconds;

        // 한 칸이 다시 차는 시간을 바꾼다(빠른 충전). 이미 쌓인 진행은 그대로 둔다.
        public void SetRechargeSeconds(float seconds)
        {
            _rechargeSeconds = Math.Max(0f, seconds);
        }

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
