using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 떼 생물: 표적을 향해 곧장 달려와 가까이에서 때린다.
    public sealed class EnemyCharger : Enemy
    {
        const float MaxHeightDifference = 1.5f;  // 낮은 상자 위의 표적도 때릴 수 있다

        Cooldown _attackGap;

        public override void Init(EnemyTuning tuning, Damageable target)
        {
            base.Init(tuning, target);
            _attackGap = new Cooldown(tuning.attackInterval);
        }

        protected override void Think(float dt)
        {
            _attackGap.Tick(dt);
            Chase(dt);

            Vector3 toTarget = Target.transform.position - transform.position;
            float height = Mathf.Abs(toTarget.y);
            toTarget.y = 0f;
            bool inRange = toTarget.magnitude <= Tuning.attackRange && height <= MaxHeightDifference;
            if (!inRange)
            {
                _attackGap.DropCredit();
                return;
            }
            if (_attackGap.TryStart()) Target.ApplyDamage(Tuning.contactDamage);
        }
    }
}
