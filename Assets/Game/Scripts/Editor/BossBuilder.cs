using ArmorRush.Gameplay;
using ArmorRush.Services;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// The boss: its kind at the end of the enemy settings, its behaviour on the enemy prefab, the slam disc with its
    /// pool, and the boss on levels 5 and 10 (level 10's waves also serve 15, 20 and so on). Safe to run again.
    /// </summary>
    internal static class BossBuilder
    {
        private const string EnemyPath = "Assets/Game/Prefabs/Enemy.prefab";
        private const string SlamPath = "Assets/Game/Prefabs/SlamZone.prefab";
        private const string EnemySettingsPath = "Assets/Game/Configs/Gameplay/Enemy Settings.asset";
        private const string ConfigPath = "Assets/Game/Resources/Configs/PoolsConfiguration.asset";
        private const string WavesFolder = "Assets/Game/Resources/Configs/Waves";
        private const float BossSpawnSeconds = 20f;

        // Batchmode entry: -executeMethod ArmorRush.EditorTools.BossBuilder.Build
        [MenuItem("Armor Rush/Create Boss")]
        public static void Build()
        {
            AddKind();
            AddAbility();
            var zone = BuildZone();
            AddPool(zone);
            MarkBossLevels();
            AssetDatabase.SaveAssets();
            Debug.Log("[ArmorRush] Boss built");
        }

        // Appended at the end: other code indexes the kinds by position. It wears the Brute's look (index 3).
        private static void AddKind()
        {
            var settings = AssetDatabase.LoadAssetAtPath<EnemySettings>(EnemySettingsPath);
            var serialized = new SerializedObject(settings);
            var kinds = serialized.FindProperty("kinds");

            SerializedProperty kind = null;
            for (int i = 0; i < kinds.arraySize; i++)
            {
                if (kinds.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == "Boss")
                    kind = kinds.GetArrayElementAtIndex(i);
            }

            if (kind == null)
            {
                kinds.arraySize++;
                kind = kinds.GetArrayElementAtIndex(kinds.arraySize - 1);
            }

            kind.FindPropertyRelative("name").stringValue = "Boss";
            kind.FindPropertyRelative("health").floatValue = 40f;
            kind.FindPropertyRelative("speed").floatValue = 0.27f;
            kind.FindPropertyRelative("damage").floatValue = 0f;
            kind.FindPropertyRelative("size").floatValue = 2.4f;
            kind.FindPropertyRelative("fromLevel").intValue = 999;
            kind.FindPropertyRelative("weight").floatValue = 0f;
            kind.FindPropertyRelative("behavior").enumValueIndex = (int)EnemyBehavior.Boss;
            kind.FindPropertyRelative("maxAlive").intValue = 0;
            kind.FindPropertyRelative("singleUntilLevel").intValue = 0;
            kind.FindPropertyRelative("lookOf").intValue = 3;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        private static void AddAbility()
        {
            var root = PrefabUtility.LoadPrefabContents(EnemyPath);
            try
            {
                if (!root.TryGetComponent(out BossBehaviour _)) root.AddComponent<BossBehaviour>();
                PrefabUtility.SaveAsPrefabAsset(root, EnemyPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // A thin red disc, see-through; the script grows it.
        private static SlamZone BuildZone()
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            root.name = "SlamZone";
            Object.DestroyImmediate(root.GetComponent<Collider>());
            root.transform.localScale = new Vector3(1f, 0.05f, 1f);

            var material = FxBuilder.Material("FxSlam", new Color(0.95f, 0.12f, 0.1f, 0.4f));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;

            var renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            root.AddComponent<SlamZone>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, SlamPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<SlamZone>();
        }

        private static void AddPool(SlamZone zone)
        {
            var config = AssetDatabase.LoadAssetAtPath<PoolsConfiguration>(ConfigPath);
            var serialized = new SerializedObject(config);
            ExplosiveKindsBuilder.Add(serialized.FindProperty("entries"), ExplosiveKindsBuilder.Entry(PoolKeys.SlamZone, 2, zone));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        // Only the boss fields are touched, whatever else a designer changed in the waves.
        private static void MarkBossLevels()
        {
            foreach (int level in new[] { 5, 10 })
            {
                string path = $"{WavesFolder}/LevelWaves_L{level:00}.asset";
                var asset = AssetDatabase.LoadAssetAtPath<LevelWaves>(path);
                if (asset == null)
                {
                    Debug.LogWarning($"[ArmorRush] No waves at {path}, boss not set");
                    continue;
                }

                var serialized = new SerializedObject(asset);
                serialized.FindProperty("hasBoss").boolValue = true;
                serialized.FindProperty("bossTime").floatValue = BossSpawnSeconds;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
        }
    }
}
