using NameFramework.Event;
using NameFramework.Resource;
using NameFramework.Scene;
using UnityEngine;

namespace NameFramework.Examples
{
    public sealed class ModulesExample : MonoBehaviour
    {
        private const string _messageLoaded = "MessageLoaded";

        private void OnEnable() => EventManager.AddListener<string>(_messageLoaded, ShowMessage);
        private void OnDisable() => EventManager.RemoveListener<string>(_messageLoaded, ShowMessage);

        private void Start()
        {
            ResourceManager.LoadAsync<TextAsset>("NameFrameworkExample", asset =>
            {
                if (asset != null) EventManager.Trigger(_messageLoaded, asset.text);
            });
        }

        private void ShowMessage(string message) => Debug.Log(message);

        [ContextMenu("异步加载示例场景")]
        private void LoadSample()
        {
            if (Application.isPlaying)
                SceneLoader.LoadAsync("SampleScene", progress => Debug.Log(progress), () => Debug.Log("加载完成"));
        }
    }
}
