using System;
using System.IO;
using NameFramework.Editor;
using NameFramework.Save;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace NameFramework.Tests
{
    public sealed class SaveDocumentTests
    {
        public sealed class Wallet : SaveData
        {
            public int Coin { get; set; } = 12;
        }

        public sealed class Options : SaveData
        {
            public bool Music = true;
        }

        private string _path;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine("Library", "SaveDocumentTests", Guid.NewGuid().ToString("N"), "save.json");
        }

        [Test]
        public void CreateOnceAndPreserveUnknownDataWhenAddingTypes()
        {
            SaveDocument document = new SaveDocument(_path, new[] { typeof(Wallet) });
            Assert.IsFalse(document.Exists);
            document.Write(document.WithDefaults(), true);
            Assert.Throws<InvalidOperationException>(() => document.Write(document.WithDefaults(), true));
            Assert.AreEqual(12, new SaveFile(_path).Read()["Wallet"].ToObject<Wallet>().Coin);

            document.Root["Wallet"]["Coin"] = 999;
            document.Root["Legacy"] = new JObject { ["Date"] = "2025-01-01T00:00:00+08:00" };
            document.Write(document.Root, false);
            Assert.AreEqual(12, (int)new SaveFile(_path + ".bak").Read()["Wallet"]["Coin"]);

            SaveDocument updated = new SaveDocument(_path, new[] { typeof(Wallet), typeof(Options) });
            CollectionAssert.AreEqual(new[] { "Options" }, updated.Missing);
            updated.Write(updated.WithDefaults(), false);
            JObject root = new SaveFile(_path).Read();
            Assert.AreEqual(999, root["Wallet"].ToObject<Wallet>().Coin);
            Assert.IsTrue((bool)root["Options"]["Music"]);
            Assert.AreEqual("2025-01-01T00:00:00+08:00", (string)root["Legacy"]["Date"]);
        }

        [Test]
        public void RecoverBackupAndRejectInvalidJson()
        {
            Type[] types = { typeof(Wallet) };
            new SaveFile(_path + ".bak").Write(new JObject { ["Wallet"] = new JObject { ["Coin"] = 42 } });
            SaveDocument restored = new SaveDocument(_path, types);
            Assert.IsTrue(restored.Exists);
            Assert.AreEqual(42, (int)restored.Root["Wallet"]["Coin"]);
            Assert.Catch<JsonException>(() => SaveFile.ParseObject("{\"Coin\":1,\"Coin\":2}"));
            Assert.Catch<JsonException>(() => SaveFile.ParseObject("{}{}"));
            File.WriteAllText(_path, "invalid");
            File.WriteAllText(_path + ".bak", "invalid");
            Assert.Catch<JsonException>(() => new SaveDocument(_path, types));
            Assert.AreEqual("invalid", File.ReadAllText(_path));
        }

        [Test]
        public void RejectStaleDraftsAndIncompatibleValues()
        {
            Type[] types = { typeof(Wallet) };
            SaveDocument first = new SaveDocument(_path, types);
            SaveDocument second = new SaveDocument(_path, types);
            first.Write(first.WithDefaults(), true);
            Assert.Throws<InvalidOperationException>(() => second.Write(second.WithDefaults(), true));
            first.Root["Wallet"]["Coin"] = "invalid";
            Assert.Catch<JsonException>(() => first.Write(first.Root, false));
            Assert.AreEqual(12, (int)new SaveFile(_path).Read()["Wallet"]["Coin"]);
            File.WriteAllText(_path, "{}");
            Assert.Throws<InvalidOperationException>(() => first.Write(first.Root, false));
            Assert.AreEqual("{}", File.ReadAllText(_path));
        }
    }
}
