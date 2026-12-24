using ArmorRush.Meta;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>One perk: what it changes per stack, how often it is offered and from which level.</summary>
    [CreateAssetMenu(fileName = "Perk", menuName = "Settings/Perk")]
    public class PerkConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Stable id for analytics and saves, e.g. rapid_fire. Never rename a shipped id")]
        private string id;

        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private PerkRarity rarity;

        [SerializeField, Min(0f), Tooltip("Relative chance to be offered among the available perks; 0 = never")]
        private float weight = 10f;

        [SerializeField, Min(1)] private int maxStacks = 1;

        [SerializeField, Min(1), Tooltip("Offered from this level on")]
        private int unlockLevel = 1;

        [SerializeField, Tooltip("Offered only with this weapon on the turret")]
        private WeaponKind weapon;

        [SerializeField] private PerkStat stat;

        [SerializeField, Tooltip("Multiplier for FireRate, Damage, CarHealth and EnemySpeed (1.2 = +20%); " +
                                 "amount added for every other stat")]
        private float valuePerStack = 1f;

        public string Id => id;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public PerkRarity Rarity => rarity;
        public bool IsRare => rarity == PerkRarity.Rare;
        public float Weight => weight;
        public int MaxStacks => maxStacks;
        public int UnlockLevel => unlockLevel;
        public WeaponKind Weapon => weapon;
        public PerkStat Stat => stat;
        public float ValuePerStack => valuePerStack;
    }
}
