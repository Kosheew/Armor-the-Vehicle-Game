using ArmorRush.Gameplay;
using ArmorRush.Services;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArmorRush.EditorTools
{
    /// <summary>What the biomes put on the road and on the car: fuel barrels, fires, headlights. Safe to run again.</summary>
    internal static class RoadThingsBuilder
    {
        private const string PrefabFolder = "Assets/Game/Prefabs";
        private const string CarPath = "Assets/Game/Prefabs/Car.prefab";
        private const string ModelFolder = "Assets/Game/Art/Models/Props";
        private const string BeamMaterial = "Assets/Game/Art/Materials/HeadlightBeam.mat";
        private const string EnemySettingsPath = "Assets/Game/Configs/Gameplay/Enemy Settings.asset";

        public static void Build()
        {
            var enemies = AssetDatabase.LoadAssetAtPath<EnemySettings>(EnemySettingsPath);
            var barrel = new KitMesh().At(Vector3.zero, 0f, k => RoadProps.Barrel(k, "D9382E", "*FFB52E"), 1.9f)
                .Save($"{ModelFolder}/RoadBarrel.asset");
            var flame = new KitMesh().At(Vector3.zero, 0f, k => RoadProps.Flame(k, 1.5f))
                .At(new Vector3(1.3f, 0f, 0.4f), 70f, k => RoadProps.Flame(k, 1f))
                .At(new Vector3(-1.25f, 0f, -0.3f), 200f, k => RoadProps.Flame(k, 1.05f))
                .Save($"{ModelFolder}/RoadFlame.asset");
            var ash = new KitMesh().Disc(0f, 0f, 2.6f, "2A2028", 11, 0.05f).Disc(0.2f, 0.1f, 1.7f, "*FF6A1F", 9, 0.07f)
                .Save($"{ModelFolder}/RoadAsh.asset");
            var props = KitPalette.Save();

            RunContentBuilder.AddPool(PoolKeys.RoadBarrel, 6, Thing<RoadBarrel>("RoadBarrel", 1, 1.1f, thing =>
            {
                Part(thing.transform, "Model", barrel, props);
                UIKit.Set(thing, "enemies", enemies);
            }));
            RunContentBuilder.AddPool(PoolKeys.RoadFire, 6, Thing<RoadFire>("RoadFire", 5, 1.7f, thing =>
            {
                Part(thing.transform, "Ash", ash, props);
                UIKit.Set(thing, "flame", Part(thing.transform, "Flame", flame, props));
                UIKit.Set(thing, "enemies", enemies);
            }));
            RunContentBuilder.AddPool(PoolKeys.SteamFx, 3, FxBuilder.Effect("SteamFx", 1.1f, root =>
                FxBuilder.Burst(root, "Steam", FxBuilder.Material("FxChunk", Color.white),
                    Resources.GetBuiltinResource<Mesh>("Sphere.fbx"), 14, 0.9f, new Vector2(2f, 6f), new Vector2(0.5f, 1.2f),
                    -0.5f, UIKit.Hex("E8EDF5"), UIKit.Hex("8F97A8"))));
            BuildHeadlights();
        }

        // The collider is a tall column: bullets fly flat above the road.
        private static T Thing<T>(string name, int shots, float radius, System.Action<T> fill) where T : RoadThing
        {
            var root = new GameObject(name, typeof(CapsuleCollider), typeof(T));
            var column = root.GetComponent<CapsuleCollider>();
            column.isTrigger = true;
            column.radius = radius;
            column.height = 12f;
            var thing = root.GetComponent<T>();
            var serialized = new SerializedObject(thing);
            serialized.FindProperty("shots").intValue = shots;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            fill(thing);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<T>();
        }

        private static Transform Part(Transform parent, string name, Mesh mesh, Material material)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return part.transform;
        }

        private static void BuildHeadlights()
        {
            var root = PrefabUtility.LoadPrefabContents(CarPath);
            try
            {
                var old = root.transform.Find("Headlights");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var lights = Part(root.transform, "Headlights", BeamMesh(), Beam()).gameObject;
                lights.transform.localScale = Vector3.one / root.transform.localScale.x;
                lights.GetComponent<MeshRenderer>().receiveShadows = false;
                lights.SetActive(false);
                if (!root.TryGetComponent(out CarInBiome biome)) biome = root.AddComponent<CarInBiome>();
                UIKit.Set(biome, "headlights", lights);
                PrefabUtility.SaveAsPrefabAsset(root, CarPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // shortcut: the beams are a glow drawn on the road, real lights are switched off on the weakest phones.
        private static Mesh BeamMesh()
        {
            const int steps = 8;
            var vertices = new Vector3[2 * (steps + 1) * 3];
            var colors = new Color[vertices.Length];
            var triangles = new int[2 * steps * 12];
            int v = 0;
            int t = 0;
            for (int lamp = -1; lamp <= 1; lamp += 2)
            {
                for (int i = 0; i <= steps; i++)
                {
                    float share = (float)i / steps;
                    float half = Mathf.Lerp(0.45f, 5.2f, share);
                    float x = lamp * Mathf.Lerp(0.95f, 2.6f, share);
                    float z = Mathf.Lerp(2.6f, 46f, share);
                    float light = 0.55f * (1f - share) * (1f - share) + 0.12f * (1f - share);
                    for (int side = -1; side <= 1; side++)
                    {
                        vertices[v] = new Vector3(x + side * half, 0.12f, z);
                        colors[v] = side == 0 ? new Color(light, light, light, 1f) : Color.black;
                        if (i < steps && side < 1)
                        {
                            triangles[t++] = v; triangles[t++] = v + 3; triangles[t++] = v + 1;
                            triangles[t++] = v + 1; triangles[t++] = v + 3; triangles[t++] = v + 4;
                        }

                        v++;
                    }
                }
            }

            string path = $"{ModelFolder}/HeadlightBeam.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Material Beam()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(BeamMaterial);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, BeamMaterial);
            }

            material.SetColor("_BaseColor", UIKit.Hex("FFE9A8"));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
