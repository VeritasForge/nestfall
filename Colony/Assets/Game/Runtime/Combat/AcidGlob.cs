using UnityEngine;

namespace Colony.Game
{
    // 점액 탄: 중력 없이 곧게 날아간다. 표적에 닿으면 피해를 주고, 다른 것에 닿거나 4초가 지나면 사라진다.
    // 곧게 날아오므로 쏜 뒤에 옆으로 비키거나 대시하면 피할 수 있다.
    // 충돌체가 없고, 매 프레임 지난 위치에서 새 위치까지 조준선으로 닿았는지 본다.
    public sealed class AcidGlob : MonoBehaviour
    {
        const float LifeSeconds = 4f;

        Vector3 _velocity;
        int _damage;
        Damageable _target;
        LayerMask _hitMask;
        float _lifeLeft;
        bool _flying;

        public void Launch(Vector3 from, Vector3 velocity, int damage, Damageable target, LayerMask hitMask)
        {
            transform.position = from;
            _velocity = velocity;
            _damage = damage;
            _target = target;
            _hitMask = hitMask;
            _lifeLeft = LifeSeconds;
            _flying = true;
            if (velocity.sqrMagnitude > 0f) Effects.Play(EffectKind.Spit, from, velocity.normalized);
            SoundBoard.Play(SoundCue.Spit, from);
        }

        void Update()
        {
            if (!_flying) return;
            float dt = Time.deltaTime;
            _lifeLeft -= dt;
            Vector3 step = _velocity * dt;
            float distance = step.magnitude;
            if (distance > 0f && Physics.Raycast(transform.position, step / distance, out RaycastHit hit, distance,
                    _hitMask, QueryTriggerInteraction.Ignore))
            {
                if (_target != null && hit.collider.GetComponentInParent<Damageable>() == _target)
                    _target.ApplyDamage(_damage);
                Effects.Play(EffectKind.SpitSplash, hit.point, hit.normal);
                Destroy(gameObject);
                return;
            }
            transform.position += step;
            if (_lifeLeft <= 0f) Destroy(gameObject);
        }
    }
}
