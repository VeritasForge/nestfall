// 구역 모양 프리팹을 만든다. 구역마다 길 찾기 지도를 문이 닫힌 모양으로 구워 함께 저장한다.
// 실행: unity command script run --file AgentScripts/ZoneBuilder.cs --entry ZoneBuilder.BuildAllZones --project-path <프로젝트>
//
// 모든 구역의 공통 틀 (가로 W, 세로 D, 단위 m):
//   남쪽 벽 가운데 4m 입구 문(z -0.5, 처음엔 열림) / 북쪽 벽 가운데 4m 출구 문(z D+0.5, 처음엔 닫힘)
//   출구 뒤 폭 4m·길이 6m 통로, 통로 끝(z D+7)이 출구 기준점. 다음 구역이 붙기 전까지 통로 끝은 막혀 있다.
//   입구 기준점은 남쪽 벽 바깥 면(z -1). 다음 구역의 입구 기준점을 앞 구역의 출구 기준점에 맞춰 잇는다.
//   입구 안쪽 3~5m가 시작 감지 상자, 플레이어 시작 자리는 입구 안 1.5m.
using System;
using Colony.Game;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class ZoneBuilder
{
    const string ZonesFolder = "Assets/Game/Zones";
    const float WallHeight = 4f;
    const float DoorWidth = 4f;
    const float CorridorLength = 6f;
    const int IgnoreRaycastLayer = 2;

    // 01 격납고: 1단계의 방(30×20, 기둥 4, 상자 2).
    public static string BuildZone01()
    {
        return BuildZone("Zone01", "격납고", 30f, 20f, room =>
        {
            Box(room, "Pillar NE", new Vector3(7f, 2f, 14f), new Vector3(1.5f, 4f, 1.5f));
            Box(room, "Pillar NW", new Vector3(-7f, 2f, 14f), new Vector3(1.5f, 4f, 1.5f));
            Box(room, "Pillar SE", new Vector3(7f, 2f, 6f), new Vector3(1.5f, 4f, 1.5f));
            Box(room, "Pillar SW", new Vector3(-7f, 2f, 6f), new Vector3(1.5f, 4f, 1.5f));
            Box(room, "Crate North", new Vector3(0f, 0.5f, 14f), new Vector3(2f, 1f, 2f));
            Box(room, "Crate Center", new Vector3(0f, 0.5f, 9f), new Vector3(2f, 1f, 2f));
        },
        spawns: new[]
        {
            new Vector3(-13f, 0f, 18f), new Vector3(13f, 0f, 18f), new Vector3(-13f, 0f, 10f),
            new Vector3(13f, 0f, 10f), new Vector3(-6f, 0f, 18.5f), new Vector3(6f, 0f, 18.5f),
        },
        weaponSpots: new[] { new Vector3(-10f, 0f, 16f), new Vector3(10f, 0f, 16f) });
    }

    // 03 기둥 숲: 28×28, 기둥 12개가 4×3 격자로 서 있어 시야가 자주 끊긴다.
    public static string BuildZone03()
    {
        return BuildZone("Zone03", "기둥 숲", 28f, 28f, room =>
        {
            float[] xs = { -9f, -3f, 3f, 9f };
            float[] zs = { 8f, 14f, 20f };
            foreach (float z in zs)
                foreach (float x in xs)
                    Box(room, $"Pillar {x:0} {z:0}", new Vector3(x, 2f, z), new Vector3(1.5f, 4f, 1.5f));
        },
        spawns: new[]
        {
            new Vector3(-12f, 0f, 26f), new Vector3(12f, 0f, 26f), new Vector3(-6f, 0f, 26f), new Vector3(6f, 0f, 26f),
            new Vector3(0f, 0f, 26f), new Vector3(-12f, 0f, 14f), new Vector3(12f, 0f, 14f),
        },
        weaponSpots: new[] { new Vector3(-12f, 0f, 20f), new Vector3(12f, 0f, 20f) });
    }

    // 10 넓은 광장: 36×30, 허리 높이(1.2m)의 낮은 엄폐물만 있어 멀리서 오는 적이 잘 보인다.
    public static string BuildZone10()
    {
        return BuildZone("Zone10", "넓은 광장", 36f, 30f, room =>
        {
            Box(room, "Cover W", new Vector3(-10f, 0.6f, 9f), new Vector3(4f, 1.2f, 1f));
            Box(room, "Cover E", new Vector3(10f, 0.6f, 9f), new Vector3(4f, 1.2f, 1f));
            Box(room, "Cover Center", new Vector3(0f, 0.6f, 15f), new Vector3(6f, 1.2f, 1f));
            Box(room, "Cover NW", new Vector3(-12f, 0.6f, 21f), new Vector3(1f, 1.2f, 4f));
            Box(room, "Cover NE", new Vector3(12f, 0.6f, 21f), new Vector3(1f, 1.2f, 4f));
            Box(room, "Crate North", new Vector3(0f, 0.6f, 23f), new Vector3(2f, 1.2f, 2f));
        },
        spawns: new[]
        {
            new Vector3(-16f, 0f, 28f), new Vector3(16f, 0f, 28f), new Vector3(-8f, 0f, 28.5f), new Vector3(8f, 0f, 28.5f),
            new Vector3(0f, 0f, 28.5f), new Vector3(-16f, 0f, 17f), new Vector3(16f, 0f, 17f),
        },
        weaponSpots: new[] { new Vector3(-15f, 0f, 10f), new Vector3(15f, 0f, 10f) });
    }

    // 지금 있는 구역 모양을 모두 만든다.
    public static string BuildAllZones()
    {
        return string.Join("\n", BuildZone01(), BuildZone03(), BuildZone10());
    }

    // 공통 틀을 만들고, interior로 안쪽 모양을 더한 뒤, 지도를 굽고 프리팹으로 저장한다.
    static string BuildZone(string file, string title, float width, float depth, Action<Transform> interior,
        Vector3[] spawns, Vector3[] weaponSpots)
    {
        var root = new GameObject(file + " " + title);
        var shape = new GameObject("Shape").transform;
        shape.SetParent(root.transform, false);
        float half = width * 0.5f;

        // 바닥(문 아래까지), 둘레 벽(남·북은 가운데 문 자리를 비움)
        Box(shape, "Floor", new Vector3(0f, -0.5f, depth * 0.5f), new Vector3(width + 2f, 1f, depth + 2f));
        WallWithDoorGap(shape, "Wall South", -0.5f, half);
        WallWithDoorGap(shape, "Wall North", depth + 0.5f, half);
        Box(shape, "Wall East", new Vector3(half + 0.5f, WallHeight * 0.5f, depth * 0.5f), new Vector3(1f, WallHeight, depth + 2f));
        Box(shape, "Wall West", new Vector3(-half - 0.5f, WallHeight * 0.5f, depth * 0.5f), new Vector3(1f, WallHeight, depth + 2f));

        // 출구 뒤 통로와 그 끝을 막는 판
        float corridorStart = depth + 1f;
        float corridorMid = corridorStart + CorridorLength * 0.5f;
        Box(shape, "Corridor Floor", new Vector3(0f, -0.5f, corridorMid), new Vector3(DoorWidth + 2f, 1f, CorridorLength));
        Box(shape, "Corridor Wall East", new Vector3(DoorWidth * 0.5f + 0.5f, WallHeight * 0.5f, corridorMid), new Vector3(1f, WallHeight, CorridorLength));
        Box(shape, "Corridor Wall West", new Vector3(-DoorWidth * 0.5f - 0.5f, WallHeight * 0.5f, corridorMid), new Vector3(1f, WallHeight, CorridorLength));
        var cap = Box(root.transform, "Corridor Cap", new Vector3(0f, WallHeight * 0.5f, corridorStart + CorridorLength), new Vector3(DoorWidth, WallHeight, 0.3f));
        cap.gameObject.isStatic = false;      // 다음 구역이 붙으면 끈다

        interior(shape);

        var entryDoor = MakeDoor(root.transform, "Entry Door", new Vector3(0f, 0f, -0.5f), startOpen: true);
        var exitDoor = MakeDoor(root.transform, "Exit Door", new Vector3(0f, 0f, depth + 0.5f), startOpen: false);

        var trigger = Point(root.transform, "Start Trigger", new Vector3(0f, 2f, 4f));
        trigger.gameObject.layer = IgnoreRaycastLayer;
        var box = trigger.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(width, 4f, 2f);
        box.isTrigger = true;
        var startTrigger = trigger.gameObject.AddComponent<ZoneTrigger>();

        // 길 찾기 지도: 문이 닫힌 모양 그대로, 감지 상자·플레이어·적은 빼고 굽는다.
        var surface = root.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~((1 << IgnoreRaycastLayer) | Layer("Player") | Layer("Enemy"));
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        EnsureFolder(ZonesFolder);
        string navPath = ZonesFolder + "/" + file + "-NavMesh.asset";
        AssetDatabase.DeleteAsset(navPath);
        AssetDatabase.CreateAsset(surface.navMeshData, navPath);
        int triangles = NavMesh.CalculateTriangulation().indices.Length / 3;

        var encounter = root.AddComponent<ZoneEncounter>();
        var layout = root.AddComponent<ZoneLayout>();
        var so = new SerializedObject(layout);
        so.FindProperty("entry").objectReferenceValue = Point(root.transform, "Entry", new Vector3(0f, 0f, -1f));
        so.FindProperty("exit").objectReferenceValue = Point(root.transform, "Exit", new Vector3(0f, 0f, corridorStart + CorridorLength));
        so.FindProperty("entryDoor").objectReferenceValue = entryDoor;
        so.FindProperty("exitDoor").objectReferenceValue = exitDoor;
        so.FindProperty("startTrigger").objectReferenceValue = startTrigger;
        SetPoints(so.FindProperty("spawnPoints"), root.transform, "Spawn", spawns);
        SetPoints(so.FindProperty("weaponSpots"), root.transform, "Weapon Spot", weaponSpots);
        so.FindProperty("playerStart").objectReferenceValue = Point(root.transform, "Player Start", new Vector3(0f, 0.05f, 1.5f));
        so.FindProperty("encounter").objectReferenceValue = encounter;
        so.FindProperty("corridorCap").objectReferenceValue = cap.gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();

        string prefabPath = ZonesFolder + "/" + file + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        NavMesh.RemoveAllNavMeshData();
        AssetDatabase.SaveAssets();
        return $"{prefabPath} ({title}, {width}×{depth}m, 길 찾기 삼각형 {triangles}, 출현 {spawns.Length}, 무기 자리 {weaponSpots.Length})";
    }

    static void WallWithDoorGap(Transform parent, string name, float z, float half)
    {
        float segment = half - DoorWidth * 0.5f + 1f;   // 벽 끝(모서리 1m 포함)부터 문 가장자리까지
        float center = DoorWidth * 0.5f + segment * 0.5f;
        Box(parent, name + " W", new Vector3(-center, WallHeight * 0.5f, z), new Vector3(segment, WallHeight, 1f));
        Box(parent, name + " E", new Vector3(center, WallHeight * 0.5f, z), new Vector3(segment, WallHeight, 1f));
    }

    static Door MakeDoor(Transform parent, string name, Vector3 position, bool startOpen)
    {
        var frame = new GameObject(name).transform;
        frame.SetParent(parent, false);
        frame.localPosition = position;
        var panel = Box(frame, "Panel", new Vector3(0f, WallHeight * 0.5f, 0f), new Vector3(DoorWidth, WallHeight, 0.3f));
        panel.GetComponent<Renderer>().sharedMaterial = DoorMaterial();
        panel.gameObject.isStatic = false;   // 움직이는 문짝
        var door = frame.gameObject.AddComponent<Door>();
        var so = new SerializedObject(door);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("startOpen").boolValue = startOpen;
        so.ApplyModifiedPropertiesWithoutUndo();
        return door;
    }

    static Material DoorMaterial()
    {
        const string path = "Assets/Game/Materials/Door.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.55f, 0.45f, 0.2f) };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static void SetPoints(SerializedProperty list, Transform parent, string name, Vector3[] positions)
    {
        list.arraySize = positions.Length;
        for (int i = 0; i < positions.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = Point(parent, name + " " + (i + 1), positions[i]);
    }

    static Transform Point(Transform parent, string name, Vector3 position)
    {
        var point = new GameObject(name).transform;
        point.SetParent(parent, false);
        point.localPosition = position;
        return point;
    }

    static Transform Box(Transform parent, string name, Vector3 position, Vector3 scale)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = scale;
        box.isStatic = true;
        return box.transform;
    }

    static int Layer(string name)
    {
        int index = LayerMask.NameToLayer(name);
        return index < 0 ? 0 : 1 << index;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
