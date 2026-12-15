// 수송선 장면(Ship.unity)을 조립한다: 12×12m 방(천장 4m), 단말기 셋(서쪽 기록, 동쪽 장비, 북쪽 강하정), 플레이어,
// 수송선 흐름(ShipDirector)과 화면(ShipHud, MessageScreen, ArmoryScreen, RecordsScreen, 시작 화면, 설정, 멈춤 메뉴).
// 빌드 장면 목록을 [Ship, Run]으로 정한다(게임이 수송선으로 켜진다).
// 실행: unity command script run --file AgentScripts/ShipBuilder.cs --entry ShipBuilder.BuildShipScene --project-path <프로젝트>
// 먼저 ArenaBuilder.BuildPlayer와 RunBuilder.BuildRunScene을 실행해 두어야 한다. 만든 뒤 이 장면이 에디터에 열려 있다.
// 메뉴만 다시 놓기: --entry ShipBuilder.AddMenus (장면의 나머지는 그대로 둔다).
using Colony.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ShipBuilder
{
    const string ScenePath = "Assets/Game/Scenes/Ship.unity";
    const string RunScenePath = "Assets/Game/Scenes/Run.unity";
    const string PlayerPrefabPath = "Assets/Game/Prefabs/Player.prefab";
    const string MaterialsFolder = "Assets/Game/Materials";
    const float Size = 12f;
    const float Height = 4f;
    const float Wall = 0.5f;

    public static string BuildShipScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sceneCamera = GameObject.Find("Main Camera");
        if (sceneCamera != null) Object.DestroyImmediate(sceneCamera);   // 플레이어의 눈이 카메라다

        var hull = Lit("ShipHull.mat", new Color(0.34f, 0.36f, 0.38f));
        var deck = Lit("ShipDeck.mat", new Color(0.2f, 0.21f, 0.22f));
        var room = new GameObject("Ship Room").transform;
        float outer = Size + Wall * 2f;
        Box(room, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(outer, 1f, outer), deck);
        Box(room, "Ceiling", new Vector3(0f, Height + 0.25f, 0f), new Vector3(outer, 0.5f, outer), hull);
        Box(room, "Wall North", new Vector3(0f, Height * 0.5f, (Size + Wall) * 0.5f), new Vector3(outer, Height, Wall), hull);
        Box(room, "Wall South", new Vector3(0f, Height * 0.5f, -(Size + Wall) * 0.5f), new Vector3(outer, Height, Wall), hull);
        Box(room, "Wall East", new Vector3((Size + Wall) * 0.5f, Height * 0.5f, 0f), new Vector3(Wall, Height, Size), hull);
        Box(room, "Wall West", new Vector3(-(Size + Wall) * 0.5f, Height * 0.5f, 0f), new Vector3(Wall, Height, Size), hull);

        var records = Console(room, "Records Terminal", new Vector3(-Size * 0.5f + 0.6f, 0f, 0f), 90f, "기록 읽기",
            Unlit("ShipRecordsScreen.mat", new Color(0.35f, 0.8f, 1f)));
        var armory = Console(room, "Armory Terminal", new Vector3(Size * 0.5f - 0.6f, 0f, 0f), -90f, "장비 해금",
            Unlit("ShipArmoryScreen.mat", new Color(1f, 0.66f, 0.25f)));
        var pod = Pod(room, new Vector3(0f, 0f, Size * 0.5f - 1f), hull);

        var light = new GameObject("Cabin Light").AddComponent<Light>();
        light.type = LightType.Point;
        light.transform.position = new Vector3(0f, Height - 0.5f, 0f);
        light.range = 16f;
        light.intensity = 2.5f;
        light.color = new Color(1f, 0.93f, 0.85f);

        var player = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath)))
            .GetComponent<Player>();
        player.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -Size * 0.5f + 1.5f), Quaternion.identity);
        var interactor = player.gameObject.AddComponent<Interactor>();

        var hud = new GameObject("ShipHud").AddComponent<ShipHud>();
        var message = new GameObject("Message").AddComponent<MessageScreen>();
        var armoryScreen = new GameObject("Armory").AddComponent<ArmoryScreen>();
        var recordsScreen = new GameObject("Records").AddComponent<RecordsScreen>();
        var director = new GameObject("Ship").AddComponent<ShipDirector>();
        var so = new SerializedObject(director);
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("interactor").objectReferenceValue = interactor;
        so.FindProperty("recordsTerminal").objectReferenceValue = records;
        so.FindProperty("armoryTerminal").objectReferenceValue = armory;
        so.FindProperty("podTerminal").objectReferenceValue = pod;
        so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("message").objectReferenceValue = message;
        so.FindProperty("armory").objectReferenceValue = armoryScreen;
        so.FindProperty("records").objectReferenceValue = recordsScreen;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 효과음을 내는 곳(단말기, 발소리). 소리 설정은 AudioBuilder가 채운 Audio/SoundBank.asset.
        var bank = AssetDatabase.LoadAssetAtPath<SoundBank>("Assets/Game/Audio/SoundBank.asset");
        if (bank == null) throw new System.InvalidOperationException("소리 설정이 없다: AudioBuilder.BuildBank를 먼저 돌린다");
        var sound = new SerializedObject(new GameObject("Sound").AddComponent<SoundBoard>());
        sound.FindProperty("bank").objectReferenceValue = bank;
        sound.ApplyModifiedPropertiesWithoutUndo();
        var music = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Audio/Music.prefab");
        if (music == null) throw new System.InvalidOperationException("음악 프리팹이 없다: AudioBuilder.BuildMusic을 먼저 돌린다");
        PrefabUtility.InstantiatePrefab(music);   // 배경 음악(판에서 돌아오면 그 곡이 이어서 넘어간다)

        PlaceMenus();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene(RunScenePath, true),
        };
        AssetDatabase.SaveAssets();
        return "Ship scene: " + ScenePath + " (빌드 장면 Ship, Run)";
    }

    // 이미 있는 수송선 장면에 시작 화면·설정·멈춤 메뉴를 (다시) 놓는다.
    public static string AddMenus()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        PlaceMenus();
        EditorSceneManager.SaveScene(scene);
        return "Ship menus: Title, Settings, Pause";
    }

    // 시작 화면(TitleScreen)·설정(SettingsScreen)·멈춤 메뉴(PauseMenu)를 열린 수송선 장면에 놓고 수송선 흐름에 잇는다.
    // 멈춤 메뉴의 조작법은 수송선의 안내 글 화면(Message)에 띄운다. 이미 있으면 지우고 새로 놓는다.
    static void PlaceMenus()
    {
        foreach (var name in new[] { "Title", "Settings", "Pause" })
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }
        var director = Object.FindAnyObjectByType<ShipDirector>();
        var player = Object.FindAnyObjectByType<Player>();
        var message = Object.FindAnyObjectByType<MessageScreen>();
        var title = new GameObject("Title").AddComponent<TitleScreen>();
        var settings = new GameObject("Settings").AddComponent<SettingsScreen>();
        var pause = new GameObject("Pause").AddComponent<PauseMenu>();
        var so = new SerializedObject(director);
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("settings").objectReferenceValue = settings;
        so.ApplyModifiedPropertiesWithoutUndo();
        var pauseSo = new SerializedObject(pause);
        pauseSo.FindProperty("player").objectReferenceValue = player;
        pauseSo.FindProperty("settings").objectReferenceValue = settings;
        pauseSo.FindProperty("controls").objectReferenceValue = message;
        pauseSo.FindProperty("ship").objectReferenceValue = director;
        pauseSo.ApplyModifiedPropertiesWithoutUndo();
    }

    // 벽에 붙은 단말기: 허리 높이의 몸통과 그 위에 선 색 화면. 바라보기 쉽게 눈높이까지 닿는 감지 상자를 둔다(몸은 막지 않음).
    // 단말기: 소품 키트의 컴퓨터(1.25배). 화면 색으로 단말기를 구별한다(기록 하늘색, 장비 주황).
    static Terminal Console(Transform parent, string name, Vector3 position, float yaw, string prompt, Material screen)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        var computer = Model(root.transform, "Prop_Computer", Vector3.zero, 0f, 1.25f);
        foreach (var renderer in computer.GetComponentsInChildren<Renderer>())
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
                if (materials[i] != null && materials[i].name == "Screen") materials[i] = screen;
            renderer.sharedMaterials = materials;
        }
        return AddTerminal(root, prompt, new Vector3(0f, 1.1f, 0.2f), new Vector3(1.6f, 2.2f, 1.2f));
    }

    // 북쪽 벽의 강하정: 어두운 껍데기와 방 쪽(남쪽)의 출입구(소품 키트 문), 위의 붉은 경고등.
    static Terminal Pod(Transform parent, Vector3 position, Material body)
    {
        var root = new GameObject("Drop Pod");
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        Box(root.transform, "Shell", new Vector3(0f, 1.5f, 0.2f), new Vector3(2.2f, 3f, 1.4f), body, local: true);
        Model(root.transform, "Door_DarkMetal", new Vector3(-0.58f, 0.14f, -0.52f), 0f, 0.55f);   // 출입구(1.16×2.2m)
        // 붉은 경고등: 천장용 등이라 받침(+Y)이 껍데기 쪽(+Z)을 보게 붙여 빛나는 관이 방 쪽에 오게 한다.
        var lamp = Model(root.transform, "Prop_Light_Small", new Vector3(0f, 2.65f, -0.52f), 0f, 0.6f);
        lamp.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.right, Vector3.forward), Vector3.forward);
        return AddTerminal(root, "강하", new Vector3(0f, 1.2f, -0.8f), new Vector3(2.2f, 2.4f, 0.6f));
    }

    static Terminal AddTerminal(GameObject root, string prompt, Vector3 center, Vector3 size)
    {
        var trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = center;
        trigger.size = size;
        var terminal = root.AddComponent<Terminal>();
        var so = new SerializedObject(terminal);
        so.FindProperty("prompt").stringValue = prompt;
        so.ApplyModifiedPropertiesWithoutUndo();
        return terminal;
    }

    static void Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool local = false)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        if (local) box.transform.localPosition = position;
        else box.transform.position = position;
        box.transform.localScale = scale;
        box.GetComponent<Renderer>().sharedMaterial = material;
        box.isStatic = true;
    }

    static Material Lit(string file, Color color) => MaterialAt(file, "Universal Render Pipeline/Lit", color);
    static Material Unlit(string file, Color color) => MaterialAt(file, "Universal Render Pipeline/Unlit", color);

    static Material MaterialAt(string file, string shaderName, Color color)
    {
        string path = MaterialsFolder + "/" + file;
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var shader = Shader.Find(shaderName);
        if (shader == null) throw new System.InvalidOperationException(shaderName + " 셰이더를 찾지 못했다");
        material = new Material(shader) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static GameObject Model(Transform parent, string name, Vector3 position, float yaw, float scale)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Art/Models/MegaKit/{name}.fbx");
        if (asset == null) throw new System.InvalidOperationException("모델이 없다: " + name);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        model.transform.localPosition = position;
        model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        model.transform.localScale = Vector3.one * scale;
        return model;
    }
}
