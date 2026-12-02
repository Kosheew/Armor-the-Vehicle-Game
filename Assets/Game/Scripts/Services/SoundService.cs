using System.Collections.Generic;
using UnityEngine;

namespace ArmorRush.Services
{
    /// <summary>Music plus a small pool of effect voices. Lives across scene reloads.</summary>
    public class SoundService
    {
        private const int Voices = 10;

        private readonly Dictionary<SoundId, SoundConfig.Entry> _entries = new Dictionary<SoundId, SoundConfig.Entry>();
        private readonly Dictionary<SoundId, float> _lastPlayed = new Dictionary<SoundId, float>();
        private readonly AudioSource[] _sources = new AudioSource[Voices];
        private readonly AudioSource _music;
        private readonly SaveService _save;
        private int _next;

        public SoundService(Transform root, SoundConfig config, SaveService save)
        {
            _save = save;

            for (int i = 0; i < Voices; i++) _sources[i] = CreateSource(root, "Sfx");
            _music = CreateSource(root, "Music");
            _music.loop = true;

            if (config == null)
            {
                Debug.LogWarning("[Sound] SoundConfig is missing, the game stays silent.");
                return;
            }

            foreach (var entry in config.sounds) _entries[entry.id] = entry;
            _music.clip = config.music;
            _music.volume = config.musicVolume;
            ApplySettings();
        }

        public bool SoundEnabled
        {
            get => _save.Data.sound;
            set { _save.Data.sound = value; _save.Save(); }
        }

        public bool MusicEnabled
        {
            get => _save.Data.music;
            set { _save.Data.music = value; _save.Save(); ApplySettings(); }
        }

        public void Play(SoundId id)
        {
            if (!SoundEnabled || !_entries.TryGetValue(id, out var entry) || entry.clip == null) return;

            // Unscaled: popups play sounds while the game is paused.
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(id, out float last) && now - last < entry.minInterval) return;
            _lastPlayed[id] = now;

            var source = _sources[_next];
            _next = (_next + 1) % Voices;
            source.clip = entry.clip;
            source.volume = entry.volume;
            source.pitch = 1f + Random.Range(-entry.pitchSpread, entry.pitchSpread);
            source.Play();
        }

        private void ApplySettings()
        {
            if (_music.clip == null) return;

            if (!MusicEnabled) _music.Pause();
            else if (!_music.isPlaying) _music.Play();
        }

        private static AudioSource CreateSource(Transform root, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }
    }
}
