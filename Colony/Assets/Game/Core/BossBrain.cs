using System;

namespace Colony.Core
{
    public enum BossAction { Approach, PhaseShift, VolleyWindUp, Volley, SlamWindUp, Slam, ChargeWindUp, Charge, Recover, Summon }

    // 보스의 시간 수치. 거리는 m, 시간은 초. 배열은 단계 1~3 순서(불러내기 간격 0은 그 단계에서 안 함).
    public struct BossTimings
    {
        public float SlamRange, SlamWindUp, VolleyRange, VolleyWindUp, ChargeRange, ChargeWindUp, ChargeDuration, ChargeCooldown, Recover, PhaseShift;
        public float[] VolleyInterval;
        public float[] SummonInterval;
    }

    // 둥지 여왕의 판단. 체력에 따라 세 단계로 바뀌고(66%, 33% 이하), 바뀔 때 PhaseShift 동안 멈춰 몸을 떤다(예고).
    // 판단하는 때(공격 사이)마다 차례로 본다: 단계가 올랐는가 → 불러낼 때인가(2단계부터, 보이지 않아도) →
    // 보이고 가까운가(내려찍기) → 3단계이고 돌진 거리인가(돌진) → 보이고 연발 거리인가(점액 연발) → 다가가기.
    // 연발은 단계마다 간격, 돌진은 시작한 때부터 간격이 지나야 다시 한다. 예고를 시작하면 끝까지 가고, 공격 뒤에는 숨을 고른다.
    public sealed class BossBrain
    {
        public const float PhaseTwoAt = 0.66f;
        public const float PhaseThreeAt = 0.33f;
        const float Epsilon = 1e-4f;

        enum State { Approach, PhaseShift, VolleyWindUp, SlamWindUp, ChargeWindUp, Charge, Recover }

        readonly BossTimings _t;
        State _state = State.Approach;
        float _timer;
        float _volleyLeft;
        float _summonLeft;
        float _chargeCooldownLeft;

        public BossBrain(BossTimings timings)
        {
            _t = timings;
        }

        public int Phase { get; private set; } = 1;

        public static int PhaseFor(float healthFraction)
        {
            if (healthFraction <= PhaseThreeAt) return 3;
            if (healthFraction <= PhaseTwoAt) return 2;
            return 1;
        }

        public BossAction Tick(float dt, float distance, bool canSee, float healthFraction)
        {
            _volleyLeft = Math.Max(0f, _volleyLeft - dt);
            _summonLeft = Math.Max(0f, _summonLeft - dt);
            _chargeCooldownLeft = Math.Max(0f, _chargeCooldownLeft - dt);
            switch (_state)
            {
                case State.PhaseShift:
                    _timer -= dt;
                    if (_timer > Epsilon) return BossAction.PhaseShift;
                    _state = State.Approach;
                    return Decide(distance, canSee, healthFraction);
                case State.SlamWindUp:
                    _timer -= dt;
                    if (_timer > Epsilon) return BossAction.SlamWindUp;
                    Enter(State.Recover, _t.Recover);
                    return BossAction.Slam;
                case State.VolleyWindUp:
                    _timer -= dt;
                    if (_timer > Epsilon) return BossAction.VolleyWindUp;
                    Enter(State.Recover, _t.Recover);
                    return BossAction.Volley;
                case State.ChargeWindUp:
                    _timer -= dt;
                    if (_timer > Epsilon) return BossAction.ChargeWindUp;
                    Enter(State.Charge, _t.ChargeDuration);
                    _chargeCooldownLeft = _t.ChargeCooldown;
                    return BossAction.Charge;
                case State.Charge:
                    _timer -= dt;
                    if (_timer > Epsilon) return BossAction.Charge;
                    Enter(State.Recover, _t.Recover);
                    return BossAction.Recover;
                case State.Recover:
                    _timer -= dt;
                    if (_timer > Epsilon) return BossAction.Recover;
                    _state = State.Approach;
                    return Decide(distance, canSee, healthFraction);
                default:
                    return Decide(distance, canSee, healthFraction);
            }
        }

        BossAction Decide(float distance, bool canSee, float healthFraction)
        {
            int phase = PhaseFor(healthFraction);
            if (phase > Phase)
            {
                Phase = phase;
                _summonLeft = 0f;                               // 새 단계가 시작되면 바로 불러낸다
                Enter(State.PhaseShift, _t.PhaseShift);
                return BossAction.PhaseShift;
            }
            float summonInterval = Interval(_t.SummonInterval);
            if (summonInterval > 0f && _summonLeft <= Epsilon)
            {
                _summonLeft = summonInterval;
                return BossAction.Summon;
            }
            if (!canSee) return BossAction.Approach;
            if (distance <= _t.SlamRange)
            {
                Enter(State.SlamWindUp, _t.SlamWindUp);
                return BossAction.SlamWindUp;
            }
            if (Phase >= 3 && distance <= _t.ChargeRange && _chargeCooldownLeft <= Epsilon)
            {
                Enter(State.ChargeWindUp, _t.ChargeWindUp);
                return BossAction.ChargeWindUp;
            }
            if (distance <= _t.VolleyRange && _volleyLeft <= Epsilon)
            {
                _volleyLeft = Interval(_t.VolleyInterval);
                Enter(State.VolleyWindUp, _t.VolleyWindUp);
                return BossAction.VolleyWindUp;
            }
            return BossAction.Approach;
        }

        float Interval(float[] byPhase)
        {
            if (byPhase == null || byPhase.Length == 0) return 0f;
            return byPhase[Math.Min(Phase, byPhase.Length) - 1];
        }

        void Enter(State state, float seconds)
        {
            _state = state;
            _timer = seconds;
        }
    }
}
