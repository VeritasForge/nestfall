using Colony.Game;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.AI;
using UnityEngine.TextCore.LowLevel;

// 장면을 코드로 만드는 도구. Assets 밖에 두어 게임에 포함되지 않는다.
// 실행: unity command script run --file AgentScripts/ArenaBuilder.cs --entry ArenaBuilder.<이름>
// 각 메서드는 여러 번 실행해도 같은 결과가 나오게, 자기가 만든 것을 지우고 다시 만든다.
public static class ArenaBuilder
{
    const string PlayerTuningPath = "Assets/Game/Tuning/Player.asset";
    const string PlayerPrefabPath = "Assets/Game/Prefabs/Player.prefab";
    const string SensitivityKey = "Colony.MouseSensitivity";   // 키로 바꾼 마우스 감도를 저장하는 이름
    const string RifleTuningPath = "Assets/Game/Tuning/Rifle.asset";
    const string ShotgunTuningPath = "Assets/Game/Tuning/Shotgun.asset";
    const string LauncherTuningPath = "Assets/Game/Tuning/Launcher.asset";
    const string GrenadePrefabPath = "Assets/Game/Prefabs/Grenade.prefab";
    const string GrenadeMaterialPath = "Assets/Game/Materials/Grenade.mat";
    const string ExplosionFlashMaterialPath = "Assets/Game/Materials/ExplosionFlash.mat";
    const string FeelTuningPath = "Assets/Game/Tuning/Feel.asset";
    const string GunMaterialPath = "Assets/Game/Materials/Gun.mat";
    const string MuzzleGlowMaterialPath = "Assets/Game/Materials/MuzzleGlow.mat";
    const string HitFlashMaterialPath = "Assets/Game/Materials/HitFlash.mat";
    const string ChargerTuningPath = "Assets/Game/Tuning/Charger.asset";
    const string ChargerPrefabPath = "Assets/Game/Prefabs/Charger.prefab";
    const string ChargerMaterialPath = "Assets/Game/Materials/Charger.mat";
    const string SpitterTuningPath = "Assets/Game/Tuning/Spitter.asset";
    const string SpitterPrefabPath = "Assets/Game/Prefabs/Spitter.prefab";
    const string SpitterMaterialPath = "Assets/Game/Materials/Spitter.mat";
    const string AcidGlobPrefabPath = "Assets/Game/Prefabs/AcidGlob.prefab";
    const string BruteTuningPath = "Assets/Game/Tuning/Brute.asset";
    const string EncounterTuningPath = "Assets/Game/Tuning/Encounter.asset";
    const string RosterPath = "Assets/Game/Tuning/Roster.asset";
    const string BrutePrefabPath = "Assets/Game/Prefabs/Brute.prefab";
    const string BruteMaterialPath = "Assets/Game/Materials/Brute.mat";
    const string AcidGlobMaterialPath = "Assets/Game/Materials/AcidGlob.mat";
    const string HealthBarBackMaterialPath = "Assets/Game/Materials/HealthBarBack.mat";
    const string HealthBarFillMaterialPath = "Assets/Game/Materials/HealthBarFill.mat";
    const string AmmoPickupPrefabPath = "Assets/Game/Prefabs/AmmoPickup.prefab";
    const string AmmoPickupMaterialPath = "Assets/Game/Materials/AmmoPickup.mat";
    const string WeaponCachePrefabPath = "Assets/Game/Prefabs/WeaponCache.prefab";
    const string RecordPickupPrefabPath = "Assets/Game/Prefabs/RecordPickup.prefab";
    const string BossTuningPath = "Assets/Game/Tuning/Boss.asset";
    const string BossPrefabPath = "Assets/Game/Prefabs/Boss.prefab";
    const string BossMaterialPath = "Assets/Game/Materials/Boss.mat";
    const string RecordPadMaterialPath = "Assets/Game/Materials/RecordPad.mat";
    const string RecordBeamMaterialPath = "Assets/Game/Materials/RecordBeam.mat";
    const string MarineMaterialPath = "Assets/Game/Materials/Marine.mat";
    const string WeaponCrateMaterialPath = "Assets/Game/Materials/WeaponCrate.mat";
    const string BeamMaterialPath = "Assets/Game/Materials/Beam.mat";
    const string HudFontSourcePath = "Assets/Game/Fonts/NotoSansKR-Bold.otf";
    const string HudFontAssetPath = "Assets/Game/Fonts/NotoSansKR-Bold SDF.asset";
    const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
    const string PlayerLayer = "Player";
    const string EnemyLayer = "Enemy";

