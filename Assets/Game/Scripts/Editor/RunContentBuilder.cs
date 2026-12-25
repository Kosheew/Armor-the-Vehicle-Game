using System.Collections.Generic;
using ArmorRush.Gameplay;
using ArmorRush.Services;
using ArmorRush.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ArmorRush.EditorTools
{
    /// <summary>What fills a run: shooting feedback, biomes, enemies, bosses, weapons. Safe to run again.</summary>
    public static class RunContentBuilder
    {
        private const string ScenePath = "Assets/Game/Scenes/Game.unity";
        private const string EnemyPath = "Assets/Game/Prefabs/Enemy.prefab";
        private const string CarPath = "Assets/Game/Prefabs/Car.prefab";
        private const string CorpsePath = "Assets/Game/Prefabs/Corpse.prefab";
        private const string CorpseFolder = "Assets/Game/Art/Models/Zombies";
        private const string ZombieMaterial = "Assets/Game/Art/Materials/Zombie.mat";
        private const string RunningClip = "Assets/Game/Art/Animations/StickMan/StickMan Running.anim";
        private const string ConfigPath = "Assets/Game/Resources/Configs/PoolsConfiguration.asset";
        private const string StreakRoot = "Streak Canvas";

        /// <summary>After a change of the effects only: the pools they reset are filled again.</summary>
        [MenuItem("Armor Rush/Rebuild Run Content")]
        public static void BuildAll()
        {
            FxBuilder.Build();
            ExplosiveKindsBuilder.Build();
            BossBuilder.Build();
            PerkGateBuilder.Build();
            Build();
        }

        public static void Build()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            ConfigBuilder.FillWaves();
            BiomeBuilder.Build(scene);
            RunKindsBuilder.Build();
            RoadThingsBuilder.Build();
            BakeCorpses();
            AddPool(PoolKeys.Corpse, 14, BuildCorpse());
            LoadoutBuilder.AddShots();
            AddRecoil();
            BuildStreak(scene);
            var hud = Object.FindFirstObjectByType<BossHud>(FindObjectsInactive.Include);
            foreach (var text in hud.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if (text.name == "boss name") UIKit.Set(hud, "nameText", text);
                if (text.text.StartsWith("SHOOT IT")) text.text = HudBuilder.BossHint;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[ArmorRush] Run content built");
        }

        internal static void AddPool(string key, int size, Component prefab)
        {
            var config = AssetDatabase.LoadAssetAtPath<PoolsConfiguration>(ConfigPath);
            var serialized = new SerializedObject(config);
            ExplosiveKindsBuilder.Add(serialized.FindProperty("entries"), ExplosiveKindsBuilder.Entry(key, size, prefab));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        // Every look frozen in a running pose, in the space of the enemy's model and centred on its middle.
        private static void BakeCorpses()
        {
            var root = PrefabUtility.LoadPrefabContents(EnemyPath);
            try
            {
                var skin = new SerializedObject(root.GetComponent<EnemySkin>());
                var body = (SkinnedMeshRenderer)skin.FindProperty("body").objectReferenceValue;
                var model = (Transform)new SerializedObject(root.GetComponent<Enemy>()).FindProperty("model").objectReferenceValue;
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RunningClip);
                clip.SampleAnimation(root.GetComponentInChildren<Animator>(true).gameObject, clip.length * 0.25f);

                var variants = skin.FindProperty("variants");
                var corpses = skin.FindProperty("corpses");
                corpses.arraySize = variants.arraySize;
                var rest = body.sharedMesh;
                for (int i = 0; i < variants.arraySize; i++)
                {
                    body.sharedMesh = (Mesh)variants.GetArrayElementAtIndex(i).objectReferenceValue;
                    corpses.GetArrayElementAtIndex(i).objectReferenceValue = BakeCorpse(body, model);
                }

                body.sharedMesh = rest;
                skin.ApplyModifiedPropertiesWithoutUndo();
                // The pose must not stay in the prefab: only the list of meshes is written to it.
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPath);
                var saved = new SerializedObject(prefab.GetComponent<EnemySkin>());
                var target = saved.FindProperty("corpses");
                target.arraySize = corpses.arraySize;
                for (int i = 0; i < corpses.arraySize; i++)
                {
                    target.GetArrayElementAtIndex(i).objectReferenceValue =
                        corpses.GetArrayElementAtIndex(i).objectReferenceValue;
                }

                saved.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SavePrefabAsset(prefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Mesh BakeCorpse(SkinnedMeshRenderer body, Transform model)
        {
            var baked = new Mesh();
            body.BakeMesh(baked, true);
            var toModel = model.worldToLocalMatrix * body.transform.localToWorldMatrix;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            baked.GetVertices(vertices);
            baked.GetNormals(normals);
            var bounds = new Bounds(toModel.MultiplyPoint3x4(vertices[0]), Vector3.zero);
            for (int i = 0; i < vertices.Count; i++)
            {
                vertices[i] = toModel.MultiplyPoint3x4(vertices[i]);
                normals[i] = toModel.MultiplyVector(normals[i]).normalized;
                bounds.Encapsulate(vertices[i]);
            }

            for (int i = 0; i < vertices.Count; i++) vertices[i] -= bounds.center;

            string path = $"{CorpseFolder}/{body.sharedMesh.name}Corpse.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.indexFormat = baked.indexFormat;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.uv = baked.uv;
            mesh.triangles = baked.triangles;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            Object.DestroyImmediate(baked);
            return mesh;
        }

        private static Corpse BuildCorpse()
        {
            var root = new GameObject("Corpse", typeof(MeshFilter), typeof(MeshRenderer), typeof(Corpse));
            var renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(ZombieMaterial);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            UIKit.Set(root.GetComponent<Corpse>(), "body", root.GetComponent<MeshFilter>());
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, CorpsePath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Corpse>();
        }

        private static void AddRecoil()
        {
            var root = PrefabUtility.LoadPrefabContents(CarPath);
            try
            {
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == "TurretKit" && !child.TryGetComponent(out TurretRecoil _))
                        child.gameObject.AddComponent<TurretRecoil>();
                }

                PrefabUtility.SaveAsPrefabAsset(root, CarPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildStreak(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == StreakRoot) Object.DestroyImmediate(root);
            }

            UIKit.CreateFont();
            // Below the HUD canvas: a popup that opens on the same kill covers it.
            var canvas = ArmorRushBuilder.CreateCanvas(StreakRoot, -1);
            Object.DestroyImmediate(canvas.GetComponent<GraphicRaycaster>());
            // On the empty roadside right of the car: over the road it covered the gates, the numbers and the zombies.
            var panel = UIKit.At("Streak", canvas.transform, UIKit.Pin.Middle, 775f, 1560f, 384f, 250f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;

            var title = UIKit.Label(UIKit.Box("Title", panel, 32f, 0f, 320f, 250f), "RAMPAGE!", 60f, Color.white);

            var view = canvas.AddComponent<StreakView>();
            UIKit.Set(view, "panel", panel);
            UIKit.Set(view, "group", group);
            UIKit.Set(view, "title", title);
        }
    }
}
