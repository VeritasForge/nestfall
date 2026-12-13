using System;
using UnityEngine;

namespace Colony.Game
{
    // 유탄: 포물선으로 날아가다 무엇에 닿거나 2.5초가 지나면 터진다.
    // 매 프레임 지난 위치에서 새 위치까지 조준선을 쏴 보므로 빠르게 날아도 얇은 벽을 뚫지 않는다.
    // 충돌체가 없어 다른 것을 밀지 않는다.
    public sealed class Grenade : MonoBehaviour
    {
        const float FuseSeconds = 2.5f;
        const float SurfaceOffset = 0.05f;    // 닿은 면에서 이만큼 떨어진 곳에서 터진다(벽 속이 아니게)

        [SerializeField] Material flashMaterial;   // 터질 때 잠깐 보이는 공. 없으면 공 없이 터진다

        WeaponTuning _tuning;
        int _damage;
        Vector3 _velocity;
        LayerMask _hitMask;
        LayerMask _blockers;
        Damageable _owner;
        Action<Damageable, bool> _onHit;
        float _fuseLeft;
        bool _flying;

        public void Launch(Vector3 position, Vector3 velocity, WeaponTuning tuning, LayerMask hitMask,
            LayerMask blockers, Damageable owner, Action<Damageable, bool> onHit, float damageMultiplier = 1f)
        {
            transform.position = position;
            _velocity = velocity;
            _tuning = tuning;
            _damage = Mathf.RoundToInt(tuning.explosionDamage * damageMultiplier);
            _hitMask = hitMask;
            _blockers = blockers;
            _owner = owner;
            _onHit = onHit;
            _fuseLeft = FuseSeconds;
            _flying = true;
        }

        void Update()
        {
            if (!_flying) return;
            float dt = Time.deltaTime;
            _fuseLeft -= dt;
            _velocity += Vector3.up * (_tuning.projectileGravity * dt);
            Vector3 step = _velocity * dt;
            float distance = step.magnitude;
            if (distance > 0f && Physics.Raycast(transform.position, step / distance, out RaycastHit hit, distance,
                    _hitMask, QueryTriggerInteraction.Ignore))
            {
                Explode(hit.point + hit.normal * SurfaceOffset);
                return;
            }
            transform.position += step;
            if (_fuseLeft <= 0f) Explode(transform.position);
        }

        void Explode(Vector3 at)
        {
            _flying = false;
            Explosion.Detonate(at, _tuning.explosionRadius, _damage, _blockers, _owner, _onHit);
            if (flashMaterial != null) ExplosionFlash.Spawn(at, _tuning.explosionRadius, flashMaterial);
            Destroy(gameObject);
        }
    }
}
