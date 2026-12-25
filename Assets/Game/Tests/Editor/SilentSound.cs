using ArmorRush.Services;

namespace ArmorRush.Tests
{
    internal class SilentSound : ISoundService
    {
        public bool SoundEnabled { get; set; }
        public bool MusicEnabled { get; set; }

        public void Play(SoundId id, float pitch = 1f)
        {
        }

        public void PlayDelayed(SoundId id, float delay, float pitch = 1f)
        {
        }

        public void PlayMusic(SoundId id)
        {
        }

        public void SetAmbience(SoundId id, float intensity)
        {
        }

        public void StopAmbience()
        {
        }

        public void Duck(float level, float seconds)
        {
        }
    }
}
