using System;
using System.IO;
using NameFramework.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Serialization;

namespace NameFramework.Tests
{
    public class SaveTests
    {
        [Serializable, SaveKey("progress")]
        public sealed class Progress : SaveData
        {
            [FormerlySerializedAs("coin"), SerializeField] private int _coin;
            public int Coin { get => _coin; set => SetField(ref _coin, value); }
        }

        [Serializable, SaveKey("progress")]
        public sealed class Duplicate { }

        [Serializable, SaveKey("other")]
        public sealed class Other { [FormerlySerializedAs("level")] public int Level = 1; }

        private string _folder;
        private FileStorage _store;

        // 每个用例使用独立临时目录，避免读写真实游戏进度。
        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "NameFramework-" + Guid.NewGuid().ToString("N"));
            _store = new FileStorage(_folder);
            SaveManager.Init(_store);
        }

        // 丢弃本次测试的待保存数据，防止模拟的写入错误影响清理。
        [TearDown]
        public void TearDown()
        {
            SaveManager.Shutdown(false);
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test]
        // 验证缓存共用、相同值不标脏，以及清空缓存后仍能从文件读回金币。
        public void CacheAndDirtyRoundTrip()
        {
            var data = SaveManager.Load<Progress>();
            Assert.AreSame(data, SaveManager.Load<Progress>());
            data.Coin = 0;
            Assert.IsFalse(SaveManager.IsDirty<Progress>());
            data.Coin = 123;
            Assert.IsTrue(SaveManager.IsDirty<Progress>());
            SaveManager.SaveAll();
            Assert.IsFalse(SaveManager.IsDirty<Progress>());
            SaveManager.Shutdown();
            SaveManager.Init(_store);
            Assert.AreEqual(123, SaveManager.Load<Progress>().Coin);
        }

        [Test]
        // 删除并重建后，旧对象的修改不应影响新对象。
        public void DeleteDetachesOldInstance()
        {
            var old = SaveManager.Load<Progress>();
            SaveManager.Save<Progress>();
            SaveManager.Delete<Progress>();
            var fresh = SaveManager.Load<Progress>();
            old.Coin++;
            Assert.IsFalse(SaveManager.IsDirty<Progress>());
            Assert.AreEqual(0, fresh.Coin);
            Assert.IsFalse(SaveManager.Has<Progress>());
        }

        [Test]
        // 不同数据类型使用相同的键时，应在覆盖数据前报错。
        public void DuplicateKeysFail()
        {
            SaveManager.Load<Progress>();
            Assert.Throws<InvalidOperationException>(() => SaveManager.Load<Duplicate>());
        }

        [Test]
        // 空存档应保留原样，同时拒绝含有路径分隔符的键。
        public void InvalidInputDoesNotOverwriteFile()
        {
            _store.Save("progress", "");
            Assert.Throws<InvalidDataException>(() => SaveManager.Load<Progress>());
            SaveManager.SaveAll();
            Assert.AreEqual("", _store.Load("progress"));
            Assert.Throws<ArgumentException>(() => _store.Delete("../escape"));
        }

        [Test]
        // 连续覆盖后，主文件保存最新值，备份保留上一次的值。
        public void RepeatedWritesKeepLastBackup()
        {
            _store.Save("progress", "1");
            _store.Save("progress", "2");
            _store.Save("progress", "3");
            Assert.AreEqual("3", _store.Load("progress"));
            Assert.AreEqual("2", File.ReadAllText(Path.Combine(_folder, "save_progress.json.bak")));
        }

        [Test]
        // 用同名目录阻止临时文件创建，验证失败项保留标记且其他键仍可保存。
        public void FailedWriteRemainsDirtyAndOtherKeysStillSave()
        {
            Directory.CreateDirectory(Path.Combine(_folder, "save_progress.json.tmp"));
            SaveManager.Load<Progress>().Coin++;
            SaveManager.Load<Other>().Level++;
            SaveManager.MarkDirty<Other>();
            Assert.Throws<AggregateException>(() => SaveManager.SaveAll());
            Assert.IsTrue(SaveManager.IsDirty<Progress>());
            Assert.IsFalse(SaveManager.IsDirty<Other>());
            Assert.IsTrue(SaveManager.Has<Other>());
        }
    }
}
