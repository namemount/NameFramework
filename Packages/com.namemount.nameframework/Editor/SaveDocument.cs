using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NameFramework.Save;
using Newtonsoft.Json.Linq;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("NameFramework.Save.Tests")]

namespace NameFramework.Editor
{
    // 窗口只持有磁盘快照和草稿，不初始化游戏的 SaveManager 缓存。
    internal sealed class SaveDocument
    {
        private readonly string _path;
        private readonly Dictionary<string, Type> _types = new Dictionary<string, Type>();
        private string _snapshot;

        public JObject Root { get; private set; }
        public bool Exists => _snapshot != null;
        public IEnumerable<string> Missing => _types.Keys.Where(key => !Root.ContainsKey(key));

        public SaveDocument(string path, IEnumerable<Type> types)
        {
            _path = path;
            foreach (Type type in types.OrderBy(item => item.Name, StringComparer.Ordinal))
            {
                if (type.IsAbstract || type.ContainsGenericParameters || type.GetConstructor(Type.EmptyTypes) == null)
                    continue;
                if (_types.TryGetValue(type.Name, out Type other))
                    throw new InvalidOperationException($"存档类型重名：{other.FullName} 和 {type.FullName}");
                _types.Add(type.Name, type);
            }

            // 与游戏保持相同的备份恢复规则，损坏且无法恢复时禁止覆盖。
            Root = new SaveFile(path).Read(out _snapshot);
        }

        public JObject WithDefaults()
        {
            JObject next = (JObject)Root.DeepClone();
            foreach (string key in Missing)
                next.Add(key, JObject.FromObject(Activator.CreateInstance(_types[key])));
            return next;
        }

        public void Write(JObject draft, bool creating)
        {
            bool changed = Exists
                ? !File.Exists(_path) || File.ReadAllText(_path) != _snapshot
                : File.Exists(_path) || File.Exists(_path + ".bak");
            if (creating == Exists || changed)
                throw new InvalidOperationException("存档文件已变化，请刷新后再操作。");

            JObject next = SaveFile.ParseRoot(draft.ToString());
            foreach (KeyValuePair<string, Type> entry in _types)
            {
                // 验证能按游戏类型读取，直接写原节点，保留旧版本或未知字段。
                if (next.TryGetValue(entry.Key, out JToken node) && node.ToObject(entry.Value) == null)
                    throw new InvalidDataException($"无法读取 {entry.Key}");
            }
            new SaveFile(_path).Write(next);
            _snapshot = File.ReadAllText(_path);
            Root = next;
        }
    }
}
