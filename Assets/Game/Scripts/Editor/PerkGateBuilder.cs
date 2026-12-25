using ArmorRush.Gameplay;
using ArmorRush.Services;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>The perk gate prefab (only the box bullets meet: the HUD draws the gate) and its pool. Safe to run again.</summary>
    internal static class PerkGateBuilder
    {
        private const string GatePath = "Assets/Game/Prefabs/PerkGate.prefab";
        private const string ConfigPath = "Assets/Game/Resources/Configs/PoolsConfiguration.asset";
        private static readonly Vector3 Size = new Vector3(3.6f, 4f, 0.6f);

        // Batchmode entry: -executeMethod ArmorRush.EditorTools.PerkGateBuilder.Build
        [MenuItem("Armor Rush/Create Perk Gate")]
        public static void Build()
        {
            var gate = BuildPrefab();
            AddPool(gate);
            AssetDatabase.SaveAssets();
            Debug.Log("[ArmorRush] Perk gate built");
        }

        private static PerkGate BuildPrefab()
        {
            var root = new GameObject("PerkGate");
            var collider = root.AddComponent<BoxCollider>();
            collider.size = Size;
            collider.isTrigger = true;

            var gate = root.AddComponent<PerkGate>();
            UIKit.Set(gate, "body", collider);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, GatePath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<PerkGate>();
        }

        private static void AddPool(PerkGate gate)
        {
            var config = AssetDatabase.LoadAssetAtPath<PoolsConfiguration>(ConfigPath);
            var serialized = new SerializedObject(config);
            ExplosiveKindsBuilder.Add(serialized.FindProperty("entries"), ExplosiveKindsBuilder.Entry(PoolKeys.PerkGate, 3, gate));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }
    }
}
