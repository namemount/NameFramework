using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace NameFramework.Save
{
    // 每个键对应一个 JSON 文件。运行平台需要支持文件系统及 File.Replace。
    public sealed class FileStorage : ISaveStorage
    {
        private readonly string _directory;

        // 默认使用应用的持久化目录，测试时可通过另一个构造函数传入独立目录。
        public FileStorage() : this(Path.Combine(Application.persistentDataPath, "NameFramework")) { }
        public FileStorage(string directory) => _directory = Path.GetFullPath(directory);

        private string FilePath(string key)
        {
            // 限制文件名字符，拒绝路径分隔符，防止键指向存档目录之外。
            if (string.IsNullOrEmpty(key) || !Regex.IsMatch(key, @"\A[A-Za-z0-9_.-]{1,120}\z"))
                throw new ArgumentException("Invalid save key.", nameof(key));
            return Path.Combine(_directory, "save_" + key + ".json");
        }

        public bool HasKey(string key) => File.Exists(FilePath(key));
        public string Load(string key) => File.ReadAllText(FilePath(key));

        public void Save(string key, string value)
        {
            string path = FilePath(key);
            Directory.CreateDirectory(_directory);
            // 先写同目录的临时文件，避免写入中断时直接截断原文件。
            string temp = path + ".tmp";
            File.WriteAllText(temp, value);
            // 首次保存直接移动。覆盖时将上一版保留为 .bak，读取时不会自动恢复备份。
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }

        public void Delete(string key)
        {
            string path = FilePath(key);
            if (!Directory.Exists(_directory)) return;
            // 重置进度时一并删除临时文件和备份。
            File.Delete(path + ".tmp");
            File.Delete(path + ".bak");
            File.Delete(path);
        }
    }
}
