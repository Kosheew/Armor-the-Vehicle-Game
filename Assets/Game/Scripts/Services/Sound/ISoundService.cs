namespace ArmorRush.Services
{
    public interface ISoundService
    {
        bool SoundEnabled { get; set; }
        bool MusicEnabled { get; set; }

        /// <summary>One-shot on the effect or interface voices; Music and Ambience entries go to their channel.</summary>
        void Play(SoundId id, float pitch = 1f);

        void PlayDelayed(SoundId id, float delay, float pitch = 1f);

        /// <summary>Cross-fades to the track; asking for the playing one changes nothing.</summary>
        void PlayMusic(SoundId id);

        /// <summary>The looping channel (the engine). Volume and pitch follow <paramref name="intensity"/>.</summary>
        void SetAmbience(SoundId id, float intensity);

        void StopAmbience();

        /// <summary>Quiets the music under a jingle, 1 = normal.</summary>
        void Duck(float level, float seconds);
    }
}
