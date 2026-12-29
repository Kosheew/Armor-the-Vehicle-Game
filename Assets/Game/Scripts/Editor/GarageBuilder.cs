using System;
using System.Linq;
using ArmorRush.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// The garage by the road, drawn around the middle of its lift with the open side to +z. It stands right of the
    /// yard gap that <see cref="RoadTiles"/> leaves in the first tiles.
    /// </summary>
    internal static class GarageBuilder
    {
        public const string StageName = "Garage Stage";

        private const string Folder = "Assets/Game/Art/Models/Garage";
        private const float StandX = 17f;
        private const float StandZ = -78.75f;
        private const int Slats = 5;
        private const float SlatHeight = 1.08f;
        private const float GateHeight = Slats * SlatHeight;
        private const float GateHalf = 4.2f;
        private const float Front = 4.5f;
        private const float Back = -5.5f;
        private const float Side = 6f;
        private const float WallHeight = 7.2f;
        private const float LiftRadius = 3.3f;

        private const string Wall = "3A4268";
        private const string WallDark = "2A3154";
        private const string Orange = "FF6A1F";
        private const string Yellow = "F2B01D";
        private const string Dark = "1C2036";
        private const string Steel = "8C96B4";
        private const string Light = "*FFE9B0";
        private const string Neon = "*25D6C8";

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static GarageStage Build(Transform ground)
        {
            var old = ground.Find(StageName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var root = new GameObject(StageName).transform;
            root.SetPositionAndRotation(new Vector3(StandX, 0f, StandZ), Quaternion.Euler(0f, -90f, 0f));
            var stage = root.gameObject.AddComponent<GarageStage>();

            // The shell lets the sun in: its shadow would leave the car in the dark.
            Part("Shell", root, V(0f, 0f, 0f), Shell, false);
            Part("Tools", root, V(0f, 0f, 0f), Tools, true);
            Part("Yard", root, V(0f, 0f, 0f), Yard, true);

            var stand = Empty("Stand", root, V(0f, 0f, 0f));
            var lift = Part("Lift", stand, V(0f, 0f, 0f), Lift, false);
            var gate = Empty("Gate", root, V(0f, 0f, Front - 0.42f));
            var slats = Enumerable.Range(0, Slats)
                .Select(i => (Object)Part(i == 0 ? "Edge" : "Slat", gate, V(0f, i * SlatHeight, 0f), i == 0 ? Edge : Slat, false))
                .ToArray();
            var fan = Part("Fan", root, V(3.6f, 5f, Back + 0.45f), Fan, false);
            var lamps = new[] { -2.7f, 2.7f }
                .Select(x => (Object)Part("Lamp", root, V(x, WallHeight, 0.6f), Lamp, false)).ToArray();

            UIKit.Set(stage, "slats", slats);
            UIKit.Set(stage, "slatHeight", SlatHeight);
            UIKit.Set(stage, "lift", lift);
            UIKit.Set(stage, "fan", fan);
            UIKit.Set(stage, "lamps", lamps);
            Sign(root);
            UIKit.Set(stage, "glow", Glow(root));

            root.SetParent(ground, true);
            return stage;
        }

        private static Transform Empty(string name, Transform parent, Vector3 position)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }

        private static Transform Part(string name, Transform parent, Vector3 position, Action<KitMesh> draw, bool shadow)
        {
            var part = Empty(name, parent, position);
            var kit = new KitMesh();
            draw(kit);
            System.IO.Directory.CreateDirectory(Folder);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = kit.Save($"{Folder}/{name}.asset");
            var renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = KitPalette.Save();
            renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return part;
        }

        // The lamps under the roof: the sun is behind the garage, so the car on the lift needs its own light.
        private static Light Glow(Transform root)
        {
            var light = Empty("Glow", root, V(0f, 4.4f, 4.6f)).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = UIKit.Hex("FFE3B8");
            light.range = 13f;
            light.shadows = LightShadows.None;
            return light;
        }

        private static void Sign(Transform root)
        {
            var node = Empty("Sign", root, V(0f, 6.4f, Front + 0.52f));
            node.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var text = node.gameObject.AddComponent<TextMeshPro>();
            text.font = UIKit.Font;
            text.fontSharedMaterial = UIKit.Outline("6E2600");
            text.text = "GARAGE";
            text.fontSize = 15f;
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(8f, 2f);
        }

        private static void Shell(KitMesh k)
        {
            // Floor and the way out to the road.
            k.Box(V(0f, -0.14f, (Back + 8f) / 2f), V(Side * 2f + 0.6f, 0.28f, 8f - Back), "6A7190");
            for (int i = 0; i < 3; i++) k.Flat(0f, 5.6f + i * 0.9f, GateHalf * 2f - 0.6f, 0.1f, "565C7C", 0f, 0.012f);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Flat(side * 2.1f, 5.6f, 0.2f, 4.6f, Yellow, 0f, 0.014f);
                k.Box(V(side * (Side + 0.15f), WallHeight / 2f, -0.5f), V(0.3f, WallHeight, Front - Back), Wall);
                k.Box(V(side * (Side - 0.03f), 0.7f, -0.5f), V(0.1f, 1.4f, Front - Back), WallDark);
                k.Box(V(side * (Side - 0.05f), 1.48f, -0.5f), V(0.12f, 0.16f, Front - Back), Orange);
                k.Box(V(side * (Side - 0.1f), 5.3f, -1f), V(0.14f, 0.2f, 5f), Light);
                // Front pillars with hazard stripes along the opening.
                k.Box(V(side * 5.25f, WallHeight / 2f, Front), V(2.1f, WallHeight, 0.5f), Wall);
                k.Box(V(side * 5.25f, 0.35f, Front), V(2.2f, 0.7f, 0.62f), WallDark);
                for (int i = 0; i < 9; i++)
                    k.Box(V(side * (GateHalf + 0.16f), 0.3f + i * 0.6f, Front + 0.04f), V(0.36f, 0.6f, 0.56f), i % 2 == 0 ? Yellow : Dark);
                k.Box(V(side * 5.5f, 4.3f, Front + 0.42f), V(0.5f, 0.34f, 0.42f), Dark);
                k.Box(V(side * 5.5f, 4.1f, Front + 0.42f), V(0.42f, 0.12f, 0.36f), Light);
            }

            k.Box(V(0f, WallHeight / 2f, Back - 0.15f), V(Side * 2f + 0.6f, WallHeight, 0.3f), Wall);
            k.Box(V(0f, 0.7f, Back + 0.03f), V(Side * 2f, 1.4f, 0.1f), WallDark);
            k.Box(V(0f, 1.48f, Back + 0.05f), V(Side * 2f, 0.16f, 0.12f), Orange);
            for (int i = -2; i <= 2; i++) k.Box(V(i * 2.6f, 3.6f, Back + 0.04f), V(0.18f, 4.2f, 0.1f), "465080");
            k.Box(V(-1.2f, 5.75f, Back + 0.12f), V(5.6f, 0.2f, 0.16f), Light);

            // The board over the gate hides the raised slats.
            float over = WallHeight - GateHeight;
            k.Box(V(0f, GateHeight + over / 2f, Front), V(Side * 2f + 0.6f, over, 0.5f), WallDark);
            k.Box(V(0f, 6.4f, Front + 0.33f), V(7.2f, 1.62f, 0.2f), Yellow);
            k.Box(V(0f, 6.4f, Front + 0.38f), V(6.9f, 1.34f, 0.2f), Orange);
            k.Box(V(0f, GateHeight + 0.06f, Front + 0.32f), V(8f, 0.1f, 0.14f), Neon);

            k.Box(V(0f, WallHeight + 0.18f, -0.4f), V(Side * 2f + 1.2f, 0.36f, Front - Back + 1f), "1F8F96");
            k.Box(V(0f, WallHeight + 0.2f, Front + 0.12f), V(Side * 2f + 1.3f, 0.5f, 0.16f), Neon);
            for (int i = 0; i < 3; i++) k.Box(V(0f, WallHeight - 0.18f, -3.6f + i * 3.2f), V(Side * 2f, 0.3f, 0.3f), "4B5688");
            k.At(V(-3.4f, WallHeight + 0.36f, -2f), 0f, m =>
            {
                m.Box(V(0f, 0.5f, 0f), V(2f, 1f, 1.6f), Steel);
                m.Tube(V(0f, 1.05f, 0f), 0.6f, 0.12f, Dark, 10);
            });
            k.Tube(V(3.6f, 5f, Back + 0.15f), 1f, 0.24f, Dark, 12, -1f, V(90f, 0f, 0f));
        }

        private static void Tools(KitMesh k)
        {
            // Tool board.
            k.At(V(-1.3f, 3.1f, Back + 0.14f), 0f, m =>
            {
                m.Box(V(0f, 0f, 0f), V(4f, 2f, 0.12f), "C58A4C");
                m.Box(V(0f, 1.05f, 0.03f), V(4.2f, 0.14f, 0.2f), "8A5A2E");
                m.Box(V(0f, -1.05f, 0.03f), V(4.2f, 0.14f, 0.2f), "8A5A2E");
                for (int i = 0; i < 4; i++)
                {
                    float size = 1.35f - i * 0.18f;
                    m.At(V(-1.65f + i * 0.42f, 0.1f, 0.1f), 0f, w =>
                    {
                        w.Box(V(0f, 0f, 0f), V(0.13f, size, 0.08f), "D5DBEA");
                        w.Tube(V(0f, size / 2f, 0f), 0.17f, 0.1f, "D5DBEA", 6, -1f, V(90f, 0f, 0f));
                        w.Tube(V(0f, -size / 2f, 0f), 0.14f, 0.1f, "D5DBEA", 6, -1f, V(90f, 0f, 0f));
                    });
                }

                m.Box(V(0.45f, 0f, 0.12f), V(0.14f, 1.3f, 0.1f), "E0A33A");
                m.Box(V(0.45f, 0.62f, 0.14f), V(0.62f, 0.3f, 0.2f), "4C536E");
                m.Box(V(1.2f, -0.2f, 0.12f), V(0.2f, 0.62f, 0.14f), "D8342C");
                m.Box(V(1.2f, 0.42f, 0.12f), V(0.09f, 0.7f, 0.08f), "D5DBEA");
                m.Box(V(1.7f, 0f, 0.12f), V(0.3f, 0.9f, 0.08f), "4C536E", V(0f, 0f, 12f));
            });

            // Workbench under it.
            k.At(V(-1.3f, 0f, Back + 0.8f), 0f, m =>
            {
                m.Box(V(0f, 1.18f, 0f), V(4.2f, 0.18f, 1.3f), "A56B35");
                m.Box(V(0f, 0.55f, -0.1f), V(3.9f, 1.1f, 1f), "39416A");
                for (int i = -1; i <= 1; i++) m.Box(V(i * 1.25f, 0.7f, 0.42f), V(1.1f, 0.5f, 0.06f), "4D5890");
                m.Box(V(-1.3f, 1.45f, 0f), V(0.5f, 0.4f, 0.5f), "D8342C");
                m.Tube(V(0.2f, 1.42f, 0.1f), 0.16f, 0.34f, "3FBF6B", 8);
                m.Tube(V(0.7f, 1.4f, -0.1f), 0.2f, 0.3f, Yellow, 8);
                m.Box(V(1.5f, 1.38f, 0f), V(0.7f, 0.24f, 0.4f), Steel);
            });

            // Red tool cabinet.
            k.At(V(3.6f, 0f, Back + 0.75f), 0f, m =>
            {
                m.Box(V(0f, 1.15f, 0f), V(2.1f, 2f, 1.1f), "D8342C");
                m.Box(V(0f, 2.2f, 0f), V(2.2f, 0.14f, 1.2f), "8E1F22");
                for (int i = 0; i < 4; i++)
                {
                    m.Box(V(0f, 0.5f + i * 0.46f, 0.57f), V(1.86f, 0.38f, 0.06f), "F0524A");
                    m.Box(V(0f, 0.56f + i * 0.46f, 0.63f), V(0.9f, 0.08f, 0.08f), "E8ECF5");
                }
                m.Box(V(-0.4f, 2.45f, 0f), V(0.8f, 0.36f, 0.5f), Yellow);
            });

            // Along the side walls: a tyre rack, barrels, a crate and gas bottles.
            for (int row = 0; row < 2; row++)
            {
                k.Box(V(-5.4f, 2f + row * 1.7f, -1.6f), V(1.1f, 0.12f, 4f), Steel);
                for (int i = 0; i < 4; i++)
                    Tyre(k, V(-5.35f, 2.66f + row * 1.7f, -3f + i * 0.95f), V(90f, 0f, 0f));
            }

            k.At(V(-5.2f, 0f, -2.4f), 0f, m => RoadProps.Barrel(m, "2F8FD8", "E8ECF5"));
            k.At(V(-5.2f, 0f, -1.2f), 0f, m => RoadProps.Barrel(m, "D8342C", "E8ECF5"));
            k.Box(V(-5.1f, 0.6f, 0.8f), V(1.3f, 1.2f, 1.5f), "A56B35");
            k.Box(V(-5.1f, 1.24f, 0.8f), V(1.4f, 0.12f, 1.6f), "8A5A2E");
            k.Box(V(-5.1f, 1.6f, 0.7f), V(0.8f, 0.6f, 0.9f), "4F9C5A");

            for (int i = 0; i < 3; i++) Tyre(k, V(5f, 0.24f + i * 0.48f, -2.6f), Vector3.zero);
            for (int i = 0; i < 2; i++)
            {
                k.Tube(V(5.4f, 1.1f, -0.6f + i * 0.8f), 0.32f, 2.1f, i == 0 ? "3FBF6B" : Orange, 8);
                k.Tube(V(5.4f, 2.3f, -0.6f + i * 0.8f), 0.14f, 0.36f, Steel, 6);
            }

            k.Box(V(5.72f, 3.6f, -1.2f), V(0.16f, 1.7f, 2.6f), "E8ECF5");
            k.Box(V(5.62f, 3.6f, -1.2f), V(0.1f, 1.4f, 2.3f), "2F8FD8");
            k.Box(V(5.55f, 3.4f, -1.2f), V(0.1f, 0.4f, 1.5f), Orange);
        }

        private static void Yard(KitMesh k)
        {
            for (int side = -1; side <= 1; side += 2) k.At(V(side * 5.2f, 0f, 7.4f), 0f, RoadProps.Cone);
            k.At(V(-7.4f, -0.1f, 4.4f), 0f, m => RoadProps.Barrel(m, Orange, "E8ECF5"));
            k.At(V(-7.6f, -0.1f, 3f), 0f, m => RoadProps.Barrel(m, "2F8FD8", "E8ECF5"));
            for (int i = 0; i < 3; i++) Tyre(k, V(7.5f, 0.14f + i * 0.48f, 4.6f), Vector3.zero);
            Tyre(k, V(8.6f, 0.62f, 4.6f), V(0f, 0f, 74f));
            k.At(V(-8.8f, -0.1f, 6.4f), 180f, m => RoadProps.Lamp(m, "4B5688", Light));
        }

        private static void Tyre(KitMesh k, Vector3 center, Vector3 angles)
        {
            k.At(center, angles, m =>
            {
                m.Tube(V(0f, 0f, 0f), 0.62f, 0.44f, "23263A", 12);
                m.Tube(V(0f, 0f, 0f), 0.36f, 0.48f, Steel, 8);
                m.Tube(V(0f, 0f, 0f), 0.14f, 0.52f, Yellow, 6);
            });
        }

        private static void Lift(KitMesh k)
        {
            k.Tube(V(0f, -0.4f, 0f), 1f, 0.8f, Steel, 12);
            k.Tube(V(0f, -0.06f, 0f), LiftRadius, 0.16f, "4A5278", 28);
            k.Tube(V(0f, -0.1f, 0f), LiftRadius + 0.05f, 0.08f, Neon, 28);
            k.Disc(0f, 0f, LiftRadius - 0.5f, "5C668F", 28, 0.03f);
            const int marks = 28;
            for (int i = 0; i < marks; i++)
            {
                float a = (i + 0.5f) * 2f * Mathf.PI / marks;
                const float radius = LiftRadius - 0.24f;
                k.Flat(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0.4f, 0.6f, i % 2 == 0 ? Yellow : Dark,
                    -a * Mathf.Rad2Deg, 0.034f);
            }

            for (int side = -1; side <= 1; side += 2) k.Flat(side * 1.2f, 0f, 0.8f, 4.8f, "3A4268", 0f, 0.036f);
        }

        private static void Slat(KitMesh k)
        {
            k.Box(V(0f, SlatHeight / 2f, 0f), V(GateHalf * 2f + 0.5f, SlatHeight - 0.06f, 0.14f), "7C88B4");
            k.Box(V(0f, SlatHeight * 0.72f, 0.06f), V(GateHalf * 2f + 0.5f, 0.12f, 0.1f), "A3AED4");
            k.Box(V(0f, 0.05f, 0.02f), V(GateHalf * 2f + 0.5f, 0.1f, 0.12f), "4B5688");
        }

        private static void Edge(KitMesh k)
        {
            const int stripes = 14;
            float width = (GateHalf * 2f + 0.5f) / stripes;
            for (int i = 0; i < stripes; i++)
                k.Box(V((i + 0.5f - stripes / 2f) * width, 0.3f, 0f), V(width, 0.6f, 0.18f), i % 2 == 0 ? Yellow : Dark);
            k.Box(V(0f, 0.83f, 0f), V(GateHalf * 2f + 0.5f, 0.44f, 0.14f), "7C88B4");
        }

        private static void Fan(KitMesh k)
        {
            for (int i = 0; i < 4; i++)
                k.At(V(0f, 0f, 0f), V(0f, 0f, i * 90f), m => m.Box(V(0f, 0.45f, 0f), V(0.34f, 0.8f, 0.06f), "A3AED4", V(0f, 24f, 0f)));
            k.Tube(V(0f, 0f, 0f), 0.16f, 0.2f, Orange, 8, -1f, V(90f, 0f, 0f));
        }

        private static void Lamp(KitMesh k)
        {
            k.Tube(V(0f, -0.6f, 0f), 0.03f, 1.2f, Dark, 5);
            k.Tube(V(0f, -1.3f, 0f), 0.62f, 0.4f, Orange, 10, 0.16f);
            k.Tube(V(0f, -1.52f, 0f), 0.5f, 0.06f, Light, 10);
        }
    }
}
