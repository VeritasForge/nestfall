using UnityEngine;

namespace Colony.Game
{
    // 구역 프리팹의 뿌리: 입구·출구 기준점, 문, 시작 감지, 출현 지점, 무기 자리, 통로 끝을 막는 판.
    public sealed class ZoneLayout : MonoBehaviour
    {
        [SerializeField] Transform entry;
        [SerializeField] Transform exit;
        [SerializeField] Door entryDoor;
        [SerializeField] Door exitDoor;
        [SerializeField] ZoneTrigger startTrigger;
        [SerializeField] Transform[] spawnPoints;
        [SerializeField] Transform[] weaponSpots;
        [SerializeField] Transform playerStart;
        [SerializeField] ZoneEncounter encounter;
        [SerializeField] GameObject corridorCap;

        public Transform Entry => entry;
        public Transform Exit => exit;
        public Door EntryDoor => entryDoor;
        public Door ExitDoor => exitDoor;
        public ZoneTrigger StartTrigger => startTrigger;
        public Transform[] SpawnPoints => spawnPoints;
        public Transform[] WeaponSpots => weaponSpots;
        public Transform PlayerStart => playerStart;
        public ZoneEncounter Encounter => encounter;

        // 모양이 바뀔 때마다 1씩 는다(미니맵·전체 지도가 보고 다시 그린다).
        public int ShapeVersion { get; private set; }

        // 다음 구역이 통로 끝에 붙으면 통로 끝을 막던 판을 치운다.
        public void OpenCorridor()
        {
            if (corridorCap != null) corridorCap.SetActive(false);
            ShapeVersion++;
        }
    }
}
