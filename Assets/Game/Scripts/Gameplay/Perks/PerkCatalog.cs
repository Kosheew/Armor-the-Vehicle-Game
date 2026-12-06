using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>Every perk the game can offer. Loaded from Resources/Configs by the ServicesInstaller.</summary>
    [CreateAssetMenu(fileName = "PerkCatalog", menuName = "Settings/PerkCatalog")]
    public class PerkCatalog : ScriptableObject
    {
        [SerializeField] private PerkConfig[] perks = Array.Empty<PerkConfig>();

        public IReadOnlyList<PerkConfig> Perks => perks;

        /// <summary>The perk with this id, or null.</summary>
        public PerkConfig Find(string id)
        {
            foreach (var perk in perks)
            {
                if (perk != null && perk.Id == id) return perk;
            }

            return null;
        }

        // A duplicate id would make stacks and analytics mix two perks up.
        private void OnValidate()
        {
            for (int i = 0; i < perks.Length; i++)
            {
                if (perks[i] == null) continue;

                for (int j = i + 1; j < perks.Length; j++)
                {
                    if (perks[j] != null && perks[j].Id == perks[i].Id)
                        Debug.LogWarning($"[PerkCatalog] Perk id '{perks[i].Id}' is used twice", this);
                }
            }
        }
    }
}
