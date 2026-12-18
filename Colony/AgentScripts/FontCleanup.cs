// 글꼴 자산(필요할 때 글자를 그려 넣는 Dynamic 글꼴)에 검사·재생 중 쌓인 글자를 에디터 안에서 비워, 파일을 git의 판(빈 상태)과 같게 돌린다.
// 비우는 것: 글자 그림·글자 표·글자 사이 간격 정보(ClearFontAssetData), 그리고 쓰이지 않는 채 파일에 남은 글자 그림판.
// (글자 그림판은 TMP가 새로 만든 뒤 지우지 못하고 남기기도 한다 — 2026-12-18 한글 글꼴에 49장, 약 100MB가 쌓여 있었다.)
// 글자는 화면에 나올 때 원본 글꼴(.otf)에서 다시 그려지고, 앱을 만들 때도 TMP가 같은 부분을 비우므로 게임에는 차이가 없다.
// git으로 파일을 되돌리면 에디터가 기억하는 글꼴과 어긋나 검사가 실패한다(4단계) — 그래서 에디터 안에서 비운다.
// run-tests.sh·playcheck.sh가 끝날 때 부른다. 직접 실행:
//   unity command script run --file AgentScripts/FontCleanup.cs --entry FontCleanup.Clear --project-path <프로젝트>
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

public static class FontCleanup
{
    public static string Clear()
    {
        var log = new StringBuilder();
        foreach (var guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null || font.atlasPopulationMode != AtlasPopulationMode.Dynamic) continue;
            bool filled = font.glyphTable.Count > 0 || font.atlasTextures.Length > 1 || font.atlasTexture.width > 1
                || font.fontFeatureTable.glyphPairAdjustmentRecords.Count > 0;
            if (filled) font.ClearFontAssetData(true);
            var used = new HashSet<Object>(font.atlasTextures);
            int leftover = 0;
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(sub is Texture2D texture) || used.Contains(texture)) continue;
                AssetDatabase.RemoveObjectFromAsset(texture);
                Object.DestroyImmediate(texture, true);
                leftover++;
            }
            if (!filled && leftover == 0) continue;
            EditorUtility.SetDirty(font);
            log.Append("fonts: cleared ").Append(font.name).Append(leftover > 0 ? " (leftover atlases " + leftover + ")" : "").Append('\n');
        }
        AssetDatabase.SaveAssets();
        return log.Length > 0 ? log.ToString().TrimEnd() : "fonts: already clean";
    }
}
