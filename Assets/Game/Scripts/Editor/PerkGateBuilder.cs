using ArmorRush.Gameplay;
using ArmorRush.Services;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArmorRush.EditorTools
{
    /// <summary>The perk gate prefab (a slab with the perk name and the hits) and its pool. Safe to run again.</summary>
    internal static class PerkGateBuilder
    {
        private const string GatePath = "Assets/Game/Prefabs/PerkGate.prefab";
        private const string ConfigPath = "Assets/Game/Resources/Configs/PoolsConfiguration.asset";
        private const string FontPath = "Assets/Game/Art/UI/Fonts/Nunito-Black SDF.asset";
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

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = Size;
            var renderer = body.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = FxBuilder.Material("FxPerkGate", Color.white);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var nameLabel = Label(root.transform, "Name", new Vector3(0f, 0.7f, -0.35f), new Vector2(3.4f, 1.8f), 4f, font);
            var hitsLabel = Label(root.transform, "Hits", new Vector3(0f, -1.1f, -0.35f), new Vector2(3.4f, 1.2f), 6f, font);

            var gate = root.AddComponent<PerkGate>();
            UIKit.Set(gate, "body", renderer);
            UIKit.Set(gate, "nameLabel", nameLabel);
            UIKit.Set(gate, "hitsLabel", hitsLabel);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, GatePath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<PerkGate>();
        }

        // The camera looks along +z, so text readable from behind the gate faces -z (no rotation).
        private static TextMeshPro Label(Transform parent, string name, Vector3 position, Vector2 size, float fontSize,
            TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;

            var label = go.GetComponent<TextMeshPro>();
            if (font != null) label.font = font;
            label.rectTransform.sizeDelta = size;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = fontSize;
            label.enableAutoSizing = true;
            label.fontSizeMin = 1f;
            label.fontSizeMax = fontSize;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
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
