using System.Collections.Generic;
using UnityEngine;

namespace MisionBotanica.Core
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource musicSource;
        private AudioSource sfxSource;
        private readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();
        private string currentMusicName = "";

        public static AudioManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("AudioManager");
            Instance = go.AddComponent<AudioManager>();
            DontDestroyOnLoad(go);
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;

            ApplySavedVolumes();
        }

        public void ApplySavedVolumes()
        {
            if (musicSource != null) musicSource.volume = SaveSystem.MusicVolume;
            if (sfxSource != null) sfxSource.volume = SaveSystem.SfxVolume;
        }

        public void SetMusicVolume(float value)
        {
            SaveSystem.MusicVolume = value;
            if (musicSource != null) musicSource.volume = SaveSystem.MusicVolume;
        }

        public void SetSfxVolume(float value)
        {
            SaveSystem.SfxVolume = value;
            if (sfxSource != null) sfxSource.volume = SaveSystem.SfxVolume;
        }

        public void PlayMusic(string trackName)
        {
            if (string.IsNullOrEmpty(trackName)) return;
            if (currentMusicName == trackName && musicSource.isPlaying) return;

            AudioClip clip = LoadClip("Audio/Music/" + trackName);
            if (clip == null) return;

            currentMusicName = trackName;
            musicSource.clip = clip;
            musicSource.volume = SaveSystem.MusicVolume;
            musicSource.Play();
        }

        public void PlaySfx(string sfxName, float pitch = 1f)
        {
            if (string.IsNullOrEmpty(sfxName)) return;
            AudioClip clip = LoadClip("Audio/SFX/" + sfxName);
            if (clip == null) return;

            sfxSource.pitch = Mathf.Clamp(pitch, 0.6f, 1.8f);
            sfxSource.PlayOneShot(clip, SaveSystem.SfxVolume);
        }

        private AudioClip LoadClip(string resourcePath)
        {
            if (clipCache.TryGetValue(resourcePath, out AudioClip cached))
                return cached;

            AudioClip clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null)
                clipCache[resourcePath] = clip;
            return clip;
        }
    }
}
