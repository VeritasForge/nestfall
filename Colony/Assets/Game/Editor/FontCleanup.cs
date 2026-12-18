using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Colony.EditorTools
{
    // 글꼴 비우기: 필요할 때 글자를 그려 넣는(Dynamic) 글꼴 자산은 검사·재생 중 글자가 쌓여 파일이 계속 바뀐다.
    // 쌓인 것(글자 그림·글자 표·글자 사이 간격 정보·더 생긴 글자 그림판, 그리고 쓰이지 않는 채 파일에 남은 그림판)을 에디터 안에서 모두 비워
    // 파일을 git의 빈 판과 같게 둔다. 글자는 화면에 나올 때 원본 글꼴(.otf)에서 다시 그려지므로 게임에는 차이가 없다.
    // 언제: 에디터를 끌 때(TMP도 이때 비우지만 간격 정보를 남겨 파일이 바뀌었다 — 2026-12-19),
    // 그리고 run-tests.sh·playcheck.sh·capture-hud.sh가 끝날 때(ClearAll).
    // git으로 파일을 되돌리면 켜져 있는 에디터가 기억하는 글꼴과 어긋나 검사가 실패한다(4단계) — 그래서 에디터 안에서 비운다.
    public static class FontCleanup
    {
        [InitializeOnLoadMethod]
        static void ClearWhenQuitting() => EditorApplication.quitting += () => ClearAll();

        // 프로젝트의 모든 Dynamic 글꼴 자산을 비우고 저장한다. 무엇을 비웠는지 한 줄씩 돌려준다.
        public static string ClearAll()
        {
            var log = new StringBuilder();
            foreach (var guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (font == null || font.atlasPopulationMode != AtlasPopulationMode.Dynamic) continue;
                bool cleared = Empty(font);
                int leftover = RemoveUnusedAtlases(font, path);   // 2026-12-18 한글 글꼴에 49장(약 100MB)이 남아 있었다
                if (!cleared && leftover == 0) continue;
                EditorUtility.SetDirty(font);
                log.Append("fonts: cleared ").Append(font.name).Append(leftover > 0 ? " (leftover atlases " + leftover + ")" : "").Append('\n');
            }
            AssetDatabase.SaveAssets();
            return log.Length > 0 ? log.ToString().TrimEnd() : "fonts: already clean";
        }

        // 쌓인 것이 있으면 비우고 true. 이미 비어 있으면 건드리지 않고 false.
        public static bool Empty(TMP_FontAsset font)
        {
            bool filled = font.glyphTable.Count > 0 || font.characterTable.Count > 0 || font.atlasTextures.Length > 1
                || font.atlasTexture.width > 1 || font.fontFeatureTable.glyphPairAdjustmentRecords.Count > 0;
            if (filled) font.ClearFontAssetData(true);
            return filled;
        }

        static int RemoveUnusedAtlases(TMP_FontAsset font, string path)
        {
            var used = new HashSet<Object>(font.atlasTextures);
            int removed = 0;
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(sub is Texture2D texture) || used.Contains(texture)) continue;
                AssetDatabase.RemoveObjectFromAsset(texture);
                Object.DestroyImmediate(texture, true);
                removed++;
            }
            return removed;
        }
    }
}
