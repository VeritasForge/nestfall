using System.Collections.Generic;
using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 보스의 판단: 체력에 따라 세 단계(66%, 33%에서 바뀜, 바뀔 때 1.5초 예고). 가까우면 내려찍기, 보이면 단계마다 간격을 두고 점액 연발,
    // 2단계부터 떼 생물 불러내기(보이지 않아도), 3단계에서만 돌진. 예고를 시작하면 끝까지 간다. 0.1초씩 돌린다.
    public class BossBrainTests
    {
        const float Dt = 0.1f;

        static BossTimings Timings(float[] summon = null) => new BossTimings
        {
            SlamRange = 4.5f, SlamWindUp = 0.8f,
            VolleyRange = 24f, VolleyWindUp = 0.6f,
            ChargeRange = 14f, ChargeWindUp = 0.9f, ChargeDuration = 0.8f, ChargeCooldown = 5f,
            Recover = 0.9f, PhaseShift = 1.5f,
            VolleyInterval = new[] { 3f, 2.5f, 2f },
            SummonInterval = summon ?? new[] { 0f, 6f, 5f },
        };

        static List<BossAction> Run(BossBrain brain, int ticks, float distance, bool canSee, float health)
        {
            var actions = new List<BossAction>(ticks);
            for (int i = 0; i < ticks; i++) actions.Add(brain.Tick(Dt, distance, canSee, health));
            return actions;
        }

        // 이 행동이 시작된(앞 틱과 다른) 틱 번호들
        static List<int> Starts(List<BossAction> actions, BossAction action)
        {
            var starts = new List<int>();
            for (int i = 0; i < actions.Count; i++)
                if (actions[i] == action && (i == 0 || actions[i - 1] != action)) starts.Add(i);
            return starts;
        }

        [Test]
        public void Phase_follows_health()
        {
            Assert.AreEqual(1, BossBrain.PhaseFor(1f));
            Assert.AreEqual(1, BossBrain.PhaseFor(0.67f));
            Assert.AreEqual(2, BossBrain.PhaseFor(0.66f));
            Assert.AreEqual(2, BossBrain.PhaseFor(0.34f));
            Assert.AreEqual(3, BossBrain.PhaseFor(0.33f));
            Assert.AreEqual(3, BossBrain.PhaseFor(0f));
        }

        [Test]
        public void Phase_change_pauses_with_a_tell()
        {
            var brain = new BossBrain(Timings());
            Assert.AreEqual(BossAction.Approach, brain.Tick(Dt, 30f, false, 1f));
            Assert.AreEqual(1, brain.Phase);
            Assert.AreEqual(BossAction.PhaseShift, brain.Tick(Dt, 30f, false, 0.6f));
            Assert.AreEqual(2, brain.Phase);
            var during = Run(brain, 14, 3f, true, 0.6f);                 // 예고 중에는 가까이 있어도 공격하지 않는다
            Assert.IsTrue(during.TrueForAll(a => a == BossAction.PhaseShift));
            Assert.AreEqual(BossAction.Summon, brain.Tick(Dt, 3f, true, 0.6f));   // 2단계가 시작되면 바로 불러낸다
        }

        [Test]
        public void Slams_when_close_and_seen()
        {
            var brain = new BossBrain(Timings());
            Assert.AreEqual(BossAction.SlamWindUp, brain.Tick(Dt, 3f, true, 1f));
            CollectionAssert.AreEqual(new[] { BossAction.SlamWindUp, BossAction.SlamWindUp, BossAction.SlamWindUp,
                BossAction.SlamWindUp, BossAction.SlamWindUp, BossAction.SlamWindUp, BossAction.SlamWindUp }, Run(brain, 7, 3f, true, 1f));
            Assert.AreEqual(BossAction.Slam, brain.Tick(Dt, 3f, true, 1f));   // 0.8초
            var recover = Run(brain, 8, 3f, true, 1f);
            Assert.IsTrue(recover.TrueForAll(a => a == BossAction.Recover));
            Assert.AreNotEqual(BossAction.Recover, brain.Tick(Dt, 3f, true, 1f));   // 숨 고르기 0.9초 끝
        }

        [Test]
        public void Volleys_on_the_phase_interval()
        {
            var calm = new BossBrain(Timings());
            var starts = Starts(Run(calm, 100, 15f, true, 1f), BossAction.VolleyWindUp);
            Assert.GreaterOrEqual(starts.Count, 3);
            Assert.AreEqual(0, starts[0]);
            for (int i = 1; i < starts.Count; i++) Assert.AreEqual(30, starts[i] - starts[i - 1]);   // 1단계 3초

            var angry = new BossBrain(Timings(new[] { 0f, 0f, 0f }));
            var actions = Run(angry, 100, 15f, true, 0.2f);
            Assert.AreEqual(BossAction.PhaseShift, actions[0]);
            var angryStarts = Starts(actions, BossAction.VolleyWindUp);
            Assert.AreEqual(15, angryStarts[0]);                               // 예고 1.5초 뒤
            for (int i = 1; i < angryStarts.Count; i++) Assert.AreEqual(20, angryStarts[i] - angryStarts[i - 1]);   // 3단계 2초
            Assert.IsFalse(actions.Contains(BossAction.ChargeWindUp));        // 15m는 돌진 거리(14m) 밖
        }

        [Test]
        public void No_attack_without_sight()
        {
            var brain = new BossBrain(Timings());
            Assert.IsTrue(Run(brain, 50, 3f, false, 1f).TrueForAll(a => a == BossAction.Approach));
            Assert.IsTrue(Run(brain, 50, 15f, false, 1f).TrueForAll(a => a == BossAction.Approach));
        }

        [Test]
        public void Summons_only_from_phase_two()
        {
            var brain = new BossBrain(Timings());
            Assert.IsFalse(Run(brain, 200, 30f, false, 1f).Contains(BossAction.Summon));
            var actions = Run(brain, 130, 30f, false, 0.5f);
            Assert.AreEqual(BossAction.PhaseShift, actions[0]);
            CollectionAssert.AreEqual(new[] { 15, 75 }, Starts(actions, BossAction.Summon));   // 시작하자마자, 그 뒤 6초마다
        }

        [Test]
        public void Charges_only_in_phase_three()
        {
            var brain = new BossBrain(Timings(new[] { 0f, 0f, 0f }));
            var calm = Run(brain, 50, 10f, true, 1f);
            Assert.IsFalse(calm.Contains(BossAction.ChargeWindUp));
            Assert.IsTrue(calm.Contains(BossAction.VolleyWindUp));
            var angry = Run(brain, 120, 10f, true, 0.2f);
            int shift = angry.IndexOf(BossAction.PhaseShift);
            Assert.GreaterOrEqual(shift, 0);
            int afterShift = shift;
            while (angry[afterShift] == BossAction.PhaseShift) afterShift++;
            Assert.AreEqual(BossAction.ChargeWindUp, angry[afterShift]);       // 3단계 첫 판단은 돌진
            var windups = Starts(angry, BossAction.ChargeWindUp);
            var charges = Starts(angry, BossAction.Charge);
            Assert.AreEqual(windups[0] + 9, charges[0]);                       // 예고 0.9초
            Assert.AreEqual(BossAction.Recover, angry[charges[0] + 8]);        // 돌진 0.8초
            Assert.GreaterOrEqual(windups.Count, 2);
            Assert.GreaterOrEqual(charges[1] - charges[0], 50);                // 돌진 간격 5초
        }
    }
}
