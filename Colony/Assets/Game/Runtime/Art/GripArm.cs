using UnityEngine;

namespace Colony.Game
{
    // 총을 쥔 팔: 총으로 때리는 동안(WeaponViews가 켠다) 손은 총의 손잡이에 붙어 다니고, 팔은 몸 쪽 팔꿈치 자리에서 뻗어 온다.
    // 때릴 때 총은 사람 손목이 꺾이는 만큼 크게 돌지만 팔 메시는 굳어 있다. 그래서 팔을 총에 붙여 함께 돌리지 않고,
    // 순간마다 팔꿈치 → 손잡이 방향으로 놓은 뒤 쥔 손이 손잡이 축을 감싸게 팔 축 둘레로 돌린다.
    // 총 보기 프리팹(뿌리) 바로 아래에 있고, 팔꿈치 자리는 그 뿌리의 부모(총 자리) 기준이다. 값은 ArenaBuilder가 프리팹에 넣는다.
    public sealed class GripArm : MonoBehaviour
    {
        [SerializeField] Transform grip;        // 총의 손잡이 가운데(총과 함께 움직인다). 위(+Y)가 손잡이 축의 엄지 쪽
        [SerializeField] Vector3 elbow;         // 팔꿈치 쪽 자리(총 자리 기준)
        [SerializeField] Vector3 palm;          // 팔 메시에서 쥔 손잡이가 지나가는 자리
        [SerializeField] Vector3 thumbSide;     // 팔 메시에서 쥔 손잡이 축의 엄지 쪽 방향

        public void Set(Transform gripPoint, Vector3 elbowAt, Vector3 palmAt, Vector3 towardThumb)
        {
            grip = gripPoint;
            elbow = elbowAt;
            palm = palmAt;
            thumbSide = towardThumb;
        }

        // 쥐고 있는 동안만 보인다. 총을 옮긴 뒤에 부른다(손이 그 순간의 손잡이에 붙는다).
        public void Hold(bool holding)
        {
            if (gameObject.activeSelf != holding) gameObject.SetActive(holding);
            if (!holding || grip == null) return;
            Transform seat = transform.parent != null ? transform.parent.parent : null;
            Vector3 forearm = grip.position - (seat != null ? seat.TransformPoint(elbow) : elbow);
            if (forearm.sqrMagnitude < 1e-8f) return;
            var rotation = Quaternion.LookRotation(forearm, grip.up);
            float roll = Vector3.SignedAngle(Vector3.ProjectOnPlane(rotation * thumbSide, forearm),
                Vector3.ProjectOnPlane(grip.up, forearm), forearm);
            rotation = Quaternion.AngleAxis(roll, forearm) * rotation;
            transform.SetPositionAndRotation(grip.position - rotation * (palm * transform.lossyScale.x), rotation);
        }
    }
}
