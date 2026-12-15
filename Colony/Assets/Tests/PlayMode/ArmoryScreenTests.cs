using System.Collections;
using System.Collections.Generic;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 장비 단말기 화면: 해금 6종을 줄마다 보이고(이름, 단계, 다음 비용), 샘플이 충분한 줄을 누르면 해금하고 알린다.
    public class ArmoryScreenTests
    {
        ArmoryScreen _screen;
        List<UnlockId> _unlocked;

        [SetUp]
        public void SetUp()
        {
            _screen = new GameObject("Armory").AddComponent<ArmoryScreen>();
            _unlocked = new List<UnlockId>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_screen.gameObject);
        }

        Progress Open(int samples)
        {
            var progress = Progress.FromData(new ProgressData { samples = samples });
            _screen.Show(progress, id => _unlocked.Add(id), null);
            return progress;
        }

        [UnityTest]
        public IEnumerator Clicking_an_affordable_row_unlocks_and_reports()
        {
            var progress = Open(200);
            yield return null;
            Assert.IsTrue(_screen.IsOpen);
            Assert.AreEqual(6, _screen.RowCount);
            Assert.AreEqual("강화 방탄복  0/3  다음 60", _screen.RowText(0));
            Assert.AreEqual("샘플 200", _screen.SamplesText);
            _screen.Click(0);
            Assert.AreEqual(1, progress.Level(UnlockId.ArmoredVest));
            Assert.AreEqual(140, progress.Samples);
            CollectionAssert.AreEqual(new[] { UnlockId.ArmoredVest }, _unlocked);
            Assert.AreEqual("강화 방탄복  1/3  다음 120", _screen.RowText(0));
            Assert.AreEqual("샘플 140", _screen.SamplesText);
        }

        [UnityTest]
        public IEnumerator Clicking_without_enough_samples_does_nothing()
        {
            var progress = Open(10);
            yield return null;
            _screen.Click(0);
            Assert.AreEqual(0, progress.Level(UnlockId.ArmoredVest));
            Assert.AreEqual(10, progress.Samples);
            Assert.AreEqual(0, _unlocked.Count);
        }

        [UnityTest]
        public IEnumerator Maxed_row_shows_done()
        {
            var progress = Open(1000);
            yield return null;
            for (int i = 0; i < 4; i++) _screen.Click(0);
            Assert.AreEqual(3, progress.Level(UnlockId.ArmoredVest));
            Assert.AreEqual(3, _unlocked.Count);
            Assert.AreEqual("강화 방탄복  3/3  완료", _screen.RowText(0));
        }
    }
}
