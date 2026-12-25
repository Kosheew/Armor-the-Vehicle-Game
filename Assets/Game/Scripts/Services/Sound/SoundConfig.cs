using System;
using UnityEngine;
using UnityEngine.Audio;

namespace ArmorRush.Services
{
    /// <summary>Serialized by index: append only.</summary>
    public enum SoundId
    {
        Click,
        Shot,
        Hit,
        Kill,
        CarHit,
        Explosion,
        Win,
        Lose,
        Coin,
        PopupOpen,
        Upgrade,
        NewPart,
        Denied,
        Whoosh,
        EngineStart,
        DoorClose,
        DoorOpen,
        EngineLoop,
        MenuMusic,
        GameMusic,
        ShotgunShot,
        RocketShot,
        Blast,
        ShieldHit,
        ShieldBreak,
        Scream,
        Spit,
        SwarmBurst,
        BossRoar,
        BossWindUp,
        BossStagger,
        DesertMusic,
        SnowMusic,
        NightMusic,
        FireMusic,
        BossMusic
    }

    public enum SoundType
    {
        Music,
        Sfx,
        Ui,
        Ambience
    }

    [CreateAssetMenu(fileName = "SoundConfig", menuName = "Settings/SoundConfig")]
    public class SoundConfig : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public SoundId id;
            public AudioClip clip;
            public SoundType type = SoundType.Sfx;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("The same sound is not started again sooner than this, seconds")]
            public float minInterval = 0.05f;
            [Range(0f, 0.3f)] public float pitchSpread;
            [Tooltip("Unity convention: the higher the number, the sooner a full pool takes this voice back")]
            [Range(0, 256)] public int priority = 128;
        }

        public Entry[] sounds = Array.Empty<Entry>();

        [Header("Mixer groups, optional")]
        public AudioMixerGroup musicGroup;
        public AudioMixerGroup sfxGroup;
        public AudioMixerGroup uiGroup;
        public AudioMixerGroup ambienceGroup;

        [Header("Music and ambience")]
        public float musicFade = 0.8f;
        public int sfxVoices = 12;
        public int uiVoices = 3;
    }
}
