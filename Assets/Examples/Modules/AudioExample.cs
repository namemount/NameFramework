using NameFramework.Audio;
using UnityEngine;

namespace NameFramework.Examples
{
    public sealed class AudioExample : MonoBehaviour
    {
        [SerializeField] private AudioClip _music;
        [SerializeField] private AudioClip _coin;

        private void Start()
        {
            if (_music != null) AudioManager.PlayMusic(_music);
            else AudioManager.PlayMusic("Main");
        }

        [ContextMenu("播放金币音效")]
        private void PlayCoin()
        {
            if (!Application.isPlaying) return;
            if (_coin != null) AudioManager.PlaySound(_coin);
            else AudioManager.PlaySound("Coin");
        }

        [ContextMenu("播放受击音效")]
        private void PlayHurt()
        {
            if (Application.isPlaying) AudioManager.PlaySound("Hurt", AudioPriority.High, 0.8f);
        }
    }
}
