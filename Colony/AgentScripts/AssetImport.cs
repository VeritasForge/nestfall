// 받은 외부 재료를 게임에 맞게 들여오는 도구. 원본은 Colony/Imports/(git에서 제외)에 풀어 두고, 줄인 결과만 Assets/Game/Art·Audio에 둔다.
// 텍스처 크기 줄이기는 셸에서 sips로 한다(파일 자체를 줄여 저장소를 가볍게). 여기서는 들여온 파일의 가져오기 설정을 맞춘다.
// 실행: unity command script run --file AgentScripts/AssetImport.cs --entry AssetImport.ConfigureTextures --project-path <프로젝트>
using System.IO;
using UnityEditor;

public static class AssetImport
{
    const string TexturesFolder = "Assets/Game/Art/Textures";

    // 이름으로 쓰임을 알아 가져오기 설정을 정한다: *_NormalGL → 법선 맵, *_AmbientOcclusion·Roughness·Metalness → 색이 아닌 값(선형),
    // 그 밖(*_Color 등) → 색(sRGB). 최대 크기 1024, 밉맵과 반복(Repeat) 켬.
    public static string ConfigureTextures()
    {
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            string name = Path.GetFileNameWithoutExtension(path);
            bool normal = name.EndsWith("_NormalGL");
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
}
