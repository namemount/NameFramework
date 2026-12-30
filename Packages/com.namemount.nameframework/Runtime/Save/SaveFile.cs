using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NameFramework.Save
{
    internal sealed class SaveFile
    {
        private readonly string _filePath;
        private readonly string _tempPath;
        private readonly string _backupPath;

        public SaveFile(string filePath)
        {
            _filePath = Path.GetFullPath(filePath);
            _tempPath = _filePath + ".tmp";
            _backupPath = _filePath + ".bak";
        }

        internal static JObject ParseObject(string json)
        {
            // 保留日期形式的字符串，避免改写尚未加载的节点。
            using JsonTextReader reader = new JsonTextReader(new StringReader(json))
            {
                DateParseHandling = DateParseHandling.None
            };
            JObject root = JObject.Load(reader, new JsonLoadSettings
            {
                DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
            });
            if (reader.Read()) throw new JsonReaderException("Unexpected trailing content.");
            return root;
        }

        internal static JObject ParseRoot(string json)
        {
            JObject root = ParseObject(json);
            // 每个顶层节点都应对应一个存档对象。
            foreach (JProperty property in root.Properties())
                if (!(property.Value is JObject))
                    throw new JsonReaderException($"Invalid save node: {property.Name}");
            return root;
        }

        public JObject Read() => Read(out _);

        internal JObject Read(out string snapshot)
        {
            snapshot = null;
            try
            {
                snapshot = File.ReadAllText(_filePath);
                return ParseRoot(snapshot);
            }
            catch (FileNotFoundException) when (!File.Exists(_backupPath)) { return new JObject(); }
            catch (DirectoryNotFoundException) { return new JObject(); }
            catch (FileNotFoundException) { }
            catch (JsonException) when (File.Exists(_backupPath)) { }

            // 备份验证成功后才恢复，避免损坏的主文件覆盖有效备份。
            snapshot = File.ReadAllText(_backupPath);
            JObject root = ParseRoot(snapshot);
            File.Copy(_backupPath, _tempPath, true);
            Replace(null);
            return root;
        }

        public void Write(JObject root)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath));
            // 先写同目录临时文件，写入中断时保留原存档。
            File.WriteAllText(_tempPath, root.ToString(Formatting.Indented));
            Replace(_backupPath);
        }

        private void Replace(string backup)
        {
            if (File.Exists(_filePath)) File.Replace(_tempPath, _filePath, backup);
            else File.Move(_tempPath, _filePath);
        }

        public void Delete()
        {
            if (!Directory.Exists(Path.GetDirectoryName(_filePath))) return;
            File.Delete(_tempPath);
            File.Delete(_backupPath);
            File.Delete(_filePath);
        }
    }
}
