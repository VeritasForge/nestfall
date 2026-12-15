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

        static void Chmod(string mode, string path)
        {
            using (var process = System.Diagnostics.Process.Start("/bin/chmod", mode + " \"" + path + "\"")) process.WaitForExit();
        }

        [Test]
        public void Unreadable_file_is_left_alone_and_not_overwritten()
        {
            new SaveStore(_path).Save(Sample());
            string before = File.ReadAllText(_path);
            Chmod("000", _path);                                          // 백업 프로그램이 잠깐 잠근 것처럼 읽을 수 없게
            try
            {
                var store = new SaveStore(_path);
                Assert.AreEqual(0, store.Load().Samples);
                Assert.AreEqual(0, Directory.GetFiles(_folder, "progress.broken-*.json").Length);   // 깨진 파일로 치우지 않는다
                store.Save(Progress.FromData(new ProgressData { samples = 1 }));                   // 읽지 못한 파일을 덮어쓰지 않는다
            }
            finally
            {
                Chmod("644", _path);
            }
            Assert.AreEqual(before, File.ReadAllText(_path));
        }

        [Test]
        public void Broken_file_that_cannot_be_moved_is_left_alone()
        {
            File.WriteAllText(_path, "{깨짐");
            Chmod("555", _folder);                                        // 폴더에 쓸 수 없어 이름을 바꿀 수 없다
            try
            {
                var store = new SaveStore(_path);
                Assert.AreEqual(0, store.Load().Samples);                 // 예외 없이 처음 상태
                Assert.DoesNotThrow(() => store.Save(Progress.FromData(new ProgressData { samples = 1 })));
            }
            finally
            {
                Chmod("755", _folder);
            }
            Assert.AreEqual("{깨짐", File.ReadAllText(_path));
        }

        // 처음부터 다시 전에 지금 진행을 같은 폴더에 복사해 둔다.
        [Test]
        public void Backup_copies_the_file()
        {
            new SaveStore(_path).Save(Sample());
            string backup = new SaveStore(_path).Backup(new DateTime(2026, 12, 15, 21, 4, 5));
            StringAssert.IsMatch(@"^progress\.backup-\d{8}-\d{6}\.json$", Path.GetFileName(backup));
            Assert.AreEqual(File.ReadAllText(_path), File.ReadAllText(backup));
        }

        [Test]
        public void Backup_without_a_file_returns_null()
        {
            Assert.IsNull(new SaveStore(_path).Backup(DateTime.Now));
        }

        [Test]
        public void Two_backups_in_the_same_second_are_both_kept()
        {
            new SaveStore(_path).Save(Sample());
            var at = new DateTime(2026, 12, 15, 21, 4, 5);
            string first = new SaveStore(_path).Backup(at);
            string second = new SaveStore(_path).Backup(at);
            Assert.AreNotEqual(first, second);
            Assert.IsTrue(File.Exists(first));
            Assert.IsTrue(File.Exists(second));
        }
    }
}
