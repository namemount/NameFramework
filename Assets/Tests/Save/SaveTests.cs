using System;
using System.IO;
using NameFramework.Save;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace NameFramework.Tests
{
    public class SaveTests
    {
        public sealed class Progress : SaveData
        {
            private int _coin;
            public int Coin { get => _coin; set => SetField(ref _coin, value); }
        }

        private static class Duplicate
        {
            public sealed class Progress : SaveData { }
        }

        public sealed class Other : SaveData
        {
            public int Level;
            public Other Loop;
        }

        private string _folder;
        private string _path;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            _path = Path.Combine(_folder, "save.json");
            SaveManager.Init(_path);
        }

        [TearDown]
        public void TearDown()
        {
            SaveManager.Shutdown(false);
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        private void Reload()
        {
            SaveManager.Shutdown(false);
            SaveManager.Init(_path);
        }

        [Test]
        public void BatchWritesOnceAndCachesDefaults()
        {
            Progress data = SaveManager.Load<Progress>();
            Assert.AreSame(data, SaveManager.Load<Progress>());
            Assert.IsTrue(SaveManager.IsDirty<Progress>());
            Assert.IsFalse(SaveManager.Has<Progress>());
            data.Coin = 123;
            SaveManager.Load<Other>().Level = 7;
            SaveManager.SaveAll();
            SaveManager.SaveAll();
            // 首次保存后再次空保存，不应产生备份。
            Assert.AreEqual(1, Directory.GetFiles(_folder).Length);
            JObject root = JObject.Parse(File.ReadAllText(_path));
            Assert.AreEqual(123, (int)root["Progress"]["Coin"]);
            Assert.AreEqual(7, (int)root["Other"]["Level"]);
            Reload();
            Progress loaded = SaveManager.Load<Progress>();
            Assert.AreEqual(123, loaded.Coin);
            loaded.Coin = 123;
            Assert.IsFalse(SaveManager.IsDirty<Progress>());
            loaded.Coin++;
            Assert.IsTrue(SaveManager.IsDirty<Progress>());
        }

        [Test]
        public void SingleSavePreservesUnloadedAndPendingNodes()
        {
            SaveManager.Load<Other>().Level = 4;
            SaveManager.SaveAll();
            Reload();
            SaveManager.Load<Progress>().Coin = 10;
            SaveManager.Save<Progress>();
            Assert.AreEqual(4, SaveManager.Load<Other>().Level);
            SaveManager.Load<Other>().Level++;
            SaveManager.MarkDirty<Other>();
            SaveManager.Save<Progress>();
            Assert.IsTrue(SaveManager.IsDirty<Other>());
            Reload();
            Assert.AreEqual(4, SaveManager.Load<Other>().Level);
        }

        [Test]
        public void DeleteDetachesOldReferencesAndResetClearsFiles()
        {
            Progress old = SaveManager.Load<Progress>();
            SaveManager.Load<Other>();
            SaveManager.SaveAll();
            SaveManager.Delete<Progress>();
            Assert.IsFalse(SaveManager.Has<Progress>());
            Assert.IsTrue(SaveManager.Has<Other>());
            Assert.AreNotSame(old, SaveManager.Load<Progress>());
            SaveManager.SaveAll();
            old.Coin++;
            Assert.IsFalse(SaveManager.IsDirty<Progress>());
            File.WriteAllText(_path + ".tmp", "partial");
            SaveManager.DeleteAll();
            Assert.IsEmpty(Directory.GetFiles(_folder));
            Assert.IsFalse(SaveManager.Has<Other>());
        }

        [Test]
        public void RejectsDuplicateClassNames()
        {
            SaveManager.Load<Progress>();
            Assert.Throws<InvalidOperationException>(() => SaveManager.Load<Duplicate.Progress>());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RecoversPreviousSnapshotWithoutOverwritingBackup(bool missing)
        {
            Progress data = SaveManager.Load<Progress>();
            for (int i = 1; i <= 3; i++)
            {
                data.Coin = i;
                SaveManager.SaveAll();
            }
            if (missing) File.Delete(_path);
            else File.WriteAllText(_path, "{");
            Reload();
            Assert.AreEqual(2, SaveManager.Load<Progress>().Coin);
            Assert.AreEqual(File.ReadAllText(_path + ".bak"), File.ReadAllText(_path));
        }

        [Test]
        public void InvalidFilesRemainIntact()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(_path, "{");
            File.WriteAllText(_path + ".bak", "[]");
            Assert.Catch<JsonException>(Reload);
            Assert.AreEqual("{", File.ReadAllText(_path));
            Assert.AreEqual("[]", File.ReadAllText(_path + ".bak"));
        }

        [Test]
        public void FailedBatchCanRetryWithoutPartialCommit()
        {
            SaveManager.Load<Progress>().Coin++;
            Other other = SaveManager.Load<Other>();
            // 用循环引用模拟序列化失败。
            other.Loop = other;
            Assert.Throws<JsonSerializationException>(SaveManager.SaveAll);
            Assert.IsFalse(File.Exists(_path));
            other.Loop = null;
            // 用同名目录阻止临时文件写入，验证整批数据可重试。
            Directory.CreateDirectory(_path + ".tmp");
            Assert.Catch<Exception>(SaveManager.SaveAll);
            Assert.IsTrue(SaveManager.IsDirty<Progress>());
            Assert.IsTrue(SaveManager.IsDirty<Other>());
            Assert.IsFalse(SaveManager.Has<Progress>());
            Directory.Delete(_path + ".tmp");
            SaveManager.SaveAll();
            Reload();
            Assert.IsTrue(SaveManager.Has<Other>());
            Assert.AreEqual(1, SaveManager.Load<Progress>().Coin);
        }
    }
}
