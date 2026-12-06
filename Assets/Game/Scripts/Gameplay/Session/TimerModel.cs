using System;

namespace ArmorRush.Gameplay
{
    public class TimerModel
    {
        private bool _isRunning;

        /// <summary>Boss levels: the time still counts, but running out is not a win.</summary>
        public bool Endless { get; set; }

        public float Elapsed { get; private set; }
        public float Duration { get; }
        public float Progress => Duration > 0 ? Math.Min(1f, Elapsed / Duration) : 1f;
        public float Remaining => Math.Max(0f, Duration - Elapsed);

        public event Action Completed;

        public TimerModel(float duration)
        {
            Duration = duration;
        }

        public void Start() => _isRunning = true;

        public void Stop() => _isRunning = false;

        public void Update(float deltaTime)
        {
            if (!_isRunning) return;

            Elapsed += deltaTime;
            if (Endless || Elapsed < Duration) return;

            Stop();
            Completed?.Invoke();
        }
    }
}
