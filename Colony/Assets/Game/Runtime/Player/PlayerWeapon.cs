using System;
using System.Collections.Generic;
using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 플레이어가 가진 무기들과 근접 타격. 숫자 키로 무기를 바꾸고, 사격은 카메라 한가운데로 한다.
    // 소총은 곧게 한 발, 산탄총은 원뿔 안으로 퍼지는 여러 알갱이, 유탄 발사기는 포물선으로 날아가 터지는 유탄을 쏜다.
    public sealed class PlayerWeapon : MonoBehaviour
    {
        public const float SwitchSeconds = 0.25f;   // 무기를 바꾼 뒤 이 시간 동안은 쏘지 못한다
        const int OwnedWeaponGiveMultiplier = 3;     // 이미 가진 무기를 또 주우면 탄약 상자 3개만큼
        const float KillBlastRadius = 2.5f;           // 처치 폭발(강화)
        const int KillBlastDamage = 20;

        [SerializeField] LayerMask hitMask = ~0;   // 맞을 수 있는 레이어. 플레이어 자신은 뺀다
        [SerializeField] LayerMask blockMask = 1;  // 폭발을 가리는 벽의 레이어(Default)
        [SerializeField] WeaponTuning knife;       // 칼(4번 키)의 수치와 손에 든 모델(없으면 칼이 없다)
        [SerializeField] WeaponTuning handGrenade; // 손으로 던지는 수류탄의 폭발 수치와 유탄 프리팹(없으면 던지지 않는다)

        readonly List<WeaponSlot> _slots = new List<WeaponSlot>();
        readonly List<Damageable> _slashTargets = new List<Damageable>();
        WeaponSlot _knifeSlot;
        PlayerTuning _player;
        Camera _aimCamera;
        Damageable _self;   // 내 유탄에 내가 다치지 않게
        PlayerStats _stats;
        Cooldown _meleeGap;
        readonly Collider[] _meleeHits = new Collider[16];
        readonly List<RaycastHit> _pelletHits = new List<RaycastHit>();
        readonly Dictionary<Damageable, int> _pelletDamage = new Dictionary<Damageable, int>();
        readonly List<Vector3> _pendingBlasts = new List<Vector3>();
        bool _blasting;
        bool _fireHeld;
        bool _dryFired;   // 이번에 누른 동안 빈 소리를 냈는지
        float _reloadLeft;
        float _switchLeft;

        public IReadOnlyList<WeaponSlot> Slots => _slots;
        public int CurrentIndex { get; private set; }
        public WeaponSlot Current => KnifeOut && _knifeSlot != null ? _knifeSlot : _slots.Count > 0 ? _slots[CurrentIndex] : null;
        public WeaponAmmo Ammo => Current?.Ammo;
        public bool IsReloading => _reloadLeft > 0f;
        public float ReloadSeconds => Tuning == null ? 0f : Tuning.reloadSeconds * (_stats != null ? _stats.ReloadTimeMultiplier : 1f);
        public float ShotsPerSecond => Tuning == null ? 0f : Tuning.shotsPerSecond * FireRateMultiplier;

        public bool KnifeOut { get; private set; }            // 칼을 들고 있다(4번 키)
        public bool HasKnife => KnifeSlot != null;
        public string KnifeName => knife != null ? knife.displayName : "";
        public event Action Slashed;                         // 칼로 벤 순간(맞았든 아니든)

        // 칼 칸: 총 칸 목록(Slots) 밖에 따로 둔다. 탄약 줍기·무기 상자·판 기록은 총만 본다.
        WeaponSlot KnifeSlot
        {
            get
            {
                if (_knifeSlot == null && knife != null)
                {
                    _knifeSlot = new WeaponSlot(knife);
                    _knifeSlot.FireGap.SetDuration(1f / Mathf.Max(0.01f, knife.shotsPerSecond));
                }
                return _knifeSlot;
            }
        }

        // 칼을 꺼낸다. 이미 들었거나 칼이 없으면 무시한다. 재장전이 취소되고 잠시 베지 못한다.
        public void EquipKnife()
        {
            if (KnifeOut || KnifeSlot == null) return;
            KnifeOut = true;
            _reloadLeft = 0f;
            _switchLeft = SwitchSeconds;
            Equipped?.Invoke(Current);
        }

        public int Grenades { get; private set; }            // 가진 수류탄(G 키)
        public int GrenadeMax => _player != null ? _player.grenadeMax : 0;
        public event Action GrenadeThrown;

        public bool Aiming { get; set; }                     // 조준 모드(Player가 정한다). 산탄이 덜 퍼진다
        public float AimSpreadScale { get; set; } = 0.5f;
        public bool CanAim => Tuning != null && !IsReloading && Tuning.kind != WeaponKind.Melee;
        public float SpreadDegrees => Tuning == null ? 0f : Tuning.spreadDegrees * (Aiming ? AimSpreadScale : 1f);

        public event Action Fired;
        public event Action<Vector3> Impact;   // 맞은 지점
        public event Action<Damageable, bool> HitTarget;   // 살아 있는 대상을 맞혔을 때. bool은 이번 공격으로 죽었는지
        public event Action<WeaponSlot> Equipped;
        public event Action ReloadStarted;
        public event Action DryFired;      // 탄창도 예비도 비었는데 쏘려 함(누를 때마다 한 번)
        public event Action MeleeSwung;                      // 총으로 때린 순간(맞았든 아니든)

        WeaponTuning Tuning => Current?.Tuning;
        float DamageMultiplier => _stats != null ? _stats.DamageMultiplier : 1f;
        float MagazineMultiplier => _stats != null ? _stats.MagazineMultiplier : 1f;
        float FireRateMultiplier => _stats != null ? _stats.FireRateMultiplier : 1f;

        public void Init(PlayerTuning player, WeaponTuning startWeapon, Camera aimCamera)
        {
            _player = player;
            _aimCamera = aimCamera;
            _self = GetComponent<Damageable>();
            _meleeGap = new Cooldown(player.meleeCooldown);
            _slots.Clear();
            _slots.Add(new WeaponSlot(startWeapon));
            CurrentIndex = 0;
            KnifeOut = false;
            _knifeSlot = null;
            Grenades = Mathf.Min(player.grenadeStart, player.grenadeMax);
            ApplyStats();
        }

        // 수류탄 하나를 눈에서 조준 방향으로 던진다(위로 조금 띄운 포물선). 무엇에 닿으면 터진다. 없으면 false.
        public bool ThrowGrenade()
        {
            if (_player == null || handGrenade == null || handGrenade.grenadePrefab == null || Grenades <= 0) return false;
            Grenades--;
            Transform aim = _aimCamera.transform;
            Vector3 velocity = aim.forward * _player.grenadeThrowSpeed + Vector3.up * _player.grenadeThrowLift;
            var grenade = Instantiate(handGrenade.grenadePrefab, aim.position, Quaternion.LookRotation(velocity));
            grenade.Launch(aim.position, velocity, handGrenade, hitMask, blockMask, _self, ReportExplosionHit, DamageMultiplier);
            GrenadeThrown?.Invoke();
            return true;
        }

        // 수류탄을 더한다(구역 정리). 최대를 넘지 않고 0 아래로 내려가지 않는다. 실제로 바뀐 수를 돌려준다.
        public int AddGrenades(int count)
        {
            int before = Grenades;
            Grenades = Mathf.Clamp(Grenades + count, 0, GrenadeMax);
            return Grenades - before;
        }

        // 고른 강화를 따른다. 강화가 바뀔 때마다 탄창 크기와 연사 간격을 다시 계산한다.
        public void UseStats(PlayerStats stats)
        {
            if (_stats != null) _stats.Changed -= ApplyStats;
            _stats = stats;
            if (_stats != null) _stats.Changed += ApplyStats;
            ApplyStats();
        }

        void ApplyStats()
        {
            foreach (var slot in _slots)
            {
                slot.Ammo.SetMagazineSize(WeaponSlot.MagazineSize(slot.Tuning, MagazineMultiplier));
                SetFireGap(slot);
            }
        }

        void SetFireGap(WeaponSlot slot)
        {
            slot.FireGap.SetDuration(1f / Mathf.Max(0.01f, slot.Tuning.shotsPerSecond * FireRateMultiplier));
        }

        int Scaled(int damage) => Mathf.RoundToInt(damage * DamageMultiplier);

        // 새 무기면 칸을 더하고 그 무기로 바꾼 뒤 true. 이미 가진 무기면 예비 탄약을 더하고 false.
        public bool Give(WeaponTuning weapon)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Tuning != weapon) continue;
                _slots[i].Ammo.AddReserve(weapon.pickupAmount * OwnedWeaponGiveMultiplier);
                return false;
            }
            var slot = new WeaponSlot(weapon, MagazineMultiplier);
            SetFireGap(slot);
            _slots.Add(slot);
            Equip(_slots.Count - 1);
            return true;
        }

        // 없는 칸이나 지금 무기는 무시한다. 바꾸면 재장전이 취소되고 잠시 쏘지 못한다.
        public void Equip(int index)
        {
            if (index < 0 || index >= _slots.Count || (index == CurrentIndex && !KnifeOut)) return;
            KnifeOut = false;                                // 칼을 들고 있었으면 넣는다
            CurrentIndex = index;
            _reloadLeft = 0f;
            _switchLeft = SwitchSeconds;
            Equipped?.Invoke(Current);
        }

        // 적이 떨어뜨린 탄약 상자: 가진 무기마다 정해진 양을 예비에 더하고, 실제로 더한 합을 돌려준다.
        public int AddPickupAmmo()
        {
            int added = 0;
            foreach (var slot in _slots) added += slot.Ammo.AddReserve(slot.Tuning.pickupAmount);
            return added;
        }

        public void SetFireHeld(bool held)
        {
            if (!held) _dryFired = false;
            _fireHeld = held;
        }

        // 탄창이 가득이거나 예비 탄약이 없으면 무시한다.
        public void RequestReload()
        {
            if (Tuning == null || IsReloading || Tuning.kind == WeaponKind.Melee) return;
            if (Ammo.Loaded >= Ammo.MagazineSize || Ammo.Reserve <= 0) return;
            ReloadStarted?.Invoke();
            if (ReloadSeconds <= 0f) Ammo.Reload();
            else _reloadLeft = ReloadSeconds;
        }

        // 근접 공격(F). 총을 들었으면 총으로 때린다: 카메라 앞 meleeRange 안에서 가장 가까운 대상(나 말고)을 때린다.
        // 탄약과 무관하게 항상 쓸 수 있고, 근접 강화는 거리와 피해를 늘린다.
        // 칼을 들었으면 칼로 벤다(클릭과 같은 베기, 같은 간격). 꺼내는 동안에는 베지 못한다.
        public void RequestMelee()
        {
            if (_player == null) return;
            if (KnifeOut && KnifeSlot != null)
            {
                if (_switchLeft <= 0f && KnifeSlot.FireGap.TryStart()) Slash();
                return;
            }
            if (!_meleeGap.TryStart()) return;
            MeleeSwung?.Invoke();

            Transform aim = _aimCamera.transform;
            float radius = _player.meleeRange * (_stats != null ? _stats.MeleeRangeMultiplier : 1f) * 0.5f;
            Vector3 center = aim.position + aim.forward * radius;
            int count = Physics.OverlapSphereNonAlloc(center, radius, _meleeHits, hitMask,
                QueryTriggerInteraction.Ignore);

            Damageable nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var candidate = _meleeHits[i].GetComponentInParent<Damageable>();
                if (candidate == null || candidate == _self) continue;
                float distance = (_meleeHits[i].ClosestPoint(aim.position) - aim.position).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearest = candidate;
                nearestDistance = distance;
            }
            HitIfAlive(nearest, Mathf.RoundToInt(_player.meleeDamage * (_stats != null ? _stats.MeleeDamageMultiplier : 1f)));
        }

        void Update()
        {
            if (Tuning == null) return;
            float dt = Time.deltaTime;
            foreach (var slot in _slots)
            {
                slot.FireGap.Tick(dt);
                if (slot != Current) slot.FireGap.DropCredit();   // 들고 있지 않은 무기는 넘친 시간을 쌓지 않는다
            }
            if (_knifeSlot != null)
            {
                _knifeSlot.FireGap.Tick(dt);
                if (_knifeSlot != Current) _knifeSlot.FireGap.DropCredit();
            }
            var fireGap = Current.FireGap;
            _meleeGap.Tick(dt);
            _meleeGap.DropCredit();   // 근접 타격은 누를 때마다 한 번이라 넘친 시간을 쌓지 않는다

            if (_switchLeft > 0f)
            {
                _switchLeft -= dt;
                fireGap.DropCredit();
                return;
            }

            if (Tuning.kind == WeaponKind.Melee)
            {
                // 칼: 누르고 있는 동안 정해진 간격으로 벤다. 탄약도 재장전도 없다.
                if (!_fireHeld) fireGap.DropCredit();
                else if (fireGap.TryStart()) Slash();
                return;
            }
            if (IsReloading)
            {
                _reloadLeft -= dt;
                if (_reloadLeft <= 0f)
                {
                    _reloadLeft = 0f;
                    Ammo.Reload();
                }
                fireGap.DropCredit();
                return;
            }

            if (!_fireHeld)
            {
                // 한참 쉬었다가 눌렀을 때 두 발이 연달아 나가지 않게 한다.
                fireGap.DropCredit();
                return;
            }

            if (Ammo.Loaded == 0)
            {
                if (Ammo.Reserve <= 0 && !_dryFired)
                {
                    _dryFired = true;
                    DryFired?.Invoke();
                }
                RequestReload();
                return;
            }

            if (fireGap.TryStart() && Ammo.TryConsume())
            {
                Shoot();
                if (Ammo.Loaded == 0) RequestReload();
            }
        }

        // 칼로 벤다: 눈앞 구(지름 = 칼의 거리, 근접 강화로 늘어난다) 안의 살아 있는 대상 모두에게 피해를 준다.
        // 총이 아니므로 사격(Fired)은 알리지 않는다(총구 불꽃·반동 없음).
        void Slash()
        {
            Slashed?.Invoke();
            Transform aim = _aimCamera.transform;
            float radius = Tuning.range * (_stats != null ? _stats.MeleeRangeMultiplier : 1f) * 0.5f;
            int count = Physics.OverlapSphereNonAlloc(aim.position + aim.forward * radius, radius, _meleeHits, hitMask,
                QueryTriggerInteraction.Ignore);
            _slashTargets.Clear();
            for (int i = 0; i < count; i++)
            {
                var target = _meleeHits[i].GetComponentInParent<Damageable>();
                if (target == null || target == _self || _slashTargets.Contains(target)) continue;
                _slashTargets.Add(target);
            }
            int damage = Mathf.RoundToInt(Tuning.damage * (_stats != null ? _stats.MeleeDamageMultiplier : 1f));
            foreach (var target in _slashTargets)
            {
                if (target.Health == null || target.Health.IsDead) continue;
                Effects.Play(EffectKind.Goo, target.transform.position + Vector3.up * 0.8f, -aim.forward);
                HitIfAlive(target, damage);
            }
        }

        void Shoot()
        {
            if (Tuning.kind == WeaponKind.Pellets) ShootPellets();
            else if (Tuning.kind == WeaponKind.Grenade) LaunchGrenade();
            else ShootStraight();
        }

        void ShootStraight()
        {
            // 먼저 조준선을 쏘고 나서 사격을 알린다. 알림을 받은 반동이 이번 발의 방향을 바꾸지 않게 하려는 것이다.
            Transform aim = _aimCamera.transform;
            bool hitSomething = Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, Tuning.range,
                hitMask, QueryTriggerInteraction.Ignore);
            Fired?.Invoke();
            if (!hitSomething) return;

            PlayHitEffect(hit);
            Impact?.Invoke(hit.point);
            HitIfAlive(hit.collider.GetComponentInParent<Damageable>(), Scaled(Tuning.damage));
        }

        // 알갱이마다 원뿔 안의 방향으로 쏜다. 같은 대상에 맞은 피해는 모아서 한 번에 준다(죽음이 한 번만 알려지게).
        // 소총처럼 조준선을 모두 쏜 다음에 사격을 알린다.
        void ShootPellets()
        {
            Transform aim = _aimCamera.transform;
            float spread = Mathf.Tan(SpreadDegrees * Mathf.Deg2Rad);
            _pelletHits.Clear();
            _pelletDamage.Clear();
            for (int i = 0; i < Mathf.Max(1, Tuning.pelletCount); i++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * spread;
                Vector3 direction = (aim.forward + aim.right * offset.x + aim.up * offset.y).normalized;
                if (!Physics.Raycast(aim.position, direction, out RaycastHit hit, Tuning.range, hitMask,
                        QueryTriggerInteraction.Ignore))
                    continue;
                _pelletHits.Add(hit);
                var target = hit.collider.GetComponentInParent<Damageable>();
                if (target == null) continue;
                _pelletDamage.TryGetValue(target, out int sum);
                _pelletDamage[target] = sum + Scaled(Tuning.damage);
            }

            Fired?.Invoke();
            foreach (var hit in _pelletHits)
            {
                PlayHitEffect(hit);
                Impact?.Invoke(hit.point);
            }
            foreach (var pair in _pelletDamage) HitIfAlive(pair.Key, pair.Value);
        }

        // 눈에서 조준 방향으로 유탄을 날린다. 바로 앞이 벽이면 첫 프레임에 그 자리에서 터진다.
        void LaunchGrenade()
        {
            Transform aim = _aimCamera.transform;
            Vector3 start = aim.position;
            Vector3 velocity = aim.forward * Tuning.projectileSpeed;
            Fired?.Invoke();
            if (Tuning.grenadePrefab == null) return;
            var grenade = Instantiate(Tuning.grenadePrefab, start, Quaternion.LookRotation(velocity));
            grenade.Launch(start, velocity, Tuning, hitMask, blockMask, _self, ReportExplosionHit, DamageMultiplier);
        }

        void HitIfAlive(Damageable target, int damage)
        {
            if (target == null || target.Health == null || target.Health.IsDead) return;
            target.ApplyDamage(damage);
            ReportExplosionHit(target, target.Health.IsDead);
        }

        // 맞힌 것을 알린다(사격·근접·폭발 모두 여기로). 처치 폭발 강화가 있으면 죽은 자리에 폭발을 예약한다.
        // 폭발 계산은 버퍼를 함께 쓰므로 폭발 도중에 또 터뜨리지 않고 프레임 끝(LateUpdate)에 터뜨린다.
        // 처치 폭발로 죽은 적은 다시 폭발하지 않는다(연쇄 없음).
        void ReportExplosionHit(Damageable target, bool killed)
        {
            HitTarget?.Invoke(target, killed);
            if (killed && !_blasting && _stats != null && _stats.KillBlast)
                _pendingBlasts.Add(target.transform.position + Vector3.up * 0.5f);
        }

        void LateUpdate()
        {
            if (_pendingBlasts.Count == 0) return;
            _blasting = true;
            foreach (var at in _pendingBlasts)
            {
                Explosion.Detonate(at, KillBlastRadius, KillBlastDamage, blockMask, _self, ReportExplosionHit);   // 폭발 효과도 여기서
            }
            _pendingBlasts.Clear();
            _blasting = false;
        }

        // 맞은 자리의 효과: 맞을 수 있는 것(적·보스)이면 청록 체액, 그 밖(벽·바닥·상자)이면 불똥과 먼지.
        static void PlayHitEffect(RaycastHit hit)
        {
            bool flesh = hit.collider.GetComponentInParent<Damageable>() != null;
            Effects.Play(flesh ? EffectKind.Goo : EffectKind.Spark, hit.point, hit.normal);
        }
    }
}
