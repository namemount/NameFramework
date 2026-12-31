using System.Collections;
using NameFramework.Event;
using NameFramework.Resource;
using NameFramework.Scene;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NameFramework.Tests
{
    public class ModuleTests
    {
        [Test]
        public void EventsUseMessageTypeAndAllowUnregisterDuringSend()
        {
            int sum = 0;
            void Once(int value)
            {
                sum += value;
                EventManager.Unregister<int>(Once);
            }
            void Always(int value) => sum += value;
            EventManager.Register<int>(Once);
            EventManager.Register<int>(Always);
            try
            {
                EventManager.Send(2f);
                EventManager.Send(2);
                EventManager.Send(3);
                Assert.AreEqual(7, sum);
            }
            finally
            {
                EventManager.Unregister<int>(Once);
                EventManager.Unregister<int>(Always);
            }
        }

        [UnityTest]
        public IEnumerator DestroyingOwnerRemovesListener()
        {
            GameObject host = new GameObject("Listener");
            int calls = 0;
            EventManager.Register<int>(value => calls++, host.AddComponent<TestListener>());
            EventManager.Send(1);
            UnityEngine.Object.Destroy(host);
            yield return null;
            EventManager.Send(1);
            Assert.AreEqual(1, calls);
        }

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
