using System.Collections.Generic;
using System.IO;
using ArmorRush.Gameplay;
using ArmorRush.Meta;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// Creates the default perk assets of the soft launch 1 spec (Docs/Design/2026-12-06-soft-launch-1-spec.md)
    /// and the PerkCatalog that lists them. Only missing assets are created, so values tuned by hand survive a rerun.
    /// </summary>
    internal static class PerkConfigBuilder
    {
        private const string ConfigsFolder = "Assets/Game/Resources/Configs";
        private const string PerksFolder = ConfigsFolder + "/Perks";
        private const string CatalogPath = ConfigsFolder + "/PerkCatalog.asset";

        [MenuItem("Armor Rush/Create Perk Configs")]
        public static void CreateMissing()
        {
            Directory.CreateDirectory(PerksFolder);
            AssetDatabase.Refresh();

            var perks = new List<PerkConfig>
            {
                Perk("rapid_fire", "Rapid Fire", PerkStat.FireRate, 1.20f, 3, 10f, PerkRarity.Common, 2),
                Perk("heavy_rounds", "Heavy Rounds", PerkStat.Damage, 1.25f, 3, 10f, PerkRarity.Common, 2),
                Perk("armor_plating", "Armor Plating", PerkStat.CarHealth, 1.25f, 2, 8f, PerkRarity.Common, 2),
                Perk("repair", "Field Repair", PerkStat.RegenPerSecond, 0.01f, 3, 6f, PerkRarity.Uncommon, 4),
                Perk("pierce", "Pierce", PerkStat.Pierce, 1f, 2, 6f, PerkRarity.Uncommon, 4),
                Perk("crit", "Critical Hit", PerkStat.CritChance, 0.15f, 3, 6f, PerkRarity.Uncommon, 5),
                Perk("multishot", "Multishot", PerkStat.ExtraBullets, 1f, 2, 4f, PerkRarity.Rare, 6),
                Perk("explosive_rounds", "Explosive Rounds", PerkStat.SplashChance, 0.25f, 3, 4f, PerkRarity.Rare, 8),
                Perk("incendiary", "Incendiary", PerkStat.BurnDps, 0.35f, 2, 4f, PerkRarity.Rare, 10),
                Perk("frost", "Frost", PerkStat.EnemySpeed, 0.88f, 2, 3f, PerkRarity.Rare, 12),
                Perk("spin_up", "Spin-Up", PerkStat.SpinUp, 0.35f, 2, 6f, PerkRarity.Uncommon, 3, WeaponKind.MachineGun, "weapon_machine_gun"),
                Perk("ricochet", "Ricochet", PerkStat.Ricochet, 1f, 2, 5f, PerkRarity.Rare, 4, WeaponKind.MachineGun, "bolt"),
                Perk("point_blank", "Point Blank", PerkStat.PointBlank, 0.4f, 2, 6f, PerkRarity.Uncommon, 1, WeaponKind.Shotgun, "weapon_shotgun"),
                Perk("more_pellets", "More Pellets", PerkStat.ExtraPellets, 2f, 3, 6f, PerkRarity.Uncommon, 1, WeaponKind.Shotgun, "multishot"),
                Perk("big_blast", "Big Blast", PerkStat.BlastRadius, 1.3f, 2, 6f, PerkRarity.Uncommon, 1, WeaponKind.Rocket, "weapon_rocket"),
                Perk("cluster", "Cluster", PerkStat.Cluster, 4f, 2, 5f, PerkRarity.Rare, 1, WeaponKind.Rocket, "heavy_rounds")
            };

            FillCatalog(perks);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ArmorRush] Perk configs ready: {perks.Count} perks in {CatalogPath}");
        }

        // An existing asset keeps its values and only gets a missing icon; a new one gets the spec values.
        private static PerkConfig Perk(string id, string displayName, PerkStat stat, float valuePerStack, int maxStacks,
            float weight, PerkRarity rarity, int unlockLevel, WeaponKind weapon = WeaponKind.Any, string icon = null)
        {
            string path = $"{PerksFolder}/{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<PerkConfig>(path);
            if (existing != null)
            {
                AddIcon(existing, icon ?? id);
                return existing;
            }

            var perk = ScriptableObject.CreateInstance<PerkConfig>();
            AssetDatabase.CreateAsset(perk, path);

            // The fields are private, so they are written the way the inspector writes them.
            var serialized = new SerializedObject(perk);
            serialized.FindProperty("id").stringValue = id;
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.FindProperty("rarity").enumValueIndex = (int)rarity;
            serialized.FindProperty("weight").floatValue = weight;
            serialized.FindProperty("maxStacks").intValue = maxStacks;
            serialized.FindProperty("unlockLevel").intValue = unlockLevel;
            serialized.FindProperty("weapon").enumValueIndex = (int)weapon;
            serialized.FindProperty("stat").enumValueIndex = (int)stat;
            serialized.FindProperty("valuePerStack").floatValue = valuePerStack;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AddIcon(perk, icon ?? id);
            EditorUtility.SetDirty(perk);
            return perk;
        }

        private static void AddIcon(PerkConfig perk, string id)
        {
            // The picture of the weapon itself always wins: these perks used to share an icon with a common one.
            if (id.StartsWith("weapon_")) UIKit.Set(perk, "icon", UIKit.ArtSprite(id));
            else if (id == "bolt") UIKit.Set(perk, "icon", UIKit.Icon(id));
            else if (perk.Icon == null) UIKit.Set(perk, "icon", UIKit.Icon("perk_" + id));
        }

        // Perks already in the catalog keep their order; missing ones are appended.
        private static void FillCatalog(List<PerkConfig> perks)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PerkCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<PerkCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            var serialized = new SerializedObject(catalog);
            var list = serialized.FindProperty("perks");

            foreach (var perk in perks)
            {
                if (Contains(list, perk)) continue;

                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = perk;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static bool Contains(SerializedProperty list, Object perk)
        {
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == perk) return true;
            }

            return false;
        }
    }
}
