using System.Reflection;
using Unity.AI.Navigation;
using UnityEngine;

namespace Colony.Game.Tests
{
    // 검사에서 플레이어와 길 찾기 바닥을 코드로 만드는 도구.
    public static class TestRig
    {
        public static Player MakePlayer(Transform parent, Vector3 position, string sensitivityKey = "")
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

            var player = body.AddComponent<Player>();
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

        public static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
