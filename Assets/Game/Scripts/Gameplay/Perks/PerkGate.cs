using System;
using ArmorRush.Services;
using TMPro;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// A perk on the road. Bullets that reach it count as hits; it is not an enemy, so nothing that targets or hurts
    /// zombies (assist, splash, the boss) touches it. <see cref="PerkGates"/> decides what a hit means.
    /// </summary>
    public class PerkGate : MonoBehaviour, IPooledObject
    {
        private const float PunchDecay = 7f;
        private const float PunchSize = 0.1f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static MaterialPropertyBlock _block;

        [SerializeField] private Renderer body;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text hitsLabel;

        private Vector3 _baseScale;
        private float _punch;

        public PerkConfig Perk { get; private set; }
        public int Hits { get; private set; }
        public int MaxHits { get; private set; }
        public bool IsBroken => Hits >= MaxHits;

        /// <summary>While true a hit is absorbed but not counted (an ad is on screen).</summary>
        public bool Locked { get; set; }

        /// <summary>A hit was counted.</summary>
        public event Action<PerkGate> Struck;

        private void Awake() => _baseScale = transform.localScale;

        public void Show(PerkConfig perk, Color tint, int maxHits)
        {
            Perk = perk;
            MaxHits = Mathf.Max(1, maxHits);
            Hits = 0;
            Locked = false;
            _punch = 0f;
            transform.localScale = _baseScale;

            _block ??= new MaterialPropertyBlock();
            _block.SetColor(BaseColor, tint);
            body.SetPropertyBlock(_block);
            nameLabel.text = perk.DisplayName;
            RefreshHits();
        }

        public void Hit()
        {
            if (Locked || Perk == null || IsBroken) return;

            Hits++;
            _punch = 1f;
            RefreshHits();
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

        private void Update()
        {
            if (_punch <= 0f) return;

            _punch = Mathf.Max(0f, _punch - Time.deltaTime * PunchDecay);
            transform.localScale = _baseScale * (1f + PunchSize * _punch);
        }

        private void RefreshHits() => hitsLabel.SetText("{0}/{1}", Hits, MaxHits);
    }
}
