using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Game
{
    // 폭발 피해 계산. 반경 안의 대상마다 중심에서 그 대상의 가장 가까운 점까지의 거리에 따라
    // 피해가 줄어든다(가장자리에서 30%). 중심과 대상 사이를 벽(blockers)이 가리면 맞지 않고,
    // ignore(쏜 사람)도 맞지 않는다. 맞힌 대상 수를 돌려준다.
    public static class Explosion
    {
        const float EdgeDamageFraction = 0.3f;
        const float EffectReferenceRadius = 3.5f;   // 이 반경일 때 폭발 효과 크기 1(유탄)

        static readonly Collider[] Overlaps = new Collider[64];
        static readonly RaycastHit[] RayHits = new RaycastHit[16];
        static readonly List<Damageable> Seen = new List<Damageable>();

        public static event Action<Vector3, float> Detonated;   // 터진 자리와 반경(화면 흔들림 등)

        public static int Detonate(Vector3 center, float radius, int damage, LayerMask blockers,
            Damageable ignore, Action<Damageable, bool> onHit)
        {
            Detonated?.Invoke(center, radius);
            Effects.Play(EffectKind.Explosion, center, Vector3.up, radius / EffectReferenceRadius);
            SoundBoard.Play(SoundCue.Explosion, center);
            int count = Physics.OverlapSphereNonAlloc(center, radius, Overlaps, ~0, QueryTriggerInteraction.Ignore);
            Seen.Clear();
            int hits = 0;
            for (int i = 0; i < count; i++)
            {
                var target = Overlaps[i].GetComponentInParent<Damageable>();
                if (target == null || target == ignore || Seen.Contains(target)) continue;
                Seen.Add(target);
                if (target.Health == null || target.Health.IsDead) continue;

                Vector3 closest = Overlaps[i].ClosestPoint(center);
                if (IsBlocked(center, closest, blockers)) continue;
                float t = Mathf.Clamp01(Vector3.Distance(center, closest) / radius);
                target.ApplyDamage(Mathf.RoundToInt(damage * Mathf.Lerp(1f, EdgeDamageFraction, t)));
                hits++;
                onHit?.Invoke(target, target.Health.IsDead);
            }
            return hits;
        }

        // 중심에서 대상까지 사이에 벽이 있으면 가려진 것이다. 다른 적이나 대상 자신은 가리지 않는다.
        static bool IsBlocked(Vector3 from, Vector3 to, LayerMask blockers)
        {
            Vector3 direction = to - from;
            float distance = direction.magnitude;
            if (distance < 0.001f) return false;
            int count = Physics.RaycastNonAlloc(from, direction / distance, RayHits, distance, blockers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (RayHits[i].collider.GetComponentInParent<Damageable>() == null) return true;
            return false;
        }
    }
}
