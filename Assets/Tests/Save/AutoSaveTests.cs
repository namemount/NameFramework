using System.Collections;
using NameFramework.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NameFramework.Tests
{
    public class AutoSaveTests
    {
        [UnityTest]
        public IEnumerator RuntimeLifecycle()
        {
            yield return new EnterPlayMode();
            var folder = System.IO.Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            var store = new FileStorage(folder);
            try
            {
                SaveManager.Init(store);
                var first = Object.FindFirstObjectByType<AutoSave>();
                Assert.IsNotNull(first);
                SaveManager.Load<SaveTests.Progress>().Coin = 1;
                SaveManager.Shutdown(false);
                Assert.IsFalse(store.HasKey("progress"));

                SaveManager.Init(store, autoSave: false);
                Assert.IsNull(Object.FindFirstObjectByType<AutoSave>());
                SaveManager.Load<SaveTests.Progress>().Coin = 2;
                yield return null;
                Assert.IsTrue(first == null);
                Assert.IsFalse(store.HasKey("progress"));
                SaveManager.Shutdown();

                SaveManager.Init(store, autoSaveInterval: 1f);
                var data = SaveManager.Load<SaveTests.Progress>();
                Assert.AreEqual(2, data.Coin);
                data.Coin = 3;
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.IsFalse(SaveManager.IsDirty<SaveTests.Progress>());
                SaveManager.Shutdown(false);
                SaveManager.Init(store);
                Assert.AreEqual(3, SaveManager.Load<SaveTests.Progress>().Coin);
            }
            finally
            {
                SaveManager.Shutdown(false);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
            yield return new ExitPlayMode();
        }
    }
}
