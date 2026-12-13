using System;
using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 한 판의 흐름: 구역을 놓고, 플레이어가 구역 안쪽으로 들어오면 입구를 잠그고 전투를 시작하며,
    // 정리하면 출구를 연다. (구역을 9개 잇는 것은 다음 작업에서 더한다.)
    public sealed class RunDirector : MonoBehaviour
    {
        [SerializeField] Player player;
        [SerializeField] Hud hud;
        [SerializeField] ZoneLayout[] shapes;            // 구역 모양 프리팹들
        [SerializeField] EncounterTuning encounterTuning;
        [SerializeField] EnemyRoster roster;
        [SerializeField] AmmoPickup ammoPickup;
        [SerializeField] bool autoStart = true;          // 검사에서는 끄고 Begin을 직접 부른다

        readonly PlayerStats _stats = new PlayerStats();

        public int Depth { get; private set; }           // 1부터
        public ZoneLayout CurrentZone { get; private set; }
        public event Action<int> ZoneStarted;
        public event Action<int> ZoneCleared;

        void Start()
        {
            if (autoStart) Begin(Environment.TickCount);
        }

        public void Begin(int seed)
        {
            Depth = 1;
            CurrentZone = Spawn(shapes[0], Vector3.zero);
            PlacePlayer(CurrentZone.PlayerStart);
            Prepare(CurrentZone);
        }

        // 구역은 꺼진 상태의 견본일 수도 있으므로 만든 뒤 켠다. 길 찾기 지도는 켜지는 순간의 위치에 놓이므로
        // 만든 다음에 옮기지 않고 처음부터 제자리에 만든다.
        static ZoneLayout Spawn(ZoneLayout shape, Vector3 position)
        {
            var zone = Instantiate(shape, position, Quaternion.identity);
            zone.gameObject.SetActive(true);
            return zone;
        }

        void PlacePlayer(Transform spot)
        {
            var controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            player.transform.SetPositionAndRotation(spot.position, spot.rotation);
            if (controller != null) controller.enabled = true;
        }

        void Prepare(ZoneLayout zone)
        {
            zone.Encounter.Configure(encounterTuning, roster, ammoPickup, zone.SpawnPoints);
            zone.StartTrigger.Watch(player.transform);
            zone.StartTrigger.PlayerEntered += () => OnZoneEntered(zone);
        }

        void OnZoneEntered(ZoneLayout zone)
        {
            zone.EntryDoor.Close();
            zone.Encounter.ZoneCleared += OnZoneCleared;
            if (hud != null) hud.SetEncounter(zone.Encounter);
            zone.Encounter.Begin(player.Body, player.Weapon, _stats, Depth);
            ZoneStarted?.Invoke(Depth);
        }

        void OnZoneCleared()
        {
            CurrentZone.ExitDoor.Open();
            ZoneCleared?.Invoke(Depth);
        }
    }
}
