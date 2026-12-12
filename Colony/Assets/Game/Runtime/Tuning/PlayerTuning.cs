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
        public float gravity = -25f;
        public float mouseSensitivity = 0.1f;

        [Header("체력")]
        public int maxHealth = 100;

        [Header("대시")]
        public float dashDistance = 6f;
        public float dashDuration = 0.15f;
        public int dashCharges = 2;
        public float dashRechargeSeconds = 1.5f;
    }
}
