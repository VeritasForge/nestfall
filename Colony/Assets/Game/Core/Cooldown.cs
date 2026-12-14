using System;

namespace Colony.Core
{
    // 일정 간격으로만 허용되는 동작(연사, 근접 타격, 적의 공격)의 간격을 잰다.
    // 한 프레임이 길어 간격을 넘겨 기다린 시간은 다음 간격에서 빼 주어, 화면이 느려져도 평균 속도가 유지된다.
    public sealed class Cooldown
    {
        float _duration;
        float _remaining;   // 0 이하면 준비됨. 음수는 넘겨 기다린 시간(최대 _duration)

        public Cooldown(float duration)
        {
            _duration = Math.Max(0f, duration);
        }

        public bool Ready => _remaining <= 0f;

        // 간격의 길이를 바꾼다(연사 강화). 이미 남은 시간은 그대로 두고, 다음 간격부터 새 길이를 쓴다.
        public void SetDuration(float duration)
        {
            _duration = Math.Max(0f, duration);
        }

        public bool TryStart()
        {
            if (!Ready) return false;
            _remaining += _duration;
            return true;
        }

        public void Tick(float dt)
        {
            _remaining -= dt;
            if (_remaining < -_duration) _remaining = -_duration;
        }

        // 넘겨 기다린 시간을 버린다. 연속으로 쓰지 않는 프레임에 부른다.
        public void DropCredit()
        {
            if (_remaining < 0f) _remaining = 0f;
        }
    }
}
