using System;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>A time window of a run reserved for a perk gate. Data only: the gates themselves are a later feature.</summary>
    [Serializable]
    public class GateWindow
    {
        [Tooltip("Seconds from the start of the run")]
        public float startTime;

        [Tooltip("How long the gate stays open, seconds")]
        public float duration = 6f;
    }
}
