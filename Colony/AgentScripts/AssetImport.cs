// 받은 외부 재료를 게임에 맞게 들여오는 도구. 원본은 Colony/Imports/(git에서 제외)에 풀어 두고, 줄인 결과만 Assets/Game/Art·Audio에 둔다.
// 텍스처 크기 줄이기는 셸에서 sips로 한다(파일 자체를 줄여 저장소를 가볍게). 여기서는 들여온 파일의 가져오기 설정을 맞춘다.
// 실행: unity command script run --file AgentScripts/AssetImport.cs --entry AssetImport.ConfigureTextures --project-path <프로젝트>
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class AssetImport
{
    const string TexturesFolder = "Assets/Game/Art/Textures";

    // 이름으로 쓰임을 알아 가져오기 설정을 정한다: *_NormalGL·*_Normal·*_nor_gl_* → 법선 맵, *_AmbientOcclusion·Roughness·Metalness → 색이 아닌 값(선형),
    // 그 밖(*_Color 등) → 색(sRGB). 최대 크기 1024, 밉맵과 반복(Repeat) 켬.
    public static string ConfigureTextures()
    {
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("/Effects/")) continue;   // 효과 텍스처는 MakeEffectTextures가 정한다(가장자리 Clamp)
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            string name = Path.GetFileNameWithoutExtension(path);
            bool normal = name.EndsWith("_NormalGL") || name.EndsWith("_Normal") || name.Contains("_nor_gl");
            bool data = name.EndsWith("_AmbientOcclusion") || name.EndsWith("_Roughness") || name.EndsWith("_Metalness");
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !(normal || data);
            importer.maxTextureSize = 1024;
            importer.mipmapEnabled = true;
            importer.wrapMode = UnityEngine.TextureWrapMode.Repeat;
            importer.SaveAndReimport();
            count++;
        }
        return $"텍스처 {count}개 설정";
    }

    // 소품 모델(MegaKit, Poly Haven 배관): 동작·카메라·조명은 가져오지 않고, 모델 안의 재질 이름을 우리 재질(Art/Materials/Props)에 잇는다.
    // 같은 이름이라도 모델마다 다르게 이을 수 있다(비상등 갓의 빛나는 면은 빨강, 작업등은 흰색).
    const string ModelsFolder = "Assets/Game/Art/Models";
    const string PropMaterials = "Assets/Game/Art/Materials/Props";

    // 모델마다 다르게 잇는 재질: 비상등 갓은 빨강, 탄약 가방 손잡이는 노랑(줍는 것), 기록 받침의 빛 그림은 하늘색(기록 표시와 같은 색).
    static readonly Dictionary<string, Dictionary<string, string>> ModelOverrides = new Dictionary<string, Dictionary<string, string>>
    {
        { "Prop_Light_Small", new Dictionary<string, string> { { "M_Light", "LampRed" } } },
        { "Prop_Clamp", new Dictionary<string, string> { { "MI_Trim_02_Rails", "AmmoGlow" } } },
        { "Prop_ItemHolder", new Dictionary<string, string> { { "MI_Decal_Red", "Holo" } } },
    };

    public static string ConfigureModels()
    {
        var materials = PropMaterialSet();
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder + "/MegaKit", ModelsFolder + "/Pipes" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            var remaps = new Dictionary<string, string>
            {
                { "MI_Trim_01", "Trim01" }, { "MI_Trim_02", "Trim02" }, { "MI_Trim_03_Cables", "Cables" }, { "M_Black", "Black" },
                { "M_Decal_Screen", "Screen" }, { "M_LightFade_Red", "LampRed" }, { "M_Light", "Lamp" },
                { "modular_industrial_pipes_01_group01", "Pipe01" }, { "modular_industrial_pipes_01_group02", "Pipe02" },
            };
            if (ModelOverrides.TryGetValue(Path.GetFileNameWithoutExtension(path), out var overrides))
                foreach (var pair in overrides) remaps[pair.Key] = pair.Value;
            foreach (var pair in remaps)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), materials[pair.Value]);
            importer.SaveAndReimport();
            count++;
        }
        AssetDatabase.SaveAssets();
        return $"모델 {count}개 설정, 재질 {materials.Count}개";
    }

    static Dictionary<string, Material> PropMaterialSet()
    {
        const string mk = TexturesFolder + "/MegaKit/";
        const string pipes = TexturesFolder + "/Pipes/modular_industrial_pipes_01_";
        return new Dictionary<string, Material>
        {
            { "Trim01", Lit("Trim01", mk + "T_Trim_01_BaseColor.png", mk + "T_Trim_01_Normal.png", Color.white, 0.3f, 0.45f, Color.black) },
            { "Trim02", Lit("Trim02", mk + "T_Trim_02_BaseColor.png", mk + "T_Trim_02_Normal.png", Color.white, 0.3f, 0.4f, Color.black) },
            { "Cables", Lit("Cables", mk + "T_Trim_03_Cables.png", null, Color.white, 0.1f, 0.35f, Color.black) },
            { "Black", Lit("Black", null, null, new Color(0.03f, 0.03f, 0.035f), 0.2f, 0.3f, Color.black) },
            { "Screen", Lit("Screen", null, null, new Color(0.02f, 0.05f, 0.05f), 0f, 0.8f, new Color(0.1f, 0.8f, 0.7f) * 1.5f) },
            { "LampRed", Lit("LampRed", null, null, new Color(0.3f, 0.02f, 0.02f), 0f, 0.6f, new Color(1f, 0.1f, 0.05f) * 3f) },
            { "Lamp", Lit("Lamp", null, null, new Color(0.9f, 0.9f, 0.85f), 0f, 0.6f, new Color(1f, 0.95f, 0.85f) * 3f) },
            { "AmmoGlow", Lit("AmmoGlow", null, null, new Color(0.6f, 0.45f, 0.05f), 0.2f, 0.5f, new Color(1f, 0.8f, 0.15f) * 1.6f) },
            { "Holo", Lit("Holo", null, null, new Color(0.05f, 0.15f, 0.2f), 0f, 0.7f, new Color(0.4f, 0.85f, 1f) * 2f) },
            { "Pipe01", Lit("Pipe01", pipes + "group01_diff_1k.png", pipes + "group01_nor_gl_1k.png", Color.white, 0.45f, 0.4f, Color.black) },
            { "Pipe02", Lit("Pipe02", pipes + "group02_diff_1k.png", pipes + "group02_nor_gl_1k.png", Color.white, 0.45f, 0.4f, Color.black) },
        };
    }

    static Material Lit(string name, string baseMap, string normalMap, Color color, float metallic, float smoothness, Color emission)
    {
        if (!AssetDatabase.IsValidFolder(PropMaterials)) AssetDatabase.CreateFolder("Assets/Game/Art/Materials", "Props");
        string path = $"{PropMaterials}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetTexture("_BaseMap", baseMap == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(baseMap));
        var normal = normalMap == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(normalMap);
        material.SetTexture("_BumpMap", normal);
        if (normal != null) material.EnableKeyword("_NORMALMAP"); else material.DisableKeyword("_NORMALMAP");
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        material.SetColor("_EmissionColor", emission);
        // URP 17.7은 RealtimeDirectEmission 표시가 있어야 빛나는 면을 켠다(없으면 재질을 다시 검사할 때 빛을 끈다).
        if (emission.maxColorComponent > 0f)
        {
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            material.EnableKeyword("_EMISSION");
        }
        else
        {
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            material.DisableKeyword("_EMISSION");
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    // 효과 텍스처를 코드로 만든다(외부 재료 없음): 가운데가 진하고 가장자리가 투명한 흰 점(64×64), 얼룩진 연기 덩어리(128×128).
    // 이미 있으면 그대로 둔다.
    public static string MakeEffectTextures()
    {
        const string folder = TexturesFolder + "/Effects";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(TexturesFolder, "Effects");
        MakeTexture(folder + "/SoftDot.png", 64, (x, y) => Falloff(x, y));
        MakeTexture(folder + "/Smoke.png", 128, (x, y) =>
        {
            float noise = 0.5f * Mathf.PerlinNoise(x * 4f + 3.1f, y * 4f + 7.7f) + 0.3f * Mathf.PerlinNoise(x * 9f + 1.3f, y * 9f + 4.2f)
                          + 0.2f * Mathf.PerlinNoise(x * 17f + 8.8f, y * 17f + 2.5f);
            return Falloff(x, y) * Mathf.Clamp01(0.35f + noise * 0.9f);
        });
        AssetDatabase.SaveAssets();
        return "효과 텍스처: " + folder;
    }

    // 0~1 좌표의 가운데에서 멀어질수록 부드럽게 0이 되는 값.
    static float Falloff(float x, float y)
    {
        float d = new Vector2(x - 0.5f, y - 0.5f).magnitude * 2f;
        float a = Mathf.Clamp01(1f - d);
        return a * a * (3f - 2f * a);
    }

    static void MakeTexture(string path, int size, System.Func<float, float, float> alpha)
    {
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) != null) return;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha((x + 0.5f) / size, (y + 0.5f) / size)));
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
    }

    // 손에 든 총의 재질(URP Lit): 색, 법선, 금속성·매끄러움을 한 장에 묶은 맵(URP는 R=금속성, A=매끄러움),
    // 있으면 가림(AO). 금속성·거칠기 원본은 Imports/guns/(git 제외)에 있고, 묶은 맵만 Art/Models/Weapons/에 저장한다.
    // 유탄 발사기(glb)는 glTFast가 가져온 자체 재질을 쓴다.
    const string WeaponsFolder = "Assets/Game/Art/Models/Weapons";

    public static string MakeWeaponMaterials()
    {
        var made = new List<string>();
        made.Add(WeaponMaterial("M4A1", "M4A1/M4A1_Base_Color.png", "M4A1/M4A1_Normal.png", null,
            "Imports/guns/M4A1/M4A1_Metallic.png", "Imports/guns/M4A1/M4A1_Roughness.png", "M4A1/M4A1_MetallicSmoothness.png"));
        made.Add(WeaponMaterial("DoubleBarrel", "DoubleBarrel/DoubleBarrelShotgun_Diffuse.png", "DoubleBarrel/DoubleBarrelShotgun_Normal.png",
            "DoubleBarrel/DoubleBarrelShotgun_Ambient_Occlusion.png",
            "Imports/guns/DoubleBarrel/DoubleBarrelShotgun_Metalness.png", "Imports/guns/DoubleBarrel/DoubleBarrelShotgun_Roughness.png",
            "DoubleBarrel/DoubleBarrelShotgun_MetallicSmoothness.png"));
        AssetDatabase.SaveAssets();
        return "무기 재질: " + string.Join(", ", made);
    }

    static string WeaponMaterial(string name, string color, string normal, string occlusion, string metallicSource, string roughnessSource, string mask)
    {
        string maskPath = $"{WeaponsFolder}/{mask}";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath) == null)
        {
            var metallic = new Texture2D(2, 2);
            metallic.LoadImage(File.ReadAllBytes(metallicSource));
            var roughness = new Texture2D(2, 2);
            roughness.LoadImage(File.ReadAllBytes(roughnessSource));
            var packed = new Texture2D(metallic.width, metallic.height, TextureFormat.RGBA32, false);
            var m = metallic.GetPixels();
            var r = roughness.width == metallic.width ? roughness.GetPixels() : m;
            var outPixels = new Color[m.Length];
            for (int i = 0; i < m.Length; i++) outPixels[i] = new Color(m[i].r, 0f, 0f, 1f - r[i].r);
            packed.SetPixels(outPixels);
            File.WriteAllBytes(maskPath, packed.EncodeToPNG());
            Object.DestroyImmediate(metallic);
            Object.DestroyImmediate(roughness);
            Object.DestroyImmediate(packed);
            AssetDatabase.ImportAsset(maskPath);
        }
        SetTexture($"{WeaponsFolder}/{color}", TextureImporterType.Default, true);
        SetTexture($"{WeaponsFolder}/{normal}", TextureImporterType.NormalMap, false);
        SetTexture(maskPath, TextureImporterType.Default, false);
        if (occlusion != null) SetTexture($"{WeaponsFolder}/{occlusion}", TextureImporterType.Default, false);

        string path = $"{WeaponsFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{WeaponsFolder}/{color}"));
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{WeaponsFolder}/{normal}"));
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
        material.SetFloat("_Metallic", 1f);
        material.SetFloat("_Smoothness", 1f);            // 맵의 매끄러움에 곱한다
        material.SetFloat("_SmoothnessTextureChannel", 0f);   // 금속성 맵의 A
        material.SetTexture("_OcclusionMap", occlusion == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{WeaponsFolder}/{occlusion}"));
        // URP의 재질 검사를 돌려 키워드(_NORMALMAP, _METALLICSPECGLOSSMAP, _OCCLUSIONMAP)를 그 결과로 맞춘다.
        var gui = System.Type.GetType("UnityEditor.BaseShaderGUI, Unity.RenderPipelines.Universal.Editor");
        gui.GetMethod("SetMaterialKeywords").Invoke(null, new object[] { material, null, null });
        EditorUtility.SetDirty(material);
        return name;
    }

    const string KnifeFolder = WeaponsFolder + "/CombatKnife";
    const int KnifeTextureSize = 1024;   // 화면에 작게 보이는 칼이라 1024로 충분하다

    // 칼(6단계)의 재질: .glb 안의 텍스처(2048, 압축 안 됨 — 앱이 65MB 커졌다)를 1024 PNG로 꺼내 압축하고,
    // 총들처럼 URP Lit 재질을 만든다. glTF의 금속·거칠기 지도(B = 금속, G = 거칠기)는 URP의 마스크(R = 금속, A = 매끄러움)로 바꾼다.
    // 이미 꺼낸 PNG가 있으면 다시 만들지 않는다.
    public static string MakeKnifeMaterial()
    {
        Texture2D Embedded(string suffix)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(KnifeFolder + "/CombatKnife.glb"))
                if (o is Texture2D t && t.name.EndsWith(suffix)) return t;
            throw new System.InvalidOperationException("칼 모델에 텍스처가 없다: " + suffix);
        }
        string colorPath = KnifeFolder + "/CombatKnife_Color.png";
        string normalPath = KnifeFolder + "/CombatKnife_Normal.png";
        string maskPath = KnifeFolder + "/CombatKnife_MetallicSmoothness.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(colorPath) == null)
            Extract(Embedded("Base_Color"), colorPath, true, null);
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) == null)
            Extract(Embedded("Normal"), normalPath, false, null);
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath) == null)
            Extract(Embedded("Roughness"), maskPath, false, c => new Color(c.b, 0f, 0f, 1f - c.g));
        SetSmallTexture(colorPath, TextureImporterType.Default, true);
        SetSmallTexture(normalPath, TextureImporterType.NormalMap, false);
        SetSmallTexture(maskPath, TextureImporterType.Default, false);

        string path = KnifeFolder + "/CombatKnife.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(colorPath));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
        material.SetFloat("_Metallic", 1f);
        material.SetFloat("_Smoothness", 1f);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return "칼 재질: " + path;
    }

    // GPU로 줄여 그린 뒤 읽어 PNG로 쓴다(원본 텍스처가 읽기 금지여도 된다). sRGB면 색 공간을 유지한다.
    static void Extract(Texture2D source, string path, bool sRGB, System.Func<Color, Color> remap)
    {
        var rt = RenderTexture.GetTemporary(KnifeTextureSize, KnifeTextureSize, 0, RenderTextureFormat.ARGB32,
            sRGB ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
        Graphics.Blit(source, rt);
        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var copy = new Texture2D(KnifeTextureSize, KnifeTextureSize, TextureFormat.RGBA32, false, !sRGB);
        copy.ReadPixels(new Rect(0, 0, KnifeTextureSize, KnifeTextureSize), 0, 0);
        copy.Apply();
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);
        if (remap != null)
        {
            var pixels = copy.GetPixels();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = remap(pixels[i]);
            copy.SetPixels(pixels);
            copy.Apply();
        }
        File.WriteAllBytes(path, copy.EncodeToPNG());
        Object.DestroyImmediate(copy);
        AssetDatabase.ImportAsset(path);
    }

    static void SetSmallTexture(string path, TextureImporterType type, bool sRGB)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new System.InvalidOperationException("텍스처가 없다: " + path);
        importer.textureType = type;
        importer.sRGBTexture = sRGB;
        importer.maxTextureSize = KnifeTextureSize;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.SaveAndReimport();
    }

    static void SetTexture(string path, TextureImporterType type, bool sRGB)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new System.InvalidOperationException("텍스처가 없다: " + path);
        if (importer.textureType == type && importer.sRGBTexture == sRGB && importer.maxTextureSize == 2048) return;
        importer.textureType = type;
        importer.sRGBTexture = sRGB;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
    }
}
