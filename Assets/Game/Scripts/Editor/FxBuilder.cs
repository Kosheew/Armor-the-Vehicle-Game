using System.IO;
using ArmorRush.Gameplay;
using ArmorRush.Services;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArmorRush.EditorTools
{
    /// <summary>The pooled effects, the bullet's tracer and the pool assets that list them.</summary>
    internal static class FxBuilder
    {
        private const string Folder = "Assets/Game/Prefabs/Fx";
        private const string PoolFolder = "Assets/Game/Resources/Configs/Pools";
        private const string ConfigPath = "Assets/Game/Resources/Configs/PoolsConfiguration.asset";
        private const string BulletPath = "Assets/Game/Prefabs/Bullet.prefab";
        private const string EnemyPath = "Assets/Game/Prefabs/Enemy.prefab";
        private const string EnemySettingsPath = "Assets/Game/Configs/Gameplay/Enemy Settings.asset";

        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory(PoolFolder);
            AssetDatabase.Refresh();

            var chunk = Material("FxChunk", Color.white);
            var glow = Glow();
            var tracer = Material("FxTracer", UIKit.Hex("FFE070") * 2f);
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

            var hit = HitFx();
            var death = Effect("DeathFx", 1.1f,
                root =>
                {
                    Burst(root, "Chunks", chunk, cube, 16, 0.7f, new Vector2(8f, 17f), new Vector2(0.25f, 0.6f), 3.2f,
                        UIKit.Hex("8EE04A"), UIKit.Hex("3F9A3A"));
                    Burst(root, "Splash", chunk, cube, 9, 0.5f, new Vector2(4f, 10f), new Vector2(0.2f, 0.45f), 2.4f,
                        UIKit.Hex("C6355A"), UIKit.Hex("7C2230"));
                    Burst(root, "Coins", glow, cube, 3, 0.85f, new Vector2(7f, 10f), new Vector2(0.28f, 0.36f), 2.6f,
                        UIKit.Hex("FFE14A"), UIKit.Hex("FFB300"));
                });
            var ball = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var muzzle = Effect("MuzzleFx", 0.35f,
                root =>
                {
                    Burst(root, "Core", glow, ball, 1, 0.06f, Vector2.zero, new Vector2(1.2f, 1.6f), 0f,
                        UIKit.Hex("FFF3B0"), UIKit.Hex("FFD75A"));
                    Burst(root, "Flash", glow, cube, 9, 0.1f, new Vector2(10f, 26f), new Vector2(0.3f, 0.75f), 0f,
                        UIKit.Hex("FFF6B0"), UIKit.Hex("FF9A1F"));
                });

            Tracer(tracer);

            var entries = new Object[]
            {
                Entry(PoolKeys.Enemy, 28, AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPath).GetComponent<Enemy>()),
                Entry(PoolKeys.Bullet, 24, AssetDatabase.LoadAssetAtPath<GameObject>(BulletPath).GetComponent<Bullet>()),
                Entry(PoolKeys.HitFx, 16, hit),
                Entry(PoolKeys.DeathFx, 14, death),
                Entry(PoolKeys.MuzzleFx, 5, muzzle)
            };

            var config = AssetDatabase.LoadAssetAtPath<PoolsConfiguration>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<PoolsConfiguration>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            UIKit.Set(config, "entries", entries);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        private static PoolEntry Entry(string key, int size, Component prefab)
        {
            string path = $"{PoolFolder}/{key}.asset";
            var entry = AssetDatabase.LoadAssetAtPath<PoolEntry>(path);
            if (entry == null)
            {
                entry = ScriptableObject.CreateInstance<PoolEntry>();
                AssetDatabase.CreateAsset(entry, path);

                // Sizes are only seeded: a value tuned by hand stays.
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

        // The splash picked in the enemy settings, wrapped so it can go back to a pool.
        private static PooledFx HitFx()
        {
            var settings = AssetDatabase.LoadAssetAtPath<EnemySettings>(EnemySettingsPath);
            var source = settings.ParticleHit.gameObject;
            return Effect("HitFx", 0.9f, root =>
            {
                var splash = (GameObject)PrefabUtility.InstantiatePrefab(source, root.scene);
                splash.transform.SetParent(root.transform, false);
                splash.transform.localPosition = Vector3.zero;
            });
        }

        internal static PooledFx Effect(string name, float lifeTime, System.Action<GameObject> fill, SoundId? sound = null)
        {
            var root = new GameObject(name);
            fill(root);
            var fx = root.AddComponent<PooledFx>();
            var serialized = new SerializedObject(fx);
            serialized.FindProperty("lifeTime").floatValue = lifeTime;
            if (sound.HasValue)
            {
                serialized.FindProperty("loud").boolValue = true;
                serialized.FindProperty("sound").intValue = (int)sound.Value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<PooledFx>();
        }

        internal static void Burst(GameObject root, string name, Material material, Mesh mesh, int count, float life,
            Vector2 speed, Vector2 size, float gravity, Color a, Color b)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            // Cones open along z; this one is tipped to open upwards.
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.duration = Mathf.Max(0.1f, life);
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.65f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count;

            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = gravity > 0f ? 42f : 24f;
            shape.radius = 0.25f;
            if (gravity <= 0f) go.transform.localRotation = Quaternion.identity;

            var shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // Brighter than white: the tonemapper greys out plain colours, and only what is above 1 blooms.
        internal static Material Glow() => Material("FxGlow", Color.white * 2f);

        internal static Material Material(string name, Color color)
        {
            string path = $"Assets/Game/Art/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        // A short bright streak behind every bullet, so the line of fire is readable from above.
        private static void Tracer(Material material)
        {
            var root = PrefabUtility.LoadPrefabContents(BulletPath);
            try
            {
                var trail = root.TryGetComponent(out TrailRenderer old) ? old : root.AddComponent<TrailRenderer>();
                trail.time = 0.1f;
                trail.minVertexDistance = 0.2f;
                trail.widthCurve = AnimationCurve.Linear(0f, 0.75f, 1f, 0f);
                trail.startColor = UIKit.Hex("FFFFF0");
                trail.endColor = UIKit.Hex("FF8A1F");
                trail.sharedMaterial = material;
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                root.GetComponent<MeshRenderer>().sharedMaterial = material;
                PrefabUtility.SaveAsPrefabAsset(root, BulletPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
