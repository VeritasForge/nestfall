// 한 판 장면(Run.unity)을 조립한다: 플레이어, 화면 표시, 보급품 카드 화면, 엔딩 화면, 게임 흐름(GameLoop), 한 판의 흐름(RunDirector).
// 구역은 장면에 두지 않고 RunDirector가 판을 시작할 때 프리팹에서 만든다.
// 실행: unity command script run --file AgentScripts/RunBuilder.cs --entry RunBuilder.BuildRunScene --project-path <프로젝트>
// 먼저 ArenaBuilder(부품)와 ZoneBuilder(구역 12종과 둥지 중심)를 실행해 두어야 한다.
using Colony.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);   // 빌드 장면 목록은 ShipBuilder가 정한다([Ship, Run])
        AssetDatabase.SaveAssets();
        return "Run scene: " + ScenePath + " (구역 모양 " + ZonePrefabs.Length + ")";
    }
}
