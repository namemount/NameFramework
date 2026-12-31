using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NameFramework.Resource
{
    public static class ResourceManager
    {
        // 同一路径可以加载不同类型，例如 Texture2D 和 Sprite。
        private static readonly Dictionary<string, Dictionary<Type, Object>> _cache =
            new Dictionary<string, Dictionary<Type, Object>>(StringComparer.OrdinalIgnoreCase);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => _cache.Clear();

        public static void Release(string path) => _cache.Remove(path);

        public static T Load<T>(string path) where T : Object
        {
            Dictionary<Type, Object> entry = GetEntry(path);
            if (entry.TryGetValue(typeof(T), out Object cached) && cached != null)
                return (T)cached;

            T asset = Resources.Load<T>(path);
            if (asset != null) entry[typeof(T)] = asset;
            return asset;
        }

        public static void LoadAsync<T>(string path, Action<T> onComplete) where T : Object
        {
            if (onComplete == null) throw new ArgumentNullException(nameof(onComplete));
            Dictionary<Type, Object> entry = GetEntry(path);
            if (entry.TryGetValue(typeof(T), out Object cached) && cached != null)
            {
                onComplete((T)cached);
                return;
            }

            ResourceRequest request = Resources.LoadAsync<T>(path);
            request.completed += operation =>
            {
                T asset = request.asset as T;
                // 加载途中若已 Release，旧字典已移出缓存，不会重新占用该路径。
                if (asset != null) entry[typeof(T)] = asset;
                onComplete(asset);
            };
        }

        private static Dictionary<Type, Object> GetEntry(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("资源路径不能为空", nameof(path));
            if (!_cache.TryGetValue(path, out Dictionary<Type, Object> entry))
            {
                entry = new Dictionary<Type, Object>();
                _cache.Add(path, entry);
            }
            return entry;
        }
    }
}
