using System.IO;
using ArmorRush.Gameplay;
using ArmorRush.Services;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// The Exploder and Spitter: their entries at the end of the enemy settings, their behaviours on the enemy
    /// prefab, the spit projectile and the blast effect with their pools. Safe to run again.
    /// </summary>
    internal static class ExplosiveKindsBuilder
    {
        private const string EnemyPath = "Assets/Game/Prefabs/Enemy.prefab";
        private const string SpitPath = "Assets/Game/Prefabs/SpitProjectile.prefab";
        private const string EnemySettingsPath = "Assets/Game/Configs/Gameplay/Enemy Settings.asset";
        private const string PoolFolder = "Assets/Game/Resources/Configs/Pools";
        private const string ConfigPath = "Assets/Game/Resources/Configs/PoolsConfiguration.asset";

        // Everything but the pools: the looks need the zombie meshes first.
        public static void BuildAll()
        {
            ZombieBuilder.Build();
            Build();
            AssetDatabase.SaveAssets();
        }

        public static void Build()
        {
            AddKinds();
            AddAbilities();
            var spit = BuildSpit();
            var blast = BuildBlast();
            AddPools(spit, blast);
            AssetDatabase.SaveAssets();
            Debug.Log("[ArmorRush] Exploder and Spitter built");
        }

        private static void AddKinds()
        {
            var settings = AssetDatabase.LoadAssetAtPath<EnemySettings>(EnemySettingsPath);
            var serialized = new SerializedObject(settings);
            var kinds = serialized.FindProperty("kinds");

            // Appended at the end: other code indexes the kinds by position.
            Kind(kinds, "Exploder", 0.7f, 1.25f, 4f, 6, 1.2f, EnemyBehavior.Exploder, 3, 10);
            Kind(kinds, "Spitter", 0.8f, 0.8f, 0.9f, 8, 1.5f, EnemyBehavior.Spitter, 2, 12);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        internal static void Kind(SerializedProperty kinds, string name, float health, float speed, float damage, int fromLevel,
            float weight, EnemyBehavior behavior, int maxAlive, int singleUntilLevel, float size = 1f)
        {
            SerializedProperty kind = null;
            for (int i = 0; i < kinds.arraySize; i++)
            {
                if (kinds.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name)
                    kind = kinds.GetArrayElementAtIndex(i);
            }

            if (kind == null)
            {
                kinds.arraySize++;
                kind = kinds.GetArrayElementAtIndex(kinds.arraySize - 1);
            }

            kind.FindPropertyRelative("name").stringValue = name;
            kind.FindPropertyRelative("health").floatValue = health;
            kind.FindPropertyRelative("speed").floatValue = speed;
            kind.FindPropertyRelative("damage").floatValue = damage;
            kind.FindPropertyRelative("size").floatValue = size;
            kind.FindPropertyRelative("fromLevel").intValue = fromLevel;
            kind.FindPropertyRelative("weight").floatValue = weight;
            kind.FindPropertyRelative("behavior").enumValueIndex = (int)behavior;
            kind.FindPropertyRelative("maxAlive").intValue = maxAlive;
            kind.FindPropertyRelative("singleUntilLevel").intValue = singleUntilLevel;
        }

        private static void AddAbilities()
        {
            var root = PrefabUtility.LoadPrefabContents(EnemyPath);
            try
            {
                if (!root.TryGetComponent(out ExploderBehaviour _)) root.AddComponent<ExploderBehaviour>();
                if (!root.TryGetComponent(out SpitterBehaviour _)) root.AddComponent<SpitterBehaviour>();
                PrefabUtility.SaveAsPrefabAsset(root, EnemyPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static SpitProjectile BuildSpit()
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            root.name = "SpitProjectile";
            Object.DestroyImmediate(root.GetComponent<Collider>());
            root.transform.localScale = Vector3.one * 1.1f;

            var renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = FxBuilder.Material("FxSpit", UIKit.Hex("7DFF3A"));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            root.AddComponent<SpitProjectile>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, SpitPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<SpitProjectile>();
        }

        // Orange fireworks: bigger and hotter than the death splash.
        private static PooledFx BuildBlast()
        {
            var glow = FxBuilder.Glow();
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            return FxBuilder.Effect("BlastFx", 1.2f, root =>
            {
                FxBuilder.Burst(root, "Fire", glow, cube, 24, 0.6f, new Vector2(8f, 18f), new Vector2(0.3f, 0.8f), 1.6f,
                    UIKit.Hex("FFB02E"), UIKit.Hex("E8431F"));
                FxBuilder.Burst(root, "Sparks", glow, cube, 12, 0.8f, new Vector2(6f, 14f), new Vector2(0.14f, 0.3f), 2.4f,
                    UIKit.Hex("FFF6B0"), UIKit.Hex("FFD84A"));
            }, SoundId.Blast);
        }

        private static void AddPools(SpitProjectile spit, PooledFx blast)
        {
            Directory.CreateDirectory(PoolFolder);
            var config = AssetDatabase.LoadAssetAtPath<PoolsConfiguration>(ConfigPath);
            var serialized = new SerializedObject(config);
            var entries = serialized.FindProperty("entries");

            Add(entries, Entry(PoolKeys.SpitProjectile, 6, spit));
            Add(entries, Entry(PoolKeys.BlastFx, 10, blast));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        internal static void Add(SerializedProperty entries, Object entry)
        {
            for (int i = 0; i < entries.arraySize; i++)
            {
                if (entries.GetArrayElementAtIndex(i).objectReferenceValue == entry) return;
            }

            entries.arraySize++;
            entries.GetArrayElementAtIndex(entries.arraySize - 1).objectReferenceValue = entry;
        }

        internal static PoolEntry Entry(string key, int size, Component prefab)
        {
            string path = $"{PoolFolder}/{key}.asset";
            var entry = AssetDatabase.LoadAssetAtPath<PoolEntry>(path);
            if (entry == null)
            {
                entry = ScriptableObject.CreateInstance<PoolEntry>();
                AssetDatabase.CreateAsset(entry, path);
                var seeded = new SerializedObject(entry);
                seeded.FindProperty("initialSize").intValue = size;
                seeded.ApplyModifiedPropertiesWithoutUndo();
            }

            var serialized = new SerializedObject(entry);
            serialized.FindProperty("poolName").stringValue = key;
            serialized.FindProperty("prefab").objectReferenceValue = prefab;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(entry);
            return entry;
        }
    }
}
