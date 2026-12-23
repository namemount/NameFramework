using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("NameFramework.Save.Tests")]

namespace NameFramework.Save
{
    // 仅在 Unity 主线程访问。根节点保留未加载的数据，缓存供业务层共享。
    public static class SaveManager
    {
        private static readonly Dictionary<Type, SaveData> _cache = new Dictionary<Type, SaveData>();
        private static readonly HashSet<Type> _dirty = new HashSet<Type>();
        private static readonly Dictionary<string, Type> _owners = new Dictionary<string, Type>();
        private static SaveFile _file;
        private static JObject _root;

        private static string DefaultPath => Path.Combine(Application.persistentDataPath, "NameFramework", "save.json");
        public static bool IsInitialized => _file != null;

        private static void EnsureInitialized()
        {
            if (!IsInitialized)
                Init(DefaultPath);
        }

        internal static void Init(string path, float interval = 30f)
        {
            if (IsInitialized) throw new InvalidOperationException("SaveManager already initialized.");
            var file = new SaveFile(path);
            _root = file.Read();
            _file = file;
            if (Application.isPlaying) AutoSave.Create(interval);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            AutoSave.Release();
            ClearCache();
            _file = null;
            _root = null;
        }

        private static void ClearCache()
        {
            foreach (var data in _cache.Values) data.Changed = null;
            _cache.Clear();
            _dirty.Clear();
            _owners.Clear();
        }

        public static void Shutdown(bool saveChanges = true)
        {
            if (IsInitialized && saveChanges) SaveAll();
            ResetState();
        }

        private static Type Register<T>() where T : SaveData
        {
            EnsureInitialized();
            var type = typeof(T);
            if (_owners.TryGetValue(type.Name, out var owner) && owner != type)
                throw new InvalidOperationException($"Duplicate save key: {owner} and {type}");
            _owners[type.Name] = type;
            return type;
        }

        public static T Load<T>() where T : SaveData, new()
        {
            var type = Register<T>();
            if (_cache.TryGetValue(type, out var cached)) return (T)cached;

            var node = _root[type.Name];
            var data = node == null ? new T() : node.ToObject<T>();
            if (data == null) throw new InvalidDataException(type.Name);
            data.Changed = () => _dirty.Add(type);
            _cache.Add(type, data);
            if (node == null) _dirty.Add(type);
            return data;
        }

        // Has 只查询已落盘的节点。
        public static bool Has<T>() where T : SaveData
        {
            var type = Register<T>();
            return _root.ContainsKey(type.Name);
        }

        public static bool IsDirty<T>() where T : SaveData => _dirty.Contains(Register<T>());

        private static Type Loaded<T>() where T : SaveData
        {
            var type = Register<T>();
            if (!_cache.ContainsKey(type)) throw new InvalidOperationException($"Load {type.Name} first.");
            return type;
        }

        public static void MarkDirty<T>() where T : SaveData => _dirty.Add(Loaded<T>());

        public static void Save<T>() where T : SaveData
        {
            var type = Loaded<T>();
            _dirty.Add(type);
            Write(new[] { type });
        }

        public static void SaveAll()
        {
            EnsureInitialized();
            if (_dirty.Count != 0) Write(new List<Type>(_dirty));
        }

        private static void Write(ICollection<Type> types)
        {
            // 整批成功后才发布新快照，失败时保留所有待保存标记。
            var next = (JObject)_root.DeepClone();
            foreach (var type in types) next[type.Name] = JObject.FromObject(_cache[type]);
            _file.Write(next);
            _root = next;
            _dirty.ExceptWith(types);
        }

        public static void Delete<T>() where T : SaveData
        {
            var type = Register<T>();
            if (_root.ContainsKey(type.Name))
            {
                var next = (JObject)_root.DeepClone();
                next.Remove(type.Name);
                _file.Write(next);
                _root = next;
            }
            if (_cache.TryGetValue(type, out var data)) data.Changed = null;
            _cache.Remove(type);
            _dirty.Remove(type);
        }

        public static void DeleteAll()
        {
            // 即使存档和备份都已损坏，也允许显式重置。
            if (!IsInitialized)
            {
                new SaveFile(DefaultPath).Delete();
                return;
            }
            _file.Delete();
            _root = new JObject();
            ClearCache();
        }
    }
}
