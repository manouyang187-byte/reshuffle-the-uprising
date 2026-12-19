using System.Collections.Generic;
using UnityEngine;

namespace PokerKing.Services.Audio
{
    /// <summary>
    /// GameManager audio component with separate music and effects sources.
    /// Clips currently load through Resources.Load.
    /// </summary>
    public class AudioService : MonoBehaviour, IAudioService
    {
        private AudioSource _bgmSource;
        private AudioSource _sfxSource;
        private readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();

        public bool MusicEnabled
        {
            get => _bgmSource == null || !_bgmSource.mute;
            set { if (_bgmSource != null) _bgmSource.mute = !value; }
        }

        public bool SfxEnabled
        {
            get => _sfxSource == null || !_sfxSource.mute;
            set { if (_sfxSource != null) _sfxSource.mute = !value; }
        }

        private void Awake()
        {
            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
        }

        public void PlayBGM(string clipKey, bool loop = true)
        {
            var clip = LoadClip(clipKey);
            if (clip == null) return;
            _bgmSource.clip = clip;
            _bgmSource.loop = loop;
            _bgmSource.Play();
        }

        public void StopBGM() => _bgmSource?.Stop();

        public void PlaySFX(string clipKey)
        {
            var clip = LoadClip(clipKey);
            if (clip != null) _sfxSource.PlayOneShot(clip);
        }

        private AudioClip LoadClip(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_cache.TryGetValue(key, out var c)) return c;
            var clip = Resources.Load<AudioClip>($"Audio/{key}");
            if (clip != null) _cache[key] = clip;
            return clip;
        }
    }
}
