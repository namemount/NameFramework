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
            string folder = System.IO.Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            string path = System.IO.Path.Combine(folder, "save.json");
            try
            {
                SaveManager.Init(path);
                AutoSave first = Object.FindFirstObjectByType<AutoSave>();
                Assert.IsNotNull(first);
                SaveManager.Load<SaveTests.Progress>().Coin = 1;
                SaveManager.Shutdown(false);
                Assert.IsFalse(System.IO.File.Exists(path));

                SaveManager.Init(path);
                Assert.AreNotSame(first, Object.FindFirstObjectByType<AutoSave>());
                SaveManager.Load<SaveTests.Progress>().Coin = 2;
                // 等待旧组件销毁，确认它不会保存新会话的数据。
                yield return null;
                Assert.IsTrue(first == null);
                Assert.IsFalse(System.IO.File.Exists(path));
                SaveManager.Shutdown();

                SaveManager.Init(path, 1f);
                SaveTests.Progress data = SaveManager.Load<SaveTests.Progress>();
                Assert.AreEqual(2, data.Coin);
                data.Coin = 3;
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.IsFalse(SaveManager.IsDirty<SaveTests.Progress>());
                SaveManager.Shutdown(false);
                SaveManager.Init(path);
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