    // 플레이어: 몸통(충돌체 + 이동 + 시점) 아래에 눈높이 1.6m의 카메라.
    public static string BuildPlayer()
    {
        var tuning = LoadOrCreate<PlayerTuning>(PlayerTuningPath);
        var rifle = LoadOrCreate<WeaponTuning>(RifleTuningPath);
        var feel = LoadOrCreate<FeelTuning>(FeelTuningPath);
        // 플레이어를 다시 만들면 게임 흐름과 화면 표시의 연결이 끊기므로 BuildGame, BuildHud도 다시 실행한다(BuildAll 참고).
        int playerLayer = EnsureLayer(PlayerLayer);
        EnsureLayer(EnemyLayer);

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

        // CameraPivot은 마우스 시점(상하)을, 그 아래 View는 반동·흔들림을 맡는다.
        var pivot = new GameObject("CameraPivot");
        pivot.transform.SetParent(body.transform, false);
        pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        var view = new GameObject("View");
        view.transform.SetParent(pivot.transform, false);
        view.tag = "MainCamera";
        var camera = view.AddComponent<Camera>();
        camera.nearClipPlane = 0.05f;
        camera.fieldOfView = 80f;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;   // 빛 번짐·가장자리 어둡게(판 장면의 Volume)
        view.AddComponent<AudioListener>();
        view.AddComponent<ViewKick>();
        BuildGun(view.transform);

        var so = new SerializedObject(player);
        so.FindProperty("tuning").objectReferenceValue = tuning;
        so.FindProperty("weaponTuning").objectReferenceValue = rifle;
        so.FindProperty("feel").objectReferenceValue = feel;
        so.FindProperty("cameraPivot").objectReferenceValue = pivot.transform;
        so.FindProperty("gunView").objectReferenceValue = view.transform.Find("Gun").gameObject;
        so.FindProperty("sensitivityKey").stringValue = SensitivityKey;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 자기 몸은 총에 맞지 않게 한다. 처치 폭발(강화)은 유탄과 같은 주황 공을 쓴다(BuildWeaponTunings가 먼저 만든다).
        var weaponSo = new SerializedObject(weapon);
        weaponSo.FindProperty("hitMask").intValue = ~(1 << playerLayer);
        weaponSo.FindProperty("blastFlash").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(ExplosionFlashMaterialPath);
        weaponSo.ApplyModifiedPropertiesWithoutUndo();

        EnsureFolder("Assets/Game/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(body, PlayerPrefabPath);
        Object.DestroyImmediate(body);
        AssetDatabase.SaveAssets();

        return "Player prefab: " + PlayerPrefabPath;
    }

    // 화면 오른쪽 아래에 보이는 회색 상자 총. 쏠 때 총구에 작은 노란 공이 잠깐 켜진다.
    // 크기와 거리를 함께 절반으로 줄여(화면에는 같게 보인다) 총 끝이 플레이어 몸 반지름(0.4m) 안에 들어오게 했다.
    // 그래서 벽에 붙어도 총이 벽 속으로 파고들어 보이지 않는다.
    static void BuildGun(Transform view)
    {
        var gunMaterial = ColoredMaterial(GunMaterialPath, new Color(0.22f, 0.23f, 0.25f));
        var glowMaterial = UnlitMaterial(MuzzleGlowMaterialPath, new Color(1f, 0.85f, 0.45f));

        var gun = new GameObject("Gun").transform;
        gun.SetParent(view, false);
        gun.localPosition = new Vector3(0.11f, -0.1f, 0.19f);
        gun.localScale = Vector3.one * 0.5f;
        GunPart(gun, "Body", new Vector3(0f, 0f, 0f), new Vector3(0.07f, 0.09f, 0.32f), 0f, gunMaterial);
        GunPart(gun, "Barrel", new Vector3(0f, 0.02f, 0.25f), new Vector3(0.035f, 0.035f, 0.2f), 0f, gunMaterial);
        GunPart(gun, "Grip", new Vector3(0f, -0.09f, -0.08f), new Vector3(0.05f, 0.12f, 0.06f), 15f, gunMaterial);

        var muzzle = new GameObject("Muzzle");
        muzzle.transform.SetParent(gun, false);
        muzzle.transform.localPosition = new Vector3(0f, 0.02f, 0.37f);

        // 빛(Light)은 넣지 않았다. 총구에 두면 벽에 붙어 쏠 때 화면 가운데가 하얗게 날아가고 연사하면 화면 전체가
        // 초당 10번 번쩍이며(빛에 민감한 사람에게 위험한 빠르기), 눈 근처에 두면 총 옆면이 하얗게 번쩍인다.
        // 빛이 총을 비추지 않게 하는 렌더링 설정과 함께 4단계(겉모습)에서 다시 다룬다.
        var glow = GunPart(muzzle.transform, "Glow", Vector3.zero, Vector3.one * 0.08f, 0f, glowMaterial, PrimitiveType.Sphere);
        glow.SetActive(false);

        var flash = muzzle.AddComponent<MuzzleFlash>();
        var so = new SerializedObject(flash);
        so.FindProperty("glow").objectReferenceValue = glow;
        so.FindProperty("gun").objectReferenceValue = gun;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject GunPart(Transform parent, string name, Vector3 position, Vector3 scale, float pitch,
        Material material, PrimitiveType shape = PrimitiveType.Cube)
    {
        var part = GameObject.CreatePrimitive(shape);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        part.transform.localScale = scale;
        var renderer = part.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return part;
    }

    // 달려드는 적의 프리팹: 높이 1m의 붉은 캡슐.
    public static string BuildChargerPrefab()
    {
        LoadOrCreate<EnemyTuning>(ChargerTuningPath);
        var material = ColoredMaterial(ChargerMaterialPath, new Color(0.85f, 0.2f, 0.15f));
        var root = NewEnemyRoot<EnemyCharger>("Charger", 1f, 0.4f);
        var body = EnemyPart(PrimitiveType.Capsule, "Body", root.transform, new Vector3(0f, 0.5f, 0f),
            new Vector3(0.8f, 0.5f, 0.8f), material);
        FinishEnemy(root, material, new[] { body }, 1.35f);
        SaveEnemyPrefab(root, ChargerPrefabPath);
        return "Charger prefab: " + ChargerPrefabPath;
    }

    // 점액 생물: 보라색의 키 큰 몸에 납작한 머리. 예고 때 몸(Shape)이 위로 늘어난다.
    public static string BuildSpitterPrefab()
    {
        var glob = BuildAcidGlobPrefab();
        bool created = AssetDatabase.LoadAssetAtPath<SpitterTuning>(SpitterTuningPath) == null;
        var tuning = LoadOrCreate<SpitterTuning>(SpitterTuningPath);
        if (created)
        {
            tuning.maxHealth = 60;
            tuning.moveSpeed = 3.5f;
            tuning.ammoDropChance = 0.4f;
            tuning.knockbackScale = 0.8f;
            tuning.sampleValue = SpitterSamples;
        }
        tuning.glob = glob;
        EditorUtility.SetDirty(tuning);

        var material = ColoredMaterial(SpitterMaterialPath, new Color(0.45f, 0.2f, 0.6f));
        var root = NewEnemyRoot<EnemySpitter>("Spitter", 1.6f, 0.45f);
        var shape = new GameObject("Shape").transform;
        shape.SetParent(root.transform, false);
        var body = EnemyPart(PrimitiveType.Capsule, "Body", shape, new Vector3(0f, 0.7f, 0f),
            new Vector3(0.8f, 0.7f, 0.8f), material);
        var head = EnemyPart(PrimitiveType.Sphere, "Head", shape, new Vector3(0f, 1.45f, 0.1f),
            new Vector3(0.7f, 0.35f, 0.8f), material);
        var spitter = new SerializedObject(root.GetComponent<EnemySpitter>());
        spitter.FindProperty("body").objectReferenceValue = shape;
        spitter.ApplyModifiedPropertiesWithoutUndo();
        FinishEnemy(root, material, new[] { body, head }, 2.05f);
        SaveEnemyPrefab(root, SpitterPrefabPath);
        return "Spitter prefab: " + SpitterPrefabPath + (created ? " (tuning created)" : " (tuning kept)");
    }

    // 큰 생물: 2.4m의 회갈색 몸에 솟은 어깨. 예고 때 몸(Shape)을 낮춘다. 수치는 BruteTuning의 기본값(체력 400 등)으로 시작한다.
    public static string BuildBrutePrefab()
    {
        bool created = AssetDatabase.LoadAssetAtPath<BruteTuning>(BruteTuningPath) == null;
        var tuning = LoadOrCreate<BruteTuning>(BruteTuningPath);
        if (created)
        {
            tuning.ammoDropChance = 0.8f;   // 단단한 만큼 잡으면 탄약을 거의 늘 남긴다
            tuning.sampleValue = BruteSamples;
        }
        EditorUtility.SetDirty(tuning);

        var material = ColoredMaterial(BruteMaterialPath, new Color(0.45f, 0.38f, 0.3f));
        var root = NewEnemyRoot<EnemyBrute>("Brute", 2.4f, 0.8f);
        var shape = new GameObject("Shape").transform;
        shape.SetParent(root.transform, false);
        var body = EnemyPart(PrimitiveType.Capsule, "Body", shape, new Vector3(0f, 1.2f, 0f),
            new Vector3(1.6f, 1.2f, 1.4f), material);
        var shoulders = EnemyPart(PrimitiveType.Cube, "Shoulders", shape, new Vector3(0f, 1.9f, -0.1f),
            new Vector3(2.0f, 0.6f, 1.1f), material);
        var brute = new SerializedObject(root.GetComponent<EnemyBrute>());
        brute.FindProperty("body").objectReferenceValue = shape;
        brute.ApplyModifiedPropertiesWithoutUndo();
        FinishEnemy(root, material, new[] { body, shoulders }, 2.75f);
        SaveEnemyPrefab(root, BrutePrefabPath);
        return "Brute prefab: " + BrutePrefabPath + (created ? " (tuning created)" : " (tuning kept)");
    }

    // 둥지 여왕(보스): 키 4m의 짙은 보랏빛 회색 몸, 등의 혹 셋, 앞으로 내민 머리. 예고 때 몸(Shape)을 낮추고 단계가 바뀔 때 떤다.
    // 수치는 BossTuning의 기본값(체력 6000 등)으로 시작한다. 점액 탄은 점액 생물의 것을 쓴다(BuildSpitterPrefab이 먼저 만든다).
    public static string BuildBossPrefab()
    {
        bool created = AssetDatabase.LoadAssetAtPath<BossTuning>(BossTuningPath) == null;
        var tuning = LoadOrCreate<BossTuning>(BossTuningPath);
        tuning.glob = AssetDatabase.LoadAssetAtPath<GameObject>(AcidGlobPrefabPath).GetComponent<AcidGlob>();
        EditorUtility.SetDirty(tuning);

        var material = ColoredMaterial(BossMaterialPath, new Color(0.33f, 0.29f, 0.37f));
        var root = NewEnemyRoot<EnemyBoss>("Boss", 4f, 1.2f);
        var shape = new GameObject("Shape").transform;
        shape.SetParent(root.transform, false);
        var parts = new[]
        {
            EnemyPart(PrimitiveType.Capsule, "Body", shape, new Vector3(0f, 2f, 0f), new Vector3(2.4f, 2f, 2.6f), material),
            EnemyPart(PrimitiveType.Sphere, "Head", shape, new Vector3(0f, 3.1f, 1.1f), new Vector3(1.3f, 1.1f, 1.4f), material),
            EnemyPart(PrimitiveType.Sphere, "Hump Left", shape, new Vector3(-0.7f, 3.6f, -0.5f), new Vector3(0.9f, 1.1f, 0.9f), material),
            EnemyPart(PrimitiveType.Sphere, "Hump Middle", shape, new Vector3(0f, 3.9f, -0.7f), new Vector3(1f, 1.3f, 1f), material),
            EnemyPart(PrimitiveType.Sphere, "Hump Right", shape, new Vector3(0.7f, 3.6f, -0.5f), new Vector3(0.9f, 1.1f, 0.9f), material),
        };
        var boss = new SerializedObject(root.GetComponent<EnemyBoss>());
        boss.FindProperty("body").objectReferenceValue = shape;
        boss.ApplyModifiedPropertiesWithoutUndo();
        FinishEnemy(root, material, parts, 4.9f);
        SaveEnemyPrefab(root, BossPrefabPath);
        return "Boss prefab: " + BossPrefabPath + (created ? " (tuning created)" : " (tuning kept)");
    }

    // 점액 탄: 빛나는 연두색 작은 공(충돌체 없음).
    static AcidGlob BuildAcidGlobPrefab()
    {
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "AcidGlob";
        Object.DestroyImmediate(ball.GetComponent<Collider>());
        ball.transform.localScale = Vector3.one * 0.25f;
        var renderer = ball.GetComponent<Renderer>();
        renderer.sharedMaterial = UnlitMaterial(AcidGlobMaterialPath, new Color(0.6f, 0.95f, 0.2f));
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ball.AddComponent<AcidGlob>();
        EnsureFolder("Assets/Game/Prefabs");
        var prefab = PrefabUtility.SaveAsPrefabAsset(ball, AcidGlobPrefabPath);
        Object.DestroyImmediate(ball);
        return prefab.GetComponent<AcidGlob>();
    }

    // 적 프리팹의 뿌리: 몸 충돌체(캡슐), 움직이지 않는 Rigidbody, 길 찾기, 체력, 적 종류 컴포넌트.
    static GameObject NewEnemyRoot<T>(string name, float height, float radius) where T : Enemy
    {
        int enemyLayer = EnsureLayer(EnemyLayer);
        var root = new GameObject(name) { layer = enemyLayer };
        var collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, height * 0.5f, 0f);
        collider.height = height;
        collider.radius = radius;
        root.AddComponent<Rigidbody>().isKinematic = true;
        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f;   // 구역의 길 찾기 지도는 한 가지 크기(반지름 0.4)로 굽는다
        agent.height = height;
        root.AddComponent<Damageable>();
        root.AddComponent<T>();
        return root;
    }

    // 보이기만 하는 몸 부분(충돌체 없음).
    static Renderer EnemyPart(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
        Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.layer = parent.gameObject.layer;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        var renderer = part.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    // 손맛(맞으면 몸이 하얗게 번쩍이고 밀려남, 죽으면 몸 색 조각으로 흩어짐)과 맞은 뒤에만 보이는 머리 위 체력 막대.
    static void FinishEnemy(GameObject root, Material skin, Renderer[] body, float barHeight)
    {
        int enemyLayer = root.layer;
        var feel = LoadOrCreate<FeelTuning>(FeelTuningPath);
        var hitFlash = new SerializedObject(root.AddComponent<HitFlash>());
        hitFlash.FindProperty("feel").objectReferenceValue = feel;
        hitFlash.FindProperty("flashMaterial").objectReferenceValue = UnlitMaterial(HitFlashMaterialPath, Color.white);
        var flashTargets = hitFlash.FindProperty("targets");   // 번쩍이는 것은 몸뿐이다(체력 막대는 그대로)
        flashTargets.arraySize = body.Length;
        for (int i = 0; i < body.Length; i++) flashTargets.GetArrayElementAtIndex(i).objectReferenceValue = body[i];
        hitFlash.ApplyModifiedPropertiesWithoutUndo();
        var knockback = new SerializedObject(root.AddComponent<Knockback>());
        knockback.FindProperty("feel").objectReferenceValue = feel;
        knockback.ApplyModifiedPropertiesWithoutUndo();
        var deathBurst = new SerializedObject(root.AddComponent<DeathBurst>());
        deathBurst.FindProperty("feel").objectReferenceValue = feel;
        deathBurst.FindProperty("debrisMaterial").objectReferenceValue = skin;
        deathBurst.ApplyModifiedPropertiesWithoutUndo();

        var bar = new GameObject("HealthBar").transform;
        bar.SetParent(root.transform, false);
        bar.localPosition = new Vector3(0f, barHeight, 0f);
        BarQuad("Back", bar, new Vector3(0.7f, 0.1f, 1f), Vector3.zero,
            UnlitMaterial(HealthBarBackMaterialPath, new Color(0.05f, 0.05f, 0.05f)), enemyLayer);
        var fill = BarQuad("Fill", bar, new Vector3(0.64f, 0.06f, 1f), new Vector3(0f, 0f, -0.01f),
            UnlitMaterial(HealthBarFillMaterialPath, new Color(0.95f, 0.22f, 0.16f)), enemyLayer);
        var healthBar = new SerializedObject(root.AddComponent<EnemyHealthBar>());
        healthBar.FindProperty("bar").objectReferenceValue = bar;
        healthBar.FindProperty("fill").objectReferenceValue = fill;
        healthBar.ApplyModifiedPropertiesWithoutUndo();
        bar.gameObject.SetActive(false);   // 나오는 순간 한 프레임이라도 꽉 찬 막대가 보이지 않게 꺼 둔 채로 저장한다
    }

    static void SaveEnemyPrefab(GameObject root, string path)
    {
        EnsureFolder("Assets/Game/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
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

    // 쓰러진 대원 자리의 무기 상자(회색 단계): 바닥에 누운 회색 캡슐(대원), 옆의 무기 상자, 위로 8m 솟은 노란 빛기둥.
    // 뿌리에 닿으면 줍는 감지 상자(탄약 상자처럼 움직이지 않는 물리 몸체와 함께). 모양에는 충돌체가 없다.
    public static string BuildWeaponCachePrefab()
    {
        var root = new GameObject("WeaponCache");
        var trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(2.4f, 2f, 2.4f);
        trigger.center = new Vector3(0f, 1f, 0f);
        root.AddComponent<Rigidbody>().isKinematic = true;
        root.AddComponent<WeaponCache>();

        CachePart(root.transform, "Marine", PrimitiveType.Capsule, new Vector3(-0.6f, 0.35f, 0f), new Vector3(0f, 0f, 90f),
            new Vector3(0.7f, 0.9f, 0.7f), ColoredMaterial(MarineMaterialPath, new Color(0.45f, 0.47f, 0.5f)));
        CachePart(root.transform, "Crate", PrimitiveType.Cube, new Vector3(0.9f, 0.25f, 0.2f), Vector3.zero,
            new Vector3(0.9f, 0.5f, 0.6f), ColoredMaterial(WeaponCrateMaterialPath, new Color(0.35f, 0.4f, 0.22f)));
        var beam = CachePart(root.transform, "Beam", PrimitiveType.Cylinder, new Vector3(0f, 4f, 0f), Vector3.zero,
            new Vector3(0.3f, 4f, 0.3f), UnlitMaterial(BeamMaterialPath, new Color(1f, 0.9f, 0.35f)));
        beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        EnsureFolder("Assets/Game/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(root, WeaponCachePrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return "WeaponCache prefab: " + WeaponCachePrefabPath;
    }

    // 기록 조각: 바닥에 놓인 얇은 자료판과 위로 솟은 하늘색 빛기둥(무기 상자의 노란 기둥과 구별). 닿으면 줍는다.
    public static string BuildRecordPickupPrefab()
    {
        var root = new GameObject("RecordPickup");
        var trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(1.6f, 2f, 1.6f);
        trigger.center = new Vector3(0f, 1f, 0f);
        root.AddComponent<Rigidbody>().isKinematic = true;
        root.AddComponent<RecordPickup>();

        CachePart(root.transform, "Pad", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), new Vector3(0f, 25f, 0f),
            new Vector3(0.6f, 0.05f, 0.4f), ColoredMaterial(RecordPadMaterialPath, new Color(0.18f, 0.2f, 0.22f)));
        CachePart(root.transform, "Screen", PrimitiveType.Cube, new Vector3(0f, 0.075f, 0f), new Vector3(0f, 25f, 0f),
            new Vector3(0.45f, 0.01f, 0.28f), UnlitMaterial(RecordBeamMaterialPath, new Color(0.4f, 0.85f, 1f)));
        var beam = CachePart(root.transform, "Beam", PrimitiveType.Cylinder, new Vector3(0f, 4f, 0f), Vector3.zero,
            new Vector3(0.3f, 4f, 0.3f), UnlitMaterial(RecordBeamMaterialPath, new Color(0.4f, 0.85f, 1f)));
        beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        EnsureFolder("Assets/Game/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(root, RecordPickupPrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return "RecordPickup prefab: " + RecordPickupPrefabPath;
    }

    static GameObject CachePart(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 euler,
        Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(shape);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localEulerAngles = euler;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part;
    }

    // 무기 수치 자산. 이미 있으면 건드리지 않는다(플레이 의견으로 고친 값을 지키려고).
    public static string BuildWeaponTunings()
    {
        bool created = AssetDatabase.LoadAssetAtPath<WeaponTuning>(ShotgunTuningPath) == null;
        var shotgun = LoadOrCreate<WeaponTuning>(ShotgunTuningPath);
        if (created)
        {
            shotgun.displayName = "산탄총";
            shotgun.kind = WeaponKind.Pellets;
            shotgun.damage = 12;
            shotgun.pelletCount = 8;
            shotgun.spreadDegrees = 6f;
            shotgun.shotsPerSecond = 1.25f;
            shotgun.range = 60f;
            shotgun.magazineSize = 6;
            shotgun.startReserve = 18;
            shotgun.reserveMax = 36;
            shotgun.reloadSeconds = 1.6f;
            shotgun.pickupAmount = 2;
            EditorUtility.SetDirty(shotgun);
        }

        var grenade = BuildGrenadePrefab();
        bool launcherCreated = AssetDatabase.LoadAssetAtPath<WeaponTuning>(LauncherTuningPath) == null;
        var launcher = LoadOrCreate<WeaponTuning>(LauncherTuningPath);
        if (launcherCreated)
        {
            launcher.displayName = "유탄 발사기";
            launcher.kind = WeaponKind.Grenade;
            launcher.projectileSpeed = 22f;
            launcher.projectileGravity = -12f;
            launcher.explosionRadius = 3.5f;
            launcher.explosionDamage = 90;
            launcher.shotsPerSecond = 1f;
            launcher.magazineSize = 4;
            launcher.startReserve = 6;
            launcher.reserveMax = 12;
            launcher.reloadSeconds = 2f;
            launcher.pickupAmount = 1;
        }
        launcher.grenadePrefab = grenade;   // 프리팹은 다시 만들 수 있으므로 연결은 늘 새로 한다
        EditorUtility.SetDirty(launcher);
        AssetDatabase.SaveAssets();
        return "Weapon tunings: " + ShotgunTuningPath + (created ? " (created)" : " (kept)")
             + ", " + LauncherTuningPath + (launcherCreated ? " (created)" : " (kept)");
    }

    // 유탄: 작은 어두운 공(충돌체 없음). 터질 때 주황 공이 부푼다.
    static Grenade BuildGrenadePrefab()
    {
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Grenade";
        Object.DestroyImmediate(ball.GetComponent<Collider>());
        ball.transform.localScale = Vector3.one * 0.18f;
        ball.GetComponent<Renderer>().sharedMaterial = ColoredMaterial(GrenadeMaterialPath, new Color(0.25f, 0.3f, 0.2f));
        var grenade = new SerializedObject(ball.AddComponent<Grenade>());
        grenade.FindProperty("flashMaterial").objectReferenceValue =
            UnlitMaterial(ExplosionFlashMaterialPath, new Color(1f, 0.55f, 0.15f));
        grenade.ApplyModifiedPropertiesWithoutUndo();
        EnsureFolder("Assets/Game/Prefabs");
        var prefab = PrefabUtility.SaveAsPrefabAsset(ball, GrenadePrefabPath);
        Object.DestroyImmediate(ball);
        return prefab.GetComponent<Grenade>();
    }

    // 부품(프리팹·수치 자산·글꼴)을 모두 다시 만든다. 장면 조립은 RunBuilder, 구역은 ZoneBuilder가 한다.
    public static string BuildAll()
    {
        BuildHudFont();
        BuildWeaponTunings();
        BuildPlayer();
        BuildChargerPrefab();
        BuildSpitterPrefab();
        BuildBrutePrefab();
        BuildBossPrefab();
        BuildAmmoPickupPrefab();
        BuildWeaponCachePrefab();
        BuildRecordPickupPrefab();
        return BuildEncounterAssets();
    }

    // 처치하면 얻는 시료(3단계). 떼 생물은 기본값 1.
    const int SpitterSamples = 2;
    const int BruteSamples = 5;

    // 이미 있는 적 수치 자산에 시료 값을 넣는다(3단계 전에 만든 자산용). 새로 만들 때는 위의 빌더가 넣는다.
    public static string SetSampleValues()
    {
        var spitter = AssetDatabase.LoadAssetAtPath<SpitterTuning>(SpitterTuningPath);
        var brute = AssetDatabase.LoadAssetAtPath<BruteTuning>(BruteTuningPath);
        spitter.sampleValue = SpitterSamples;
        brute.sampleValue = BruteSamples;
        EditorUtility.SetDirty(spitter);
        EditorUtility.SetDirty(brute);
        AssetDatabase.SaveAssets();
        var charger = AssetDatabase.LoadAssetAtPath<EnemyTuning>(ChargerTuningPath);
        return $"시료: 떼 {charger.sampleValue}, 점액 {spitter.sampleValue}, 큰 것 {brute.sampleValue}";
    }

    // 구역 전투의 수치와 적 3종 명단. 이미 있으면 값은 건드리지 않고 프리팹 연결만 새로 한다.
    public static string BuildEncounterAssets()
    {
        LoadOrCreate<EncounterTuning>(EncounterTuningPath);
        var roster = LoadOrCreate<EnemyRoster>(RosterPath);
        roster.swarmer = AssetDatabase.LoadAssetAtPath<GameObject>(ChargerPrefabPath).GetComponent<Enemy>();
        roster.swarmerTuning = LoadOrCreate<EnemyTuning>(ChargerTuningPath);
        roster.spitter = AssetDatabase.LoadAssetAtPath<GameObject>(SpitterPrefabPath).GetComponent<Enemy>();
        roster.spitterTuning = LoadOrCreate<SpitterTuning>(SpitterTuningPath);
        roster.brute = AssetDatabase.LoadAssetAtPath<GameObject>(BrutePrefabPath).GetComponent<Enemy>();
        roster.bruteTuning = LoadOrCreate<BruteTuning>(BruteTuningPath);
        EditorUtility.SetDirty(roster);
        AssetDatabase.SaveAssets();
        return "Encounter assets: " + EncounterTuningPath + ", " + RosterPath;
    }

    // 한글 글꼴로 TextMesh Pro 글꼴 자산을 만들고 프로젝트의 기본 글꼴로 정한다.
    // 쓰이는 글자가 생길 때마다 글자 그림을 스스로 추가하는 방식이다.
    public static string BuildHudFont()
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudFontAssetPath);
        if (existing != null) return SetDefaultFont(existing);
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
        return SetDefaultFont(fontAsset);
    }

    // 글꼴을 지정하지 않은 모든 TextMesh Pro 글자(검사에서 만드는 화면 표시 포함)가 이 글꼴을 쓴다.
    static string SetDefaultFont(TMP_FontAsset fontAsset)
    {
        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
        var so = new SerializedObject(settings);
        so.FindProperty("m_defaultFontAsset").objectReferenceValue = fontAsset;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return "Default font: " + HudFontAssetPath;
    }

    // 충돌체와 그림자가 없는 사각형 한 장. 체력 막대에 쓴다.
    static Transform BarQuad(string name, Transform parent, Vector3 scale, Vector3 position, Material material, int layer)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        quad.layer = layer;
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = position;
        quad.transform.localScale = scale;
        var renderer = quad.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return quad.transform;
    }

    static Material UnlitMaterial(string path, Color color)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) throw new System.InvalidOperationException("URP Unlit 셰이더를 찾지 못했다");
        EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
        material = new Material(shader) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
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

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }

}
