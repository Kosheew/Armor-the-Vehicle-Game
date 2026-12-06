using System;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// One wave of a level. Interval 0 is a burst: Count enemies at once, spaced by Distance Step.
    /// Interval above 0 is a stream: one enemy per interval until Duration or Count runs out.
    /// </summary>
    [Serializable]
    public class WaveConfig
    {
        [Tooltip("Seconds from the start of the run")]
        public float startTime;

        [Tooltip("Stream only: how long it runs, 0 = until the end of the run")]
        public float duration;

        [Tooltip("Index in EnemySettings kinds, -1 = a weighted random kind among those the level has unlocked")]
        public int kind = -1;

        [Tooltip("Burst: enemies spawned. Stream: the most it spawns, 0 = no limit")]
        public int count;

        [Tooltip("Stream: seconds between enemies, multiplied by the level density and the pace. 0 = a burst")]
        public float interval;

        [Tooltip("Stream: interval multiplier at the start of the run")]
        public float paceStart = 1f;

        [Tooltip("Stream: interval multiplier at the end of the run")]
        public float paceEnd = 1f;

        [Header("Place")]
        [Tooltip("Distance ahead of the car, random between min and max")]
        public float minDistance = 92f;

        public float maxDistance = 112f;

        [Tooltip("Burst: each next enemy is this much further")]
        public float distanceStep;

        [Tooltip("Centre of the lane, -1 = left edge of the road, 1 = right edge")]
        [Range(-1f, 1f)]
        public float lane;

        [Tooltip("How wide it spreads around the lane, 1 = the whole road")]
        [Range(0f, 1f)]
        public float spread = 1f;

        [Header("Pairs (stream)")]
        [Range(0f, 1f)]
        public float pairChance;

        [Tooltip("The pair can show up after this share of the run")]
        [Range(0f, 1f)]
        public float pairFromProgress = 0.5f;
    }
}
