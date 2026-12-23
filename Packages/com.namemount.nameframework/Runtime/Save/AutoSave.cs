using System;
using UnityEngine;

namespace NameFramework.Save
{
    // 由 SaveManager 管理，场景无需挂载。
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class AutoSave : MonoBehaviour
    {
        private static AutoSave _instance;
        private float _interval;
        private float _elapsed;

        internal static void Create(float seconds)
        {
            if (_instance != null) return;
            GameObject host = new GameObject("[NameFramework] AutoSave");
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<AutoSave>();
            _instance._interval = float.IsNaN(seconds) || float.IsInfinity(seconds)
                ? 30f : Mathf.Max(1f, seconds);
        }

        internal static void Release()
        {
            AutoSave current = _instance;
            _instance = null;
            if (current == null) return;
            // Destroy 延迟到帧末，先停止回调，避免误保存同帧重新初始化的数据。
            current.gameObject.SetActive(false);
            Destroy(current.gameObject);
        }

        private void Update()
        {
            if (this != _instance) return;
            // 使用不受 timeScale 影响的时间，游戏逻辑暂停时仍可计时。
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= _interval) Flush();
        }

        // 进入后台时尽快写入。系统强制结束进程时可能收不到退出回调。
        private void OnApplicationPause(bool paused)
        {
            if (paused) Flush();
        }

        private void OnApplicationQuit() => Flush();
        private void OnDisable() => Flush();

        // 每次尝试后重新计时。失败项保留脏标记，下一轮可再次尝试。
        private void Flush()
        {
            _elapsed = 0f;
            if (this != _instance || !SaveManager.IsInitialized) return;
            try { SaveManager.SaveAll(); }
            catch (Exception ex) { Debug.LogException(ex, this); }
        }
    }
}
