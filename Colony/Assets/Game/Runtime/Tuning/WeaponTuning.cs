using UnityEngine;

namespace Colony.Game
{
    // 쏘는 방식: 곧게 한 발(소총), 여러 알갱이(산탄총), 포물선으로 날아가 터지는 탄(유탄 발사기).
    public enum WeaponKind { Hitscan, Pellets, Grenade, Melee }   // Melee는 칼: 탄약 없이 눈앞을 벤다

    // 무기 하나의 조정 가능한 수치. Inspector에서 고친다.
    [CreateAssetMenu(menuName = "Colony/Weapon Tuning")]
    public sealed class WeaponTuning : ScriptableObject
    {
        [Header("이름과 종류")]
        public string displayName = "소총";
        public WeaponKind kind = WeaponKind.Hitscan;

        [Header("사격")]
        public int damage = 25;                // 산탄총은 알갱이 하나의 피해
        public float muzzleScale = 1f;         // 총구 불꽃 크기(산탄총·유탄 발사기는 크게)
        public GameObject viewModel;           // 손에 든 총 모델(총구 자리 "Muzzle"을 자식으로). 없으면 모델 없이
        public float shotsPerSecond = 10f;
        public float range = 100f;

        [Header("산탄 (Pellets)")]
        public int pelletCount = 1;
        public float spreadDegrees = 0f;

        [Header("유탄 (Grenade)")]
        public float projectileSpeed = 22f;
        public float projectileGravity = -12f;
        public float explosionRadius = 3.5f;
        public int explosionDamage = 90;
        public Grenade grenadePrefab;

        [Header("탄약")]
        public int magazineSize = 24;
        public int startReserve = 96;
        public int reserveMax = 192;
        public float reloadSeconds = 1.2f;
        [Tooltip("적이 떨어뜨린 탄약 상자 하나를 주울 때 이 무기의 예비 탄약에 더하는 양")]
        public int pickupAmount = 8;
    }
}
