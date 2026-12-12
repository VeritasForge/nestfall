using UnityEngine;

namespace Colony.Game
{
    // 무기의 조정 가능한 수치. Inspector에서 고친다.
    [CreateAssetMenu(menuName = "Colony/Weapon Tuning")]
    public sealed class WeaponTuning : ScriptableObject
    {
        [Header("사격")]
        public int damage = 25;
        public float shotsPerSecond = 10f;
        public float range = 100f;

        [Header("탄약")]
        public int magazineSize = 24;
        public int startReserve = 96;
        public int reserveMax = 192;
        public float reloadSeconds = 1.2f;

        [Header("근접 타격")]
        public int meleeDamage = 40;
        public float meleeRange = 2.2f;
        public float meleeCooldown = 0.6f;
    }
}
