using System;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>Kills made one soon after another. It only feeds the feedback: a streak pays nothing.</summary>
    public class KillStreak
    {
        /// <summary>The longest pause between two kills of one streak, seconds.</summary>
        public const float Window = 1.6f;

        private static readonly int[] Milestones = { 5, 10, 15, 25, 40 };

        private float _lastKill = float.NegativeInfinity;

        public int Count { get; private set; }

        /// <summary>The rank just reached (0 is the first one) and the kills in the streak.</summary>
        public event Action<int, int> MilestoneReached;

        public KillStreak(RunStats stats)
        {
            stats.Changed += () => Register(Time.time);
        }

        public void Register(float time)
        {
            Count = time - _lastKill <= Window ? Count + 1 : 1;
            _lastKill = time;

            int rank = Array.IndexOf(Milestones, Count);
            if (rank >= 0) MilestoneReached?.Invoke(rank, Count);
        }
    }
}
