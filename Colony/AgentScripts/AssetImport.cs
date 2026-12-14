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
            bool emergencyLamp = Path.GetFileNameWithoutExtension(path) == "Prop_Light_Small";
            foreach (var source in new[]
            {
                ("MI_Trim_01", "Trim01"), ("MI_Trim_02", "Trim02"), ("MI_Trim_03_Cables", "Cables"), ("M_Black", "Black"),
                ("M_Decal_Screen", "Screen"), ("M_LightFade_Red", "LampRed"), ("M_Light", emergencyLamp ? "LampRed" : "Lamp"),
                ("modular_industrial_pipes_01_group01", "Pipe01"), ("modular_industrial_pipes_01_group02", "Pipe02"),
            })
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), source.Item1), materials[source.Item2]);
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
}
