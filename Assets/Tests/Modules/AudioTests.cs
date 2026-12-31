using System.Collections;
using NameFramework.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NameFramework.Tests
{
    public class AudioTests
    {
        private readonly AudioClip[] _clips = new AudioClip[5];
        private static AudioSource[] Sources => GameObject.Find("NameFramework.Audio").GetComponents<AudioSource>();

        [SetUp]
        public void CreateClips()
        {
            for (int i = 0; i < _clips.Length; i++)
                _clips[i] = AudioClip.Create("Test" + i, 88200, 1, 44100, false);
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            AudioManager.StopMusic();
            AudioManager.MaxSoundCount = 0;
            AudioManager.MaxSoundCount = 16;
            AudioManager.SoundVolume = AudioManager.MusicVolume = 1f;
            AudioManager.SoundMute = AudioManager.MusicMute = false;
            foreach (AudioClip clip in _clips) Object.Destroy(clip);
            Object.Destroy(GameObject.Find("NameFramework.Audio"));
            yield return null;
        }

        [Test]
        public void MusicLoopsAndKeepsPositionUntilStopped()
        {
            AudioManager.PlayMusic(_clips[0]);
            AudioSource music = Sources[0];
            Assert.IsTrue(music.loop && music.isPlaying);
            Assert.AreEqual("DontDestroyOnLoad", music.gameObject.scene.name);
            AudioManager.PauseMusic();
            AudioManager.PlayMusic(_clips[0]);
            Assert.IsFalse(music.isPlaying);
            AudioManager.ResumeMusic();
            Assert.IsTrue(music.isPlaying);
            AudioManager.PlayMusic(_clips[1]);
            AudioManager.PlayMusic("MissingAudioTest");
            AudioManager.PlaySound("MissingAudioTest");
            Assert.AreEqual(1, Sources.Length);
            Assert.AreSame(_clips[1], music.clip);
            AudioManager.StopMusic();
            Assert.IsFalse(music.isPlaying);
            AudioManager.PlayMusic(_clips[1]);
            Assert.IsTrue(music.isPlaying);
        }

        [Test]
        public void VolumeMuteAndStopAreIndependent()
        {
            AudioManager.MusicVolume = 0.3f;
            AudioManager.SoundMute = true;
            AudioManager.PlayMusic(_clips[0]);
            AudioManager.PlaySound(_clips[1], AudioPriority.High, 0.8f);
            AudioSource music = Sources[0];
            AudioSource sound = Sources[1];
            Assert.IsTrue(sound.mute && !music.mute);
            AudioManager.MusicMute = true;
            AudioManager.SoundMute = false;
            AudioManager.SoundVolume = 0.5f;
            Assert.IsTrue(music.mute && !sound.mute);
            Assert.AreEqual(0.4f, sound.volume, 0.001f);
            AudioManager.MusicMute = false;
            Assert.AreEqual(0.3f, music.volume, 0.001f);
            AudioManager.StopAllSounds();
            Assert.IsTrue(music.isPlaying && !sound.isPlaying);
        }

        [Test]
        public void OnlyHigherPriorityReplacesOldestLowest()
        {
            AudioManager.MaxSoundCount = 3;
            AudioManager.PlaySound(_clips[0], AudioPriority.High);
            AudioManager.PlaySound(_clips[1]);
            AudioManager.PlaySound(_clips[2]);
            AudioManager.PlaySound(_clips[3]);
            AudioManager.PlaySound(_clips[4], AudioPriority.Low);
            Assert.AreSame(_clips[1], Sources[2].clip);
            AudioManager.PlaySound(_clips[3], AudioPriority.High);
            AudioManager.PlaySound(_clips[1], AudioPriority.Critical);
            Assert.AreEqual(4, Sources.Length);
            Assert.AreSame(_clips[0], Sources[1].clip);
            Assert.AreSame(_clips[3], Sources[2].clip);
            Assert.AreSame(_clips[2], Sources[3].clip);
            AudioManager.MaxSoundCount = 2;
            Assert.IsFalse(Sources[3].isPlaying);
        }

        [UnityTest]
        public IEnumerator DuplicateOnlyBlockedForOneFrameAndIdleSourceReused()
        {
            Assert.AreEqual(16, AudioManager.MaxSoundCount);
            AudioManager.PlaySound(_clips[0]);
            AudioManager.PlaySound(_clips[0]);
            Assert.AreEqual(2, Sources.Length);
            AudioSource first = Sources[1];
            yield return null;
            AudioManager.PlaySound(_clips[0]);
            Assert.AreEqual(3, Sources.Length);
            first.Stop();
            AudioManager.PlaySound(_clips[1]);
            Assert.AreEqual(3, Sources.Length);
            Assert.AreSame(_clips[1], first.clip);
        }
    }
}
