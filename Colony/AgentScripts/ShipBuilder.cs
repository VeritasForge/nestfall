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
        PlaceWindows();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene(RunScenePath, true),
        };
        AssetDatabase.SaveAssets();
        return "Ship scene: " + ScenePath + " (빌드 장면 Ship, Run)";
    }

    // 이미 있는 수송선 장면에 창문과 창밖 우주, 계기판 불빛, 엔진 소리를 (다시) 놓는다(6단계).
    // 그 뒤 DressingBuilder.DressShip을 돌려 새 벽 조각에 재질을 입힌다.
    public static string AddWindows()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        PlaceWindows();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return "Ship windows: 창 2, 계기판 불빛 " + Blinkers.Length + ", 엔진 소리";
    }

    const string SpaceFolder = "Assets/Game/Art/Space";
    const float WindowLow = 1.0f, WindowHigh = 2.8f;           // 창의 아래·위 높이
    const float WindowInner = 1.8f, WindowOuter = 5.2f;        // 강하정 옆에서 바깥까지(가운데에서 양쪽으로)
    const float FrameThickness = 0.12f;
    static readonly Vector3 PlanetDirection = new Vector3(0.36f, -0.02f, 1f);   // 처음 선 자리에서 오른쪽 창 쪽
    const float PlanetDistance = 300f, PlanetRadius = 30f, StarDomeRadius = 420f;

    // 계기판 불빛: (자리, 바라보는 쪽, 색). 단말기 옆과 강하정 둘레에 작은 빛나는 판을 둔다.
    static readonly (Vector3 at, Vector3 facing, Color color)[] Blinkers =
    {
        (new Vector3(-Size * 0.5f + 0.01f, 1.9f, -1.0f), Vector3.right, new Color(0.2f, 1f, 0.4f)),
        (new Vector3(-Size * 0.5f + 0.01f, 1.75f, -1.0f), Vector3.right, new Color(1f, 0.7f, 0.15f)),
        (new Vector3(-Size * 0.5f + 0.01f, 2.1f, 1.2f), Vector3.right, new Color(0.3f, 0.6f, 1f)),
        (new Vector3(Size * 0.5f - 0.01f, 1.9f, 1.0f), Vector3.left, new Color(1f, 0.25f, 0.2f)),
        (new Vector3(Size * 0.5f - 0.01f, 1.75f, 1.0f), Vector3.left, new Color(0.2f, 1f, 0.4f)),
        (new Vector3(Size * 0.5f - 0.01f, 2.1f, -1.2f), Vector3.left, new Color(1f, 0.7f, 0.15f)),
        (new Vector3(-1.5f, 3.2f, Size * 0.5f - 0.01f), Vector3.back, new Color(1f, 0.25f, 0.2f)),
        (new Vector3(1.5f, 3.2f, Size * 0.5f - 0.01f), Vector3.back, new Color(0.3f, 0.6f, 1f)),
    };

    // 북쪽 벽을 창 둘이 난 조각들로 바꾸고 창틀·유리, 창밖의 별 돔과 행성, 계기판 불빛, 엔진 소리를 놓는다. 이미 있으면 새로.
    static void PlaceWindows()
    {
        var room = GameObject.Find("Ship Room").transform;
        foreach (string name in new[] { "Wall North", "Windows", "Space", "Blinkers", "Ship Ambience" })
        {
            Transform old;
            while ((old = FindAnywhere(name)) != null) Object.DestroyImmediate(old.gameObject);
        }
        var hull = Lit("ShipHull.mat", new Color(0.34f, 0.36f, 0.38f));
        float z = (Size + Wall) * 0.5f;
        float outer = Size * 0.5f + Wall;
        var windows = new GameObject("Windows").transform;
        windows.SetParent(room, false);
        // 벽 조각: 양 끝, 가운데(강하정 뒤), 창 아래·위. 이름에 "Wall"이 있어 꾸밈이 선체 재질을 입힌다.
        Box(windows, "Wall North Left", new Vector3(-(outer + WindowOuter) * 0.5f, Height * 0.5f, z), new Vector3(outer - WindowOuter, Height, Wall), hull);
        Box(windows, "Wall North Right", new Vector3((outer + WindowOuter) * 0.5f, Height * 0.5f, z), new Vector3(outer - WindowOuter, Height, Wall), hull);
        Box(windows, "Wall North Middle", new Vector3(0f, Height * 0.5f, z), new Vector3(WindowInner * 2f, Height, Wall), hull);
        float width = WindowOuter - WindowInner, middle = (WindowOuter + WindowInner) * 0.5f;
        var frame = Lit("ShipWindowFrame.mat", new Color(0.12f, 0.13f, 0.14f));
        var glass = Glass();
        foreach (float side in new[] { -1f, 1f })
        {
            string label = side < 0f ? "Left" : "Right";
            float x = side * middle;
            Box(windows, $"Wall North Below {label}", new Vector3(x, WindowLow * 0.5f, z), new Vector3(width, WindowLow, Wall), hull);
            Box(windows, $"Wall North Above {label}", new Vector3(x, (WindowHigh + Height) * 0.5f, z), new Vector3(width, Height - WindowHigh, Wall), hull);
            float frameZ = z - Wall * 0.5f;
            Box(windows, $"Window Frame Top {label}", new Vector3(x, WindowHigh, frameZ), new Vector3(width + FrameThickness, FrameThickness, FrameThickness), frame);
            Box(windows, $"Window Frame Bottom {label}", new Vector3(x, WindowLow, frameZ), new Vector3(width + FrameThickness, FrameThickness, FrameThickness), frame);
            Box(windows, $"Window Frame Inner {label}", new Vector3(side * WindowInner, (WindowLow + WindowHigh) * 0.5f, frameZ), new Vector3(FrameThickness, WindowHigh - WindowLow, FrameThickness), frame);
            Box(windows, $"Window Frame Outer {label}", new Vector3(side * WindowOuter, (WindowLow + WindowHigh) * 0.5f, frameZ), new Vector3(FrameThickness, WindowHigh - WindowLow, FrameThickness), frame);
            var pane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pane.name = $"Window Glass {label}";
            Object.DestroyImmediate(pane.GetComponent<Collider>());
            pane.transform.SetParent(windows, false);
            pane.transform.position = new Vector3(x, (WindowLow + WindowHigh) * 0.5f, z);
            pane.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            pane.transform.localScale = new Vector3(width, WindowHigh - WindowLow, 1f);
            pane.GetComponent<Renderer>().sharedMaterial = glass;
            pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // 창밖: 별 돔(안쪽 면)과 행성. 둘 다 장면 조명을 쓰지 않는다.
        var space = new GameObject("Space").transform;
        var eye = new Vector3(0f, 1.6f, -Size * 0.5f + 1.5f);
        var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name = "Star Dome";
        Object.DestroyImmediate(dome.GetComponent<Collider>());
        dome.transform.SetParent(space, false);
        dome.transform.position = eye;
        dome.transform.localScale = Vector3.one * StarDomeRadius * 2f;
        dome.GetComponent<Renderer>().sharedMaterial = StarMaterial();
        dome.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var planet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        planet.name = "Planet";
        Object.DestroyImmediate(planet.GetComponent<Collider>());
        planet.transform.SetParent(space, false);
        planet.transform.position = eye + PlanetDirection.normalized * PlanetDistance;
        planet.transform.rotation = Quaternion.Euler(12f, 40f, 0f);
        planet.transform.localScale = Vector3.one * PlanetRadius * 2f;
        planet.GetComponent<Renderer>().sharedMaterial = PlanetMaterial();
        planet.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        planet.AddComponent<Spin>();

        // 계기판 불빛(조명 없이 빛나는 작은 판, 천천히 맥동).
        var blinkers = new GameObject("Blinkers").transform;
        blinkers.SetParent(room, false);
        for (int i = 0; i < Blinkers.Length; i++)
        {
            var (at, facing, color) = Blinkers[i];
            var light = GameObject.CreatePrimitive(PrimitiveType.Quad);
            light.name = "Blinker " + (i + 1);
            Object.DestroyImmediate(light.GetComponent<Collider>());
            light.transform.SetParent(blinkers, false);
            light.transform.position = at;
            light.transform.rotation = Quaternion.LookRotation(-facing);
            light.transform.localScale = new Vector3(0.14f, 0.07f, 1f);
            light.GetComponent<Renderer>().sharedMaterial = BlinkerMaterial();
            var pulse = new SerializedObject(light.AddComponent<Pulse>());
            pulse.FindProperty("startColor").colorValue = color * 2.5f;
            pulse.FindProperty("speed").floatValue = 1.5f + i * 0.37f;
            pulse.ApplyModifiedPropertiesWithoutUndo();
        }

        // 엔진 소리.
        var ambience = new GameObject("Ship Ambience");
        ambience.AddComponent<AudioSource>();
        var ambienceSo = new SerializedObject(ambience.AddComponent<ShipAmbience>());
        ambienceSo.FindProperty("hum").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Ambience/EngineHum.wav");
        ambienceSo.ApplyModifiedPropertiesWithoutUndo();
    }

    static Transform FindAnywhere(string name)
    {
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name == name) return root.transform;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
        }
        return null;
    }

    static Material StarMaterial()
    {
        string path = SpaceFolder + "/StarDome.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null && material.shader.name != "Colony/Sky")
        {
            AssetDatabase.DeleteAsset(path);                    // 예전(URP Unlit) 재질은 안쪽 면을 그리지 못했다
            material = null;
        }
        if (material == null)
        {
            material = new Material(Shader.Find("Colony/Sky"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SpaceFolder + "/Starfield.png"));
        material.SetColor("_Tint", new Color(0.5f, 0.5f, 0.55f));   // 화면 밝기 보정(+0.8)을 받아도 우주가 어둡게
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material PlanetMaterial()
    {
        string path = SpaceFolder + "/Planet.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Colony/Planet"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SpaceFolder + "/PlanetSurface.png"));
        material.SetTexture("_GlowTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SpaceFolder + "/PlanetGlow.png"));
        material.SetVector("_LightDir", new Vector4(-0.75f, 0.45f, -0.5f, 0f));
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material Glass()
    {
        string path = MaterialsFolder + "/ShipWindowGlass.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(material, path);
        }
        // 옅은 청색 반투명(투명 표면: 뒤를 그대로 보이고 깊이를 쓰지 않는다).
        material.SetColor("_BaseColor", new Color(0.45f, 0.65f, 0.85f, 0.035f));
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        material.SetOverrideTag("RenderType", "Transparent");
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material BlinkerMaterial()
    {
        string path = MaterialsFolder + "/ShipBlinker.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", Color.black);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", Color.white);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;   // URP 17.7은 이 표시가 있어야 빛나는 면을 켠다
        EditorUtility.SetDirty(material);
        return material;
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
        foreach (var name in new[] { "Title", "Settings", "Pause", "Intro" })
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
        var intro = new GameObject("Intro").AddComponent<IntroScreen>();
        var introSo = new SerializedObject(intro);
        introSo.FindProperty("starfield").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/Space/Starfield.png");
        introSo.FindProperty("planet").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/Space/PlanetDisc.png");
        introSo.ApplyModifiedPropertiesWithoutUndo();
        var so = new SerializedObject(director);
        so.FindProperty("intro").objectReferenceValue = intro;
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
