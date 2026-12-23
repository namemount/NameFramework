using NameFramework.Save;
using UnityEngine;

namespace NameFramework.Examples
{
    // 示例使用独立的键，重置示例时只删除这条记录。
    public sealed class ExampleProgress : SaveData
    {
        private int _coin;
        public int Coin { get => _coin; set => SetField(ref _coin, value); }
    }

    public sealed class ExampleSettings : SaveData
    {
        public bool Music = true;
    }

    public sealed class SaveExample : MonoBehaviour
    {
        private ExampleProgress _data;
        private ExampleSettings _settings;

        private void Awake()
        {
            _settings = SaveManager.Load<ExampleSettings>();
            _data = SaveManager.Load<ExampleProgress>();
        }

        // 点击 +100 后观察 Pending。自动保存或手动保存成功后，标记会变回 False。
        private void OnGUI()
        {
            if (_data == null) return;
            GUILayout.BeginArea(new Rect(20, 20, 350, 260), GUI.skin.box);
            GUILayout.Label("NameFramework / Save");
            GUILayout.Label($"Coins: {_data.Coin}    Pending: {SaveManager.IsDirty<ExampleProgress>() || SaveManager.IsDirty<ExampleSettings>()}");
            if (GUILayout.Button("+100", GUILayout.Height(36))) _data.Coin += 100;
            if (GUILayout.Button($"Music: {_settings.Music}", GUILayout.Height(36)))
            {
                _settings.Music = !_settings.Music;
                SaveManager.MarkDirty<ExampleSettings>();
            }
            if (GUILayout.Button("Save now", GUILayout.Height(36))) SaveManager.SaveAll();
            if (GUILayout.Button("Reset coins", GUILayout.Height(36)))
            {
                // 删除会让缓存失效，随后重新加载，替换界面持有的旧引用。
                SaveManager.Delete<ExampleProgress>();
                _data = SaveManager.Load<ExampleProgress>();
            }
            GUILayout.EndArea();
        }
    }
}
