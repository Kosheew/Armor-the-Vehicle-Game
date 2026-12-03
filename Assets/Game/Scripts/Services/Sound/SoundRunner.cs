using UnityEngine;

namespace ArmorRush.Services
{
    /// <summary>Drives fades and delayed sounds, and silences the loops while the app is in the background.</summary>
    internal class SoundRunner : MonoBehaviour
    {
        private SoundService _service;

        public void Bind(SoundService service) => _service = service;

        private void Update() => _service?.Tick(Time.unscaledDeltaTime);

        private void OnApplicationPause(bool paused)
        {
            _service?.SetPaused(paused);
            AudioListener.pause = paused;
        }
    }
}
