using System;
using UnityEngine;

namespace NameFramework.Save
{
    // 建议挂在一个跨场景保留的对象上。此组件只负责触发保存，存储方式由游戏入口初始化。
    [DisallowMultipleComponent]
    public sealed class AutoSave : MonoBehaviour
    {
        // 自动保存间隔，单位为秒。
        [SerializeField, Min(1f)] private float interval = 30f;
        private float elapsed;

        private void Update()
        {
            // 使用不受 timeScale 影响的时间，游戏逻辑暂停时仍可计时。
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= interval) Flush();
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
            elapsed = 0f;
            if (!SaveManager.IsInitialized) return;
            try { SaveManager.SaveAll(); }
            catch (Exception ex) { Debug.LogException(ex, this); }
        }
    }
}
