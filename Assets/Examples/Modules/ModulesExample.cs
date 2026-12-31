using NameFramework.Event;
using NameFramework.Resource;
using NameFramework.Scene;
using UnityEngine;

namespace NameFramework.Examples
{
    public sealed class ModulesExample : MonoBehaviour
    {
        private void Start()
        {
            EventManager.Register<string>(ShowMessage, this);
            ResourceManager.LoadAsync<TextAsset>("NameFrameworkExample", asset =>
            {
                if (asset != null) EventManager.Send(asset.text);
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
