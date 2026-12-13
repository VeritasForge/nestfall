using System;

namespace Colony.Core
{
    public enum SpitterAction { Approach, Retreat, Hold, WindUp, Spit }

    // 점액 생물의 판단. 안 보이거나 뱉는 거리 밖이면 다가가고, 너무 가까우면 물러난다.
    // 보이는 거리 안에서 간격이 지났으면 준비(예고)를 시작하고, 준비가 끝나는 프레임에 한 번 뱉는다.
    // 준비 중에 표적이 안 보이면 준비를 버리고 다시 다가간다.
    public sealed class SpitterBrain
    {
        const float Epsilon = 1e-4f;   // 0.1초씩 더할 때 생기는 소수 오차를 흡수한다

        readonly float _preferred;
        readonly float _range;
        readonly float _tooClose;
        readonly float _windUp;
        readonly float _interval;
        float _windLeft;
        float _cooldownLeft;

        public SpitterBrain(float preferredDistance, float spitRange, float tooCloseDistance,
            float windUpSeconds, float intervalSeconds)
        {
            _preferred = preferredDistance;
            _range = spitRange;
            _tooClose = tooCloseDistance;
            _windUp = Math.Max(0f, windUpSeconds);
            _interval = Math.Max(0f, intervalSeconds);
        }

        public bool IsWindingUp { get; private set; }

        public SpitterAction Tick(float dt, float distance, bool canSee)
        {
            _cooldownLeft = Math.Max(0f, _cooldownLeft - dt);
            if (!canSee || distance > _range)
            {
                IsWindingUp = false;
                return SpitterAction.Approach;
            }
            if (IsWindingUp)
            {
                _windLeft -= dt;
                if (_windLeft > Epsilon) return SpitterAction.WindUp;
                IsWindingUp = false;
                _cooldownLeft = _interval;
                return SpitterAction.Spit;
            }
            if (distance < _tooClose) return SpitterAction.Retreat;
            if (_cooldownLeft <= Epsilon)
            {
                IsWindingUp = true;
                _windLeft = _windUp;
                return SpitterAction.WindUp;
            }
            return distance > _preferred ? SpitterAction.Approach : SpitterAction.Hold;
        }
    }
}
