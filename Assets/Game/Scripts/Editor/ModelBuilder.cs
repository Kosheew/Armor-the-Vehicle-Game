using System.Collections.Generic;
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
            { "TurretBase", "Barrel1", "Barrel2", "Barrel3", "Ammo1", "Ammo2", "Ammo3" };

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

                var kit = meshCar.TryGetComponent(out CarKit existing) ? existing : meshCar.gameObject.AddComponent<CarKit>();
                SetModules(kit, parts);

                var flash = meshCar.TryGetComponent(out PaintFlash old) ? old : meshCar.gameObject.AddComponent<PaintFlash>();
                UIKit.Set(flash, "parts", parts.Values.Select(p => (Object)p.GetComponent<Renderer>()).ToArray());

                kit.Apply(_ => 0);
                PrefabUtility.SaveAsPrefabAsset(root, CarPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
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
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(part, mount.gameObject.scene);
                part.layer = mount.gameObject.layer;
                part.transform.SetParent(mount, false);
                part.transform.localPosition = source.localPosition;
                part.transform.localRotation = source.localRotation;
                part.transform.localScale = source.localScale;
                part.GetComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                parts.Add(name, part);
            }
        }

        private static void SetModules(CarKit kit, Dictionary<string, GameObject> parts)
        {
            var list = new (string part, UpgradeType upgrade, int from, int to)[]
            {
                ("Armor1", UpgradeType.Armor, 1, int.MaxValue),
                ("Armor2", UpgradeType.Armor, 3, int.MaxValue),
                ("Armor3", UpgradeType.Armor, 6, int.MaxValue),
                ("Barrel1", UpgradeType.Damage, 0, 2),
                ("Barrel2", UpgradeType.Damage, 3, 5),
                ("Barrel3", UpgradeType.Damage, 6, int.MaxValue),
                ("Ammo1", UpgradeType.FireRate, 1, int.MaxValue),
                ("Ammo2", UpgradeType.FireRate, 3, int.MaxValue),
                ("Ammo3", UpgradeType.FireRate, 6, int.MaxValue),
                ("Loot1", UpgradeType.CoinBonus, 1, int.MaxValue),
                ("Loot2", UpgradeType.CoinBonus, 3, int.MaxValue),
                ("Loot3", UpgradeType.CoinBonus, 6, int.MaxValue)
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
