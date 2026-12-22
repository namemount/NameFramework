using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace NameFramework.Save
{
    // 在 Unity 主线程管理存档。每种数据类型对应一个缓存实例和一个持久化键。
    public static class SaveManager
    {
        // 不同系统读取同一类型时共享对象，避免重复反序列化。
        private static readonly Dictionary<Type, object> _cache = new Dictionary<Type, object>();
        // 集合会去重。同一份数据连续修改多次，只需在下一轮保存时写入一次。
        private static readonly HashSet<Type> _dirty = new HashSet<Type>();
        // 忽略大小写检查键冲突，避免两个类型在 Windows 上写入同一个文件。
        private static readonly Dictionary<string, Type> _owners =
            new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
        private static ISaveStorage _storage;

        public static bool IsInitialized => _storage != null;
        private static ISaveStorage Storage => _storage ??
            throw new InvalidOperationException("Call SaveManager.Init first.");

        // 游戏启动时选择一次存储方式。切换前先调用 Shutdown 释放旧缓存。
        public static void Init(ISaveStorage backend, bool autoSave = true, float autoSaveInterval = 30f)
        {
            if (IsInitialized) throw new InvalidOperationException("SaveManager already initialized.");
            if (backend == null) throw new ArgumentNullException(nameof(backend));
            if (autoSave && Application.isPlaying) AutoSave.Create(autoSaveInterval);
            _storage = backend;
        }

        // 即使关闭了域重载，重新进入播放模式时也要清除上一轮的静态状态。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            AutoSave.Release();
            // 解除旧对象的回调，防止外部持有的旧引用再次触发标脏。
            foreach (var item in _cache.Values)
                if (item is SaveData data) data.Changed = null;
            _cache.Clear();
            _dirty.Clear();
            _owners.Clear();
            _storage = null;
        }

        // 默认先保存再释放。保存抛出异常时保留缓存，方便重试。传入 false 会丢弃未保存的修改。
        public static void Shutdown(bool saveChanges = true)
        {
            if (saveChanges) SaveAll();
            ResetState();
        }

        // 从类型的 SaveKey 特性取得固定键。首次使用该键时登记所属类型。
        private static string Key(Type type)
        {
            string key = type.GetCustomAttribute<SaveKeyAttribute>()?.Key;
            if (string.IsNullOrWhiteSpace(key))
                throw new InvalidOperationException($"Missing SaveKey on {type.FullName}.");
            if (_owners.TryGetValue(key, out Type owner) && owner != type)
                throw new InvalidOperationException($"Duplicate key '{key}' on {type} and {owner}.");
            _owners[key] = type;
            return key;
        }

        // 检查存储中是否已有记录。首次加载产生的默认对象可能只存在于内存中。
        public static bool Has<T>() => Storage.HasKey(Key(typeof(T)));
        // 检查是否有等待写入的修改。
        public static bool IsDirty<T>() => _dirty.Contains(typeof(T));

        // 优先返回缓存。只有存储中没有记录时才创建默认对象。
        public static T Load<T>() where T : class, new()
        {
            Type type = typeof(T);
            if (_cache.TryGetValue(type, out object cached)) return (T)cached;
            string key = Key(type);
            T value;
            if (Storage.HasKey(key))
            {
                // 先读取并解析，成功后再缓存，避免用默认数据覆盖读取失败的存档。
                string json = Storage.Load(key);
                if (string.IsNullOrWhiteSpace(json))
                    throw new InvalidDataException($"Empty save: {key}");
                value = JsonUtility.FromJson<T>(json) ??
                    throw new InvalidDataException($"Invalid save: {key}");
            }
            else value = new T();

            _cache.Add(type, value);
            // 将数据对象的变更通知绑定到当前类型，属性赋值时只标脏，不立即写入。
            if (value is SaveData data) data.Changed = () => _dirty.Add(type);
            return value;
        }

        // 普通数据类直接修改字段后，由调用方手动标记。
        public static void MarkDirty<T>()
        {
            if (!_cache.ContainsKey(typeof(T)))
                throw new InvalidOperationException($"Load {typeof(T)} before editing.");
            _dirty.Add(typeof(T));
        }

        // 立即保存已经加载的对象。先标脏，确保写入失败后仍可重试。
        public static void Save<T>()
        {
            MarkDirty<T>();
            Write(typeof(T));
        }

        private static void Write(Type type)
        {
            Storage.Save(Key(type), JsonUtility.ToJson(_cache[type]));
            // 存储写入正常返回后才清除标记。
            _dirty.Remove(type);
        }

        // 批量保存有改动的类型。某一项失败时继续保存其余项，最后统一报告异常。
        public static void SaveAll()
        {
            if (_dirty.Count == 0) return;
            List<Exception> errors = null;
            // 遍历快照，因为 Write 成功后会从原集合移除该类型。
            foreach (Type type in new List<Type>(_dirty))
            {
                try { Write(type); }
                catch (Exception ex)
                {
                    if (errors == null) errors = new List<Exception>();
                    errors.Add(new IOException($"Could not save {type.FullName}.", ex));
                }
            }
            if (errors != null) throw new AggregateException(errors);
        }

        // 先删除持久化记录，再解除回调并清理缓存。调用方应重新 Load 获取新实例。
        public static void Delete<T>()
        {
            Type type = typeof(T);
            Storage.Delete(Key(type));
            if (_cache.TryGetValue(type, out object item) && item is SaveData data)
                data.Changed = null;
            _cache.Remove(type);
            _dirty.Remove(type);
        }
    }
}
