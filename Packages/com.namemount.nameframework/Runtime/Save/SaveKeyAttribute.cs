using System;

namespace NameFramework.Save
{
    // 为每个存档类指定唯一且稳定的键，例如 [SaveKey("game_data")]。重命名类时保留原键才能读取旧存档。
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class SaveKeyAttribute : Attribute
    {
        public string Key { get; }
        public SaveKeyAttribute(string key) => Key = key;
    }
}
