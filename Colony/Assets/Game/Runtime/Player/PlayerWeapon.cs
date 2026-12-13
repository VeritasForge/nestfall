using System;
using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 소총과 근접 타격. 사격은 카메라 한가운데로 곧게 쏘는 방식이다.
    public sealed class PlayerWeapon : MonoBehaviour
    {
        const float ImpactMarkerSeconds = 0.1f;
        const float ImpactMarkerSize = 0.12f;

        [SerializeField] LayerMask hitMask = ~0;   // 맞을 수 있는 레이어. 플레이어 자신은 뺀다

        WeaponTuning _tuning;
        Camera _aimCamera;
        Cooldown _fireGap;
        Cooldown _meleeGap;
        readonly Collider[] _meleeHits = new Collider[16];
        bool _fireHeld;
        float _reloadLeft;
        GameObject _impactMarker;
        float _impactMarkerLeft;

        public WeaponAmmo Ammo { get; private set; }
        public bool IsReloading => _reloadLeft > 0f;

        public event Action Fired;
        public event Action<Vector3> Impact;   // 맞은 지점
        public event Action<Damageable, bool> HitTarget;   // 살아 있는 대상을 맞혔을 때. bool은 이번 공격으로 죽었는지

        public void Init(WeaponTuning tuning, Camera aimCamera)
        {
            _tuning = tuning;
            _aimCamera = aimCamera;
            Ammo = new WeaponAmmo(tuning.magazineSize, tuning.startReserve, tuning.reserveMax);
            _fireGap = new Cooldown(1f / Mathf.Max(0.01f, tuning.shotsPerSecond));
            _meleeGap = new Cooldown(tuning.meleeCooldown);
        }

        public void SetFireHeld(bool held)
        {
            _fireHeld = held;
        }

        // 탄창이 가득이거나 예비 탄약이 없으면 무시한다.
        public void RequestReload()
        {
            if (_tuning == null || IsReloading) return;
            if (Ammo.Loaded >= Ammo.MagazineSize || Ammo.Reserve <= 0) return;
            if (_tuning.reloadSeconds <= 0f) Ammo.Reload();
            else _reloadLeft = _tuning.reloadSeconds;
        }

        // 카메라 앞 meleeRange 안에서 가장 가까운 대상을 때린다. 탄약과 무관하게 항상 쓸 수 있다.
        public void RequestMelee()
        {
            if (_tuning == null || !_meleeGap.TryStart()) return;

            Transform aim = _aimCamera.transform;
            float radius = _tuning.meleeRange * 0.5f;
            Vector3 center = aim.position + aim.forward * radius;
            int count = Physics.OverlapSphereNonAlloc(center, radius, _meleeHits, hitMask,
                QueryTriggerInteraction.Ignore);

            Damageable nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var candidate = _meleeHits[i].GetComponentInParent<Damageable>();
                if (candidate == null) continue;
                float distance = (_meleeHits[i].ClosestPoint(aim.position) - aim.position).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearest = candidate;
                nearestDistance = distance;
            }
            HitIfAlive(nearest, _tuning.meleeDamage);
        }

        void Update()
        {
            if (_tuning == null) return;
            float dt = Time.deltaTime;
            _fireGap.Tick(dt);
            _meleeGap.Tick(dt);
            _meleeGap.DropCredit();   // 근접 타격은 누를 때마다 한 번이라 넘친 시간을 쌓지 않는다
            UpdateImpactMarker(dt);

            if (IsReloading)
            {
                _reloadLeft -= dt;
                if (_reloadLeft <= 0f)
                {
                    _reloadLeft = 0f;
                    Ammo.Reload();
                }
                _fireGap.DropCredit();
                return;
            }

            if (!_fireHeld)
            {
                // 한참 쉬었다가 눌렀을 때 두 발이 연달아 나가지 않게 한다.
                _fireGap.DropCredit();
                return;
            }

            if (Ammo.Loaded == 0)
            {
                RequestReload();
                return;
            }

            if (_fireGap.TryStart() && Ammo.TryConsume())
            {
                Shoot();
                if (Ammo.Loaded == 0) RequestReload();
            }
        }

        void Shoot()
        {
            // 먼저 조준선을 쏘고 나서 사격을 알린다. 알림을 받은 반동이 이번 발의 방향을 바꾸지 않게 하려는 것이다.
            Transform aim = _aimCamera.transform;
            bool hitSomething = Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, _tuning.range,
                hitMask, QueryTriggerInteraction.Ignore);
            Fired?.Invoke();
            if (!hitSomething) return;

            ShowImpactMarker(hit.point);
            Impact?.Invoke(hit.point);
            HitIfAlive(hit.collider.GetComponentInParent<Damageable>(), _tuning.damage);
        }

        void HitIfAlive(Damageable target, int damage)
        {
            if (target == null || target.Health == null || target.Health.IsDead) return;
            target.ApplyDamage(damage);
            HitTarget?.Invoke(target, target.Health.IsDead);
        }

        // 회색 상자 단계의 임시 표시: 맞은 자리에 작은 흰 공을 잠깐 띄운다.
        void ShowImpactMarker(Vector3 point)
        {
            if (_impactMarker == null)
            {
                _impactMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _impactMarker.name = "Impact Marker";
                Destroy(_impactMarker.GetComponent<Collider>());
                _impactMarker.transform.localScale = Vector3.one * ImpactMarkerSize;
            }
            _impactMarker.transform.position = point;
            _impactMarker.SetActive(true);
            _impactMarkerLeft = ImpactMarkerSeconds;
        }

        void UpdateImpactMarker(float dt)
        {
            if (_impactMarker == null || !_impactMarker.activeSelf) return;
            _impactMarkerLeft -= dt;
            if (_impactMarkerLeft <= 0f) _impactMarker.SetActive(false);
        }

        void OnDestroy()
        {
            if (_impactMarker != null) Destroy(_impactMarker);
        }
    }
}
