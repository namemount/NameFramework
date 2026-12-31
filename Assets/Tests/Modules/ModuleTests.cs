using System.Collections;
using NameFramework.Event;
using NameFramework.Resource;
using NameFramework.Scene;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NameFramework.Tests
{
    public class EventTests
    {
        [TearDown]
        public void CleanUp() => EventManager.Clear();

        [Test]
        public void NamesSeparateListenersAndAllowRemovalDuringTrigger()
        {
            int coins = 0;
            int gems = 0;
            void Once(int value)
            {
                coins += value;
                EventManager.RemoveListener<int>("Coins", Once);
            }
            EventManager.AddListener<int>("Coins", Once);
            EventManager.AddListener<int>("Coins", value => coins += value);
            EventManager.AddListener<int>("Gems", value => gems += value);
            EventManager.Trigger("Coins", 2);
            EventManager.Trigger("Coins", 3);
            EventManager.Clear("Coins");
            EventManager.Trigger("Coins", 10);
            EventManager.Trigger("Gems", 4);
            EventManager.Clear();
            EventManager.Trigger("Gems", 5);
            Assert.AreEqual(7, coins);
            Assert.AreEqual(4, gems);
        }

        [Test]
        public void MultipleArgumentsAndSignatureChecks()
        {
            string result = "";
            void Pair(int id, string item) => result = id + item;
            EventManager.AddListener<int, string>("Item", Pair);
            Assert.Throws<System.InvalidOperationException>(() => EventManager.Trigger("Item", 1));
            Assert.Throws<System.InvalidOperationException>(() => EventManager.AddListener("Item", () => { }));
            Assert.Throws<System.InvalidOperationException>(() => EventManager.RemoveListener<string>("Item", value => { }));
            EventManager.Trigger("Item", 1, "A");
            Assert.AreEqual("1A", result);
            EventManager.RemoveListener<int, string>("Item", Pair);

            // 最后一个监听移除后，同名事件可以换一组参数。
            EventManager.AddListener<int, string, int>("Item", (id, item, count) => result = id + item + count);
            EventManager.Trigger("Item", 2, "B", 3);
            Assert.AreEqual("2B3", result);
        }

        [UnityTest]
        public IEnumerator ComponentPairsEnableAndDisable()
        {
            GameObject host = new GameObject("Listener");
            TestListener listener = host.AddComponent<TestListener>();
            EventManager.Trigger("Start");
            host.SetActive(false);
            EventManager.Trigger("Start");
            host.SetActive(true);
            EventManager.Trigger("Start");
            UnityEngine.Object.Destroy(host);
            yield return null;
            EventManager.Trigger("Start");
            Assert.AreEqual(2, listener.Calls);
        }
    }

    public class ModuleTests
    {

        [UnityTest]
        public IEnumerator ResourceCacheAndRelease()
        {
            const string path = "NameFrameworkExample";
            ResourceManager.Clear();
            TextAsset asset = ResourceManager.Load<TextAsset>(path);
            Assert.IsNotNull(asset);
            TextAsset result = null;
            ResourceManager.LoadAsync<TextAsset>(path, value => result = value);
            Assert.AreSame(asset, result);
            ResourceManager.Release(path);
            result = null;
            ResourceManager.LoadAsync<TextAsset>(path, value => result = value);
            Assert.IsNull(result);
            for (int i = 0; i < 180 && result == null; i++) yield return null;
            Assert.AreEqual(asset, result);
            Assert.IsNull(ResourceManager.Load<TextAsset>("NameFrameworkMissing"));
            ResourceManager.Clear();
        }

        [UnityTest]
        public IEnumerator SceneLoadingAndReload()
        {
            Assert.IsFalse(SceneLoader.Load("NameFrameworkMissing"));
            float progress = -1f;
            bool done = false;
            Assert.IsTrue(SceneLoader.LoadAsync("SampleScene", value => progress = value, () => done = true));
            Assert.IsFalse(SceneLoader.Load("SampleScene"));
            for (int i = 0; i < 300 && !done; i++) yield return null;
            Assert.IsTrue(done);
            Assert.AreEqual(1f, progress);
            Assert.IsTrue(SceneLoader.Reload());
            Assert.IsFalse(SceneLoader.Reload());
            yield return null;
            yield return null;
            Assert.IsFalse(SceneLoader.IsLoading);
        }
    }
}
