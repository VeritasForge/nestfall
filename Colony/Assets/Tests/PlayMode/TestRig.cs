using System.Reflection;
using Unity.AI.Navigation;
using UnityEngine;

namespace Colony.Game.Tests
{
    // 검사에서 플레이어와 길 찾기 바닥을 코드로 만드는 도구.
    public static class TestRig
    {
        public static Player MakePlayer(Transform parent, Vector3 position, string sensitivityKey = "", bool withMuzzle = false,
            bool withViews = false)
        {
            var body = new GameObject("Player");
            body.SetActive(false);   // 수치를 넣기 전에 Awake가 돌지 않게 한다
            body.transform.SetParent(parent);
            body.transform.position = position;
            var controller = body.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.4f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(body.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var view = new GameObject("View");
            view.transform.SetParent(pivot.transform, false);
            view.AddComponent<Camera>();
            view.AddComponent<ViewKick>();
            GameObject gunHolder = null;
            if (withMuzzle)
            {
                var gun = new GameObject("Gun").transform;
                gun.SetParent(view.transform, false);
                gun.localPosition = new Vector3(0.11f, -0.1f, 0.19f);
                var muzzle = new GameObject("Muzzle");
                muzzle.transform.SetParent(gun, false);
                muzzle.transform.localPosition = new Vector3(0f, 0.02f, 0.37f);
                SetField(muzzle.AddComponent<MuzzleFlash>(), "gun", gun);
                if (withViews)
                {
                    gun.gameObject.AddComponent<WeaponViews>();
                    gunHolder = gun.gameObject;
                }
            }

            var player = body.AddComponent<Player>();
            if (gunHolder != null) SetField(player, "gunView", gunHolder);
            var tuning = ScriptableObject.CreateInstance<PlayerTuning>();
            tuning.mouseSensitivity = 0.3f;   // 검사는 게임의 기본값과 상관없이 이 값을 기준으로 한다
            SetField(player, "tuning", tuning);
            SetField(player, "weaponTuning", ScriptableObject.CreateInstance<WeaponTuning>());
            SetField(player, "cameraPivot", pivot.transform);
            SetField(player, "feel", ScriptableObject.CreateInstance<FeelTuning>());
            SetField(player, "sensitivityKey", sensitivityKey);
            body.SetActive(true);
            return player;
        }

        // 가로세로 size 미터의 바닥을 만들고 그 위에 길 찾기 지도를 굽는다.
        public static GameObject MakeNavFloor(Transform parent, float size)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(parent);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(size, 1f, size);
            Physics.SyncTransforms();
            var surface = floor.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            return floor;
        }

        // 검사용 구역 하나(꺼 둔 견본). 남쪽 입구(z 0, 열린 채 시작)와 북쪽 출구(z 24, 닫힌 채 시작),
        // 출구 뒤 6m 통로 끝이 출구 기준점(z 30), 입구 안쪽 3~5m가 시작 감지 상자, 플레이어 시작 자리 z 1.5,
        // 출현 지점 (±8, 0, 20). 길 찾기 지도는 문이 닫힌 모양으로 굽는다. RunDirector가 복제해 켠다.
        public static ZoneLayout MakeZone(Transform parent)
        {
            var root = new GameObject("Test Zone");
            root.transform.SetParent(parent);
            root.transform.position = new Vector3(500f, 0f, 500f);   // 견본은 멀리 두었다가 꺼 둔다
            Transform Child(string name, Vector3 local)
            {
                var t = new GameObject(name).transform;
                t.SetParent(root.transform, false);
                t.localPosition = local;
                return t;
            }
            GameObject Cube(string name, Vector3 local, Vector3 size)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c.name = name;
                c.transform.SetParent(root.transform, false);
                c.transform.localPosition = local;
                c.transform.localScale = size;
                return c;
            }
            Cube("Floor", new Vector3(0f, -0.5f, 12f), new Vector3(20f, 1f, 24f));
            Cube("Corridor Floor", new Vector3(0f, -0.5f, 27f), new Vector3(4f, 1f, 6f));
            var entryPanel = Cube("Entry Panel", new Vector3(0f, 2f, 0f), new Vector3(4f, 4f, 0.3f));
            var exitPanel = Cube("Exit Panel", new Vector3(0f, 2f, 24f), new Vector3(4f, 4f, 0.3f));
            var cap = Cube("Corridor Cap", new Vector3(0f, 2f, 30f), new Vector3(4f, 4f, 0.3f));

            Physics.SyncTransforms();
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            root.SetActive(false);   // 문·감지 부품은 수치를 넣은 뒤에 Awake가 돌아야 한다

            var trigger = Child("Start Trigger", new Vector3(0f, 2f, 4f));
            trigger.gameObject.AddComponent<BoxCollider>().size = new Vector3(20f, 4f, 2f);
            var startTrigger = trigger.gameObject.AddComponent<ZoneTrigger>();
            var entryDoor = Child("Entry Door", Vector3.zero).gameObject.AddComponent<Door>();
            entryPanel.transform.SetParent(entryDoor.transform, true);
            SetField(entryDoor, "panel", entryPanel.transform);
            SetField(entryDoor, "startOpen", true);
            var exitDoor = Child("Exit Door", new Vector3(0f, 0f, 24f)).gameObject.AddComponent<Door>();
            exitPanel.transform.SetParent(exitDoor.transform, true);
            SetField(exitDoor, "panel", exitPanel.transform);
            var encounter = root.AddComponent<ZoneEncounter>();

            var layout = root.AddComponent<ZoneLayout>();
            SetField(layout, "entry", Child("Entry", Vector3.zero));
            SetField(layout, "exit", Child("Exit", new Vector3(0f, 0f, 30f)));
            SetField(layout, "entryDoor", entryDoor);
            SetField(layout, "exitDoor", exitDoor);
            SetField(layout, "startTrigger", startTrigger);
            SetField(layout, "spawnPoints", new[] { Child("Spawn W", new Vector3(-8f, 0f, 20f)), Child("Spawn E", new Vector3(8f, 0f, 20f)) });
            SetField(layout, "weaponSpots", new[] { Child("Weapon W", new Vector3(-6f, 0f, 12f)), Child("Weapon E", new Vector3(6f, 0f, 12f)) });
            SetField(layout, "playerStart", Child("Player Start", new Vector3(0f, 0.1f, 1.5f)));
            SetField(layout, "encounter", encounter);
            SetField(layout, "corridorCap", cap);
            root.AddComponent<ZoneDressing>();   // 겉모습 손잡이(비어 있음): 판 진행이 분위기를 적용한다
            return layout;
        }

        public static object GetField(object target, string name)
        {
            return target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        }

        public static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
