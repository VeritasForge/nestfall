using System.Collections;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 기록 단말기 화면: 12칸 목록. 찾은 기록은 제목이 보이고 고르면 글이 나온다. 못 찾은 기록은 "???"이고 글이 없다.
    public class RecordsScreenTests
    {
        RecordsScreen _screen;

        [SetUp]
        public void SetUp()
        {
            _screen = new GameObject("Records").AddComponent<RecordsScreen>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_screen.gameObject);
        }

        [UnityTest]
        public IEnumerator Records_screen_hides_unfound_titles()
        {
            _screen.Show(new[] { 1 }, null);
            yield return null;
            Assert.IsTrue(_screen.IsOpen);
            Assert.AreEqual("01 " + Story.Records[0].Title, _screen.RowText(0));
            Assert.AreEqual("02 ???", _screen.RowText(1));
            Assert.AreEqual(Story.Records[0].Body, _screen.BodyText);   // 찾은 것 중 첫 기록을 펼쳐 둔다
            _screen.Select(1);
            Assert.AreEqual("", _screen.BodyText);
            _screen.Select(0);
            Assert.AreEqual(Story.Records[0].Body, _screen.BodyText);
        }

        [UnityTest]
        public IEnumerator Nothing_found_shows_a_hint()
        {
            _screen.Show(new int[0], null);
            yield return null;
            Assert.AreEqual("01 ???", _screen.RowText(0));
            Assert.AreEqual("", _screen.BodyText);
            StringAssert.Contains("하늘색 빛기둥", _screen.TitleText);     // 어떻게 찾는지 알려 준다
        }
    }
}
