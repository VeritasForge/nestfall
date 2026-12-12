using Colony.Game;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TextCore.LowLevel;

// 장면을 코드로 만드는 도구. Assets 밖에 두어 게임에 포함되지 않는다.
// 실행: unity command script run --file AgentScripts/ArenaBuilder.cs --entry ArenaBuilder.<이름>
// 각 메서드는 여러 번 실행해도 같은 결과가 나오게, 자기가 만든 것을 지우고 다시 만든다.
public static class ArenaBuilder
{
    const string ScenePath = "Assets/Game/Scenes/Arena.unity";
    const string PlayerTuningPath = "Assets/Game/Tuning/Player.asset";
    const string PlayerPrefabPath = "Assets/Game/Prefabs/Player.prefab";
    const string RifleTuningPath = "Assets/Game/Tuning/Rifle.asset";
    const string ChargerTuningPath = "Assets/Game/Tuning/Charger.asset";
    const string ChargerPrefabPath = "Assets/Game/Prefabs/Charger.prefab";
    const string ChargerMaterialPath = "Assets/Game/Materials/Charger.mat";
    const string NavMeshPath = "Assets/Game/Scenes/Arena-NavMesh.asset";
    const string WaveTuningPath = "Assets/Game/Tuning/Waves.asset";
    const string AmmoPickupPrefabPath = "Assets/Game/Prefabs/AmmoPickup.prefab";
    const string AmmoPickupMaterialPath = "Assets/Game/Materials/AmmoPickup.mat";
    const string HudFontSourcePath = "Assets/Game/Fonts/NotoSansKR-Bold.otf";
    const string HudFontAssetPath = "Assets/Game/Fonts/NotoSansKR-Bold SDF.asset";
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

    // 적이 다닐 수 있는 영역(길 찾기 지도)을 방의 충돌체로부터 구워 자산으로 저장한다.
    // 방 모양을 바꾸면 다시 실행해야 한다.
    public static string BakeNavMesh()
    {
        var room = GameObject.Find("Room");
        var surface = room.GetComponent<NavMeshSurface>();
        if (surface == null) surface = room.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();

        AssetDatabase.DeleteAsset(NavMeshPath);
        AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
        EditorUtility.SetDirty(surface);
        int vertices = NavMesh.CalculateTriangulation().vertices.Length;
        return Save("NavMesh vertices: " + vertices);
    }

    // 달려드는 적의 프리팹: 높이 1m의 붉은 캡슐.
    public static string BuildChargerPrefab()
    {
        LoadOrCreate<EnemyTuning>(ChargerTuningPath);
        int enemyLayer = EnsureLayer(EnemyLayer);

        var material = ColoredMaterial(ChargerMaterialPath, new Color(0.85f, 0.2f, 0.15f));

        var root = new GameObject("Charger") { layer = enemyLayer };
        var collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 0.5f, 0f);
        collider.height = 1f;
        collider.radius = 0.4f;
        var body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f;
        agent.height = 1f;
        root.AddComponent<Damageable>();
        root.AddComponent<EnemyCharger>();

        var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "Body";
        visual.layer = enemyLayer;
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        visual.transform.localScale = new Vector3(0.8f, 0.5f, 0.8f);
        visual.GetComponent<Renderer>().sharedMaterial = material;

        EnsureFolder("Assets/Game/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(root, ChargerPrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return "Charger prefab: " + ChargerPrefabPath;
    }

