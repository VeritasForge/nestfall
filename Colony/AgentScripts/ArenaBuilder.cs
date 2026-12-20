using System.Collections.Generic;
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
    const string FeelTuningPath = "Assets/Game/Tuning/Feel.asset";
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
    const string WeaponCachePrefabPath = "Assets/Game/Prefabs/WeaponCache.prefab";
    const string RecordPickupPrefabPath = "Assets/Game/Prefabs/RecordPickup.prefab";
    const string BossTuningPath = "Assets/Game/Tuning/Boss.asset";
    const string BossPrefabPath = "Assets/Game/Prefabs/Boss.prefab";
    const string BossMaterialPath = "Assets/Game/Materials/Boss.mat";
    const string RecordBeamMaterialPath = "Assets/Game/Materials/RecordBeam.mat";
    const string MarineMaterialPath = "Assets/Game/Materials/Marine.mat";
    const string BeamMaterialPath = "Assets/Game/Materials/Beam.mat";
    const string HudFontSourcePath = "Assets/Game/Fonts/NotoSansKR-Bold.otf";
    const string HudFontAssetPath = "Assets/Game/Fonts/NotoSansKR-Bold SDF.asset";
    const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
    const string PlayerLayer = "Player";
    const string EnemyLayer = "Enemy";

    // 플레이어: 몸통(충돌체 + 이동 + 시점) 아래에 눈높이 1.6m의 카메라.
    const string HandGrenadePath = "Assets/Game/Tuning/HandGrenade.asset";

    // 손으로 던지는 수류탄의 수치(6단계). 처음 만들 때 유탄 발사기의 폭발 수치·유탄 프리팹을 그대로 가져온다(반경 3.5m, 피해 90).
    // 이미 있으면 값은 건드리지 않고 유탄 프리팹 연결만 새로 한다.
    static WeaponTuning HandGrenadeAsset()
    {
        var launcher = AssetDatabase.LoadAssetAtPath<WeaponTuning>(LauncherTuningPath);
        var grenade = AssetDatabase.LoadAssetAtPath<WeaponTuning>(HandGrenadePath);
        if (grenade == null)
        {
            grenade = ScriptableObject.CreateInstance<WeaponTuning>();
            grenade.displayName = "수류탄";
            grenade.kind = WeaponKind.Grenade;
            grenade.explosionRadius = launcher.explosionRadius;
            grenade.explosionDamage = launcher.explosionDamage;
            grenade.projectileGravity = launcher.projectileGravity;
            AssetDatabase.CreateAsset(grenade, HandGrenadePath);
        }
        grenade.grenadePrefab = launcher.grenadePrefab;
        EditorUtility.SetDirty(grenade);
        return grenade;
    }

    const string KnifeTuningPath = "Assets/Game/Tuning/Knife.asset";
    const string KnifeModelPath = "Assets/Game/Art/Models/Weapons/CombatKnife/CombatKnife.glb";
    const string KnifeViewPath = "Assets/Game/Prefabs/Views/KnifeView.prefab";
    const string KnifeMaterialPath = "Assets/Game/Art/Models/Weapons/CombatKnife/CombatKnife.mat";

    // 칼(4번 키)의 수치와 손에 든 모습(6단계). 수치 자산이 이미 있으면 값은 건드리지 않고 모습만 새로 잇는다.
    // 모델: 3dmodelscc0 "Combat Knife"(CC0). 원본은 길이 0.3m. 손에 든 모습은 BuildKnifeView(칼을 쥔 오른팔)가 만든다.
    static WeaponTuning KnifeAsset()
    {
        var knife = AssetDatabase.LoadAssetAtPath<WeaponTuning>(KnifeTuningPath);
        if (knife == null)
        {
            knife = ScriptableObject.CreateInstance<WeaponTuning>();
            knife.displayName = "칼";
            knife.kind = WeaponKind.Melee;
            knife.damage = 60;
            knife.shotsPerSecond = 1f / 0.35f;
            knife.range = 2.4f;
            AssetDatabase.CreateAsset(knife, KnifeTuningPath);
        }
        knife.viewModel = BuildKnifeView();
        EditorUtility.SetDirty(knife);
        return knife;
    }

    // 칼을 쥔 모습(6단계, 2026-12-20): 오른팔(BuildMarineArm의 쥔 손 메시)이 화면 오른쪽 아래에서 뻗어 와 칼을 쥐고 있다.
    // 프리팹의 뿌리는 팔꿈치 자리다 — 휘두를 때 WeaponViews가 뿌리를 돌리므로 손과 칼이 팔꿈치를 중심으로 함께 움직인다.
    // 자리·방향은 카메라 기준으로 정하고, 총 자리(Gun: GunViewPosition, 절반 크기) 기준 값으로 바꿔 넣는다.
    static readonly Vector3 GunViewPosition = new Vector3(0.11f, -0.1f, 0.19f);
    const float GunViewScale = 0.5f;
    static readonly Vector3 KnifeElbowAt = new Vector3(0.44f, -0.36f, 0.10f);   // 팔꿈치(카메라 기준)
    static readonly Vector3 KnifeHandAt = new Vector3(0.18f, -0.24f, 0.44f);    // 손(카메라 기준)
    const float KnifeArmRoll = -25f;                                            // 팔 축을 따라 돌리는 각도(칼날이 화면 가운데 위를 향하게)
    // 휘두르기(SwingPath): 제자리 → 안쪽(화면 왼쪽)으로 당김, 칼날이 왼쪽으로 눕는다 → 앞으로 내밀며 바깥쪽(오른쪽)으로 둥글게 벰 → 제자리.
    // (2026-12-20 Jay: 안쪽에서 바깥쪽으로 휘두르는 쪽이 자연스럽다 — 처음에는 오른쪽 위에서 왼쪽 아래로 벴다.)
    // 팔꿈치가 카메라 바로 옆이라 팔꿈치에서 돌리기만 하면 손이 화면 밖으로 나간다 — 그래서 순간마다 손과 팔꿈치의 자리를 정하고 그 사이를 잇는다.
    const float KnifeSwingSeconds = 0.34f;                                      // 베는 간격(0.35초)보다 조금 짧게
    const int KnifeSwingSamples = 25;
    const float KnifeDrawUntil = 0.22f, KnifeSlashUntil = 0.55f;                // 전체 시간에서 당김·벰이 끝나는 때(0~1)
    static readonly Vector3 KnifeDrawHand = new Vector3(-0.10f, -0.16f, 0.42f), KnifeDrawElbow = new Vector3(0.24f, -0.40f, 0.12f);
    const float KnifeDrawRoll = 10f;
    static readonly Vector3 KnifeSlashVia = new Vector3(0.12f, -0.08f, 0.73f);   // 베는 동안 손이 끌려가는 점(이 점 쪽으로 둥글게 휜다)
    static readonly Vector3 KnifeSlashHand = new Vector3(0.42f, -0.16f, 0.44f), KnifeSlashElbow = new Vector3(0.52f, -0.42f, 0.06f);
    const float KnifeSlashRoll = -40f;
    const float KnifeArmLength = 0.43f;                                         // 메시에서 손 가운데 ~ 팔꿈치
    // 손 안의 칼(팔 메시 기준, GripCenter에서 잰 u·v·w): 손잡이 축은 손가락을 가로지르는 방향(k), 날은 엄지 쪽으로 나가고 날 끝은 손가락 쪽(f)을 본다.
    // 칼 모델은 가드가 원점, 손잡이가 −Y로 13cm, 날이 +Y로 16.5cm, 날 쪽이 +X다(프리팹을 그대로 놓았을 때).
    static readonly Vector3 KnifeGripAt = new Vector3(-0.085f, -0.085f, -0.064f);   // 가드의 자리(u, v, w)
    const float KnifeInHandScale = 1.25f;                                          // 큰 장갑 손에 맞춘 크기
    const float KnifeCant = -35f;                 // 손잡이를 손바닥에 비스듬히(손잡이 가운데를 중심으로 손등 축 둘레로 돌린다 — 날이 손가락 쪽으로 기운다)
    const float KnifeHandleMiddle = -0.065f;      // 칼 모델에서 손잡이 가운데(가드에서 −Y로)

    // 손과 팔꿈치의 자리(카메라 기준), 팔 축 둘레로 돌린 각도 → 칼 모습 뿌리(팔꿈치)의 자리와 방향(총 자리 기준).
    // 팔 길이는 제자리 자세의 길이로 맞춘다(팔꿈치를 손에서 그만큼 떨어진 곳에 둔다).
    static void KnifePose(Vector3 hand, Vector3 elbowToward, float roll, out Vector3 position, out Quaternion rotation)
    {
        var forearm = (hand - elbowToward).normalized * (KnifeHandAt - KnifeElbowAt).magnitude;
        position = (hand - forearm - GunViewPosition) / GunViewScale;
        rotation = Quaternion.LookRotation(forearm, Vector3.up) * Quaternion.AngleAxis(roll, Vector3.forward);
    }

    static GameObject BuildKnifeView()
    {
        EnsureFolder("Assets/Game/Prefabs/Views");
        var root = new GameObject("KnifeView");
        KnifePose(KnifeHandAt, KnifeElbowAt, KnifeArmRoll, out Vector3 restPosition, out Quaternion restRotation);
        root.transform.localPosition = restPosition;
        root.transform.localRotation = restRotation;
        root.transform.localScale = Vector3.one * ((KnifeHandAt - KnifeElbowAt).magnitude / KnifeArmLength / GunViewScale);
        var positions = new Vector3[KnifeSwingSamples];
        var rotations = new Quaternion[KnifeSwingSamples];
        for (int i = 0; i < KnifeSwingSamples; i++)
        {
            float t = i / (KnifeSwingSamples - 1f);
            Vector3 hand, elbow;
            float roll;
            if (t < KnifeDrawUntil)
            {
                float s = Mathf.SmoothStep(0f, 1f, t / KnifeDrawUntil);
                hand = Vector3.Lerp(KnifeHandAt, KnifeDrawHand, s);
                elbow = Vector3.Lerp(KnifeElbowAt, KnifeDrawElbow, s);
                roll = Mathf.Lerp(KnifeArmRoll, KnifeDrawRoll, s);
            }
            else if (t < KnifeSlashUntil)
            {
                float s = Mathf.SmoothStep(0f, 1f, (t - KnifeDrawUntil) / (KnifeSlashUntil - KnifeDrawUntil));
                hand = Vector3.Lerp(Vector3.Lerp(KnifeDrawHand, KnifeSlashVia, s), Vector3.Lerp(KnifeSlashVia, KnifeSlashHand, s), s);
                elbow = Vector3.Lerp(KnifeDrawElbow, KnifeSlashElbow, s);
                roll = Mathf.Lerp(KnifeDrawRoll, KnifeSlashRoll, s);
            }
            else
            {
                float s = Mathf.SmoothStep(0f, 1f, (t - KnifeSlashUntil) / (1f - KnifeSlashUntil));
                hand = Vector3.Lerp(KnifeSlashHand, KnifeHandAt, s);
                elbow = Vector3.Lerp(KnifeSlashElbow, KnifeElbowAt, s);
                roll = Mathf.Lerp(KnifeSlashRoll, KnifeArmRoll, s);
            }
            KnifePose(hand, elbow, roll, out positions[i], out rotations[i]);
        }
        root.AddComponent<SwingPath>().Set(KnifeSwingSeconds, positions, rotations);

        var arm = new GameObject("Arm");
        arm.transform.SetParent(root.transform, false);
        arm.transform.localPosition = new Vector3(0f, 0f, KnifeArmLength);       // 메시의 원점은 손 가운데, 팔꿈치는 −Z 쪽
        arm.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MarineArmFolder + "/MarineArmRight.asset");
        var armRenderer = arm.AddComponent<MeshRenderer>();
        armRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MarineArmFolder + "/MarineArm.mat");
        armRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        GripAxes(out Vector3 f, out Vector3 n, out Vector3 k);
        var knife = new GameObject("Knife");
        knife.transform.SetParent(arm.transform, false);
        var straight = Quaternion.LookRotation(-n, -k);                          // 칼의 +Y(날)가 −k, +X(날 쪽)가 f
        var cant = Quaternion.AngleAxis(KnifeCant, Vector3.forward);
        var pivot = new Vector3(0f, KnifeHandleMiddle, 0f);
        knife.transform.localRotation = straight * cant;
        knife.transform.localPosition = GripCenter + f * KnifeGripAt.x + k * KnifeGripAt.y + n * KnifeGripAt.z
            + straight * ((pivot - cant * pivot) * KnifeInHandScale);
        knife.transform.localScale = Vector3.one * KnifeInHandScale;
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(KnifeModelPath), knife.transform);
        model.name = "Model";                                                    // 모델 뿌리의 크기(0.01)와 회전은 그대로 둔다
        model.transform.localPosition = Vector3.zero;
        // 재질은 AssetImport.MakeKnifeMaterial이 만든 1024 압축 텍스처의 URP Lit(.glb 안의 2048 무압축 재질 대신 — 앱 크기).
        var knifeMaterial = AssetDatabase.LoadAssetAtPath<Material>(KnifeMaterialPath);
        if (knifeMaterial == null) throw new System.InvalidOperationException("칼 재질이 없다: AssetImport.MakeKnifeMaterial을 먼저 돌린다");
        foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial = knifeMaterial;
        }
        root.SetActive(false);   // 보기 모델은 WeaponViews가 켠다
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, KnifeViewPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // 팔 모델(6단계, 2026-12-18 교체): Grab3D "Space Marine"(CC0, 만든 이가 AI 도구 Meshy로 만들었다고 밝힘)의 오른팔.
    // 원본(리그 판 FBX 22MB, https://grab3d.com/dl/space-marine-rigged/space-marine-rigged.fbx)은 git에 넣지 않고
    // Assets/_Import/Marine/에 받아 둔 뒤 이 함수로 팔(위팔·아래팔·손 뼈가 주로 움직이는 삼각형)만 떼어 굳은 메시로 저장한다.
    // 원본에 손가락 뼈가 없고 손가락이 펴져 있어, 손가락을 접어 칼을 쥔 오른팔(MarineArmRight, 4번 키)로 쓴다.
    // (주먹 F에도 팔을 썼으나 2026-12-20에 없앴다 — 총을 들면 총으로, 칼을 들면 칼로 때린다.)
    // 메시의 원점은 손 가운데, +Z는 팔꿈치 → 손 방향이다. 재질: 색·노멀 그림 + 금속·매끈함 그림(원본의 금속·거칠기를 합침).
    const string MarineSourcePath = "Assets/_Import/Marine/space-marine-rigged.fbx";
    const string MarineSourceTextures = "Assets/_Import/Marine/Textures/space-marine-rigged_";
    const string MarineArmFolder = "Assets/Game/Art/Models/MarineArm";
    // 눈 바로 앞이라 눈 옆의 빛(View Light)을 아주 세게 받는다. 반사광(주변 반사·하이라이트)을 켜 두면 색과 상관없이 회색으로 바래므로 끄고,
    // 색을 낮춰 밝은 수송선과 어두운 구역 모두에서 검은 장갑·옅은 회색 갑옷으로 보이게 한다(두 곳의 캡처를 보며 맞춘 값).
    static readonly Color MarineArmTint = new Color(0.19f, 0.2f, 0.22f);

    public static string BuildMarineArm()
    {
        EnsureFolder(MarineArmFolder);
        var temp = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MarineSourcePath));
        try
        {
            string knife = BuildArmMesh(temp, "Right", "MarineArmRight", KnifeGripShape);
            MarineArmMaterial();
            AssetDatabase.SaveAssets();
            return knife;
        }
        finally
        {
            Object.DestroyImmediate(temp);
        }
    }

    // 원본의 한쪽 팔(side = "Left" / "Right")을 굳은 메시로 저장한다. 원점은 손 가운데, +Z는 팔꿈치 → 손.
    // shape를 주면 그 모양으로 손가락을 접는다.
    static string BuildArmMesh(GameObject temp, string side, string meshName, HandShape shape = null)
    {
        {
            var skin = temp.GetComponentInChildren<SkinnedMeshRenderer>();
            var source = skin.sharedMesh;
            var keepBones = new HashSet<int>();
            Transform elbow = null, hand = null;
            for (int i = 0; i < skin.bones.Length; i++)
            {
                string name = skin.bones[i].name;
                if (name == side + "Arm" || name == side + "ForeArm" || name == side + "Hand") keepBones.Add(i);
                if (name == side + "ForeArm") elbow = skin.bones[i];
                if (name == side + "Hand") hand = skin.bones[i];
            }
            int handBone = System.Array.IndexOf(skin.bones, hand);
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            var toWorld = skin.transform.localToWorldMatrix;
            var bakedVerts = baked.vertices;
            var bakedNormals = baked.normals;
            var bakedTangents = baked.tangents;
            var uvs = source.uv;
            var weights = source.boneWeights;
            int Dominant(int v) => weights[v].boneIndex0;   // Unity는 무게가 큰 순서로 넣는다

            // 주먹 가운데 = 손 뼈가 주로 움직이는 점들의 평균
            var fist = Vector3.zero;
            int handCount = 0;
            for (int v = 0; v < bakedVerts.Length; v++)
                if (Dominant(v) == handBone) { fist += toWorld.MultiplyPoint3x4(bakedVerts[v]); handCount++; }
            fist /= Mathf.Max(1, handCount);
            var axis = (fist - elbow.position).normalized;
            var frame = Quaternion.Inverse(Quaternion.LookRotation(axis, Vector3.forward));

            var map = new Dictionary<int, int>();
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var newUvs = new List<Vector2>();
            var isHand = new List<bool>();
            var tris = new List<int>();
            var sourceTris = source.triangles;
            int Map(int v)
            {
                if (map.TryGetValue(v, out int at)) return at;
                at = verts.Count;
                map[v] = at;
                isHand.Add(Dominant(v) == handBone);
                verts.Add(frame * (toWorld.MultiplyPoint3x4(bakedVerts[v]) - fist));
                normals.Add(frame * toWorld.MultiplyVector(bakedNormals[v]).normalized);
                var t = bakedTangents.Length > v ? bakedTangents[v] : new Vector4(1f, 0f, 0f, 1f);
                var tw = frame * toWorld.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized;
                tangents.Add(new Vector4(tw.x, tw.y, tw.z, t.w));
                newUvs.Add(uvs[v]);
                return at;
            }
            for (int i = 0; i < sourceTris.Length; i += 3)
            {
                int a = sourceTris[i], b = sourceTris[i + 1], c = sourceTris[i + 2];
                if (!keepBones.Contains(Dominant(a)) || !keepBones.Contains(Dominant(b)) || !keepBones.Contains(Dominant(c))) continue;
                tris.Add(Map(a)); tris.Add(Map(b)); tris.Add(Map(c));
            }
            string gripLog = shape != null ? " | " + CurlFingers(verts, normals, tangents, isHand, tris, shape) : "";
            // 이미 있는 메시 자산이면 그 안을 비우고 다시 채운다(프리팹이 가리키는 메시의 번호가 바뀌지 않게).
            string meshPath = MarineArmFolder + "/" + meshName + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            bool created = mesh == null;
            if (created) mesh = new Mesh();
            mesh.Clear();
            mesh.name = meshName;
            mesh.indexFormat = verts.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, newUvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            Object.DestroyImmediate(baked);
            if (created) AssetDatabase.CreateAsset(mesh, meshPath);
            else EditorUtility.SetDirty(mesh);
            return $"{meshName}: 꼭짓점 {verts.Count}, 삼각형 {tris.Count / 3}, 크기 {mesh.bounds.size}, 손-팔꿈치 {Vector3.Distance(fist, elbow.position):0.00}m{gripLog}";
        }
    }

    // 쥔 손 만들기: 원본에 손가락 뼈가 없고 손가락이 거의 펴져 있어, 네 손가락을 한 덩어리로 보고 관절 세 곳에서 손바닥 쪽으로 접고,
    // 엄지는 끝마디 쪽을 검지 앞으로 접어 얹는다.
    // 아래 방향·자리 값은 오른팔 메시(원점 = 손 가운데, +Z = 팔꿈치 → 손)의 손 점들을 내보내 잰 것이다(2026-12-19):
    // 손가락 방향 f, 손등 방향 n(손가락 끝 쪽 점들이 가장 얇게 퍼진 방향), 가로 방향 k = n × f(검지 → 새끼 쪽), 손가락 끝 쪽 점들의 가운데 GripCenter.
    // GripCenter에서 잰 자리(u = f 쪽, v = k 쪽, w = n 쪽)로: 손등 마디 u −0.095, 가운데 마디 −0.04, 끝 마디 −0.005, 가운뎃손가락 끝 +0.04.
    // 엄지는 검지 옆 아래에 손가락과 나란히 있다(끝이 u −0.006). u −0.062보다 앞은 검지와 떨어져 있고(메시가 이어진 모양으로 고른다),
    // 그 뒤는 검지 옆면에 붙어 있어 메시를 따라 가까운 쪽으로 가른다. 손가락이 접혀 내려가면 그 붙은 자리가 벌어지므로
    // 엄지와 손가락에 걸친 삼각형은 지운다(뾰족하게 늘어나지 않게).
    static readonly Vector3 GripCenter = new Vector3(-0.0248f, -0.0079f, 0.0688f);
    static readonly Vector3 GripFingerDir = new Vector3(-0.604f, -0.369f, 0.707f);
    static readonly Vector3 GripBackDir = new Vector3(0.474f, 0.547f, 0.690f);
    static readonly float[] GripJointAt = { -0.095f, -0.04f, -0.005f };
    static readonly float[] GripJointBlend = { 0.014f, 0.012f, 0.009f };   // 관절마다 앞뒤로 이만큼에 걸쳐 부드럽게 접는다
    const float GripInnerLimit = 0.018f;                                   // 접히는 안쪽으로 이보다 깊은 살은 눌러 준다(뒤집히지 않게)
    // 손등의 보호판과 마디 장식은 손가락 살보다 바깥에 떠 있다. 손등 마디에서 살과 똑같이 접으면 보호판이 마디 위로 늘어나 찢어지므로,
    // 바깥으로 뜬 만큼(GripLagFrom ~ GripLagFull) 접히기 시작하는 자리를 뒤로 미룬다(0 ~ GripLag). 미룸은 u GripLagEnd에서 0이 된다.
    const float GripLagFrom = 0.010f, GripLagFull = 0.024f, GripLag = 0.032f;
    const float GripLagStart = -0.09f, GripLagEnd = -0.055f;
    // 손바닥 살(손가락이 갈라지는 곳보다 뒤에 있는, 접히는 안쪽으로 깊은 점)은 주먹을 쥐어도 접히지 않는다.
    // 접히는 손가락과의 경계는 접힌 손가락 밑에 숨으므로 거기에 걸친 삼각형은 지운다.
    const float GripPadDepth = 0.020f, GripPadEnd = -0.072f;
    const float GripThumbFreeFrom = -0.062f;                               // 엄지가 검지와 떨어져 있는 구간의 시작(u)
    static readonly float[] GripThumbJointAt = { 0f };

    // 손 모양: 손가락 관절 세 곳의 각도, 엄지를 접는 관절의 자리(u, v, w)·각도(검지 쪽으로)·부드럽게 접는 폭.
    sealed class HandShape
    {
        public float[] FingerDegrees;
        public Vector3 ThumbJoint;
        public float ThumbDegrees, ThumbBlend;
    }
    // 칼을 쥔 손: 손잡이(반지름 1.5cm쯤)를 감는다.
    static readonly HandShape KnifeGripShape = new HandShape
        { FingerDegrees = new[] { 60f, 40f, 75f }, ThumbJoint = new Vector3(-0.042f, -0.058f, -0.035f), ThumbDegrees = 105f, ThumbBlend = 0.010f };
    const float GripThumbInnerLimit = 0.011f;

    // 손의 세 방향(메시 기준): f = 손가락, n = 손등, k = 검지 → 새끼.
    static void GripAxes(out Vector3 f, out Vector3 n, out Vector3 k)
    {
        n = GripBackDir.normalized;
        f = (GripFingerDir - n * Vector3.Dot(GripFingerDir, n)).normalized;
        k = Vector3.Cross(n, f);
    }

    static string CurlFingers(List<Vector3> verts, List<Vector3> normals, List<Vector4> tangents, List<bool> isHand, List<int> tris, HandShape shape)
    {
        GripAxes(out Vector3 f, out Vector3 n, out Vector3 k);
        float U(int i) => Vector3.Dot(verts[i] - GripCenter, f);
        float V(int i) => Vector3.Dot(verts[i] - GripCenter, k);

        // 엄지의 떨어진 구간: 엄지 끝(검지 바깥쪽에서 가장 앞의 점)에서 메시를 따라 이어진 점들. 같은 자리의 겹친 점(그림 이음매)은 하나로 본다.
        var weld = new Dictionary<Vector3Int, int>();
        var group = new int[verts.Count];
        for (int i = 0; i < verts.Count; i++)
        {
            var key = Vector3Int.RoundToInt(verts[i] * 20000f);
            if (!weld.TryGetValue(key, out int g)) { g = weld.Count; weld[key] = g; }
            group[i] = g;
        }
        var free = new bool[weld.Count];
        for (int i = 0; i < verts.Count; i++)
            if (isHand[i] && U(i) > GripThumbFreeFrom) free[group[i]] = true;
        var next = new List<int>[weld.Count];
        for (int t = 0; t < tris.Count; t += 3)
            for (int e = 0; e < 3; e++)
            {
                int a = group[tris[t + e]], b = group[tris[t + (e + 1) % 3]];
                if (!free[a] || !free[b]) continue;
                (next[a] ??= new List<int>()).Add(b);
                (next[b] ??= new List<int>()).Add(a);
            }
        int seed = -1;
        float best = float.MinValue;
        for (int i = 0; i < verts.Count; i++)
            if (isHand[i] && V(i) < -0.05f && U(i) > best) { best = U(i); seed = i; }
        var thumbFree = new bool[weld.Count];
        var queue = new Queue<int>();
        queue.Enqueue(group[seed]);
        thumbFree[group[seed]] = true;
        while (queue.Count > 0)
        {
            int g = queue.Dequeue();
            if (next[g] == null) continue;
            foreach (int other in next[g])
                if (!thumbFree[other]) { thumbFree[other] = true; queue.Enqueue(other); }
        }
        // 엄지가 검지 옆면에 붙어 있는 구간(접히기 시작하는 곳 ~ GripThumbFreeFrom): 메시를 따라 엄지의 떨어진 구간과 손가락 중
        // 어느 쪽에 더 가까운지로 가른다(두 쪽에서 한 칸씩 번져 가며 먼저 닿은 쪽).
        float bendFrom = GripJointAt[0] - GripJointBlend[0];
        var zone = new bool[weld.Count];
        var label = new int[weld.Count];               // 0 = 아직, 1 = 엄지, 2 = 손가락
        var front = new Queue<int>();
        for (int i = 0; i < verts.Count; i++)
        {
            if (!isHand[i] || U(i) <= bendFrom) continue;
            int g = group[i];
            zone[g] = true;
            if (label[g] != 0 || U(i) <= GripThumbFreeFrom) continue;
            label[g] = thumbFree[g] ? 1 : 2;
            front.Enqueue(g);
        }
        var near = new List<int>[weld.Count];
        for (int t = 0; t < tris.Count; t += 3)
            for (int e = 0; e < 3; e++)
            {
                int a = group[tris[t + e]], b = group[tris[t + (e + 1) % 3]];
                if (!zone[a] || !zone[b]) continue;
                (near[a] ??= new List<int>()).Add(b);
                (near[b] ??= new List<int>()).Add(a);
            }
        while (front.Count > 0)
        {
            int g = front.Dequeue();
            if (near[g] == null) continue;
            foreach (int other in near[g])
                if (label[other] == 0) { label[other] = label[g]; front.Enqueue(other); }
        }
        var isThumb = new bool[verts.Count];
        for (int i = 0; i < verts.Count; i++)
            isThumb[i] = isHand[i] && label[group[i]] == 1;

        // 손가락과 함께 접히는 점: 손의 점 가운데 엄지도 손바닥 살도 아닌 것.
        var curls = new bool[verts.Count];
        for (int i = 0; i < verts.Count; i++)
            curls[i] = isHand[i] && !isThumb[i] && !(U(i) < GripPadEnd && Vector3.Dot(verts[i] - GripCenter, -n) > GripPadDepth);

        // 접기 전에: 접히는 점(접히기 시작하는 곳보다 앞)과 접히지 않는 손의 점(엄지, 손바닥 살)에 걸친 삼각형을 지운다.
        int cut = 0;
        for (int t = tris.Count - 3; t >= 0; t -= 3)
        {
            bool moving = false, still = false;
            for (int e = 0; e < 3; e++)
            {
                int i = tris[t + e];
                if (!isHand[i]) continue;
                if (!curls[i]) still = true;
                else if (U(i) > bendFrom) moving = true;
            }
            if (!moving || !still) continue;
            tris.RemoveRange(t, 3);
            cut++;
        }

        var thumbJoint = GripCenter + f * shape.ThumbJoint.x + k * shape.ThumbJoint.y + n * shape.ThumbJoint.z;
        int fingers = Bend(verts, normals, tangents, i => curls[i], GripCenter, f, -n,
            GripJointAt, shape.FingerDegrees, GripJointBlend, GripInnerLimit, lag: true);
        int thumb = Bend(verts, normals, tangents, i => isHand[i] && thumbFree[group[i]], thumbJoint, f, k,
            GripThumbJointAt, new[] { shape.ThumbDegrees }, new[] { shape.ThumbBlend }, GripThumbInnerLimit);
        return $"쥔 손: 접은 점 손가락 {fingers}, 엄지 {thumb}, 가른 삼각형 {cut}";
    }

    // 고른 점들을 along 방향으로 가며 관절마다 toward 쪽으로 접는다(가운데 선을 따라 접힌 각도와 자리를 미리 재 두고 옮긴다).
    // origin에서 along 쪽으로 잰 자리가 관절 자리, toward 쪽으로 잰 깊이가 접히는 안쪽이다. 나머지 한 방향은 그대로 둔다.
    static int Bend(List<Vector3> verts, List<Vector3> normals, List<Vector4> tangents, System.Func<int, bool> pick,
        Vector3 origin, Vector3 along, Vector3 toward, float[] jointAt, float[] jointDegrees, float[] jointBlend, float innerLimit,
        bool lag = false)
    {
        const float Step = 0.0005f;
        float start = jointAt[0] - jointBlend[0];
        int steps = Mathf.CeilToInt(0.25f / Step);
        var angleAt = new float[steps + 1];
        var forward = new float[steps + 1];            // along 쪽 자리
        var inward = new float[steps + 1];             // toward 쪽 자리
        forward[0] = start;
        for (int i = 0; i <= steps; i++)
        {
            float u = start + i * Step;
            float degrees = 0f;
            for (int j = 0; j < jointAt.Length; j++)
                degrees += jointDegrees[j] * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(jointAt[j] - jointBlend[j], jointAt[j] + jointBlend[j], u));
            angleAt[i] = degrees * Mathf.Deg2Rad;
            if (i == 0) continue;
            float mid = (angleAt[i] + angleAt[i - 1]) * 0.5f;
            forward[i] = forward[i - 1] + Mathf.Cos(mid) * Step;
            inward[i] = inward[i - 1] + Mathf.Sin(mid) * Step;
        }
        // 미리 고른다(옮기는 동안 고르는 기준이 바뀌지 않게).
        var picked = new List<int>();
        for (int i = 0; i < verts.Count; i++)
            if (pick(i) && Vector3.Dot(verts[i] - origin, along) > start) picked.Add(i);
        foreach (int i in picked)
        {
            var d = verts[i] - origin;
            float u = Vector3.Dot(d, along), depth = Vector3.Dot(d, toward);
            var rest = d - along * u - toward * depth;
            float bendAt = u;
            if (lag && depth < 0f)
                bendAt -= GripLag * Mathf.InverseLerp(GripLagFrom, GripLagFull, -depth)
                    * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(GripLagStart, GripLagEnd, u)));
            if (bendAt <= start) continue;
            int at = Mathf.Min(steps, Mathf.RoundToInt((bendAt - start) / Step));
            float angle = angleAt[at], sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
            // 안쪽 깊은 살: 접힌 만큼 눌러서 접히는 중심을 넘지 않게 한다.
            if (depth > innerLimit)
                depth = innerLimit + (depth - innerLimit) * Mathf.Lerp(1f, 0.08f, Mathf.Clamp01(angle / 0.6f));
            // 미룬 점은 가운데 선에서 미룬 만큼 뒤에 놓이므로, 그만큼 접힌 방향으로 다시 내보낸다(u가 이어지게).
            float slip = u - bendAt;
            verts[i] = origin + along * (forward[at] - depth * sin + slip * cos) + toward * (inward[at] + depth * cos + slip * sin) + rest;
            Vector3 Turn(Vector3 dir)
            {
                float a = Vector3.Dot(dir, along), b = Vector3.Dot(dir, toward);
                return dir + along * (a * cos - b * sin - a) + toward * (a * sin + b * cos - b);
            }
            normals[i] = Turn(normals[i]);
            var t = Turn(new Vector3(tangents[i].x, tangents[i].y, tangents[i].z));
            tangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w);
        }
        return picked.Count;
    }

    // 색·노멀 그림은 복사하고, 금속(R)·매끈함(A = 1 - 거칠기) 그림을 하나로 합쳐 URP Lit 재질을 만든다.
    static Material MarineArmMaterial()
    {
        string color = MarineArmFolder + "/MarineArm_Color.jpg";
        string normal = MarineArmFolder + "/MarineArm_Normal.jpg";
        string metal = MarineArmFolder + "/MarineArm_MetalSmooth.png";
        AssetDatabase.CopyAsset(MarineSourceTextures + "basecolor.jpg", color);
        AssetDatabase.CopyAsset(MarineSourceTextures + "normal.jpg", normal);
        var normalImporter = (TextureImporter)AssetImporter.GetAtPath(normal);
        normalImporter.textureType = TextureImporterType.NormalMap;
        normalImporter.SaveAndReimport();

        Texture2D Read(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = false;
            importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var rt = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(texture, rt);
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false, true);
            read.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            return read;
        }
        var metallic = Read(MarineSourceTextures + "metallic-roughness_metallic.jpg");
        var roughness = Read(MarineSourceTextures + "metallic-roughness_roughness.jpg");
        var a = metallic.GetPixels32();
        var r = roughness.GetPixels32();
        for (int i = 0; i < a.Length; i++) a[i] = new Color32(a[i].r, 0, 0, (byte)(255 - r[i].r));
        metallic.SetPixels32(a);
        System.IO.File.WriteAllBytes(metal, metallic.EncodeToPNG());
        Object.DestroyImmediate(metallic);
        Object.DestroyImmediate(roughness);
        AssetDatabase.ImportAsset(metal);
        var metalImporter = (TextureImporter)AssetImporter.GetAtPath(metal);
        metalImporter.sRGBTexture = false;
        metalImporter.SaveAndReimport();

        string path = MarineArmFolder + "/MarineArm.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(color));
        material.SetColor("_BaseColor", MarineArmTint);
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
        material.EnableKeyword("_NORMALMAP");
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(metal));
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.SetFloat("_Smoothness", 0.5f);
        material.SetFloat("_EnvironmentReflections", 0f);
        material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        material.SetFloat("_SpecularHighlights", 0f);
        material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(material);
        return material;
    }

    // 6단계에 더한 것을 지금 있는 플레이어 프리팹에 잇는다(프리팹 전체를 다시 만들지 않고): 수류탄 수치, 칼.
    // BuildPlayer도 같은 연결을 한다.
    public static string WireStage6()
    {
        var grenade = HandGrenadeAsset();
        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        var weapon = new SerializedObject(root.GetComponent<PlayerWeapon>());
        weapon.FindProperty("handGrenade").objectReferenceValue = grenade;
        weapon.FindProperty("knife").objectReferenceValue = KnifeAsset();
        weapon.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        return $"Stage 6 wiring: 수류탄 반경 {grenade.explosionRadius}, 피해 {grenade.explosionDamage}";
    }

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
        var grenadeSo = new SerializedObject(weapon);
        grenadeSo.FindProperty("handGrenade").objectReferenceValue = HandGrenadeAsset();
        grenadeSo.FindProperty("knife").objectReferenceValue = KnifeAsset();
        grenadeSo.ApplyModifiedPropertiesWithoutUndo();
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
        // 손에 든 총을 비추는 약한 빛(헬멧 등): 어두운 방에서도 총이 검은 그림자가 되지 않게. 닿는 거리 1.2m라 주로 총만 비추고
        // 벽에 바짝 붙으면 벽을 조금 밝힌다. 깜빡이지 않는다(3단계의 총구 빛 문제와 다름).
        var viewLight = new GameObject("View Light").AddComponent<Light>();
        viewLight.transform.SetParent(view.transform, false);
        viewLight.transform.localPosition = new Vector3(0.05f, 0.12f, 0.05f);
        viewLight.type = LightType.Point;
        viewLight.range = 1.2f;
        viewLight.intensity = 1.6f;
        viewLight.color = new Color(1f, 0.95f, 0.88f);
        viewLight.shadows = LightShadows.None;
        body.AddComponent<SoundHooks>();   // 사격·재장전·빈 탄창·근접·대시·피격 소리
        body.AddComponent<Footsteps>();    // 같은 오브젝트의 CharacterController로 걷는지 본다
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

        // 자기 몸은 총에 맞지 않게 한다.
        var weaponSo = new SerializedObject(weapon);
        weaponSo.FindProperty("hitMask").intValue = ~(1 << playerLayer);
        weaponSo.ApplyModifiedPropertiesWithoutUndo();

        EnsureFolder("Assets/Game/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(body, PlayerPrefabPath);
        Object.DestroyImmediate(body);
        AssetDatabase.SaveAssets();

        return "Player prefab: " + PlayerPrefabPath;
    }

    // 화면 오른쪽 아래의 총 자리. 손에 든 총 모델(WeaponViews)이 지금 무기를 따라 바뀌고, 총구 불꽃은 그 모델의 총구로 옮겨 붙는다.
    // 크기와 거리를 함께 절반으로 줄여(화면에는 같게 보인다) 총 끝이 플레이어 몸 반지름(0.4m) 안에 들어오게 했다.
    // 그래서 벽에 붙어도 총이 벽 속으로 파고들어 보이지 않는다.
    static void BuildGun(Transform view)
    {

        var gun = new GameObject("Gun").transform;
        gun.SetParent(view, false);
        gun.localPosition = GunViewPosition;
        gun.localScale = Vector3.one * GunViewScale;
        gun.gameObject.AddComponent<WeaponViews>();

        var muzzle = new GameObject("Muzzle");
        muzzle.transform.SetParent(gun, false);
        muzzle.transform.localPosition = new Vector3(0f, 0.02f, 0.37f);

        // 빛(Light)은 넣지 않는다. 총구에 두면 벽에 붙어 쏠 때 화면 가운데가 하얗게 날아가고 연사하면 화면 전체가
        // 초당 10번 번쩍이며(빛에 민감한 사람에게 위험한 빠르기), 눈 근처에 두면 총 옆면이 하얗게 번쩍인다.
        // 불꽃은 빛을 내지 않는 파티클(더하기 섞기)이라 주변을 비추지 않는다.
        var flash = muzzle.AddComponent<MuzzleFlash>();
        var so = new SerializedObject(flash);
        so.FindProperty("gun").objectReferenceValue = gun;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 달려드는 적의 프리팹: 높이 1m의 붉은 캡슐.
    public static string BuildChargerPrefab()
    {
        LoadOrCreate<EnemyTuning>(ChargerTuningPath);
        var material = ColoredMaterial(ChargerMaterialPath, new Color(0.85f, 0.2f, 0.15f));
        var root = NewEnemyRoot<EnemyCharger>("Charger", 1f, 0.4f);
        var body = EnemyPart(PrimitiveType.Capsule, "Body", root.transform, new Vector3(0f, 0.5f, 0f),
            new Vector3(0.8f, 0.5f, 0.8f), material);
        Eyes(root.transform, "Charger", new Vector3(0f, 0.72f, 0.34f), 0.14f, 0.15f, new Color(1f, 0.85f, 0.15f));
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
        Eyes(shape, "Spitter", new Vector3(0f, 1.5f, 0.44f), 0.16f, 0.16f, new Color(0.45f, 1f, 0.1f));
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
        Eyes(shape, "Brute", new Vector3(0f, 1.5f, 0.66f), 0.24f, 0.22f, new Color(1f, 0.5f, 0.05f));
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
        Eyes(shape, "Boss", new Vector3(0f, 3.3f, 1.7f), 0.32f, 0.34f, Color.white);
        FinishEnemy(root, material, parts, 4.9f);
        var voice = new SerializedObject(root.GetComponent<CreatureVoice>());
        voice.FindProperty("call").intValue = (int)SoundCue.BossRoar;
        voice.FindProperty("callEvery").vector2Value = new Vector2(8f, 14f);
        voice.ApplyModifiedPropertiesWithoutUndo();
        SaveEnemyPrefab(root, BossPrefabPath);
        return "Boss prefab: " + BossPrefabPath + (created ? " (tuning created)" : " (tuning kept)");
    }

    // 점액 탄: 빛나는 연두색 작은 공(충돌체 없음). 날아가는 길에 점액 방울 꼬리를 남긴다.
    static AcidGlob BuildAcidGlobPrefab()
    {
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "AcidGlob";
        Object.DestroyImmediate(ball.GetComponent<Collider>());
        ball.transform.localScale = Vector3.one * 0.25f;
        var renderer = ball.GetComponent<Renderer>();
        renderer.sharedMaterial = UnlitMaterial(AcidGlobMaterialPath, new Color(0.6f, 0.95f, 0.2f));
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var trail = NewParticles(ball.transform, "Trail", EffectMaterial("FxDrop", "SoftDot", false), 1f);
        var trailMain = trail.main;
        trailMain.loop = true;
        trailMain.playOnAwake = true;
        trailMain.scalingMode = ParticleSystemScalingMode.Local;   // 공의 작은 크기(0.25)를 따르지 않는다
        trailMain.startLifetime = Range(0.25f, 0.4f);
        trailMain.startSpeed = Range(0f, 0.3f);
        trailMain.startSize = Range(0.06f, 0.14f);
        trailMain.startColor = new Color(0.6f, 0.95f, 0.2f, 0.9f);
        var trailEmission = trail.emission;
        trailEmission.rateOverDistance = 14f;
        var trailShape = trail.shape;
        trailShape.shapeType = ParticleSystemShapeType.Sphere;
        trailShape.radius = 0.05f;
        Grow(trail, 1f, 0.2f);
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
    const float EyeGlow = 1.8f;   // 눈의 밝기 배수(1보다 커야 빛 번짐에 걸린다). 캡처를 보고 맞춘 값

    // 빛나는 눈 둘(6단계: 어두운 방에서도 적의 위치가 보이게). 머리 앞쪽(+Z)에 작은 구를 놓는다.
    // 조명이 아니라 빛나는 재질만 쓰고(성능), 충돌체·그림자가 없고, 맞았을 때 번쩍이는 대상에도 넣지 않는다.
    // 색은 방의 조명색(붉은 비상등, 청록·보라 둥지 빛)과 구별되게 종류마다 다르다. 진짜 적 모델을 넣을 때 다시 붙인다.
    static void Eyes(Transform parent, string enemy, Vector3 center, float halfSpacing, float size, Color color)
    {
        string path = "Assets/Game/Materials/Eye" + enemy + ".mat";
        var material = UnlitMaterial(path, color * EyeGlow);
        material.color = color * EyeGlow;
        EditorUtility.SetDirty(material);
        foreach (float side in new[] { -1f, 1f })
        {
            var eye = EnemyPart(PrimitiveType.Sphere, side < 0f ? "Eye Left" : "Eye Right", parent,
                center + new Vector3(side * halfSpacing, 0f, 0f), Vector3.one * size, material);
            eye.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            eye.receiveShadows = false;
        }
    }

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
        root.AddComponent<CreatureVoice>();   // 신음·비명·울음(보스는 BuildBossPrefab이 포효로 바꾼다)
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

    // 바닥에 떨어지는 탄약의 프리팹: 국방색 탄약 상자. 노란 띠가 빛나고, 열린 위로 총알 머리가 두 줄로 보인다.
    // 2026-12-20 Jay와 꼬마: 전의 모양(회색 받침에 노란 고리, 소품 키트의 Prop_Clamp)은 무엇인지 알 수 없어 샘플로 알았다 — 총알이 바로 보이게 한다.
    // 기본 도형으로 만들어 메시 하나(재질 다섯)로 합친다. 줍는 범위(0.4m 상자)는 전과 같다.
    const string AmmoBoxFolder = "Assets/Game/Art/Models/AmmoBox";
    const float AmmoBoxScale = 1.2f;       // 상자의 크기: 0.6 × 0.34 × 0.36m(총알 끝까지 0.53m)
    const float AmmoBoxDrop = 0.29f;       // 줍는 범위의 가운데(바닥 위 0.3m)에서 상자 바닥까지

    public static string BuildAmmoPickupPrefab()
    {
        EnsureFolder(AmmoBoxFolder);
        var olive = PickupMaterial("AmmoBoxBody", new Color(0.33f, 0.42f, 0.2f), new Color(0.05f, 0.07f, 0.03f), 0.1f);
        var tray = PickupMaterial("AmmoBoxTray", new Color(0.1f, 0.11f, 0.12f), Color.black, 0.4f);
        var brass = PickupMaterial("AmmoBrass", new Color(0.85f, 0.62f, 0.18f), new Color(0.9f, 0.6f, 0.1f), 0.6f);
        var copper = PickupMaterial("AmmoCopper", new Color(0.9f, 0.5f, 0.2f), new Color(0.75f, 0.32f, 0.08f), 0.6f);
        var band = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Materials/Props/AmmoGlow.mat");   // 전의 탄약 표시와 같은 노란 빛
        if (band == null) throw new System.InvalidOperationException("AmmoGlow 재질이 없다(AssetImport.ConfigureMaterials)");
        var materials = new[] { olive, band, tray, brass, copper };

        var shape = new GameObject("AmmoBoxShape");
        Part(shape.transform, PrimitiveType.Cube, new Vector3(0f, 0.14f, 0f), new Vector3(0.5f, 0.28f, 0.3f), olive);
        Part(shape.transform, PrimitiveType.Cube, new Vector3(0f, 0.2f, 0f), new Vector3(0.51f, 0.05f, 0.31f), band);
        Part(shape.transform, PrimitiveType.Cube, new Vector3(0f, 0.285f, 0f), new Vector3(0.44f, 0.02f, 0.24f), tray);
        for (int i = 0; i < 5; i++)
            for (int j = 0; j < 2; j++)
            {
                var at = new Vector3(-0.16f + i * 0.08f, 0.18f, -0.05f + j * 0.1f);   // 총알의 밑(상자 안). 길이 0.26, 반지름 0.03
                Part(shape.transform, PrimitiveType.Cylinder, at + new Vector3(0f, 0.086f, 0f), new Vector3(0.06f, 0.081f, 0.06f), brass);
                Part(shape.transform, PrimitiveType.Capsule, at + new Vector3(0f, 0.182f, 0f), new Vector3(0.051f, 0.078f, 0.051f), copper);
            }
        var mesh = CombinedMesh(AmmoBoxFolder + "/AmmoBox.asset", shape.transform, materials);
        Object.DestroyImmediate(shape);

        var box = new GameObject("AmmoPickup");
        box.transform.localScale = Vector3.one * 0.4f;
        box.AddComponent<BoxCollider>().isTrigger = true;     // 0.4m 감지 상자(예전 상자와 같은 크기)
        box.AddComponent<Rigidbody>().isKinematic = true;   // 플레이어가 닿았을 때 트리거 알림이 오게 한다
        var look = new GameObject("Look");
        look.transform.SetParent(box.transform, false);
        look.transform.localPosition = new Vector3(0f, -AmmoBoxDrop / 0.4f, 0f);
        look.transform.localScale = Vector3.one * (AmmoBoxScale / 0.4f);
        look.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = look.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        box.AddComponent<AmmoPickup>();
        EnsureFolder("Assets/Game/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(box, AmmoPickupPrefabPath);
        Object.DestroyImmediate(box);
        AssetDatabase.SaveAssets();
        return "AmmoPickup prefab: " + AmmoPickupPrefabPath;
    }

    // 탄약 상자의 재질(URP Lit). 이미 있으면 값만 고친다. glow가 검정이 아니면 스스로 빛난다(어두운 구역에서도 보이게).
    static Material PickupMaterial(string name, Color color, Color glow, float metallic)
    {
        string path = AmmoBoxFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new System.InvalidOperationException("URP Lit 셰이더를 찾지 못했다");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", 0.55f);
        bool glows = glow.maxColorComponent > 0f;
        if (glows) material.EnableKeyword("_EMISSION");
        else material.DisableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", glow);
        material.globalIlluminationFlags = glows ? MaterialGlobalIlluminationFlags.None : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        EditorUtility.SetDirty(material);
        return material;
    }

    // 기본 도형 하나를 부모 아래에 놓는다(충돌체 없음). 메시를 합치기 전의 모양을 잡는 데 쓴다.
    static void Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
    }

    // root 아래 도형들을 메시 하나로 합쳐 path에 둔다. 재질마다 묶음(서브메시) 하나, 순서는 materials와 같다.
    // 이미 있는 자산이면 내용만 바꾼다(프리팹이 가리키는 것이 끊기지 않게).
    static Mesh CombinedMesh(string path, Transform root, Material[] materials)
    {
        var groups = new CombineInstance[materials.Length];
        for (int slot = 0; slot < materials.Length; slot++)
        {
            var parts = new List<CombineInstance>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                if (filter.GetComponent<Renderer>().sharedMaterial == materials[slot])
                    parts.Add(new CombineInstance { mesh = filter.sharedMesh, transform = root.worldToLocalMatrix * filter.transform.localToWorldMatrix });
            var group = new Mesh();
            group.CombineMeshes(parts.ToArray(), true, true);
            groups[slot] = new CombineInstance { mesh = group, transform = Matrix4x4.identity };
        }
        var combined = new Mesh();
        combined.CombineMeshes(groups, false, true);
        foreach (var group in groups) Object.DestroyImmediate(group.mesh);
        combined.RecalculateBounds();
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            combined.name = System.IO.Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(combined, path);
            return combined;
        }
        string name = mesh.name;
        EditorUtility.CopySerialized(combined, mesh);
        mesh.name = name;
        Object.DestroyImmediate(combined);
        EditorUtility.SetDirty(mesh);
        return mesh;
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
        Model(root.transform, "Prop_Chest", new Vector3(0.9f, 0f, 0.2f), 15f, 0.6f);   // 뚜껑이 열린 상자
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

        Model(root.transform, "Prop_ItemHolder", Vector3.zero, 25f, 0.6f);   // 하늘색 빛 그림이 뜬 받침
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
            shotgun.damage = 17;
            shotgun.pelletCount = 16;
            shotgun.spreadDegrees = 10f;
            shotgun.shotsPerSecond = 1.25f;
            shotgun.range = 60f;
            shotgun.magazineSize = 6;
            shotgun.startReserve = 18;
            shotgun.reserveMax = 36;
            shotgun.reloadSeconds = 1.6f;
            shotgun.pickupAmount = 2;
            shotgun.muzzleScale = 1.8f;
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
            launcher.muzzleScale = 1.4f;
        }
        launcher.grenadePrefab = grenade;   // 프리팹은 다시 만들 수 있으므로 연결은 늘 새로 한다
        EditorUtility.SetDirty(launcher);
        AssetDatabase.SaveAssets();
        return "Weapon tunings: " + ShotgunTuningPath + (created ? " (created)" : " (kept)")
             + ", " + LauncherTuningPath + (launcherCreated ? " (created)" : " (kept)");
    }

    // 유탄: 작은 어두운 공(충돌체 없음). 터질 때의 효과는 Explosion이 낸다.
    static Grenade BuildGrenadePrefab()
    {
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Grenade";
        Object.DestroyImmediate(ball.GetComponent<Collider>());
        ball.transform.localScale = Vector3.one * 0.18f;
        ball.GetComponent<Renderer>().sharedMaterial = ColoredMaterial(GrenadeMaterialPath, new Color(0.25f, 0.3f, 0.2f));
        ball.AddComponent<Grenade>();
        EnsureFolder("Assets/Game/Prefabs");
        var prefab = PrefabUtility.SaveAsPrefabAsset(ball, GrenadePrefabPath);
        Object.DestroyImmediate(ball);
        return prefab.GetComponent<Grenade>();
    }

    // 부품(프리팹·수치 자산·글꼴)을 모두 다시 만든다. 장면 조립은 RunBuilder, 구역은 ZoneBuilder가 한다.
    public static string BuildAll()
    {
        BuildHudFont();
        BuildEffects();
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

    // 처치하면 얻는 샘플(3단계). 떼 생물은 기본값 1.
    const int SpitterSamples = 2;
    const int BruteSamples = 5;
    const int ZoneClearSamples = 15;   // 구역을 정리할 때(5단계 첫 조정: 5 → 15. 앞 구역에서 끝나는 판도 해금을 살 수 있게)

    // 이미 있는 적·구역 수치 자산에 샘플 값을 넣는다(3단계 전에 만든 자산용, 5단계 구역 정리 값). 새로 만들 때는 위의 빌더가 넣는다.
    public static string SetSampleValues()
    {
        var spitter = AssetDatabase.LoadAssetAtPath<SpitterTuning>(SpitterTuningPath);
        var brute = AssetDatabase.LoadAssetAtPath<BruteTuning>(BruteTuningPath);
        spitter.sampleValue = SpitterSamples;
        brute.sampleValue = BruteSamples;
        var encounter = AssetDatabase.LoadAssetAtPath<EncounterTuning>(EncounterTuningPath);
        encounter.zoneClearSamples = ZoneClearSamples;
        EditorUtility.SetDirty(spitter);
        EditorUtility.SetDirty(brute);
        EditorUtility.SetDirty(encounter);
        AssetDatabase.SaveAssets();
        var charger = AssetDatabase.LoadAssetAtPath<EnemyTuning>(ChargerTuningPath);
        return $"샘플: 떼 {charger.sampleValue}, 점액 {spitter.sampleValue}, 큰 것 {brute.sampleValue}, 구역 {encounter.zoneClearSamples}";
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


    // ── 효과(4단계): 파티클 프리팹 8종(Art/Effects). 판 장면의 Effects가 종류별로 풀에 꺼내 쓴다 ──
    // 재질은 URP Particles/Unlit: 불꽃·불똥은 더하기 섞기(밝게 겹침), 방울·연기는 알파 섞기. 텍스처는 AssetImport.MakeEffectTextures.
    // 효과의 앞(+Z)이 맞은 면의 바깥쪽(또는 총구 방향)이다.
    const string EffectsFolder = "Assets/Game/Art/Effects";

    public static string BuildEffects()
    {
        EnsureFolder(EffectsFolder);
        var glow = EffectMaterial("FxGlow", "SoftDot", true);
        var drop = EffectMaterial("FxDrop", "SoftDot", false);
        var smoke = EffectMaterial("FxSmoke", "Smoke", false);
        var flashLight = FlashLightPrefab();

        // 총구: 짧은 노란 불꽃 6개와 가운데 섬광 하나(0.07초).
        var muzzle = NewParticles(null, "Muzzle", glow, 0.08f);
        Shape(muzzle, 14f, 0.005f);
        Main(muzzle, Range(0.04f, 0.07f), Range(0.3f, 1.2f), Range(0.05f, 0.1f), new Color(1f, 0.82f, 0.5f));
        Burst(muzzle, 6);
        Grow(muzzle, 1f, 0.3f);
        var core = NewParticles(muzzle.transform, "Core", glow, 0.08f);
        Main(core, Range(0.04f, 0.05f), Range(0f, 0f), Range(0.09f, 0.12f), new Color(1f, 0.95f, 0.8f));
        Burst(core, 1);
        Save(EffectKind.Muzzle, muzzle);

        // 벽·바닥에 맞음: 튀는 불똥 8개(늘어난 모양, 떨어짐)와 먼지 3개.
        var spark = NewParticles(null, "Spark", glow, 0.3f);
        Shape(spark, 40f, 0.02f);
        Main(spark, Range(0.12f, 0.3f), Range(3f, 7f), Range(0.02f, 0.045f), new Color(1f, 0.75f, 0.35f), gravity: 1.2f);
        Burst(spark, 8);
        Stretch(spark, 0.03f);
        var dust = NewParticles(spark.transform, "Dust", smoke, 0.7f);
        Shape(dust, 35f, 0.05f);
        Main(dust, Range(0.4f, 0.7f), Range(0.3f, 1.2f), Range(0.15f, 0.35f), new Color(0.55f, 0.53f, 0.5f, 0.45f));
        Burst(dust, 3);
        Grow(dust, 0.7f, 1.4f);
        Fade(dust);
        Save(EffectKind.Spark, spark);

        // 적에 맞음: 청록 체액 방울 10개(떨어짐)와 옅은 안개 2개.
        var goo = NewParticles(null, "Goo", drop, 0.5f);
        Shape(goo, 45f, 0.03f);
        Main(goo, Range(0.25f, 0.5f), Range(1.5f, 4.5f), Range(0.04f, 0.1f), new Color(0.25f, 0.95f, 0.8f), gravity: 2.5f);
        var gooMain = goo.main;
        gooMain.startColor = new ParticleSystem.MinMaxGradient(new Color(0.1f, 0.6f, 0.5f), new Color(0.35f, 1f, 0.85f));
        Burst(goo, 10);
        var mist = NewParticles(goo.transform, "Mist", smoke, 0.35f);
        Shape(mist, 30f, 0.03f);
        Main(mist, Range(0.25f, 0.35f), Range(0.3f, 0.8f), Range(0.25f, 0.4f), new Color(0.2f, 0.8f, 0.7f, 0.35f));
        Burst(mist, 2);
        Fade(mist);
        Save(EffectKind.Goo, goo);

        // 폭발: 불덩이 20개, 오르는 검은 연기 10개, 불똥 20개, 잠깐 주변을 비추는 빛(0.3초).
        var explosion = NewParticles(null, "Explosion", glow, 0.5f);
        Shape(explosion, 0f, 0.4f, ParticleSystemShapeType.Sphere);
        Main(explosion, Range(0.3f, 0.5f), Range(1.5f, 5f), Range(1.3f, 2.4f), Color.white);
        Burst(explosion, 20);
        Grow(explosion, 0.6f, 1.3f);
        Colors(explosion, new Color(1f, 0.9f, 0.6f), new Color(1f, 0.45f, 0.1f), new Color(0.6f, 0.1f, 0.05f));
        var plume = NewParticles(explosion.transform, "Smoke", smoke, 1.6f);
        Shape(plume, 0f, 0.6f, ParticleSystemShapeType.Sphere);
        Main(plume, Range(0.9f, 1.6f), Range(0.8f, 2.5f), Range(1.2f, 2.6f), new Color(0.2f, 0.18f, 0.17f, 0.6f), gravity: -0.15f);
        Burst(plume, 10);
        Grow(plume, 0.6f, 1.6f);
        Fade(plume);
        var embers = NewParticles(explosion.transform, "Sparks", glow, 0.7f);
        Shape(embers, 0f, 0.2f, ParticleSystemShapeType.Sphere);
        Main(embers, Range(0.3f, 0.7f), Range(6f, 12f), Range(0.03f, 0.06f), new Color(1f, 0.7f, 0.3f), gravity: 1.5f);
        Burst(embers, 20);
        Stretch(embers, 0.03f);
        var flash = NewParticles(explosion.transform, "Flash", glow, 0.3f);
        Main(flash, Range(0.25f, 0.25f), Range(0f, 0f), Range(5f, 5f), new Color(1f, 0.6f, 0.25f, 0.8f));
        Burst(flash, 1);
        Fade(flash);
        var lights = flash.lights;
        lights.enabled = true;
        lights.light = flashLight;
        lights.ratio = 1f;
        lights.maxLights = 1;
        lights.useParticleColor = true;
        lights.alphaAffectsIntensity = true;
        lights.sizeAffectsRange = false;
        lights.rangeMultiplier = 9f;
        lights.intensityMultiplier = 14f;
        Save(EffectKind.Explosion, explosion);

        // 점액을 뱉음(입 앞): 연두 방울 6개.
        var spit = NewParticles(null, "Spit", drop, 0.35f);
        Shape(spit, 20f, 0.05f);
        Main(spit, Range(0.2f, 0.35f), Range(1f, 3f), Range(0.05f, 0.12f), new Color(0.6f, 0.95f, 0.2f), gravity: 1f);
        Burst(spit, 6);
        Save(EffectKind.Spit, spit);

        // 점액이 닿음: 연두 방울 12개와 지글거리는 김 3개.
        var splash = NewParticles(null, "SpitSplash", drop, 0.6f);
        Shape(splash, 55f, 0.08f);
        Main(splash, Range(0.3f, 0.6f), Range(1.5f, 4f), Range(0.06f, 0.14f), new Color(0.6f, 0.95f, 0.2f), gravity: 2f);
        Burst(splash, 12);
        var hiss = NewParticles(splash.transform, "Hiss", smoke, 0.9f);
        Shape(hiss, 25f, 0.1f);
        Main(hiss, Range(0.6f, 0.9f), Range(0.4f, 1f), Range(0.4f, 0.7f), new Color(0.55f, 0.8f, 0.3f, 0.35f), gravity: -0.1f);
        Burst(hiss, 3);
        Grow(hiss, 0.7f, 1.5f);
        Fade(hiss);
        Save(EffectKind.SpitSplash, splash);

        // 불(1.2초 동안 피어오름): 노랑→주황→빨강 불꽃과 연기.
        var fire = NewParticles(null, "Fire", glow, 1.2f);
        Shape(fire, 15f, 0.4f);
        Main(fire, Range(0.4f, 0.8f), Range(0.8f, 2f), Range(0.3f, 0.7f), Color.white);
        Rate(fire, 30f);
        Grow(fire, 1f, 0.3f);
        Colors(fire, new Color(1f, 0.85f, 0.4f), new Color(1f, 0.45f, 0.1f), new Color(0.5f, 0.08f, 0.03f));
        var fireSmoke = NewParticles(fire.transform, "Smoke", smoke, 1.2f);
        Shape(fireSmoke, 12f, 0.4f);
        Main(fireSmoke, Range(0.9f, 1.4f), Range(1f, 2f), Range(0.6f, 1.1f), new Color(0.15f, 0.13f, 0.12f, 0.5f));
        Rate(fireSmoke, 8f);
        Grow(fireSmoke, 0.8f, 1.6f);
        Fade(fireSmoke);
        Save(EffectKind.Fire, fire);

        // 증기 한 번 뿜기(0.8초).
        var steam = NewParticles(null, "Steam", smoke, 0.8f);
        Shape(steam, 12f, 0.15f);
        Main(steam, Range(1.2f, 2f), Range(1f, 2f), Range(0.4f, 0.9f), new Color(0.8f, 0.8f, 0.82f, 0.3f), gravity: -0.05f);
        Rate(steam, 15f);
        Grow(steam, 0.7f, 1.8f);
        Fade(steam);
        Save(EffectKind.Steam, steam);

        AssetDatabase.SaveAssets();
        return "효과 8종: " + EffectsFolder;
    }

    static void Save(EffectKind kind, ParticleSystem effect)
    {
        PrefabUtility.SaveAsPrefabAsset(effect.gameObject, $"{EffectsFolder}/{kind}.prefab");
        Object.DestroyImmediate(effect.gameObject);
    }

    // 폭발 빛의 본: 파티클의 빛 모듈이 이것을 복제해 파티클의 색과 투명도로 밝기를 바꾼다.
    static Light FlashLightPrefab()
    {
        var go = new GameObject("Flash Light");
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 1f;
        light.intensity = 1f;
        light.shadows = LightShadows.None;
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{EffectsFolder}/FlashLight.prefab");
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Light>();
    }

    static Material EffectMaterial(string name, string texture, bool additive)
    {
        string path = $"Assets/Game/Art/Materials/Effects/{name}.mat";
        EnsureFolder("Assets/Game/Art/Materials/Effects");
        var map = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Game/Art/Textures/Effects/{texture}.png");
        if (map == null) throw new System.InvalidOperationException($"효과 텍스처가 없다({texture}): AssetImport.MakeEffectTextures를 먼저 돌린다");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", map);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Surface", 1f);                 // 투명
        material.SetFloat("_Blend", additive ? 2f : 0f);   // 2 더하기, 0 알파
        // URP의 재질 검사를 직접 돌려 섞기 설정과 키워드를 그 결과로 맞춘다(나중에 다시 검사돼도 바뀌지 않게).
        var gui = System.Type.GetType("UnityEditor.BaseShaderGUI, Unity.RenderPipelines.Universal.Editor");
        gui.GetMethod("SetMaterialKeywords").Invoke(null, new object[] { material, null, null });
        EditorUtility.SetDirty(material);
        return material;
    }

    static ParticleSystem NewParticles(Transform parent, string name, Material material, float duration)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.duration = duration;
        main.loop = false;
        main.playOnAwake = false;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startRotation = Range(0f, Mathf.PI * 2f);
        main.maxParticles = 64;
        var emission = particles.emission;
        emission.rateOverTime = 0f;
        var shape = particles.shape;
        shape.enabled = false;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return particles;
    }

    static ParticleSystem.MinMaxCurve Range(float min, float max) => new ParticleSystem.MinMaxCurve(min, max);

    static void Main(ParticleSystem particles, ParticleSystem.MinMaxCurve life, ParticleSystem.MinMaxCurve speed,
        ParticleSystem.MinMaxCurve size, Color color, float gravity = 0f)
    {
        var main = particles.main;
        main.startLifetime = life;
        main.startSpeed = speed;
        main.startSize = size;
        main.startColor = color;
        main.gravityModifier = gravity;
    }

    static void Shape(ParticleSystem particles, float angle, float radius, ParticleSystemShapeType type = ParticleSystemShapeType.Cone)
    {
        var shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = type;
        shape.angle = angle;
        shape.radius = radius;
    }

    static void Burst(ParticleSystem particles, int count)
    {
        var emission = particles.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
    }

    static void Rate(ParticleSystem particles, float perSecond)
    {
        var emission = particles.emission;
        emission.rateOverTime = perSecond;
    }

    static void Grow(ParticleSystem particles, float from, float to)
    {
        var size = particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
    }

    // 나타나자마자 진했다가 서서히 사라진다.
    static void Fade(ParticleSystem particles)
    {
        var color = particles.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;
    }

    static void Colors(ParticleSystem particles, Color start, Color middle, Color end)
    {
        var color = particles.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(start, 0f), new GradientColorKey(middle, 0.4f), new GradientColorKey(end, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;
    }

    // 날아가는 방향으로 늘어난 모양(불똥).
    static void Stretch(ParticleSystem particles, float velocityScale)
    {
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = velocityScale;
        renderer.lengthScale = 1f;
    }

    // 소품 키트(MegaKit) 모델을 겉모습으로 붙인다(충돌체 없음, 그림자 없음). 위치는 부모 기준, 크기는 배율.
    static GameObject Model(Transform parent, string name, Vector3 position, float yaw, float scale)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Art/Models/MegaKit/{name}.fbx");
        if (asset == null) throw new System.InvalidOperationException("모델이 없다: " + name);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        model.transform.localPosition = position;
        model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        model.transform.localScale = Vector3.one * scale;
        foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return model;
    }

    // ── 손에 든 총 모델(4단계): 무기마다 보기 프리팹(Prefabs/Views)을 만들어 무기 수치의 viewModel에 잇는다 ──
    // 총 자리(Gun, 카메라 앞 0.5배)의 공간에서 총구가 앞(+Z)을 보고 총구 끝이 (0, 0.02, 0.38)에 오게 놓는다
    // (총 끝이 플레이어 몸 반지름 0.4m 안에 들어와 벽에 붙어도 파고들지 않게 — 1단계와 같은 방식).
    static readonly Vector3 MuzzleTip = new Vector3(0f, 0.02f, 0.38f);
    // 총을 쥔 팔(2026-12-20 Jay: 총으로 때릴 때 팔이 안 보이고 총만 움직인다): 칼을 쥔 팔과 같은 메시(MarineArmRight)를 총마다 붙인다.
    // 총으로 때리는 동안만 보이고(WeaponViews), 손은 총의 손잡이(Grip)에 붙어 다니며 팔은 화면 아래의 팔꿈치 쪽에서 뻗어 온다(GripArm).
    static readonly Vector3 GunElbowAt = new Vector3(0.12f, -0.45f, 0.10f);   // 팔꿈치 쪽(카메라 기준). 이보다 옆·뒤에 두면 때리는 순간 팔의 잘린 끝이 화면에 들어온다
    const float GunArmScale = 0.42f;                                          // 팔 크기(카메라 기준). 총이 눈앞에 실제의 절반쯤 크기로 있어 칼을 쥔 팔보다 작다

    public static string BuildWeaponViews()
    {
        EnsureFolder("Assets/Game/Prefabs/Views");
        var made = new List<string>();
        // (무기 수치, 모델, 재질(없으면 모델의 것), 모델을 돌리는 방향, 모델 공간의 총구 끝, 총 자리 공간의 길이, 모델의 길이,
        //  손잡이 가운데와 손잡이 축의 엄지 쪽 방향 — 둘은 만든 프리팹 기준(옆모습을 찍어 읽은 값))
        made.Add(WeaponView(RifleTuningPath, "RifleView", "Assets/Game/Art/Models/Weapons/M4A1/M4A1.fbx",
            "Assets/Game/Art/Models/Weapons/M4A1.mat", Quaternion.Euler(0f, 180f, 0f), new Vector3(0f, 0.02f, -0.536f), 0.75f, 0.859f,
            new Vector3(0f, -0.065f, -0.17f), new Vector3(0f, 0.925f, 0.38f)));
        made.Add(WeaponView(ShotgunTuningPath, "ShotgunView", "Assets/Game/Art/Models/Weapons/DoubleBarrel/DoubleBarrelShotgun_00.fbx",
            "Assets/Game/Art/Models/Weapons/DoubleBarrel.mat", Quaternion.identity, new Vector3(0f, 0.04f, 0.859f), 0.8f, 1.233f,
            new Vector3(0f, -0.012f, -0.205f), new Vector3(0f, 0.35f, 0.94f)));                       // 개머리판의 잘록한 목
        // 발사기 모델은 총구가 −Z, 아래(손잡이 쪽)가 −X다. 2026-12-20까지는 돌리지 않고 놓아, 개머리판이 앞을 보고 옆으로 누워 있었다.
        made.Add(WeaponView(LauncherTuningPath, "LauncherView", "Assets/Game/Art/Models/Weapons/GrenadeLauncher/grenade_launcher.glb",
            null, Quaternion.LookRotation(Vector3.back, Vector3.right), new Vector3(0.0355f, 0f, -0.548f), 0.7f, 1.257f,
            new Vector3(0f, -0.083f, -0.148f), new Vector3(0f, 0.894f, 0.447f)));
        AssetDatabase.SaveAssets();
        return "손에 든 총: " + string.Join(", ", made);
    }

    static string WeaponView(string tuningPath, string name, string modelPath, string materialPath, Quaternion rotation,
        Vector3 modelTip, float length, float modelLength, Vector3 gripAt, Vector3 gripUp)
    {
        var root = new GameObject(name);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath), root.transform);
        model.name = "Model";
        float scale = length / modelLength;
        model.transform.localRotation = rotation;
        model.transform.localScale = Vector3.one * scale;
        model.transform.localPosition = MuzzleTip - rotation * (modelTip * scale);
        var material = materialPath == null ? null : AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (material == null) continue;
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            renderer.sharedMaterials = materials;
        }
        var muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(root.transform, false);
        muzzle.localPosition = MuzzleTip;

        var grip = new GameObject("Grip").transform;
        grip.SetParent(root.transform, false);
        grip.localPosition = gripAt;
        grip.localRotation = Quaternion.FromToRotation(Vector3.up, gripUp.normalized);
        var arm = new GameObject("Arm");
        arm.transform.SetParent(root.transform, false);
        arm.transform.localScale = Vector3.one * (GunArmScale / GunViewScale);
        arm.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MarineArmFolder + "/MarineArmRight.asset");
        var armRenderer = arm.AddComponent<MeshRenderer>();
        armRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MarineArmFolder + "/MarineArm.mat");
        armRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // 손 안에서 손잡이가 지나가는 자리와 방향은 칼을 쥔 손과 같다(BuildKnifeView): 손잡이 가운데, 손잡이 축의 엄지 쪽(칼날 쪽).
        GripAxes(out Vector3 f, out Vector3 n, out Vector3 k);
        var palm = GripCenter + f * KnifeGripAt.x + k * (KnifeGripAt.y - KnifeHandleMiddle * KnifeInHandScale) + n * KnifeGripAt.z;
        var towardThumb = Quaternion.LookRotation(-n, -k) * Quaternion.AngleAxis(KnifeCant, Vector3.forward) * Vector3.up;
        arm.AddComponent<GripArm>().Set(grip, (GunElbowAt - GunViewPosition) / GunViewScale, palm, towardThumb);
        arm.SetActive(false);    // 총으로 때리는 동안만 WeaponViews가 켠다

        root.SetActive(false);   // 보기 모델은 WeaponViews가 켠다
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"Assets/Game/Prefabs/Views/{name}.prefab");
        Object.DestroyImmediate(root);
        var tuning = AssetDatabase.LoadAssetAtPath<WeaponTuning>(tuningPath);
        tuning.viewModel = prefab;
        EditorUtility.SetDirty(tuning);
        return name;
    }
}
