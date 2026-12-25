using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>Where the phases of a boss end. A phase ends exactly at its floor, however big the last hit was.</summary>
    public static class BossPhases
    {
        /// <summary>The share of health at which every phase but the last ends; the health bar has its marks there.</summary>
        public static readonly float[] Floors = { 0.66f, 0.33f };

        public static int Count => Floors.Length + 1;

        /// <summary>The health at which this phase ends; 0 in the last one.</summary>
        public static int Floor(int phase, int healthMax) =>
            phase < Floors.Length ? Mathf.Max(1, Mathf.CeilToInt(Floors[phase] * healthMax)) : 0;

        /// <summary>The part of the damage that does not break into the next phase.</summary>
        public static int Limit(int damage, int health, int healthMax, int phase) =>
            Mathf.Clamp(damage, 0, Mathf.Max(0, health - Floor(phase, healthMax)));

        /// <summary>True when the health is down to the floor and the next phase has to begin.</summary>
        public static bool IsOver(int health, int healthMax, int phase) =>
            phase < Floors.Length && health <= Floor(phase, healthMax);
    }
}
