using System;
using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// A perk on the road; the HUD draws it. Bullets that reach it count as hits; it is not an enemy, so nothing that
    /// targets or hurts zombies (assist, splash, the boss) touches it. <see cref="PerkGates"/> decides what a hit means.
    /// </summary>
    public class PerkGate : MonoBehaviour, IPooledObject
    {
        [SerializeField] private BoxCollider body;

        public PerkConfig Perk { get; private set; }
        public int Hits { get; private set; }
        public int MaxHits { get; private set; }
        public bool IsBroken => Hits >= MaxHits;

        /// <summary>While true a hit is absorbed but not counted (an ad is on screen).</summary>
        public bool Locked { get; set; }

        /// <summary>A hit was counted.</summary>
        public event Action<PerkGate> Struck;

        public void Show(PerkConfig perk, int maxHits)
        {
            Perk = perk;
            MaxHits = Mathf.Max(1, maxHits);
            Hits = 0;
            Locked = false;
        }

        /// <summary>Covers the road between two sides, so that a bullet meets the gate the player sees on the HUD.</summary>
        public void Stand(float left, float right)
        {
            var position = transform.position;
            position.x = (left + right) * 0.5f;
            transform.position = position;
            var size = body.size;
            size.x = Mathf.Max(0f, right - left);
            body.size = size;
        }

        public void Hit()
        {
            if (Locked || Perk == null || IsBroken) return;

            Hits++;
            Struck?.Invoke(this);
        }

        public void OnSpawned()
        {
            Struck = null;
            Locked = false;
        }

        public void OnDespawned()
        {
            Struck = null;
            Perk = null;
        }
    }
}
