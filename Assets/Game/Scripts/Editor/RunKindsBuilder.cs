using System.IO;
using ArmorRush.Gameplay;
using ArmorRush.Services;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// The zombies of the later biomes and the three bosses: their kinds, looks and abilities, the weak spot, the
    /// shield and the thrown barrel. Safe to run again.
    /// </summary>
    internal static class RunKindsBuilder
    {
        private const string EnemyPath = "Assets/Game/Prefabs/Enemy.prefab";
        private const string BarrelPath = "Assets/Game/Prefabs/ThrownBarrel.prefab";
        private const string EnemySettingsPath = "Assets/Game/Configs/Gameplay/Enemy Settings.asset";
        private const string ModelFolder = "Assets/Game/Art/Models/Props";

        public static void Build()
        {
            Directory.CreateDirectory(ModelFolder);
            AddKinds();
            ZombieBuilder.Build();
            var shield = ShieldMesh().Save($"{ModelFolder}/Shield.asset");
            var barrel = BarrelMesh().Save($"{ModelFolder}/ThrownBarrel.asset");
            var target = TargetMesh().Save($"{ModelFolder}/WeakSpot.asset");
            var props = KitPalette.Save();
            BuildParts(shield, target, props);
            RunContentBuilder.AddPool(PoolKeys.ThrownBarrel, 2, BuildBarrel(barrel, props));
            RunContentBuilder.AddPool(PoolKeys.ShieldFx, 3, BuildShieldFx());
        }

        // The order is the order of the looks; waves and tests know the kinds by these positions. Weight 0: only waves call them.
        private static void AddKinds()
        {
            var settings = AssetDatabase.LoadAssetAtPath<EnemySettings>(EnemySettingsPath);
            var serialized = new SerializedObject(settings);
            var kinds = serialized.FindProperty("kinds");
            Kind(kinds, "Runner", 0.5f, 1.6f, 0.7f, EnemyBehavior.None, 0, 0.9f);
            Kind(kinds, "Armored", 1.3f, 0.8f, 1.6f, EnemyBehavior.Armored, 4, 1.1f);
            Kind(kinds, "Screamer", 0.6f, 0.9f, 0.6f, EnemyBehavior.Screamer, 2, 1f);
            Kind(kinds, "SwarmMother", 3f, 0.65f, 1.8f, EnemyBehavior.SwarmMother, 2, 1.45f);
            Kind(kinds, "Swarmling", 0.35f, 1.5f, 0.4f, EnemyBehavior.None, 0, 0.62f);
            Kind(kinds, "Boss Plague", 36f, 0.27f, 0f, EnemyBehavior.Boss, 0, 2.2f);
            Kind(kinds, "Boss Iron", 44f, 0.27f, 0f, EnemyBehavior.Boss, 0, 2.4f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        private static void Kind(SerializedProperty kinds, string name, float health, float speed, float damage,
            EnemyBehavior behavior, int maxAlive, float size) =>
            ExplosiveKindsBuilder.Kind(kinds, name, health, speed, damage, 999, 0f, behavior, maxAlive, 0, size);

        private static void BuildParts(Mesh shieldMesh, Mesh targetMesh, Material props)
        {
            var root = PrefabUtility.LoadPrefabContents(EnemyPath);
            try
            {
                var enemy = root.GetComponent<Enemy>();
                var model = (Transform)new SerializedObject(enemy).FindProperty("model").objectReferenceValue;
                Remove(root.transform, "WeakSpot");
                Remove(model, "Shield");

                var spot = new GameObject("WeakSpot", typeof(CapsuleCollider), typeof(WeakSpot)) { layer = root.layer };
                spot.transform.SetParent(root.transform, false);
                var column = spot.GetComponent<CapsuleCollider>();
                column.isTrigger = true;
                column.radius = 1.3f;
                column.height = 14f;
                // Unlit and in the colours of the kit, so it reads the same in the dark tunnel.
                var paint = FxBuilder.Material("FxWeakSpot", Color.white * 1.25f);
                paint.SetTexture("_BaseMap", props.GetTexture("_BaseMap"));
                var target = new GameObject("Target", typeof(MeshFilter), typeof(MeshRenderer));
                target.GetComponent<MeshFilter>().sharedMesh = targetMesh;
                target.transform.SetParent(spot.transform, false);
                Dress(target.GetComponent<MeshRenderer>(), paint);
                var weak = spot.GetComponent<WeakSpot>();
                UIKit.Set(weak, "owner", enemy);
                UIKit.Set(weak, "model", model);
                UIKit.Set(weak, "target", target.transform);
                UIKit.Set(enemy, "weakSpot", weak);
                UIKit.Set(enemy, "shape", root.GetComponent<CapsuleCollider>());

                // Hung on the model, so it turns and grows with the body; the mesh is in world units.
                var shield = new GameObject("Shield", typeof(MeshFilter), typeof(MeshRenderer));
                shield.GetComponent<MeshFilter>().sharedMesh = shieldMesh;
                Dress(shield.GetComponent<MeshRenderer>(), props);
                shield.transform.SetPositionAndRotation(root.transform.position + model.forward * 1.25f, model.rotation);
                shield.transform.SetParent(model, true);

                if (!root.TryGetComponent(out ArmoredBehaviour armored)) armored = root.AddComponent<ArmoredBehaviour>();
                UIKit.Set(armored, "shield", shield.transform);
                if (!root.TryGetComponent(out ScreamerBehaviour _)) root.AddComponent<ScreamerBehaviour>();
                if (!root.TryGetComponent(out SwarmMotherBehaviour _)) root.AddComponent<SwarmMotherBehaviour>();
                PrefabUtility.SaveAsPrefabAsset(root, EnemyPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Remove(Transform parent, string child)
        {
            var old = parent.Find(child);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        private static void Dress(MeshRenderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // A riot shield cut from a car door, standing on the ground.
        private static KitMesh ShieldMesh() => new KitMesh()
            .Box(new Vector3(0f, 1.75f, 0f), new Vector3(2.1f, 2.7f, 0.18f), "3E5C86")
            .Box(new Vector3(0f, 2.55f, 0.1f), new Vector3(1.4f, 0.42f, 0.08f), "A9D4F0")
            .Box(new Vector3(0f, 1.35f, 0.1f), new Vector3(1.9f, 0.3f, 0.08f), "FFC22E")
            .Box(new Vector3(-0.98f, 1.75f, 0.03f), new Vector3(0.16f, 2.8f, 0.24f), "B9C2CF")
            .Box(new Vector3(0.98f, 1.75f, 0.03f), new Vector3(0.16f, 2.8f, 0.24f), "B9C2CF")
            .Box(new Vector3(0f, 0.42f, 0.03f), new Vector3(2.1f, 0.16f, 0.24f), "B9C2CF");

        // A shooting target one unit wide with four sight marks. It lies face up and is stood up to look back along z.
        private static KitMesh TargetMesh() => new KitMesh().At(Vector3.zero, new Vector3(-90f, 0f, 0f), k =>
        {
            k.Disc(0f, 0f, 0.5f, "1A1D2E", 20, 0f).Disc(0f, 0f, 0.46f, "E8202A", 20, 0.01f)
                .Disc(0f, 0f, 0.33f, "FFFFFF", 20, 0.02f).Disc(0f, 0f, 0.2f, "E8202A", 20, 0.03f)
                .Disc(0f, 0f, 0.08f, "FFFFFF", 12, 0.04f);
            for (int i = 0; i < 4; i++)
            {
                var side = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 0.55f;
                k.Flat(side.x, side.z, 0.1f, 0.3f, "1A1D2E", i * 90f, 0.05f).Flat(side.x, side.z, 0.05f, 0.24f, "FFFFFF", i * 90f, 0.06f);
            }
        });

        private static KitMesh BarrelMesh() => new KitMesh()
            .At(new Vector3(0f, -1.3f, 0f), 0f, k => RoadProps.Barrel(k, "D9382E", "*FFB52E"), 2f);

        private static ThrownBarrel BuildBarrel(Mesh mesh, Material material)
        {
            var root = new GameObject("ThrownBarrel", typeof(Rigidbody), typeof(CapsuleCollider), typeof(ThrownBarrel));
            var body = root.GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            // Tall: bullets fly flat along the road and the barrel flies high above it.
            var column = root.GetComponent<CapsuleCollider>();
            column.isTrigger = true;
            column.radius = 1.7f;
            column.height = 26f;

            var model = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(root.transform, false);
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            model.GetComponent<MeshRenderer>().sharedMaterial = material;
            UIKit.Set(root.GetComponent<ThrownBarrel>(), "model", model.transform);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, BarrelPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ThrownBarrel>();
        }

        private static PooledFx BuildShieldFx() => FxBuilder.Effect("ShieldFx", 1f, root =>
            FxBuilder.Burst(root, "Shards", FxBuilder.Glow(), Resources.GetBuiltinResource<Mesh>("Cube.fbx"), 14, 0.7f,
                new Vector2(6f, 13f), new Vector2(0.2f, 0.5f), 2.2f, UIKit.Hex("8FC7F0"), UIKit.Hex("3E5C86")), SoundId.ShieldBreak);
    }
}
