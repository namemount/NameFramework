namespace NameFramework.Save
{
    // 同步键值存储接口。上层负责 JSON 转换，存储操作失败时应抛出异常。
    public interface ISaveStorage
    {
        // 检查键是否存在，以区分首次加载和已有记录读取失败。
        bool HasKey(string key);
        // 按键读取原始字符串。
        string Load(string key);
        // 写入新记录，或覆盖同键的旧记录。
        void Save(string key, string value);
        // 删除指定键及其关联的备份。
        void Delete(string key);
    }
}
