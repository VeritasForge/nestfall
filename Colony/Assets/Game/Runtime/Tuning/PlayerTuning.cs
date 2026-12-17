using UnityEngine;

namespace Colony.Game
{
    // 플레이어의 조정 가능한 수치. Inspector에서 고친다.
    [CreateAssetMenu(menuName = "Colony/Player Tuning")]
    public sealed class PlayerTuning : ScriptableObject
    {
        [Header("이동")]
        public float moveSpeed = 8f;
        public float jumpHeight = 1.2f;
        public int airJumps = 1;             // 공중에서 더 뛸 수 있는 횟수(더블 점프). 땅에 닿으면 다시 찬다
        public float airJumpHeight = 1.0f;   // 공중 점프로 그 자리에서 더 올라가는 높이
        public float gravity = -25f;
        public float mouseSensitivity = 0.33f; // 마우스 1칸에 도는 각도(도). 플레이 의견으로 0.1 → 0.3 → 0.33. 게임 중 -/= 키로 바꾼 값이 있으면 그 값을 쓴다

        [Header("수류탄(G 키)")]
        public int grenadeStart = 2;            // 판을 시작할 때
        public int grenadeMax = 4;
        public float grenadeThrowSpeed = 14f;   // 조준 방향 속도(유탄 발사기보다 느리다)
        public float grenadeThrowLift = 3f;     // 위로 더하는 속도(높은 포물선)

        [Header("체력")]
        public int maxHealth = 100;

        [Header("근접 타격 (무기와 상관없이 언제든)")]
        public int meleeDamage = 40;
        public float meleeRange = 2.2f;
        public float meleeCooldown = 0.6f;

        [Header("대시")]
        public float dashDistance = 6f;
        public float dashDuration = 0.15f;
        public int dashCharges = 2;
        public float dashRechargeSeconds = 1.5f;
    }
}
