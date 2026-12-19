using UnityEngine;

namespace Colony.Game
{
    // 휘두르는 길: 보기 모델(칼을 쥔 팔)이 한 번 휘두르는 동안 지나가는 자리와 방향을 같은 시간 간격으로 적어 둔 것(총 자리 기준).
    // 처음과 끝은 제자리다. WeaponViews가 휘두르는 동안 이 길을 따라 모델을 옮긴다. 값은 ArenaBuilder가 프리팹에 넣는다.
    public sealed class SwingPath : MonoBehaviour
    {
        [SerializeField] float seconds;
        [SerializeField] Vector3[] positions;
        [SerializeField] Quaternion[] rotations;

        public float Seconds => seconds;
        public bool Ready => seconds > 0f && positions != null && rotations != null
            && positions.Length >= 2 && positions.Length == rotations.Length;

        public void Set(float duration, Vector3[] pathPositions, Quaternion[] pathRotations)
        {
            seconds = duration;
            positions = pathPositions;
            rotations = pathRotations;
        }

        // progress 0(시작) ~ 1(끝)의 자리와 방향. 적어 둔 점 사이는 곧게 잇는다.
        public void Sample(float progress, out Vector3 position, out Quaternion rotation)
        {
            float at = Mathf.Clamp01(progress) * (positions.Length - 1);
            int from = Mathf.Min((int)at, positions.Length - 2);
            float t = at - from;
            position = Vector3.Lerp(positions[from], positions[from + 1], t);
            rotation = Quaternion.Slerp(rotations[from], rotations[from + 1], t);
        }
    }
}
