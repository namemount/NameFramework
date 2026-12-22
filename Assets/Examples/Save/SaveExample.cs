using NameFramework.Save;
using UnityEngine;
using UnityEngine.Serialization;

namespace NameFramework.Examples
{
    // 示例使用独立的键，重置示例时只删除这条记录。
    [System.Serializable, SaveKey("nameframework.sample.progress")]
    public sealed class ExampleProgress : SaveData
    {
        // JsonUtility 保存带标记的私有字段，业务代码通过公开属性修改金币并触发标脏。
        [FormerlySerializedAs("coin"), SerializeField] private int _coin;
        public int Coin { get => _coin; set => SetField(ref _coin, value); }
    }

    public sealed class SaveExample : MonoBehaviour
    {
        private ExampleProgress _data;

        private void Awake()
        {
            // 优先复用游戏已配置的存储方式。独立演示时默认使用 PlayerPrefs。
            if (!SaveManager.IsInitialized) SaveManager.Init(new PlayerPrefsStorage());
            _data = SaveManager.Load<ExampleProgress>();
        }

        // 点击 +100 后观察 Pending。自动保存或手动保存成功后，标记会变回 False。
        private void OnGUI()
        {
            if (_data == null) return;
            GUILayout.BeginArea(new Rect(20, 20, 300, 220), GUI.skin.box);
            GUILayout.Label("NameFramework / Save");
            GUILayout.Label($"Coins: {_data.Coin}    Pending: {SaveManager.IsDirty<ExampleProgress>()}");
            if (GUILayout.Button("+100", GUILayout.Height(36))) _data.Coin += 100;
            if (GUILayout.Button("Save now", GUILayout.Height(36))) SaveManager.Save<ExampleProgress>();
            if (GUILayout.Button("Reset sample", GUILayout.Height(36)))
            {
                // 删除会让缓存失效，随后重新加载，替换界面持有的旧引用。
                SaveManager.Delete<ExampleProgress>();
                _data = SaveManager.Load<ExampleProgress>();
            }
            GUILayout.EndArea();
        }
    }
}
