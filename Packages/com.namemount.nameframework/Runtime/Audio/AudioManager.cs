using System.Collections.Generic;
using NameFramework.Resource;
using UnityEngine;

namespace NameFramework.Audio
{
    public enum AudioPriority { Low, Normal, High, Critical }

    public static class AudioManager
    {
        private sealed class Channel
        {
            public AudioSource Source;
            public AudioPriority Priority;
            public float Volume;
        }

        private static AudioSource _music;
        private static readonly List<Channel> _sounds = new List<Channel>();
        private static readonly HashSet<int> _played = new HashSet<int>();
        private static int _frame = -1;
        private static int _maxSoundCount = 16;
        private static float _soundVolume = 1f;
        private static bool _soundMute;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _music = null;
            _sounds.Clear();
            _played.Clear();
            _maxSoundCount = 16;
            _soundVolume = 1f;
            _soundMute = false;
        }

        private static AudioSource Music
        {
            get
            {
                if (_music != null) return _music;

                _sounds.Clear();
                GameObject root = new GameObject("NameFramework.Audio");
                Object.DontDestroyOnLoad(root);
                _music = root.AddComponent<AudioSource>();
                _music.playOnAwake = false;
                _music.loop = true;
                return _music;
            }
        }

        public static float MusicVolume
        {
            get => Music.volume;
            set => Music.volume = Mathf.Clamp01(value);
        }

        public static bool MusicMute
        {
            get => Music.mute;
            set => Music.mute = value;
        }

        public static float SoundVolume
        {
            get => _soundVolume;
            set
            {
                _soundVolume = Mathf.Clamp01(value);
                foreach (Channel channel in _sounds)
                    channel.Source.volume = channel.Volume * _soundVolume;
            }
        }

        public static bool SoundMute
        {
            get => _soundMute;
            set
            {
                _soundMute = value;
                foreach (Channel channel in _sounds)
                    channel.Source.mute = value;
            }
        }

        public static int MaxSoundCount
        {
            get => _maxSoundCount;
            set
            {
                _maxSoundCount = Mathf.Max(0, value);
                while (_sounds.Count > _maxSoundCount)
                {
                    Channel channel = FindChannel();
                    channel.Source.Stop();
                    Object.Destroy(channel.Source);
                    _sounds.Remove(channel);
                }
            }
        }

        public static void PlayMusic(string name) =>
            PlayMusic(ResourceManager.Load<AudioClip>("Audio/Music/" + name));

        public static void PlayMusic(AudioClip clip)
        {
            if (clip == null || Music.clip == clip) return;
            Music.clip = clip;
            Music.Play();
        }

        public static void PauseMusic() => Music.Pause();
        public static void ResumeMusic() => Music.UnPause();

        public static void StopMusic()
        {
            Music.Stop();
            Music.clip = null;
        }

        public static void PlaySound(string name, AudioPriority priority = AudioPriority.Normal, float volume = 1f) =>
            PlaySound(ResourceManager.Load<AudioClip>("Audio/Sound/" + name), priority, volume);

        public static void PlaySound(AudioClip clip, AudioPriority priority = AudioPriority.Normal, float volume = 1f)
        {
            if (clip == null || _maxSoundCount == 0) return;
            if (_frame != Time.frameCount)
            {
                _frame = Time.frameCount;
                _played.Clear();
            }

            // 被抢占的音效在本帧内也不能重复播放。
            if (_played.Contains(clip.GetInstanceID())) return;
            GameObject root = Music.gameObject;
            Channel channel = FindChannel();
            if (channel == null || channel.Source.isPlaying)
            {
                if (_sounds.Count < _maxSoundCount)
                {
                    channel = new Channel { Source = root.AddComponent<AudioSource>() };
                    channel.Source.playOnAwake = false;
                }
                else if (priority <= channel.Priority) return;
            }

            _played.Add(clip.GetInstanceID());
            _sounds.Remove(channel);
            _sounds.Add(channel);
            channel.Priority = priority;
            channel.Volume = Mathf.Clamp01(volume);
            AudioSource source = channel.Source;
            source.Stop();
            source.clip = clip;
            source.volume = channel.Volume * _soundVolume;
            source.mute = _soundMute;
            source.Play();
        }

        // 每次播放都移到队尾，同优先级保留最早开始的候选项。
        private static Channel FindChannel()
        {
            Channel lowest = null;
            foreach (Channel channel in _sounds)
            {
                if (!channel.Source.isPlaying) return channel;
                if (lowest == null || channel.Priority < lowest.Priority) lowest = channel;
            }
            return lowest;
        }

        public static void StopAllSounds()
        {
            foreach (Channel channel in _sounds)
            {
                channel.Source.Stop();
                channel.Source.clip = null;
            }
        }
    }
}