    // 바닥에 떨어지는 탄약의 프리팹: 작은 노란 상자.
    public static string BuildAmmoPickupPrefab()
    {
        var material = ColoredMaterial(AmmoPickupMaterialPath, new Color(0.95f, 0.8f, 0.15f));
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "AmmoPickup";
        box.transform.localScale = Vector3.one * 0.4f;
        box.GetComponent<Collider>().isTrigger = true;
        box.GetComponent<Renderer>().sharedMaterial = material;
        box.AddComponent<Rigidbody>().isKinematic = true;   // 플레이어가 닿았을 때 트리거 알림이 오게 한다
        box.AddComponent<AmmoPickup>();
        EnsureFolder("Assets/Game/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(box, AmmoPickupPrefabPath);
        Object.DestroyImmediate(box);
        AssetDatabase.SaveAssets();
        return "AmmoPickup prefab: " + AmmoPickupPrefabPath;
    }

    // 한 판의 흐름을 맡는 오브젝트와 웨이브. 출현 지점은 방의 네 구석이다.
    public static string BuildGame()
    {
        foreach (var name in new[] { "Game", "Waves", "Spawn Points" })
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }

        var pointsRoot = new GameObject("Spawn Points");
        var corners = new[]
        {
            new Vector3(13f, 0f, 8.5f), new Vector3(-13f, 0f, 8.5f),
            new Vector3(13f, 0f, -8.5f), new Vector3(-13f, 0f, -8.5f),
        };
        var points = new Transform[corners.Length];
        for (int i = 0; i < corners.Length; i++)
        {
            var point = new GameObject("Spawn " + (i + 1)).transform;
            point.SetParent(pointsRoot.transform, false);
            point.position = corners[i];
            points[i] = point;
        }

        var spawner = new GameObject("Waves").AddComponent<WaveSpawner>();
        spawner.Configure(
            LoadOrCreate<WaveTuning>(WaveTuningPath),
            LoadOrCreate<EnemyTuning>(ChargerTuningPath),
            AssetDatabase.LoadAssetAtPath<GameObject>(ChargerPrefabPath).GetComponent<EnemyCharger>(),
            AssetDatabase.LoadAssetAtPath<GameObject>(AmmoPickupPrefabPath).GetComponent<AmmoPickup>(),
            points);
        EditorUtility.SetDirty(spawner);

        var loop = new GameObject("Game").AddComponent<GameLoop>();
        var so = new SerializedObject(loop);
        so.FindProperty("player").objectReferenceValue = Object.FindAnyObjectByType<Player>();
        so.FindProperty("waves").objectReferenceValue = spawner;
        so.ApplyModifiedPropertiesWithoutUndo();
        return Save("Game, Waves, " + points.Length + " spawn points ready");
    }

    // 한글 글꼴로 TextMesh Pro 글꼴 자산을 만든다. 쓰이는 글자가 생길 때마다 글자 그림을 스스로 추가하는 방식이다.
    public static string BuildHudFont()
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudFontAssetPath);
        if (existing != null) return "Font asset exists: " + HudFontAssetPath;
        var source = AssetDatabase.LoadAssetAtPath<Font>(HudFontSourcePath);
        if (source == null) throw new System.InvalidOperationException("글꼴 파일이 없다: " + HudFontSourcePath);

        var fontAsset = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, true);
        if (fontAsset == null) throw new System.InvalidOperationException("글꼴 자산을 만들지 못했다");
        AssetDatabase.CreateAsset(fontAsset, HudFontAssetPath);
        fontAsset.atlasTextures[0].name = "NotoSansKR-Bold Atlas";
        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
        fontAsset.material.name = "NotoSansKR-Bold Material";
        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        AssetDatabase.SaveAssets();
        return "Font asset: " + HudFontAssetPath;
    }

    // 전투 중 화면 표시. 게임 흐름이 시작될 때 플레이어와 웨이브에 연결된다.
    public static string BuildHud()
    {
        var old = GameObject.Find("Hud");
        if (old != null) Object.DestroyImmediate(old);
        var hud = new GameObject("Hud").AddComponent<Hud>();
        var hudSo = new SerializedObject(hud);
        hudSo.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudFontAssetPath);
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        var loop = Object.FindAnyObjectByType<GameLoop>();
        var loopSo = new SerializedObject(loop);
        loopSo.FindProperty("hud").objectReferenceValue = hud;
        loopSo.ApplyModifiedPropertiesWithoutUndo();
        return Save("Hud ready");
    }

    static Material ColoredMaterial(string path, Color color)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new System.InvalidOperationException("URP Lit 셰이더를 찾지 못했다");
        EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
        material = new Material(shader) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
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
