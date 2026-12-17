using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 시작 화면: 시작·설정·나가기. 고르면 닫고 한 번만 알린다. 버튼은 뜬 지 0.4초 안의 클릭을 무시한다.
    // 앱을 켤 때(재생할 때)마다 한 번만 보인다(ShownThisLaunch).
    public class TitleScreenTests
    {
        TitleScreen _title;
        int _chosen;
        TitleScreen.Choice _last;

        [SetUp]
        public void SetUp()
        {
            TitleScreen.ResetOnPlay();
            _title = new GameObject("Title").AddComponent<TitleScreen>();
            _chosen = 0;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_title.gameObject);
            TitleScreen.ResetOnPlay();
        }

        void Open() => _title.Show(choice => { _chosen++; _last = choice; });

        [Test]
        public void Shows_four_choices()
        {
            Assert.AreEqual("시작", _title.ButtonText(TitleScreen.Choice.Start));
            Assert.AreEqual("설정", _title.ButtonText(TitleScreen.Choice.Settings));
            Assert.AreEqual("인트로 다시 보기", _title.ButtonText(TitleScreen.Choice.Intro));
            Assert.AreEqual("나가기", _title.ButtonText(TitleScreen.Choice.Quit));
        }

        [Test]
        public void Choose_reports_once_and_closes()
        {
            Open();
            Assert.IsTrue(_title.IsOpen);
            _title.Choose(TitleScreen.Choice.Start);
            _title.Choose(TitleScreen.Choice.Start);
            Assert.AreEqual(1, _chosen);
            Assert.AreEqual(TitleScreen.Choice.Start, _last);
            Assert.IsFalse(_title.IsOpen);
        }

        [UnityTest]
        public IEnumerator Press_right_after_opening_is_ignored()
        {
            Open();
            _title.Press(TitleScreen.Choice.Start);
            Assert.IsTrue(_title.IsOpen);
            yield return new WaitForSecondsRealtime(0.5f);
            _title.Press(TitleScreen.Choice.Start);
            Assert.IsFalse(_title.IsOpen);
            Assert.AreEqual(1, _chosen);
        }

        [Test]
        public void Showing_marks_this_launch()
        {
            Assert.IsFalse(TitleScreen.ShownThisLaunch);
            Open();
            Assert.IsTrue(TitleScreen.ShownThisLaunch);
        }
    }
}
