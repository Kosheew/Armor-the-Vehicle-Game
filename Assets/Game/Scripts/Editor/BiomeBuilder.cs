using System.IO;
using ArmorRush.Gameplay;
using ArmorRush.Services;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArmorRush.EditorTools
{
    /// <summary>The five places of the game: their road pieces, light, configs, and the road that shows them.</summary>
    internal static class BiomeBuilder
    {
        private const string ModelFolder = "Assets/Game/Art/Models/Biomes";
        private const string MaterialFolder = "Assets/Game/Art/Materials/Biomes";
        private const string ConfigFolder = "Assets/Game/Resources/Configs";
        private const string BiomeFolder = "Assets/Game/Configs/Biomes";
        private const string GroundPath = "Assets/Game/Prefabs/Ground.prefab";
        private const string DriveRoot = "Drive Fx";

        public static void Build(UnityEngine.SceneManagement.Scene scene)
        {
            Directory.CreateDirectory(ModelFolder);
            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory(BiomeFolder);
            AssetDatabase.Refresh();

            var asphalt = NoiseTexture.Build("road_noise", 11, 0.16f, 0.2f, 0.3f);
            var earth = NoiseTexture.Build("ground_noise", 23, 0.22f, 0.16f, 0f);
            var catalog = LoadOrCreate<BiomeCatalog>($"{ConfigFolder}/BiomeCatalog.asset");
            catalog.biomes = new[]
            {
                Biome(0, "Zombie Highway", BiomeRule.None, "7C86A6", "A9CF62", b =>
                {
                    Air(b, "BDE3F5", 80f, 215f);
                    Ambient(b, "B9CDEB", "9AA6BE", "8C8A72");
                    Sun(b, "FFF1D6", 2.1f, 48f, -38f);
                    b.dust = UIKit.Hex("C9D0DA");
                }),
                Biome(1, "Desert Gas Station", BiomeRule.Barrels, "B39C8A", "F0AF68", b =>
                {
                    Air(b, "FFD9A0", 70f, 200f);
                    Ambient(b, "FFE3BC", "D9A882", "B57C50");
                    Sun(b, "FFE2B0", 2.3f, 40f, 42f);
                    b.dust = UIKit.Hex("EFC07F");
                    b.music = SoundId.DesertMusic;
                }),
                Biome(2, "Frozen Pass", BiomeRule.Ice, "93AACB", "EAF4FF", b =>
                {
                    Air(b, "D5EAFA", 60f, 180f);
                    Ambient(b, "BCD6F5", "A5BCDC", "93A8CC");
                    Sun(b, "FFF6EC", 1.8f, 38f, -50f);
                    b.dust = UIKit.Hex("FFFFFF");
                    b.music = SoundId.SnowMusic;
                }),
                Biome(3, "Night Tunnel", BiomeRule.Night, "565C86", "3A3E62", b =>
                {
                    Air(b, "1B1D3A", 34f, 120f);
                    Ambient(b, "4A5090", "3B3F70", "2C2E52");
                    Sun(b, "8FA0FF", 0.55f, 62f, 20f);
                    b.dust = UIKit.Hex("7A80B0");
                    b.music = SoundId.NightMusic;
                }),
                Biome(4, "Burning City", BiomeRule.Fire, "6E5260", "5E4048", b =>
                {
                    Air(b, "8A3A34", 55f, 185f);
                    Ambient(b, "A8606A", "8C4A4A", "5A2F36");
                    Sun(b, "FFB27A", 1.7f, 32f, -30f);
                    b.dust = UIKit.Hex("8C6A6A");
                    b.music = SoundId.FireMusic;
                })
            };
            EditorUtility.SetDirty(catalog);

            DressGround(catalog.biomes[0]);
            BuildDriveFx(scene);

            BiomeConfig Biome(int index, string title, BiomeRule rule, string road, string side, System.Action<BiomeConfig> light)
            {
                string key = title.Replace(" ", "");
                var biome = LoadOrCreate<BiomeConfig>($"{BiomeFolder}/{key}.asset");
                biome.title = title;
                biome.rule = rule;
                biome.tiles = new Mesh[RoadTiles.Looks];
                for (int look = 0; look < RoadTiles.Looks; look++)
                    biome.tiles[look] = RoadTiles.Draw(index, look).Save($"{ModelFolder}/{key}{look}.asset");
                biome.materials = new[]
                {
                    KitPalette.Save(), Surface($"{key}Road", asphalt, road, rule == BiomeRule.Ice ? 0.55f : 0.12f),
                    Surface($"{key}Side", earth, side, 0.05f)
                };
                light(biome);
                EditorUtility.SetDirty(biome);
                return biome;
            }
        }

        internal static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material Surface(string name, Texture2D texture, string color, float smoothness)
        {
            var material = ModelBuilder.LitMaterial($"{MaterialFolder}/{name}.mat", texture);
            material.SetColor("_BaseColor", UIKit.Hex(color));
            material.SetFloat("_Smoothness", smoothness);
            return material;
        }

        private static void Air(BiomeConfig biome, string haze, float start, float end)
        {
            biome.haze = UIKit.Hex(haze);
            biome.hazeStart = start;
            biome.hazeEnd = end;
        }

        private static void Ambient(BiomeConfig biome, string sky, string side, string ground)
        {
            biome.ambientSky = UIKit.Hex(sky);
            biome.ambientSide = UIKit.Hex(side);
            biome.ambientGround = UIKit.Hex(ground);
        }

        private static void Sun(BiomeConfig biome, string color, float power, float height, float yaw)
        {
            biome.sun = UIKit.Hex(color);
            biome.sunPower = power;
            biome.sunAngles = new Vector3(height, yaw, 0f);
        }

        // Every road slot keeps one renderer: the biome gives it the mesh and the materials when the level starts.
        private static void DressGround(BiomeConfig first)
        {
            var root = PrefabUtility.LoadPrefabContents(GroundPath);
            try
            {
                var slots = new System.Collections.Generic.List<Transform>();
                foreach (var box in root.GetComponentsInChildren<BoxCollider>(true)) slots.Add(box.transform);
                slots.Sort((a, b) => a.position.z.CompareTo(b.position.z));

                var filters = new MeshFilter[slots.Count];
                var renderers = new MeshRenderer[slots.Count];
                for (int i = 0; i < slots.Count; i++)
                {
                    var mount = slots[i].Find("Visual");
                    while (mount.childCount > 0) Object.DestroyImmediate(mount.GetChild(0).gameObject);
                    var road = new GameObject("Road", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                    road.SetParent(mount, false);
                    filters[i] = road.GetComponent<MeshFilter>();
                    filters[i].sharedMesh = first.tiles[0];
                    renderers[i] = road.GetComponent<MeshRenderer>();
                    renderers[i].sharedMaterials = first.materials;
                }

                var view = root.TryGetComponent(out BiomeView old) ? old : root.AddComponent<BiomeView>();
                UIKit.Set(view, "tiles", filters);
                UIKit.Set(view, "renderers", renderers);
                PrefabUtility.SaveAsPrefabAsset(root, GroundPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The car stays where it is and the road moves, so everything here flies towards the camera.
        private static void BuildDriveFx(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects())
            {
                if (old.name == DriveRoot) Object.DestroyImmediate(old);
            }

            var car = Object.FindFirstObjectByType<Car>(FindObjectsInactive.Include).transform.position;
            var root = new GameObject(DriveRoot);
            root.transform.position = new Vector3(car.x, 0f, car.z);
            var chunk = FxBuilder.Material("FxChunk", Color.white);
            var wind = Stream(root, "Wind", new Vector3(0f, 3.5f, 46f), new Vector3(21f, 5f, 4f), 26f, 0.9f,
                new Vector2(75f, 95f), new Vector2(0.05f, 0.1f), new Color(1f, 1f, 1f, 1f), chunk);
            var shape = wind.GetComponent<ParticleSystemRenderer>();
            shape.renderMode = ParticleSystemRenderMode.Stretch;
            shape.velocityScale = 0.045f;
            shape.lengthScale = 1f;

            var dust = new ParticleSystem[2];
            for (int i = 0; i < 2; i++)
            {
                dust[i] = Stream(root, i == 0 ? "Dust L" : "Dust R", new Vector3(i == 0 ? -1.25f : 1.25f, 0.35f, -2.3f),
                    new Vector3(0.4f, 0.1f, 0.3f), 16f, 0.5f, new Vector2(12f, 20f), new Vector2(0.35f, 0.8f), Color.white, chunk);
                var renderer = dust[i].GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                var main = dust[i].main;
                // The dust stays where the wheels threw it up while the car drives to the garage.
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                var lift = dust[i].velocityOverLifetime;
                lift.enabled = true;
                lift.space = ParticleSystemSimulationSpace.World;
                lift.x = new ParticleSystem.MinMaxCurve(-2f, 2f);
                lift.y = new ParticleSystem.MinMaxCurve(1f, 4f);
                lift.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            }

            var fx = root.AddComponent<DriveFx>();
            UIKit.Set(fx, "systems", new[] { wind });
            UIKit.Set(fx, "dust", dust);
        }

        private static ParticleSystem Stream(GameObject root, string name, Vector3 position, Vector3 box, float rate,
            float life, Vector2 speed, Vector2 size, Color color, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = color;
            main.maxParticles = 40;

            var emission = system.emission;
            emission.rateOverTime = rate;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            var shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }
    }
}
