using System;
using UnityEngine;

namespace ArmorRush.Services
{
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
        Coin
    }

    [CreateAssetMenu(fileName = "SoundConfig", menuName = "Settings/SoundConfig")]
    public class SoundConfig : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public SoundId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("The same sound is not started again sooner than this, seconds")]
            public float minInterval = 0.05f;
            [Range(0f, 0.3f)] public float pitchSpread;
        }

        public Entry[] sounds = Array.Empty<Entry>();
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.35f;
    }
}
