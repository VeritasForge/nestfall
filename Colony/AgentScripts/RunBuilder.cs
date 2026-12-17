// 한 판 장면(Run.unity)을 조립한다: 플레이어, 화면 표시, 보급품 카드 화면, 엔딩 화면, 게임 흐름(GameLoop), 한 판의 흐름(RunDirector), 설정·조작법·멈춤 메뉴.
// 구역은 장면에 두지 않고 RunDirector가 판을 시작할 때 프리팹에서 만든다.
// 실행: unity command script run --file AgentScripts/RunBuilder.cs --entry RunBuilder.BuildRunScene --project-path <프로젝트>
// 먼저 ArenaBuilder(부품)와 ZoneBuilder(구역 12종과 둥지 중심)를 실행해 두어야 한다.
using Colony.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class RunBuilder
{
    const string ScenePath = "Assets/Game/Scenes/Run.unity";
    const string PlayerPrefabPath = "Assets/Game/Prefabs/Player.prefab";
    const string AmmoPickupPrefabPath = "Assets/Game/Prefabs/AmmoPickup.prefab";
    const string EncounterTuningPath = "Assets/Game/Tuning/Encounter.asset";
    const string RosterPath = "Assets/Game/Tuning/Roster.asset";
    const string ShotgunTuningPath = "Assets/Game/Tuning/Shotgun.asset";
    const string LauncherTuningPath = "Assets/Game/Tuning/Launcher.asset";
    const string WeaponCachePrefabPath = "Assets/Game/Prefabs/WeaponCache.prefab";
    const string RecordPickupPrefabPath = "Assets/Game/Prefabs/RecordPickup.prefab";
    const string NestCorePrefabPath = "Assets/Game/Zones/NestCore.prefab";
    static readonly string[] ZonePrefabs =
    {
        "Assets/Game/Zones/Zone01.prefab", "Assets/Game/Zones/Zone02.prefab", "Assets/Game/Zones/Zone03.prefab",
        "Assets/Game/Zones/Zone04.prefab", "Assets/Game/Zones/Zone05.prefab", "Assets/Game/Zones/Zone06.prefab",
        "Assets/Game/Zones/Zone07.prefab", "Assets/Game/Zones/Zone08.prefab", "Assets/Game/Zones/Zone09.prefab",
        "Assets/Game/Zones/Zone10.prefab", "Assets/Game/Zones/Zone11.prefab", "Assets/Game/Zones/Zone12.prefab",
    };

    public static string BuildRunScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sceneCamera = GameObject.Find("Main Camera");
        if (sceneCamera != null) Object.DestroyImmediate(sceneCamera);   // 플레이어의 눈이 카메라다
        var sun = GameObject.Find("Directional Light");
        if (sun != null) Object.DestroyImmediate(sun);                    // 구역은 천장이 있는 실내다(조명은 구역이 가진다)
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.32f, 0.32f, 0.34f);    // 깊이별 분위기가 들어올 때까지의 고른 밝기
        RenderSettings.skybox = null;                                     // 천장 있는 실내: 하늘이 없고 금속에 하늘이 비치지 않게
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = null;

        var player = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath)))
            .GetComponent<Player>();
        var hud = new GameObject("Hud").AddComponent<Hud>();

        var loop = new GameObject("Game").AddComponent<GameLoop>();
        var loopSo = new SerializedObject(loop);
        loopSo.FindProperty("player").objectReferenceValue = player;
        loopSo.FindProperty("hud").objectReferenceValue = hud;
        loopSo.ApplyModifiedPropertiesWithoutUndo();

        var supplies = new GameObject("Supplies").AddComponent<SupplyScreen>();
        var ending = new GameObject("Ending").AddComponent<EndingScreen>();

        var director = new GameObject("Run").AddComponent<RunDirector>();
        var so = new SerializedObject(director);
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("loop").objectReferenceValue = loop;
        so.FindProperty("supplies").objectReferenceValue = supplies;
        so.FindProperty("ending").objectReferenceValue = ending;
        so.FindProperty("shotgun").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WeaponTuning>(ShotgunTuningPath);
        so.FindProperty("launcher").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WeaponTuning>(LauncherTuningPath);
        so.FindProperty("cachePrefab").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameObject>(WeaponCachePrefabPath).GetComponent<WeaponCache>();
        so.FindProperty("recordPrefab").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameObject>(RecordPickupPrefabPath).GetComponent<RecordPickup>();
        var shapes = so.FindProperty("shapes");
        shapes.arraySize = ZonePrefabs.Length;
        for (int i = 0; i < ZonePrefabs.Length; i++)
            shapes.GetArrayElementAtIndex(i).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(ZonePrefabs[i]).GetComponent<ZoneLayout>();
        so.FindProperty("nestCore").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameObject>(NestCorePrefabPath).GetComponent<ZoneLayout>();
        so.FindProperty("encounterTuning").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EncounterTuning>(EncounterTuningPath);
        so.FindProperty("roster").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyRoster>(RosterPath);
        so.FindProperty("ammoPickup").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameObject>(AmmoPickupPrefabPath).GetComponent<AmmoPickup>();
        so.FindProperty("atmosphere").objectReferenceValue = AtmosphereAsset();
        BuildEffects();
        BuildSoundBoard();
        PlaceMusic();
        so.FindProperty("volume").objectReferenceValue = AtmosphereVolume();
        so.ApplyModifiedPropertiesWithoutUndo();

        PlaceMenus();
        EditorSceneManager.SaveScene(scene, ScenePath);   // 빌드 장면 목록은 ShipBuilder가 정한다([Ship, Run])
        AssetDatabase.SaveAssets();
        return "Run scene: " + ScenePath + " (구역 모양 " + ZonePrefabs.Length + ")";
    }

    // 이미 있는 판 장면에 설정·조작법·멈춤 메뉴를 (다시) 놓는다(장면의 나머지는 그대로).
    // 실행: unity command script run --file AgentScripts/RunBuilder.cs --entry RunBuilder.AddMenus --project-path <프로젝트>
    public static string AddMenus()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        PlaceMenus();
        EditorSceneManager.SaveScene(scene);
        return "Run menus: Settings, Controls, Pause";
    }

    // 설정(SettingsScreen)·조작법(MessageScreen "Controls")·멈춤 메뉴(PauseMenu)·강하 장면(DropSequence)·전체 지도(MapScreen)를 열린 판 장면에 놓고 판 흐름에 잇는다.
    // 이미 있으면 지우고 새로 놓는다.
    static void PlaceMenus()
    {
        foreach (var name in new[] { "Settings", "Controls", "Pause", "Drop", "Map" })
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }
        var director = Object.FindAnyObjectByType<RunDirector>();
        var player = Object.FindAnyObjectByType<Player>();
        var settings = new GameObject("Settings").AddComponent<SettingsScreen>();
        var controls = new GameObject("Controls").AddComponent<MessageScreen>();
        var pause = new GameObject("Pause").AddComponent<PauseMenu>();
        var so = new SerializedObject(pause);
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("settings").objectReferenceValue = settings;
        so.FindProperty("controls").objectReferenceValue = controls;
        so.FindProperty("run").objectReferenceValue = director;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 강하 장면(6단계): 판을 시작할 때마다.
        var drop = new GameObject("Drop").AddComponent<DropSequence>();
        var dropSo = new SerializedObject(drop);
        dropSo.FindProperty("player").objectReferenceValue = player;
        dropSo.FindProperty("starfield").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/Space/Starfield.png");
        dropSo.FindProperty("planet").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/Space/PlanetDisc.png");
        dropSo.FindProperty("rumble").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Ambience/EngineHum.wav");
        dropSo.ApplyModifiedPropertiesWithoutUndo();
        var directorSo = new SerializedObject(director);
        directorSo.FindProperty("drop").objectReferenceValue = drop;
        directorSo.ApplyModifiedPropertiesWithoutUndo();

        // 전체 지도(6단계): M을 누르는 동안.
        var map = new GameObject("Map").AddComponent<MapScreen>();
        var mapSo = new SerializedObject(map);
        mapSo.FindProperty("player").objectReferenceValue = player;
        mapSo.FindProperty("run").objectReferenceValue = director;
        mapSo.ApplyModifiedPropertiesWithoutUndo();
    }

    const string AtmospherePath = "Assets/Game/Tuning/Atmosphere.asset";
    const string VolumeProfilePath = "Assets/Game/Art/RunVolume.asset";

    // 깊이별 분위기 수치(없으면 코드의 시작값으로 만든다. 있으면 그대로 둔다 — 고친 값을 지우지 않게).
    static AtmosphereTuning AtmosphereAsset()
    {
        var tuning = AssetDatabase.LoadAssetAtPath<AtmosphereTuning>(AtmospherePath);
        if (tuning != null) return tuning;
        tuning = ScriptableObject.CreateInstance<AtmosphereTuning>();
        AssetDatabase.CreateAsset(tuning, AtmospherePath);
        return tuning;
    }

    // 화면 효과: 빛 번짐(빛나는 둥지·비상등), 가장자리 어둡게, 영화 같은 색 눌림(ACES), 노출 +0.5. 번짐·가장자리 세기는 판 진행이 깊이마다 바꾼다.
    static Volume AtmosphereVolume()
    {
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);
        }
        var bloom = Ensure<Bloom>(profile);
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.6f);
        bloom.scatter.Override(0.65f);
        var vignette = Ensure<Vignette>(profile);
        vignette.intensity.Override(0.3f);
        vignette.smoothness.Override(0.45f);
        var tonemapping = Ensure<Tonemapping>(profile);
        tonemapping.mode.Override(TonemappingMode.ACES);
        var color = Ensure<ColorAdjustments>(profile);
        color.postExposure.Override(0.5f);                 // ACES가 어두운 곳을 누르므로 반 단계 밝게
        EditorUtility.SetDirty(profile);
        var volume = new GameObject("Atmosphere Volume").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
        return volume;
    }

    static T Ensure<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (profile.TryGet(out T existing)) return existing;
        var component = profile.Add<T>(true);
        component.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(component, profile);
        return component;
    }

    // 효과를 내는 곳(장면에 하나): 종류마다 Art/Effects/<종류>.prefab(ArenaBuilder.BuildEffects가 만든다).
    static void BuildEffects()
    {
        var effects = new GameObject("Effects").AddComponent<Effects>();
        var so = new SerializedObject(effects);
        var prefabs = so.FindProperty("prefabs");
        var kinds = (EffectKind[])System.Enum.GetValues(typeof(EffectKind));
        prefabs.arraySize = kinds.Length;
        for (int i = 0; i < kinds.Length; i++)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Art/Effects/{kinds[i]}.prefab");
            if (prefab == null) throw new System.InvalidOperationException($"효과 프리팹이 없다({kinds[i]}): ArenaBuilder.BuildEffects를 먼저 돌린다");
            prefabs.GetArrayElementAtIndex(i).objectReferenceValue = prefab.GetComponent<ParticleSystem>();
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 효과음을 내는 곳(장면에 하나). 소리 설정은 AudioBuilder가 채운 Audio/SoundBank.asset.
    static void BuildSoundBoard()
    {
        var bank = AssetDatabase.LoadAssetAtPath<SoundBank>("Assets/Game/Audio/SoundBank.asset");
        if (bank == null) throw new System.InvalidOperationException("소리 설정이 없다: AudioBuilder.BuildBank를 먼저 돌린다");
        var so = new SerializedObject(new GameObject("Sound").AddComponent<SoundBoard>());
        so.FindProperty("bank").objectReferenceValue = bank;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 음악(AudioBuilder.BuildMusic이 만든 프리팹). 수송선에서 온 것이 있으면 그것이 이어서 튼다.
    static void PlaceMusic()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Audio/Music.prefab");
        if (prefab == null) throw new System.InvalidOperationException("음악 프리팹이 없다: AudioBuilder.BuildMusic을 먼저 돌린다");
        PrefabUtility.InstantiatePrefab(prefab);
    }
}
