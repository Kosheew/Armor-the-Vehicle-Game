using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace ArmorRush.Services
{
    /// <summary>
    /// Effect and interface voice pools with priority stealing, repeat spacing per sound, delayed one-shots,
    /// cross-fading music and one looping ambience channel. Lives on its own root across scene reloads.
    /// </summary>
    public class SoundService : ISoundService
    {
        private readonly Dictionary<SoundId, SoundConfig.Entry> _entries = new Dictionary<SoundId, SoundConfig.Entry>();
        private readonly Dictionary<SoundId, float> _nextAllowed = new Dictionary<SoundId, float>();
        private readonly List<(float at, SoundId id, float pitch)> _delayed = new List<(float, SoundId, float)>();
        private readonly SoundConfig _config;
        private readonly SaveService _save;

        private AudioSource[] _sfx, _ui;
        private AudioSource _musicA, _musicB, _ambience;
        private SoundConfig.Entry _music, _ambienceEntry;
        private float _intensity;
        private float _duckLevel = 1f, _duckUntil, _duck = 1f;
        private bool _paused;

        public SoundService(Transform root, SoundConfig config, SaveService save)
        {
            _config = config;
            _save = save;

            if (config == null)
            {
                Debug.LogWarning("[Sound] SoundConfig is missing, the game stays silent.");
                return;
            }

            foreach (var entry in config.sounds) _entries[entry.id] = entry;

            _sfx = CreatePool(root, "Sfx", Mathf.Max(1, config.sfxVoices), config.sfxGroup);
            _ui = CreatePool(root, "Ui", Mathf.Max(1, config.uiVoices), config.uiGroup);
            _musicA = CreateSource(root, "Music A", config.musicGroup, true);
            _musicB = CreateSource(root, "Music B", config.musicGroup, true);
            _ambience = CreateSource(root, "Ambience", config.ambienceGroup, true);

            var runner = root.gameObject.AddComponent<SoundRunner>();
            runner.Bind(this);
            AudioSettings.OnAudioConfigurationChanged += HandleDeviceChanged;
        }

        public bool SoundEnabled
        {
            get => _save.Data.sound;
            set
            {
                _save.Data.sound = value;
                _save.Save();
                if (value || _sfx == null) return;

                _delayed.Clear();
                foreach (var source in _sfx) source.Stop();
                foreach (var source in _ui) source.Stop();
            }
        }

        public bool MusicEnabled
        {
            get => _save.Data.music;
            set { _save.Data.music = value; _save.Save(); }
        }

        public void Play(SoundId id, float pitch = 1f)
        {
            if (!_entries.TryGetValue(id, out var entry) || entry.clip == null) return;

            if (entry.type == SoundType.Music) { PlayMusic(id); return; }
            if (entry.type == SoundType.Ambience) { SetAmbience(id, 1f); return; }
            if (!SoundEnabled) return;

            // Unscaled: popups play sounds while the game is paused. A repeat that comes too soon is dropped,
            // so a burst never trails on after the action stopped.
            float now = Time.unscaledTime;
            if (_nextAllowed.TryGetValue(id, out float next) && now < next) return;
            _nextAllowed[id] = now + entry.minInterval;

            var source = FreeVoice(entry.type == SoundType.Ui ? _ui : _sfx, entry.priority);
            if (source == null) return;

            source.clip = entry.clip;
            source.volume = entry.volume;
            source.priority = entry.priority;
            source.pitch = pitch * (1f + Random.Range(-entry.pitchSpread, entry.pitchSpread));
            source.Play();
        }

        public void PlayDelayed(SoundId id, float delay, float pitch = 1f) =>
            _delayed.Add((Time.unscaledTime + delay, id, pitch));

        public void PlayMusic(SoundId id)
        {
            if (!_entries.TryGetValue(id, out var entry) || entry.clip == null || entry == _music) return;

            _music = entry;
            // The old track fades out on the other source.
            (_musicA, _musicB) = (_musicB, _musicA);
            _musicA.clip = entry.clip;
            _musicA.volume = 0f;
        }

        public void SetAmbience(SoundId id, float intensity)
        {
            if (!_entries.TryGetValue(id, out var entry) || entry.clip == null) return;

            _ambienceEntry = entry;
            _intensity = Mathf.Max(0f, intensity);
            if (_ambience.clip != entry.clip) _ambience.clip = entry.clip;
        }

        public void StopAmbience() => _ambienceEntry = null;

        public void Duck(float level, float seconds)
        {
            _duckLevel = level;
            _duckUntil = Time.unscaledTime + seconds;
        }

        internal void SetPaused(bool paused) => _paused = paused;

        internal void Tick(float deltaTime)
        {
            if (_sfx == null || _paused) return;

            float now = Time.unscaledTime;
            for (int i = _delayed.Count - 1; i >= 0; i--)
            {
                if (now < _delayed[i].at) continue;

                var item = _delayed[i];
                _delayed.RemoveAt(i);
                Play(item.id, item.pitch);
            }

            _duck = Mathf.MoveTowards(_duck, now < _duckUntil ? _duckLevel : 1f, deltaTime * 3f);
            float step = deltaTime / Mathf.Max(0.05f, _config.musicFade);

            float target = MusicEnabled && _music != null ? _music.volume * _duck : 0f;
            Fade(_musicA, target, step * (_music != null ? _music.volume : 1f));
            Fade(_musicB, 0f, step);

            bool engine = SoundEnabled && _ambienceEntry != null;
            float volume = engine ? _ambienceEntry.volume * Mathf.Clamp01(0.4f + 0.6f * _intensity) : 0f;
            Fade(_ambience, volume, deltaTime * 2f);
            if (engine) _ambience.pitch = Mathf.MoveTowards(_ambience.pitch, 0.75f + 0.35f * _intensity, deltaTime * 1.5f);
        }

        private static void Fade(AudioSource source, float target, float step)
        {
            source.volume = Mathf.MoveTowards(source.volume, target, step);
            if (source.clip == null) return;

            if (source.volume > 0f || target > 0f)
            {
                if (!source.isPlaying) source.Play();
            }
            else if (source.isPlaying) source.Pause();
        }

        // A free voice, or the least important playing one; a more important sound is never cut for a lesser one.
        private static AudioSource FreeVoice(AudioSource[] pool, int priority)
        {
            AudioSource victim = null;
            foreach (var source in pool)
            {
                if (!source.isPlaying) return source;

                if (victim == null || source.priority > victim.priority ||
                    source.priority == victim.priority && source.time > victim.time)
                    victim = source;
            }

            return victim.priority >= priority ? victim : null;
        }

        // Headphones or Bluetooth changed: Unity stops the looping sources.
        private void HandleDeviceChanged(bool deviceWasChanged)
        {
            if (!deviceWasChanged || _musicA == null) return;

            AudioSettings.Reset(AudioSettings.GetConfiguration());
            _delayed.Clear();
            _musicA.Stop();
            _musicB.Stop();
            _ambience.Stop();
        }

        private static AudioSource[] CreatePool(Transform root, string name, int count, AudioMixerGroup group)
        {
            var pool = new AudioSource[count];
            for (int i = 0; i < count; i++) pool[i] = CreateSource(root, name, group, false);
            return pool;
        }

        private static AudioSource CreateSource(Transform root, string name, AudioMixerGroup group, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.outputAudioMixerGroup = group;
            return source;
        }
    }
}
