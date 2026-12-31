using NameFramework.Pool;
using UnityEngine;

namespace NameFramework.Examples
{
    public sealed class PoolExample : MonoBehaviour
    {
        public GameObject Prefab;

        private void Start()
        {
            if (Prefab != null) PoolManager.Preload(Prefab, 5);
        }

        [ContextMenu("生成并在两秒后回收")]
        private void Spawn()
        {
            if (!Application.isPlaying || Prefab == null) return;
            GameObject obj = PoolManager.Get(Prefab, transform.position, transform.rotation);
            PoolManager.Release(obj, 2f);
        }
    }
}
