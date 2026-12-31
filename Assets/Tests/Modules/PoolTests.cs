using System.Collections;
using NameFramework.Pool;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NameFramework.Tests
{
    public class PoolTests
    {
        private GameObject _prefab;
        private GameObject _other;

        [SetUp]
        public void SetUp()
        {
            _prefab = new GameObject("Bullet");
            _other = new GameObject("Bullet");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            PoolManager.MaxCacheCount = 100;
            Object.Destroy(_prefab);
            Object.Destroy(_other);
            Object.Destroy(GameObject.Find("NameFramework.Pool"));
            yield return null;
        }

        [Test]
        public void SameNameAndDoubleRelease()
        {
            GameObject first = PoolManager.Get(_prefab);
            first.transform.localScale = Vector3.one * 4f;
            PoolManager.Release(first);
            LogAssert.Expect(LogType.Warning, "对象未从池中取出或已回收，忽略本次回收。");
            PoolManager.Release(first);
            GameObject other = PoolManager.Get(_other);
            Assert.AreNotSame(first, other);
            _other.transform.position = Vector3.right * 10f;
            GameObject reused = PoolManager.Get(_prefab, Vector3.up, Quaternion.identity, _other.transform);
            Assert.AreSame(first, reused);
            Assert.AreEqual(Vector3.up, reused.transform.position);
            Assert.AreEqual(Vector3.one, reused.transform.localScale);
            Assert.AreSame(_other.transform, reused.transform.parent);
            Assert.IsTrue(reused.activeSelf);
            GameObject next = PoolManager.Get(_prefab);
            Assert.AreNotSame(first, next);
            PoolManager.Release(next);
            PoolManager.Release(other);
            PoolManager.Release(first);
        }

        [UnityTest]
        public IEnumerator PreloadLimitAndClear()
        {
            PoolManager.MaxCacheCount = 1;
            PoolManager.Preload(_prefab, 5);
            Transform storage = GameObject.Find("NameFramework.Pool").transform.GetChild(0);
            Assert.AreEqual(1, storage.childCount);
            GameObject idle = storage.GetChild(0).gameObject;
            Assert.IsFalse(idle.activeInHierarchy);
            Assert.AreSame(idle, PoolManager.Get(_prefab));
            GameObject extra = PoolManager.Get(_prefab);
            PoolManager.Release(idle);
            PoolManager.Release(extra);
            yield return null;
            Assert.IsTrue(extra == null);
            GameObject active = PoolManager.Get(_other);
            PoolManager.Clear(_prefab);
            yield return null;
            Assert.IsTrue(idle == null);
            Assert.IsTrue(active.activeSelf);
            PoolManager.ClearAll();
            PoolManager.Release(active);
            Assert.AreSame(active, PoolManager.Get(_other));
            PoolManager.Release(active);
            PoolManager.ClearAll();
            yield return null;
            Assert.IsTrue(active == null);
        }

        [UnityTest]
        public IEnumerator OldDelayCannotReleaseReusedInstance()
        {
            GameObject first = PoolManager.Get(_prefab);
            GameObject second = PoolManager.Get(_prefab);
            PoolManager.Release(first, 0.03f);
            PoolManager.Release(second, 0.03f);
            Assert.IsTrue(first.activeSelf);
            PoolManager.Release(first);
            Assert.AreSame(first, PoolManager.Get(_prefab));
            yield return new WaitForSeconds(0.08f);
            Assert.IsTrue(first.activeSelf);
            Assert.IsFalse(second.activeSelf);
            PoolManager.Release(first);
        }

        [UnityTest]
        public IEnumerator DestroyedIdleObjectAndSceneUnload()
        {
            GameObject old = PoolManager.Get(_prefab);
            PoolManager.Release(old);
            Object.Destroy(old);
            yield return null;
            GameObject replacement = PoolManager.Get(_prefab);
            Assert.IsTrue(replacement.activeSelf);
            PoolManager.Release(replacement);
            yield return SceneManager.LoadSceneAsync("SampleScene");
            Assert.IsTrue(replacement == null);
            Assert.IsNull(GameObject.Find("NameFramework.Pool"));
        }
    }
}
