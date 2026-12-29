using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArmorRush.Gameplay;
using ArmorRush.Meta;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// Mounts the generated models (Tools/make_models.py) on the car and ground prefabs. Colliders, animation
    /// paths and gameplay components stay as they are, only what is drawn changes. Safe to run again.
    /// </summary>
    public static class ModelBuilder
    {
        private const string CarPath = "Assets/Game/Prefabs/Car.prefab";
        private const string GroundPath = "Assets/Game/Prefabs/Ground.prefab";
        private const string CarKitPath = "Assets/Game/Art/Models/Kit/car_kit.fbx";
        private const string RoadKitPath = "Assets/Game/Art/Models/Kit/road_kit.fbx";
        private const string PalettePath = "Assets/Game/Art/Textures/palette.png";
        private const string MaterialPath = "Assets/Game/Art/Materials/Kit.mat";
        private const float TileLength = 52.5f;
        // Tiles from behind the camera to the horizon; the pattern repeats every two.
        private const int FirstTile = -1;
        private const int LastTile = 7;
        private const float FirstTileZ = -52.5f;

        private static readonly string[] HullParts = { "Body", "Armor1", "Armor2", "Armor3", "Loot1", "Loot2", "Loot3" };
        private static readonly string[] TurretParts =
            { "TurretBase", "Ammo1", "Ammo2", "Ammo3" };
        private static readonly string[] Barrels = { "Barrel1", "Barrel2", "Barrel3" };

        public static void Build()
        {
            var material = KitMaterial();
            ImportModel(CarKitPath);
            ImportModel(RoadKitPath);
            BuildCar(material);
            BuildGround(material);
            AssetDatabase.SaveAssets();
        }

        public static Material LitMaterial(string path, Texture2D texture)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.18f);
            material.SetFloat("_Metallic", 0f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        // A palette must not be filtered or compressed, or neighbouring swatches bleed into each other.
        public static Texture2D ImportPalette(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material KitMaterial() => LitMaterial(MaterialPath, ImportPalette(PalettePath));

        private static void ImportModel(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();
        }

        private static void BuildCar(Material material)
        {
            var root = PrefabUtility.LoadPrefabContents(CarPath);
            try
            {
                var meshCar = root.transform.Find("Mesh Car");
                var turret = root.GetComponentInChildren<Turret>(true).transform;
                var turretModel = turret.Find("Turret Model");

                // The old looks go away; the objects stay for the animation and the muzzle.
                meshCar.GetComponent<MeshFilter>().sharedMesh = null;
                turretModel.GetComponent<MeshRenderer>().enabled = false;
                meshCar.GetComponent<MeshRenderer>().sharedMaterials = new[] { material };

                var hull = Mount("Kit", meshCar, root.transform.position, root.transform.rotation);
                // The turret rests at a yaw of 180 degrees, where its parts must face the same way as the car.
                var gun = Mount("TurretKit", turret, turret.position, root.transform.rotation);

                var parts = new Dictionary<string, GameObject>();
                AddParts(parts, CarKitPath, HullParts, hull, material);
                AddParts(parts, CarKitPath, TurretParts, gun, material);
                AddBuilt(parts, LoadoutModels.Bodies, hull, material);
                AddBuilt(parts, LoadoutModels.Stages, hull, material);

                var machineGun = Mount("MachineGun", gun, gun.position, gun.rotation);
                AddParts(parts, CarKitPath, Barrels, machineGun, material);
                var shotgun = Mount("Shotgun", gun, gun.position, gun.rotation);
                AddBuilt(parts, LoadoutModels.Shotgun, shotgun, material);
                var rocket = Mount("Rocket", gun, gun.position, gun.rotation);
                AddBuilt(parts, LoadoutModels.Rocket, rocket, material);

                var kit = meshCar.TryGetComponent(out CarKit existing) ? existing : meshCar.gameObject.AddComponent<CarKit>();
                SetModules(kit, parts);
                SetItems(kit, "weapons", (LoadoutBuilder.MachineGun, machineGun.gameObject),
                    (LoadoutBuilder.Shotgun, shotgun.gameObject), (LoadoutBuilder.Rocket, rocket.gameObject));
                SetItems(kit, "cars", (LoadoutBuilder.Pickup, parts["Body"]), (LoadoutBuilder.Jeep, parts["Jeep"]),
                    (LoadoutBuilder.Truck, parts["Truck"]));
                SetStages(kit, parts);
                SetPaints(kit, material, parts.Values.Select(p => p.GetComponent<Renderer>())
                    .Append(meshCar.GetComponent<Renderer>()).ToArray());

                var wheels = new List<Object>();
                AddWheels(wheels, parts["Body"], material, 1.2f, new Vector2(0.68f, 0.6f), 1.85f, -1.9f);
                AddWheels(wheels, parts["Jeep"], material, 1.14f, new Vector2(0.71f, 0.5f), 1.85f, -1.9f);
                AddWheels(wheels, parts["Truck"], material, 1.14f, new Vector2(0.65f, 0.48f), 1.95f, -1.02f, -2.32f);
                if (!root.TryGetComponent(out CarWheels turning)) turning = root.AddComponent<CarWheels>();
                UIKit.Set(turning, "wheels", wheels.ToArray());

                var flash = meshCar.TryGetComponent(out PaintFlash old) ? old : meshCar.gameObject.AddComponent<PaintFlash>();
                UIKit.Set(flash, "parts", parts.Values.Where(p => !p.transform.IsChildOf(gun))
                    .Select(p => (Object)p.GetComponent<Renderer>()).ToArray());

                kit.Wear(LoadoutBuilder.MachineGun, LoadoutBuilder.Pickup, null);
                kit.Apply(_ => 0);
                PrefabUtility.SaveAsPrefabAsset(root, CarPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The wheels of the bodies are one mesh with them: a slightly larger turning wheel stands over each one.
        private static void AddWheels(List<Object> wheels, GameObject body, Material material, float side, Vector2 size,
            params float[] axles)
        {
            foreach (float z in axles)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    var wheel = Part("Wheel", LoadoutModels.Build("Wheel"), body.transform, material).transform;
                    wheel.localPosition = new Vector3(i * side, 0.65f, z);
                    wheel.localScale = new Vector3(size.y, size.x, size.x);
                    wheels.Add(wheel);
                }
            }
        }

        private static Transform Mount(string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var mount = new GameObject(name).transform;
            mount.gameObject.layer = parent.gameObject.layer;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(mount.gameObject, parent.gameObject.scene);
            mount.SetPositionAndRotation(position, rotation);
            mount.SetParent(parent, true);
            return mount;
        }

        private static void AddParts(Dictionary<string, GameObject> parts, string modelPath, string[] names, Transform mount,
            Material material)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            foreach (var name in names)
            {
                var source = model.transform.Find(name);
                var part = Part(name, source.GetComponent<MeshFilter>().sharedMesh, mount, material);
                part.transform.localPosition = source.localPosition;
                part.transform.localRotation = source.localRotation;
                part.transform.localScale = source.localScale;
                parts.Add(name, part);
            }
        }

        private static void AddBuilt(Dictionary<string, GameObject> parts, string[] names, Transform mount, Material material)
        {
            foreach (var name in names) parts.Add(name, Part(name, LoadoutModels.Build(name), mount, material));
        }

        private static GameObject Part(string name, Mesh mesh, Transform mount, Material material)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(part, mount.gameObject.scene);
            part.layer = mount.gameObject.layer;
            part.transform.SetParent(mount, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            return part;
        }

        private static void SetItems(CarKit kit, string field, params (string id, GameObject root)[] items)
        {
            var serialized = new SerializedObject(kit);
            var list = serialized.FindProperty(field);
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("id").stringValue = items[i].id;
                item.FindPropertyRelative("root").objectReferenceValue = items[i].root;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetStages(CarKit kit, Dictionary<string, GameObject> parts)
        {
            var serialized = new SerializedObject(kit);
            var list = serialized.FindProperty("stages");
            list.arraySize = LoadoutModels.Stages.Length;
            for (int i = 0; i < list.arraySize; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("fromTotalLevel").intValue = LoadoutModels.StageLevels[i];
                item.FindPropertyRelative("part").objectReferenceValue = parts[LoadoutModels.Stages[i]];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetModules(CarKit kit, Dictionary<string, GameObject> parts)
        {
            // The first three purchases of every upgrade each change the car, then once more at level 4.
            var list = new (string part, UpgradeType upgrade, int from, int to)[]
            {
                ("Armor1", UpgradeType.Armor, 1, int.MaxValue),
                ("Armor2", UpgradeType.Armor, 2, int.MaxValue),
                ("Armor3", UpgradeType.Armor, 4, int.MaxValue),
                ("Barrel1", UpgradeType.Damage, 0, 0),
                ("Barrel2", UpgradeType.Damage, 1, 3),
                ("Barrel3", UpgradeType.Damage, 4, int.MaxValue),
                ("Shotgun2", UpgradeType.Damage, 1, int.MaxValue),
                ("Shotgun3", UpgradeType.Damage, 4, int.MaxValue),
                ("Rocket2", UpgradeType.Damage, 1, int.MaxValue),
                ("Rocket3", UpgradeType.Damage, 4, int.MaxValue),
                ("Ammo1", UpgradeType.FireRate, 1, int.MaxValue),
                ("Ammo2", UpgradeType.FireRate, 2, int.MaxValue),
                ("Ammo3", UpgradeType.FireRate, 4, int.MaxValue),
                ("Loot1", UpgradeType.CoinBonus, 1, int.MaxValue),
                ("Loot2", UpgradeType.CoinBonus, 2, int.MaxValue),
                ("Loot3", UpgradeType.CoinBonus, 4, int.MaxValue)
            };

            var serialized = new SerializedObject(kit);
            var modules = serialized.FindProperty("modules");
            modules.arraySize = list.Length;
            for (int i = 0; i < list.Length; i++)
            {
                var item = modules.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("part").objectReferenceValue = parts[list[i].part];
                item.FindPropertyRelative("upgrade").enumValueIndex = (int)list[i].upgrade;
                item.FindPropertyRelative("fromLevel").intValue = list[i].from;
                item.FindPropertyRelative("toLevel").intValue = list[i].to;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // A paint job is the same palette with the two body colours swapped.
        private static void SetPaints(CarKit kit, Material standard, Renderer[] renderers)
        {
            var jobs = new (int total, string name, string body, string trim)[]
            {
                (0, null, null, null),
                (5, "Orange", "FF8A1A", "2B2F45"),
                (10, "Teal", "17C3A8", "F2F2EA"),
                (16, "Gold", "FFC21F", "6A1FD0")
            };

            var serialized = new SerializedObject(kit);
            var paints = serialized.FindProperty("paints");
            paints.arraySize = jobs.Length;
            for (int i = 0; i < jobs.Length; i++)
            {
                var item = paints.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("fromTotalLevel").intValue = jobs[i].total;
                item.FindPropertyRelative("material").objectReferenceValue = jobs[i].name == null
                    ? standard
                    : PaintMaterial(jobs[i].name, jobs[i].body, jobs[i].trim);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            UIKit.Set(kit, "painted", renderers.Cast<Object>().ToArray());
        }

        internal static Material PaintMaterial(string name, string body, string trim)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.LoadImage(File.ReadAllBytes(PalettePath));
            var pixels = source.GetPixels32();
            Color32 oldBody = UIKit.Hex("E8352F"), oldTrim = UIKit.Hex("2275E8");
            Color32 newBody = UIKit.Hex(body), newTrim = UIKit.Hex(trim);
            for (int i = 0; i < pixels.Length; i++)
            {
                if (Same(pixels[i], oldBody)) pixels[i] = newBody;
                else if (Same(pixels[i], oldTrim)) pixels[i] = newTrim;
            }

            source.SetPixels32(pixels);
            string path = $"Assets/Game/Art/Textures/palette_{name.ToLowerInvariant()}.png";
            File.WriteAllBytes(path, source.EncodeToPNG());
            Object.DestroyImmediate(source);
            return LitMaterial($"Assets/Game/Art/Materials/Kit {name}.mat", ImportPalette(path));
        }

        private static bool Same(Color32 a, Color32 b) =>
            Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 6;

        private static void BuildGround(Material material)
        {
            var root = PrefabUtility.LoadPrefabContents(GroundPath);
            try
            {
                var tiles = root.GetComponentsInChildren<BoxCollider>(true).Select(c => c.transform)
                    .OrderBy(t => t.position.z).ToList();
                var template = tiles[0];
                var height = template.position;

                // one tile per slot, new ones are copies of an existing tile with its collider
                var bySlot = tiles.ToDictionary(t => Mathf.RoundToInt((t.position.z - FirstTileZ) / TileLength));
                for (int slot = FirstTile; slot <= LastTile; slot++)
                {
                    if (!bySlot.TryGetValue(slot, out var tile))
                    {
                        tile = Object.Instantiate(template.gameObject, template.parent).transform;
                        tile.name = $"ground slot {slot}";
                        bySlot[slot] = tile;
                    }

                    tile.position = new Vector3(height.x, height.y, FirstTileZ + slot * TileLength);
                    Skin(tile, (slot & 1) == 0 ? "RoadA" : "RoadB", material);
                }

                PrefabUtility.SaveAsPrefabAsset(root, GroundPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Skin(Transform tile, string road, Material material)
        {
            if (tile.TryGetComponent(out MeshRenderer flat)) flat.enabled = false;

            // The tile is rotated and scaled for the old mesh, the road is placed in plain world units.
            var mount = Mount("Visual", tile, tile.position, Quaternion.identity);
            var parts = new Dictionary<string, GameObject>();
            AddParts(parts, RoadKitPath, new[] { road }, mount, material);
        }
    }
}
