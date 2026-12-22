using UnityEngine;

namespace NameFramework.Save
{
    // 使用 Unity 的 PlayerPrefs 存储少量字符串数据。这里没有加密。
    public sealed class PlayerPrefsStorage : ISaveStorage
    {
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public string Load(string key) => PlayerPrefs.GetString(key);

        public void Save(string key, string value)
        {
            // 先更新键值，再显式请求持久化。批量保存多个键时，每个键都会单独提交。
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }

        public void Delete(string key)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}
