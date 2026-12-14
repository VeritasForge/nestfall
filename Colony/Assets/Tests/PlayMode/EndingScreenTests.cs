using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 엔딩 화면: 검게 어두워진 뒤 글을 한 장씩 보여 주고, 클릭(Advance)으로 넘긴다.
    // 첫 장은 어두워지는 1초 동안, 그 뒤 장은 0.6초 동안 넘기지 않는다. 마지막 장 다음에 한 번만 끝을 알린다.
    public class EndingScreenTests
    {
        EndingScreen _screen;
        int _finished;

        [SetUp]
        public void SetUp()
        {
            _screen = new GameObject("Ending").AddComponent<EndingScreen>();
            _finished = 0;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_screen.gameObject);
        }

        [UnityTest]
        public IEnumerator Pages_advance_after_the_delay_and_finish_once()
        {
            _screen.Show(new[] { "가", "나", "다" }, () => _finished++);
            yield return null;
            Assert.IsTrue(_screen.IsOpen);
            Assert.AreEqual(3, _screen.PageCount);
            Assert.AreEqual(0, _screen.PageIndex);
            Assert.AreEqual("가", _screen.PageText);
            _screen.Advance();                                        // 어두워지는 중
            Assert.AreEqual("가", _screen.PageText);
            yield return new WaitForSecondsRealtime(1.1f);
            _screen.Advance();
            Assert.AreEqual("나", _screen.PageText);
            _screen.Advance();                                        // 넘기자마자 또 누름
            Assert.AreEqual("나", _screen.PageText);
            yield return new WaitForSecondsRealtime(0.7f);
            _screen.Advance();
            Assert.AreEqual(2, _screen.PageIndex);
            yield return new WaitForSecondsRealtime(0.7f);
            _screen.Advance();
            Assert.IsFalse(_screen.IsOpen);
            Assert.AreEqual(1, _finished);
            _screen.Advance();
            Assert.AreEqual(1, _finished);
        }
    }
}
