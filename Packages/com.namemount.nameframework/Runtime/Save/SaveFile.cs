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

        private static JObject Parse(string path)
        {
            // 保留日期形式的字符串，避免改写尚未加载的节点。
            using var reader = new JsonTextReader(new StringReader(File.ReadAllText(path)))
            {
                DateParseHandling = DateParseHandling.None
            };
            var root = JObject.Load(reader, new JsonLoadSettings
            {
                DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
            });
            if (reader.Read()) throw new JsonReaderException("Unexpected trailing content.");
            foreach (var property in root.Properties())
                if (!(property.Value is JObject))
                    throw new JsonReaderException($"Invalid save node: {property.Name}");
            return root;
        }

        public JObject Read()
        {
            try { return Parse(_filePath); }
            catch (FileNotFoundException) when (!File.Exists(_backupPath)) { return new JObject(); }
            catch (DirectoryNotFoundException) { return new JObject(); }
            catch (FileNotFoundException) { }
            catch (JsonException) when (File.Exists(_backupPath)) { }

            // 备份验证成功后才恢复，避免损坏的主文件覆盖有效备份。
            var root = Parse(_backupPath);
            File.Copy(_backupPath, _tempPath, true);
            Replace(null);
            return root;
        }

        public void Write(JObject root)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath));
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
