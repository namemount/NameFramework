using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NameFramework.Pool
{
    // 自动创建的场景对象负责保存两个字典和运行延迟回收协程。
    [AddComponentMenu("")]
    public sealed class PoolManager : MonoBehaviour
    {
        private static PoolManager _instance;
        private readonly Dictionary<GameObject, Stack<GameObject>> _pools = new Dictionary<GameObject, Stack<GameObject>>();
        private readonly Dictionary<GameObject, (GameObject Prefab, long Id)> _instances =
            new Dictionary<GameObject, (GameObject, long)>();
        private Transform _storage;
        private long _nextId;

        // 每种预制体最多保留的空闲数量，不限制正在使用的数量。
        public static int MaxCacheCount { get; set; } = 100;

        private static PoolManager Instance
        {
            get
            {
                if (_instance != null) return _instance;
                _instance = new GameObject("NameFramework.Pool").AddComponent<PoolManager>();
                // 在停用的父节点下创建，避免预加载时触发 OnEnable。
                _instance._storage = new GameObject("Inactive").transform;
                _instance._storage.gameObject.SetActive(false);
                _instance._storage.SetParent(_instance.transform, false);
                return _instance;
            }
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private Stack<GameObject> GetPool(GameObject prefab)
        {
            if (prefab == null) throw new System.ArgumentNullException(nameof(prefab));
            if (!_pools.TryGetValue(prefab, out Stack<GameObject> pool))
            {
                pool = new Stack<GameObject>();
                _pools.Add(prefab, pool);
            }
            return pool;
        }

        private GameObject Create(GameObject prefab)
        {
            GameObject obj = Instantiate(prefab, _storage, false);
            obj.SetActive(false);
            return obj;
        }

        public static void Preload(GameObject prefab, int count)
        {
            PoolManager manager = Instance;
            Stack<GameObject> pool = manager.GetPool(prefab);
            int target = Mathf.Min(count, MaxCacheCount);
            while (pool.Count < target) pool.Push(manager.Create(prefab));
        }

        public static GameObject Get(GameObject prefab, Transform parent = null)
        {
            if (prefab == null) throw new System.ArgumentNullException(nameof(prefab));
            Transform source = prefab.transform;
            Vector3 position = parent == null ? source.localPosition : parent.TransformPoint(source.localPosition);
            Quaternion rotation = parent == null ? source.localRotation : parent.rotation * source.localRotation;
            return Get(prefab, position, rotation, parent);
        }

        public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            PoolManager manager = Instance;
            Stack<GameObject> pool = manager.GetPool(prefab);
            GameObject obj = null;
            // 空闲期间被外部销毁的实例直接跳过。
            while (pool.Count > 0 && obj == null) obj = pool.Pop();
            if (obj == null) obj = manager.Create(prefab);

            obj.transform.SetParent(parent, false);
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.transform.localScale = prefab.transform.localScale;
            manager._instances.Add(obj, (prefab, ++manager._nextId));
            obj.SetActive(true);
            return obj;
        }

        public static void Release(GameObject obj, float delay = 0f)
        {
            if (obj == null) return;
            PoolManager manager = _instance;
            if (manager == null || !manager._instances.TryGetValue(obj, out (GameObject Prefab, long Id) entry))
            {
                Debug.LogWarning("对象未从池中取出或已回收，忽略本次回收。", obj);
                return;
            }
            if (delay > 0f)
            {
                manager.StartCoroutine(manager.ReleaseLater(obj, entry.Id, delay));
                return;
            }

            // 先移除记录，防止 OnDisable 再次回收。
            manager._instances.Remove(obj);
            obj.SetActive(false);
            Stack<GameObject> pool = entry.Prefab == null ? null : manager.GetPool(entry.Prefab);
            if (pool == null || pool.Count >= MaxCacheCount)
            {
                Destroy(obj);
                return;
            }
            obj.transform.SetParent(manager._storage, false);
            pool.Push(obj);
        }

        private IEnumerator ReleaseLater(GameObject obj, long id, float delay)
        {
            yield return new WaitForSeconds(delay);
            // 同一个实例可能已经被回收并再次取出。
            if (obj != null && _instances.TryGetValue(obj, out (GameObject Prefab, long Id) entry) && entry.Id == id)
                Release(obj);
        }

        public static void Clear(GameObject prefab)
        {
            if (_instance == null || prefab == null) return;
            if (_instance._pools.Remove(prefab, out Stack<GameObject> pool)) DestroyIdle(pool);
        }

        public static void ClearAll()
        {
            if (_instance == null) return;
            foreach (Stack<GameObject> pool in _instance._pools.Values) DestroyIdle(pool);
            _instance._pools.Clear();
        }

        private static void DestroyIdle(Stack<GameObject> pool)
        {
            foreach (GameObject obj in pool)
                if (obj != null) Destroy(obj);
        }
    }
}
