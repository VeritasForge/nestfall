using UnityEngine;

namespace Colony.Game
{
    // 손맛 효과의 세기. 0으로 두면 그 효과가 꺼진다. Inspector에서 고친다.
    [CreateAssetMenu(menuName = "Colony/Feel Tuning")]
    public sealed class FeelTuning : ScriptableObject
    {
        [Header("사격 반동 (화면이 위로 튀는 각도)")]
        public float recoilDegrees = 0.8f;
        public float recoilReturnSeconds = 0.12f;

        [Header("총구 섬광과 총 밀림")]
        public float muzzleFlashSeconds = 0.05f;
        public float gunKickDistance = 0.02f;   // 총이 절반 크기로 가까이 있으므로 작은 값

        [Header("피격 흔들림")]
        public float damageShakeDegrees = 1.2f;
        public float damageShakeSeconds = 0.2f;

        [Header("대시할 때 넓어지는 시야(도)")]
        public float dashFovBoost = 10f;

        [Header("조준 모드(오른쪽 버튼)")]
        public float aimFov = 50f;                  // 조준 중의 시야(평소 80)
        public float aimSeconds = 0.15f;            // 확대·복귀에 걸리는 시간
        public float aimSensitivityScale = 0.6f;    // 조준 중 마우스 감도 배수
        public float aimMoveScale = 0.7f;           // 조준 중 걷는 속도 배수(대시는 그대로)
        public float aimSpreadScale = 0.5f;         // 조준 중 산탄 퍼짐 배수

        [Header("적이 맞았을 때")]
        public float hitFlashSeconds = 0.06f;
        public float knockbackDistance = 0.3f;

        [Header("적이 죽을 때 흩어지는 조각")]
        public int debrisPieces = 8;
        public float debrisSpeed = 4f;
        public float debrisSeconds = 1.2f;

        [Header("화면 표시")]
        public float hitMarkerSeconds = 0.12f;
        public float damageVignetteAlpha = 0.45f;
        public float damageVignetteSeconds = 0.4f;
    }
}
