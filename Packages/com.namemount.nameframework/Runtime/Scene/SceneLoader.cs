using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NameFramework.Scene
{
    public static class SceneLoader
    {
        public static bool IsLoading { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            IsLoading = false;
        }

        public static bool Reload() => Load(SceneManager.GetActiveScene().path);

        public static bool Load(string scene)
        {
            if (!CanLoad(scene)) return false;
            // LoadScene 到下一帧才完成，期间拦截重复点击。
            IsLoading = true;
            SceneManager.sceneLoaded += OnLoaded;
            try { SceneManager.LoadScene(scene); }
            catch { Reset(); throw; }
            return true;
        }

        private static void OnLoaded(UnityEngine.SceneManagement.Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Reset();
        }

        public static bool LoadAsync(string scene, Action<float> onProgress = null, Action onComplete = null)
        {
            if (!CanLoad(scene)) return false;
            AsyncOperation operation = SceneManager.LoadSceneAsync(scene);
            if (operation == null) return false;

            IsLoading = true;
            operation.completed += result =>
            {
                IsLoading = false;
                onProgress?.Invoke(1f);
                onComplete?.Invoke();
            };
            if (onProgress != null) ReportProgress(operation, onProgress);
            return true;
        }

        private static async void ReportProgress(AsyncOperation operation, Action<float> onProgress)
        {
            while (!operation.isDone)
            {
                onProgress(operation.progress);
                await System.Threading.Tasks.Task.Yield();
            }
        }

        private static bool CanLoad(string scene)
        {
            return !IsLoading && !string.IsNullOrWhiteSpace(scene) &&
                Application.CanStreamedLevelBeLoaded(scene);
        }
    }
}
