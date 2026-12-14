using System;

namespace Colony.Core
{
    public enum BruteAction { Approach, SlamWindUp, Slam, ChargeWindUp, Charge, Recover }

    // 큰 생물의 시간 수치. 거리는 m, 시간은 초.
    public struct BruteTimings
    {
        public float SlamRange, SlamWindUp, ChargeRange, ChargeWindUp, ChargeDuration, ChargeCooldown, Recover;
    }

    // 큰 생물의 판단. 가까이에서 보이면 예고 뒤 내리찍고(Slam은 한 번), 중간 거리에서 보이면 예고 뒤 돌진한다.
    // "보인다"는 벽에 가리지 않고 높이 차가 작다는 뜻이다(벽 너머나 높은 단 위의 표적에는 다가가기만 한다).
    // 공격이 끝나면 숨을 고르는 틈이 있다. 돌진은 돌진을 시작한 때부터 간격이 지나야 다시 한다.
    // 예고를 시작하면 끝까지 간다(그사이 피하는 것이 플레이어의 몫이다).
    public sealed class BruteBrain
    {
        const float Epsilon = 1e-4f;

        enum State { Approach, SlamWindUp, ChargeWindUp, Charge, Recover }

        readonly BruteTimings _t;
        State _state = State.Approach;
        float _timer;
        float _chargeCooldownLeft;

        public BruteBrain(BruteTimings timings)
        {
            _t = timings;
        }

        public BruteAction Tick(float dt, float distance, bool canSee)
        {
            _chargeCooldownLeft = Math.Max(0f, _chargeCooldownLeft - dt);
            switch (_state)
            {
                case State.SlamWindUp:
                    _timer -= dt;
                    if (_timer > Epsilon) return BruteAction.SlamWindUp;
                    Enter(State.Recover, _t.Recover);
                    return BruteAction.Slam;
                case State.ChargeWindUp:
                    _timer -= dt;
                    if (_timer > Epsilon) return BruteAction.ChargeWindUp;
                    Enter(State.Charge, _t.ChargeDuration);
                    _chargeCooldownLeft = _t.ChargeCooldown;
                    return BruteAction.Charge;
                case State.Charge:
                    _timer -= dt;
                    if (_timer > Epsilon) return BruteAction.Charge;
                    Enter(State.Recover, _t.Recover);
                    return BruteAction.Recover;
                case State.Recover:
                    _timer -= dt;
                    if (_timer > Epsilon) return BruteAction.Recover;
                    _state = State.Approach;
                    return Decide(distance, canSee);
                default:
                    return Decide(distance, canSee);
            }
        }

        BruteAction Decide(float distance, bool canSee)
        {
            if (!canSee) return BruteAction.Approach;
            if (distance <= _t.SlamRange)
            {
                Enter(State.SlamWindUp, _t.SlamWindUp);
                return BruteAction.SlamWindUp;
            }
            if (distance <= _t.ChargeRange && _chargeCooldownLeft <= Epsilon)
            {
                Enter(State.ChargeWindUp, _t.ChargeWindUp);
                return BruteAction.ChargeWindUp;
            }
            return BruteAction.Approach;
        }

        void Enter(State state, float seconds)
        {
            _state = state;
            _timer = seconds;
        }
    }
}
