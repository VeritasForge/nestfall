using Colony.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 장면을 코드로 만드는 도구. Assets 밖에 두어 게임에 포함되지 않는다.
// 실행: unity command script run --file AgentScripts/ArenaBuilder.cs --entry ArenaBuilder.<이름>
// 각 메서드는 여러 번 실행해도 같은 결과가 나오게, 자기가 만든 것을 지우고 다시 만든다.
public static class ArenaBuilder
{
    const string ScenePath = "Assets/Game/Scenes/Arena.unity";
    const string PlayerTuningPath = "Assets/Game/Tuning/Player.asset";
    const string PlayerPrefabPath = "Assets/Game/Prefabs/Player.prefab";
    const string RifleTuningPath = "Assets/Game/Tuning/Rifle.asset";
    const string PlayerLayer = "Player";
    const string EnemyLayer = "Enemy";

    public static string CreateScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        return scene.path;
    }

    // 회색 상자 방: 바닥 30m × 20m, 벽 높이 4m, 기둥 4개와 낮은 상자 2개.
    public static string BuildRoom()
    {
        var old = GameObject.Find("Room");
        if (old != null) Object.DestroyImmediate(old);
        var room = new GameObject("Room");

        Box(room, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(30f, 1f, 20f));
        Box(room, "Wall North", new Vector3(0f, 2f, 10.5f), new Vector3(32f, 4f, 1f));
        Box(room, "Wall South", new Vector3(0f, 2f, -10.5f), new Vector3(32f, 4f, 1f));
        Box(room, "Wall East", new Vector3(15.5f, 2f, 0f), new Vector3(1f, 4f, 20f));
        Box(room, "Wall West", new Vector3(-15.5f, 2f, 0f), new Vector3(1f, 4f, 20f));

        Box(room, "Pillar NE", new Vector3(7f, 2f, 4f), new Vector3(1.5f, 4f, 1.5f));
        Box(room, "Pillar NW", new Vector3(-7f, 2f, 4f), new Vector3(1.5f, 4f, 1.5f));
        Box(room, "Pillar SE", new Vector3(7f, 2f, -4f), new Vector3(1.5f, 4f, 1.5f));
        Box(room, "Pillar SW", new Vector3(-7f, 2f, -4f), new Vector3(1.5f, 4f, 1.5f));
        Box(room, "Crate North", new Vector3(0f, 0.5f, 4f), new Vector3(2f, 1f, 2f));
        Box(room, "Crate Center", new Vector3(0f, 0.5f, -1f), new Vector3(2f, 1f, 2f));

        return Save("Room: " + room.transform.childCount + " boxes");
    }

    // 플레이어: 몸통(충돌체 + 이동 + 시점) 아래에 눈높이 1.6m의 카메라.
    public static string BuildPlayer()
    {
        var tuning = LoadOrCreate<PlayerTuning>(PlayerTuningPath);
        var rifle = LoadOrCreate<WeaponTuning>(RifleTuningPath);
        int playerLayer = EnsureLayer(PlayerLayer);
        EnsureLayer(EnemyLayer);

        var old = GameObject.Find("Player");
        if (old != null) Object.DestroyImmediate(old);
        var sceneCamera = GameObject.Find("Main Camera");
        if (sceneCamera != null) Object.DestroyImmediate(sceneCamera);

        var body = new GameObject("Player");
        var controller = body.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.4f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        body.AddComponent<PlayerMotor>();
        body.AddComponent<PlayerLook>();
        var weapon = body.AddComponent<PlayerWeapon>();
        var player = body.AddComponent<Player>();
        body.layer = playerLayer;

        var pivot = new GameObject("CameraPivot");
        pivot.transform.SetParent(body.transform, false);
        pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        pivot.tag = "MainCamera";
        var camera = pivot.AddComponent<Camera>();
        camera.nearClipPlane = 0.05f;
        camera.fieldOfView = 80f;
        pivot.AddComponent<AudioListener>();

        var so = new SerializedObject(player);
        so.FindProperty("tuning").objectReferenceValue = tuning;
        so.FindProperty("weaponTuning").objectReferenceValue = rifle;
        so.FindProperty("cameraPivot").objectReferenceValue = pivot.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 자기 몸은 총에 맞지 않게 한다.
        var weaponSo = new SerializedObject(weapon);
        weaponSo.FindProperty("hitMask").intValue = ~(1 << playerLayer);
        weaponSo.ApplyModifiedPropertiesWithoutUndo();

        EnsureFolder("Assets/Game/Prefabs");
        PrefabUtility.SaveAsPrefabAssetAndConnect(body, PlayerPrefabPath, InteractionMode.AutomatedAction);
        body.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -8f), Quaternion.identity);

        return Save("Player prefab: " + PlayerPrefabPath);
    }

    // 사격 연습용 표적 3개. 체력 100, 체력이 0이 되면 사라진다.
    public static string BuildTargets()
    {
        var old = GameObject.Find("Targets");
        if (old != null) Object.DestroyImmediate(old);
        var targets = new GameObject("Targets");
        Target(targets, "Target Left", new Vector3(-3f, 1f, -3f));
        Target(targets, "Target Right", new Vector3(3f, 1f, -3f));
        Target(targets, "Target Crate", new Vector3(0f, 1.5f, -1f));
        return Save("Targets: " + targets.transform.childCount);
    }

    public static string RemoveTargets()
    {
        var old = GameObject.Find("Targets");
        if (old != null) Object.DestroyImmediate(old);
        return Save("Targets removed");
    }

    static void Target(GameObject parent, string name, Vector3 position)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent.transform, false);
        box.transform.localPosition = position;
        var damageable = box.AddComponent<Damageable>();
        var so = new SerializedObject(damageable);
        so.FindProperty("startingHealth").intValue = 100;
        so.FindProperty("destroyOnDeath").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    // 이름의 레이어가 없으면 비어 있는 사용자 레이어 칸(8번부터)에 만든다.
    static int EnsureLayer(string name)
    {
        int existing = LayerMask.NameToLayer(name);
        if (existing >= 0) return existing;
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            var slot = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(slot.stringValue)) continue;
            slot.stringValue = name;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            return i;
        }
        throw new System.InvalidOperationException("빈 레이어 칸이 없다: " + name);
    }

    static void Box(GameObject parent, string name, Vector3 position, Vector3 scale)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent.transform, false);
        box.transform.localPosition = position;
        box.transform.localScale = scale;
        box.isStatic = true;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }

    static string Save(string message)
    {
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return message + " (saved " + scene.path + ")";
    }
}
