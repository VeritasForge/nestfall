using System;
using System.IO;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;

namespace Colony.Game.Tests
{
    // 저장 파일: 없으면 처음 상태, 저장한 것은 그대로 읽힌다. 임시 파일에 다 쓴 뒤에만 바꿔 넣어
    // 저장 도중에 꺼져도 옛 파일이 남는다. 깨진 파일은 처음 상태로 시작하고 이름을 바꿔 남긴다.
    // 검사는 임시 폴더만 쓴다(Jay의 저장 파일을 건드리지 않는다).
    public class SaveStoreTests
    {
        string _folder;
        string _path;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "save-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _path = Path.Combine(_folder, SaveStore.FileName);
        }

        [TearDown]
        public void TearDown()
        {
            SaveStore.Default = null;
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        static Progress Sample()
        {
            var progress = Progress.FromData(new ProgressData { samples = 500 });
            progress.TryUnlock(UnlockId.ArmoredVest);
            progress.RecordRun(new RunResult { Samples = 20, Records = new[] { 2 }, Depth = 5 });
            return progress;
        }

        [Test]
        public void Missing_file_loads_a_fresh_progress()
        {
            var progress = new SaveStore(_path).Load();
            Assert.AreEqual(0, progress.Samples);
            Assert.AreEqual(0, progress.Sorties);
        }

        [Test]
        public void Saved_progress_loads_back()
        {
            new SaveStore(_path).Save(Sample());
            var loaded = new SaveStore(_path).Load();
            Assert.AreEqual(500 - 60 + 20, loaded.Samples);
            Assert.AreEqual(1, loaded.Level(UnlockId.ArmoredVest));
            CollectionAssert.AreEquivalent(new[] { 2 }, loaded.FoundRecords);
            Assert.AreEqual(1, loaded.Sorties);
        }

        [Test]
        public void Save_writes_a_temp_file_then_replaces()
        {
            var store = new SaveStore(_path);
            store.Save(Sample());
            Assert.IsTrue(File.Exists(_path));
            Assert.IsFalse(File.Exists(_path + ".tmp"));
            File.WriteAllText(_path + ".tmp", "{\"samples\":");        // 임시 파일을 쓰다 꺼진 상태
            Assert.AreEqual(460, store.Load().Samples);                   // 옛 파일이 그대로 읽힌다
            store.Save(Progress.FromData(new ProgressData { samples = 7 }));
            Assert.AreEqual(7, store.Load().Samples);
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }

        [Test]
        public void Broken_file_starts_fresh_and_is_kept_aside()
        {
            File.WriteAllText(_path, "{깨짐");
            var progress = new SaveStore(_path).Load();
            Assert.AreEqual(0, progress.Samples);
            Assert.IsFalse(File.Exists(_path));
            Assert.AreEqual(1, Directory.GetFiles(_folder, "progress.broken-*.json").Length);
        }

        [Test]
        public void Empty_file_is_broken_too()
        {
            File.WriteAllText(_path, "");
            Assert.AreEqual(0, new SaveStore(_path).Load().Samples);
            Assert.AreEqual(1, Directory.GetFiles(_folder, "progress.broken-*.json").Length);
        }

        [Test]
        public void Default_store_is_reset_when_play_starts()
        {
            SaveStore.Default = new SaveStore(_path);
            SaveStore.ResetOnPlay();
            Assert.AreEqual(Path.Combine(Application.persistentDataPath, SaveStore.FileName), SaveStore.Default.Path);
        }
    }
}
