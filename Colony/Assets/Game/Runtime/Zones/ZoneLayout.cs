using UnityEngine;

namespace Colony.Game
{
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
    }
}
