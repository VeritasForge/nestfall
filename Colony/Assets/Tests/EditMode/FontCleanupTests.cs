using Colony.EditorTools;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Colony.Core.Tests
{
    // 글꼴 비우기: 검사·재생·에디터 끄기 때 글꼴에 쌓인 글자·글자 사이 간격 정보·더 생긴 글자 그림판을 모두 비워, 파일이 git의 빈 판과 같게 남는다.
    public class FontCleanupTests
    {
        TMP_FontAsset _font;

        [SetUp]
        public void MakeFont()
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/Game/Fonts/NotoSansKR-Bold.otf");
            _font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 256, 256);   // 작은 그림판이라 금방 한 장을 넘는다
        }

        [TearDown]
        public void DropFont()
        {
            foreach (var texture in _font.atlasTextures) Object.DestroyImmediate(texture);
            Object.DestroyImmediate(_font.material);
            Object.DestroyImmediate(_font);
        }

        [Test]
        public void Empty_clears_glyphs_spacing_and_extra_atlases()
        {
            _font.TryAddCharacters("AVAWToTyLTYa가나다라마바사아자차카타파하거너더러머버서어저처커터퍼허", true);
            Assert.Greater(_font.glyphTable.Count, 0);
            Assert.Greater(_font.fontFeatureTable.glyphPairAdjustmentRecords.Count, 0);   // 에디터를 끌 때 Unity가 남기던 것
            Assert.Greater(_font.atlasTextures.Length, 1);

            Assert.IsTrue(FontCleanup.Empty(_font));

            Assert.AreEqual(0, _font.glyphTable.Count);
            Assert.AreEqual(0, _font.characterTable.Count);
            Assert.AreEqual(0, _font.fontFeatureTable.glyphPairAdjustmentRecords.Count);
            Assert.AreEqual(1, _font.atlasTextures.Length);
            Assert.AreEqual(1, _font.atlasTexture.width);
        }

        [Test]
        public void Empty_font_is_left_alone()
        {
            FontCleanup.Empty(_font);
            Assert.IsFalse(FontCleanup.Empty(_font));
        }
    }
}
