using ArmorRush.Gameplay;
using UnityEngine;
using UnityEditor;

namespace ArmorRush.Tests
{
    /// <summary>Builds perk and catalog ScriptableObjects in memory (their fields are private).</summary>
    public static class TestPerkFactory
    {
        public static PerkConfig Perk(string id, PerkStat stat, float value, int maxStacks = 3, int unlockLevel = 1,
            float weight = 10f)
        {
            var perk = ScriptableObject.CreateInstance<PerkConfig>();
            var so = new SerializedObject(perk);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("stat").enumValueIndex = (int)stat;
            so.FindProperty("valuePerStack").floatValue = value;
            so.FindProperty("maxStacks").intValue = maxStacks;
            so.FindProperty("unlockLevel").intValue = unlockLevel;
            so.FindProperty("weight").floatValue = weight;
            so.ApplyModifiedPropertiesWithoutUndo();
            return perk;
        }

        public static PerkCatalog Catalog(params PerkConfig[] perks)
        {
            var catalog = ScriptableObject.CreateInstance<PerkCatalog>();
            var so = new SerializedObject(catalog);
            var list = so.FindProperty("perks");
            list.arraySize = perks.Length;
            for (int i = 0; i < perks.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = perks[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }
    }
}
