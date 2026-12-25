using ArmorRush.Gameplay;
using ArmorRush.Meta;
using ArmorRush.Services;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// Writes the weapons, cars, paints and trails of the garage and what the new weapons shoot. The values live here:
    /// every run writes them over the config.
    /// </summary>
    internal static class LoadoutBuilder
    {
        // Ids are kept in saves: never rename a shipped one.
        public const string MachineGun = "machine_gun";
        public const string Shotgun = "shotgun";
        public const string Rocket = "rocket";
        public const string Pickup = "pickup";
        public const string Jeep = "jeep";
        public const string Truck = "truck";

        private const string ConfigPath = "Assets/Game/Resources/Configs/LoadoutConfig.asset";
        private const string BulletPath = "Assets/Game/Prefabs/Bullet.prefab";
        private const string KitMaterial = "Assets/Game/Art/Materials/Kit.mat";

        /// <summary>The pictures of the cars and weapons must be rendered before.</summary>
        [MenuItem("Armor Rush/Rebuild Loadout Config")]
        public static void Build()
        {
            var config = AssetDatabase.LoadAssetAtPath<LoadoutConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<LoadoutConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            config.weapons = Weapons();
            config.cars = Cars();
            config.paints = Paints();
            config.trails = Trails();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        private static WeaponItem[] Weapons() => new[]
        {
            new WeaponItem
            {
                id = MachineGun, title = "MACHINE GUN", text = "Fast and exact. Good at any range",
                icon = UIKit.ArtSprite("weapon_" + MachineGun)
            },
            new WeaponItem
            {
                id = Shotgun, title = "SHOTGUN", text = "A wide wall of lead. Deadly up close", cost = 8000, unlockLevel = 5,
                icon = UIKit.ArtSprite("weapon_" + Shotgun), kind = WeaponKind.Shotgun, sound = SoundId.ShotgunShot, bullet = PoolKeys.Pellet,
                cooldown = 2.2f, damage = 0.36f, speed = 1.1f, pellets = 7, spread = 22f, range = 58f, kick = 1.6f
            },
            new WeaponItem
            {
                id = Rocket, title = "ROCKET LAUNCHER", text = "Slow, but one hit clears a crowd", cost = 8000, unlockLevel = 10,
                icon = UIKit.ArtSprite("weapon_" + Rocket), kind = WeaponKind.Rocket, sound = SoundId.RocketShot, bullet = PoolKeys.Rocket,
                cooldown = 3.5f, damage = 2.2f, speed = 0.6f, blastRadius = 6f, hits = 4, kick = 1.9f
            }
        };

        private static CarItem[] Cars() => new[]
        {
            new CarItem { id = Pickup, title = "PICKUP", text = "A car for every road", icon = UIKit.ArtSprite("car") },
            new CarItem
            {
                id = Jeep, title = "JEEP", text = "FIRE RATE +15%   ARMOR -15%", cost = 15000, unlockLevel = 8,
                icon = UIKit.ArtSprite("car_" + Jeep), armor = 0.85f, fireRate = 1.15f
            },
            new CarItem
            {
                id = Truck, title = "TRUCK", text = "ARMOR +40%   DAMAGE -10%   BOSS HITS -25%", cost = 15000, unlockLevel = 12,
                icon = UIKit.ArtSprite("car_" + Truck), armor = 1.4f, damage = 0.9f, bossDamage = 0.75f
            }
        };

        private static PaintItem[] Paints() => new[]
        {
            new PaintItem { id = "factory", title = "FACTORY", text = "Changes as you upgrade the car", color = UIKit.Hex("E8352F") },
            Colour("Blue", "2F7BEA", "F2F2EA", 300), Colour("Lime", "8FD41F", "2B2F45", 300),
            Colour("Pink", "FF5FA8", "F2F2EA", 400), Colour("Mint", "7FE8C4", "2B2F45", 400),
            Colour("Violet", "8A45E0", "FFC21F", 500), Colour("Sand", "D9B47A", "5A4632", 500),
            Colour("Olive", "6F7F3A", "2B2F1F", 600), Colour("Sky", "57C7F5", "F2F2EA", 600),
            Colour("Snow", "F2F2EA", "E8352F", 800), Colour("Black", "2A2D38", "FF8A1A", 1000),
            Colour("Hornet", "FFD21F", "22242E", 1200), Colour("Crimson", "A3122B", "FFC21F", 1500),
            Metallic("Steel", "B9C4D6", "2B2F45", 1200), Metallic("Copper", "D98046", "3A2218", 1300),
            Metallic("Emerald", "17A566", "F0C94A", 1400), Metallic("Cobalt", "2348D9", "C9D6F5", 1500),
            Rare("Royal Gold", "FFC933", "7A0F2E", 2500, 10), Rare("Neon Toxic", "B6FF1A", "7A1FE0", 3000, 20),
            Rare("Midnight Ruby", "D4145A", "14132B", 4000, 30)
        };

        private static TrailItem[] Trails() => new[]
        {
            // The same two colours as the trail of Bullet.prefab.
            Trail("tracer", "TRACER", "FFFFF0", "FF8A1F", 0),
            Trail("trail_blue", "BLUE", "E8FBFF", "1F9DFF", 600),
            Trail("trail_green", "GREEN", "F4FFD9", "35E02B", 900),
            Trail("trail_fire", "FIRE", "FFF07A", "FF2A0A", 1500)
        };

        private static PaintItem Colour(string name, string body, string trim, int cost) =>
            Paint(name, body, trim, cost, 1, "Paint", 0f, 0.18f);

        private static PaintItem Metallic(string name, string body, string trim, int cost) =>
            Paint(name, body, trim, cost, 1, "Metallic paint", 0.45f, 0.62f);

        private static PaintItem Rare(string name, string body, string trim, int cost, int unlockLevel) =>
            Paint(name, body, trim, cost, unlockLevel, "Rare paint", 0.55f, 0.75f);

        private static PaintItem Paint(string name, string body, string trim, int cost, int unlockLevel, string text,
            float metallic, float smoothness)
        {
            var material = ModelBuilder.PaintMaterial(name, body, trim);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            return new PaintItem
            {
                id = "paint_" + name.ToLowerInvariant().Replace(' ', '_'), title = name.ToUpperInvariant(), text = text,
                cost = cost, unlockLevel = unlockLevel, material = material, color = UIKit.Hex(body)
            };
        }

        private static TrailItem Trail(string id, string title, string head, string tail, int cost) => new TrailItem
        {
            id = id, title = title, text = "Bullet trail", cost = cost, head = UIKit.Hex(head), tail = UIKit.Hex(tail)
        };

        /// <summary>Pellets and rockets: the bullet with another body and trail.</summary>
        public static void AddShots()
        {
            RunContentBuilder.AddPool(PoolKeys.Pellet, 60, Shot("Pellet", null, 0.3f, 0.35f, 0.018f));
            RunContentBuilder.AddPool(PoolKeys.Rocket, 14, Shot("Rocket", LoadoutModels.Build("RocketShell"), 1f, 1.3f, 0.12f));
        }

        private static Bullet Shot(string name, Mesh body, float scale, float trailWidth, float trailTime)
        {
            var shot = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BulletPath));
            PrefabUtility.UnpackPrefabInstance(shot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            shot.name = name;
            shot.transform.localScale = Vector3.one * scale;
            if (body != null)
            {
                shot.GetComponent<MeshFilter>().sharedMesh = body;
                shot.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(KitMaterial);
            }

            var trail = shot.GetComponentInChildren<TrailRenderer>(true);
            trail.widthMultiplier *= trailWidth;
            trail.time = trailTime;
            var prefab = PrefabUtility.SaveAsPrefabAsset(shot, $"Assets/Game/Prefabs/{name}.prefab");
            Object.DestroyImmediate(shot);
            return prefab.GetComponent<Bullet>();
        }
    }
}
