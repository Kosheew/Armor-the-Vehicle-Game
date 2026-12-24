using System;
using System.Collections.Generic;
using ArmorRush.Meta;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Perks of the current run: what to offer, what was picked, how many rerolls are left.
    /// A pick changes the shared <see cref="RunModifiers"/> at once, so Turret, Bullet, Enemy and Car see it next frame.
    /// Lives in the game scene, which is reloaded for every run, so RunModifiers start clean each time.
    /// No visuals and no ads here: gates and the reroll button call this API.
    /// </summary>
    public class PerkService
    {
        private readonly RunModifiers _run;
        private readonly IRefreshableMaxHealth _carHealth;
        private readonly IReadOnlyList<PerkConfig> _perks;

        // Stacks picked this run, by the perk's index in _perks.
        private readonly int[] _stacks;

        // Reused so offering does not allocate.
        private readonly List<PerkConfig> _offer = new List<PerkConfig>();
        private readonly List<PerkConfig> _previousOffer = new List<PerkConfig>();
        private readonly List<PerkConfig> _candidates = new List<PerkConfig>();

        /// <summary>A new offer, a reroll, or the offer was cleared (empty list). The list is live: copy it to keep it.</summary>
        public event Action<IReadOnlyList<PerkConfig>> OfferChanged;

        /// <summary>A perk was applied; the int is its stack count now (1 = first time this run).</summary>
        public event Action<PerkConfig, int> Picked;

        public PerkService(PerkCatalog catalog, RunModifiers run, IRefreshableMaxHealth carHealth)
        {
            _run = run;
            _carHealth = carHealth;
            _perks = catalog != null ? catalog.Perks : Array.Empty<PerkConfig>();
            _stacks = new int[_perks.Count];
            RerollsLeft = PerkConstants.RerollsPerRun;
        }

        public IReadOnlyList<PerkConfig> AllPerks => _perks;

        /// <summary>The perks currently on the gates; empty when no choice is open.</summary>
        public IReadOnlyList<PerkConfig> CurrentOffer => _offer;

        public int RerollsLeft { get; private set; }

        public bool CanReroll => RerollsLeft > 0 && _offer.Count > 0;

        /// <summary>Forgets the picks and gives the reroll back. Called when a run starts (not on revive).</summary>
        public void StartRun()
        {
            Array.Clear(_stacks, 0, _stacks.Length);
            _offer.Clear();
            _previousOffer.Clear();
            RerollsLeft = PerkConstants.RerollsPerRun;
        }

        /// <summary>
        /// Up to <paramref name="count"/> different perks, drawn by weight among those unlocked on this level and
        /// not yet at max stacks. Fewer (or none) when fewer are available.
        /// </summary>
        public IReadOnlyList<PerkConfig> Offer(int count)
        {
            _previousOffer.Clear();
            Fill(count, false);
            OfferChanged?.Invoke(_offer);
            return _offer;
        }

        /// <summary>
        /// Replaces the open offer with the same number of perks, avoiding the ones just shown while the pool allows.
        /// Call only after the reward is confirmed (rewarded ad callback): a failed ad must not spend the reroll.
        /// </summary>
        public bool Reroll()
        {
            if (!CanReroll) return false;

            int count = _offer.Count;
            _previousOffer.Clear();
            _previousOffer.AddRange(_offer);
            Fill(count, true);
            RerollsLeft--;
            OfferChanged?.Invoke(_offer);
            return true;
        }

        /// <summary>
        /// Applies one stack and closes the open offer. Any available perk can be picked, not only an offered one
        /// (FTUE fallback, QA menu). False when the id is unknown, locked on this level or at max stacks.
        /// </summary>
        public bool Pick(string id)
        {
            int index = IndexOf(id);
            if (index < 0 || !IsAvailable(index))
            {
                Debug.LogWarning($"[Perks] '{id}' cannot be picked now");
                return false;
            }

            var perk = _perks[index];
            _stacks[index]++;
            PerkEffects.ApplyStack(_run, perk);
            // Armor Plating raises max armor mid-run; for every other perk this does nothing.
            _carHealth.RefreshMaxHealth();

            _offer.Clear();
            Picked?.Invoke(perk, _stacks[index]);
            return true;
        }

        /// <summary>Closes the offer without a perk (the window ran out with no hits).</summary>
        public void ClearOffer()
        {
            if (_offer.Count == 0) return;

            _offer.Clear();
            OfferChanged?.Invoke(_offer);
        }

        public int GetStacks(string id)
        {
            int index = IndexOf(id);
            return index < 0 ? 0 : _stacks[index];
        }

        private void Fill(int count, bool avoidPrevious)
        {
            _offer.Clear();
            CollectCandidates(avoidPrevious);
            DrawByWeight(count);

            // Too few fresh perks for a full set: the rest may repeat the ones shown before.
            if (avoidPrevious && _offer.Count < count)
            {
                CollectCandidates(false);
                DrawByWeight(count);
            }
        }

        private void CollectCandidates(bool avoidPrevious)
        {
            _candidates.Clear();
            for (int i = 0; i < _perks.Count; i++)
            {
                var perk = _perks[i];
                if (!IsAvailable(i) || perk.Weight <= 0f || _offer.Contains(perk)) continue;
                if (avoidPrevious && _previousOffer.Contains(perk)) continue;

                _candidates.Add(perk);
            }
        }

        // Weighted draw without repeats: a drawn perk leaves the candidate list.
        private void DrawByWeight(int count)
        {
            while (_offer.Count < count && _candidates.Count > 0)
            {
                float total = 0f;
                for (int i = 0; i < _candidates.Count; i++) total += _candidates[i].Weight;

                float roll = Random.value * total;
                int chosen = _candidates.Count - 1;
                for (int i = 0; i < _candidates.Count; i++)
                {
                    roll -= _candidates[i].Weight;
                    if (roll >= 0f) continue;

                    chosen = i;
                    break;
                }

                _offer.Add(_candidates[chosen]);
                _candidates.RemoveAt(chosen);
            }
        }

        private bool IsAvailable(int index)
        {
            var perk = _perks[index];
            return perk != null && _run.Level >= perk.UnlockLevel && _stacks[index] < perk.MaxStacks &&
                   (perk.Weapon == WeaponKind.Any || perk.Weapon == _run.Weapon.kind);
        }

        private int IndexOf(string id)
        {
            for (int i = 0; i < _perks.Count; i++)
            {
                if (_perks[i] != null && _perks[i].Id == id) return i;
            }

            return -1;
        }
    }
}
