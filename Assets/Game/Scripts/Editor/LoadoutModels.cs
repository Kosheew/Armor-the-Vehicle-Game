using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// The meshes of the extra cars, the extra weapons and the parts a well upgraded car earns, in the space of
    /// Tools/make_models.py: x right, y up, z forward. The bodies keep the pickup's chassis, so its armor and loot
    /// parts fit all of them.
    /// </summary>
    internal static class LoadoutModels
    {
        private const string Folder = "Assets/Game/Art/Models/Loadout";

        /// <summary>Upgrade levels in total at which the car gets the next evolution part.</summary>
        public static readonly int[] StageLevels = { 5, 10, 15, 20 };

        // The order of COLORS in Tools/make_models.py.
        private static readonly string[] Palette =
        {
            "paint", "paint_dark", "rubber", "metal_dark", "metal", "metal_light", "glass", "lamp",
            "red", "orange", "gold", "wood", "wood_dark", "armor", "armor_dark", "white",
            "asphalt", "asphalt_dark", "line", "line_yellow", "sand", "sand_dark", "sand_light", "rock",
            "rock_dark", "cactus", "dead_wood", "concrete", "rust", "blue", "blood", "black"
        };

        public static readonly string[] Bodies = { "Jeep", "Truck" };
        public static readonly string[] Shotgun = { "Shotgun1", "Shotgun2", "Shotgun3" };
        public static readonly string[] Rocket = { "Rocket1", "Rocket2", "Rocket3" };
        public static readonly string[] Stages = { "Stage1", "Stage2", "Stage3", "Stage4" };

        private static readonly Dictionary<string, Action<KitMesh>> Draw = new Dictionary<string, Action<KitMesh>>
        {
            { "Jeep", Jeep }, { "Truck", Truck },
            { "Shotgun1", ShotgunBase }, { "Shotgun2", ShotgunWide }, { "Shotgun3", ShotgunDrum },
            { "Rocket1", RocketPair }, { "Rocket2", RocketTop }, { "Rocket3", RocketPods },
            { "Stage1", SidePipes }, { "Stage2", Wing }, { "Stage3", Stacks }, { "Stage4", Banners },
            { "RocketShell", RocketShell }, { "Wheel", TurningWheel }
        };

        public static Mesh Build(string name)
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Game/Art/Models", "Loadout");
            var mesh = new KitMesh(Uv);
            Draw[name](mesh);
            return mesh.Save($"{Folder}/{name}.asset");
        }

        // The car wears the palette of Tools/make_models.py, so the paints change the colour of these parts too.
        private static Vector2 Uv(string color)
        {
            int index = Array.IndexOf(Palette, color);
            if (index < 0) throw new ArgumentException($"No colour {color} in the palette of the car");
            return new Vector2((index % 8 + 0.5f) / 8f, 1f - (index / 8 + 0.5f) / 4f);
        }

        // One wheel for every car, a metre in radius and in width; the bolts and lugs show that it turns.
        private static void TurningWheel(KitMesh m)
        {
            var along = new Vector3(0f, 0f, 90f);
            m.Tube(Vector3.zero, 0.96f, 0.98f, "rubber", 14, -1f, along);
            m.Tube(Vector3.zero, 0.58f, 1.04f, "metal_dark", 10, -1f, along);
            m.Tube(Vector3.zero, 0.2f, 1.14f, "gold", 6, -1f, along);
            for (int i = 0; i < 10; i++)
            {
                m.At(Vector3.zero, new Vector3(i * 36f, 0f, 0f),
                    lug => lug.Box(new Vector3(0f, 0.94f, 0f), new Vector3(1f, 0.12f, 0.26f), "metal_dark"));
            }

            for (int i = 0; i < 5; i++)
            {
                m.At(Vector3.zero, new Vector3(i * 72f, 0f, 0f),
                    spoke => spoke.Box(new Vector3(0f, 0.34f, 0f), new Vector3(1.1f, 0.44f, 0.16f), "metal_light"));
            }
        }

        private static void Wheel(KitMesh m, float side, float z, float radius, float width)
        {
            var along = new Vector3(0f, 0f, 90f);
            var hub = new Vector3(side * 1.14f, radius, z);
            m.Tube(hub, radius, width, "rubber", 12, -1f, along);
            m.Tube(hub, radius * 0.55f, width + 0.06f, "metal_light", 8, -1f, along);
            m.Tube(hub, radius * 0.2f, width + 0.14f, "gold", 6, -1f, along);
        }

        private static void Jeep(KitMesh m)
        {
            m.Box(new Vector3(0f, 0.72f, 0f), new Vector3(1.8f, 0.36f, 5.2f), "metal_dark");
            m.Box(new Vector3(0f, 0.94f, -0.8f), new Vector3(2.02f, 0.1f, 3.9f), "rubber");
            m.Box(new Vector3(0f, 1.24f, 1.95f), new Vector3(1.72f, 0.62f, 1.7f), "paint", default, 0.94f);
            m.Box(new Vector3(0f, 1.57f, 1.95f), new Vector3(0.5f, 0.06f, 1.4f), "white");
            // The flat grille with its slots and two round lamps.
            m.Box(new Vector3(0f, 1.2f, 2.82f), new Vector3(1.8f, 0.66f, 0.1f), "paint");
            for (int i = -3; i <= 3; i++)
                m.Box(new Vector3(i * 0.14f, 1.2f, 2.88f), new Vector3(0.07f, 0.46f, 0.04f), "metal_dark");
            m.Box(new Vector3(0f, 0.74f, 2.98f), new Vector3(2.1f, 0.26f, 0.26f), "metal");
            m.Box(new Vector3(0f, 0.95f, -2.74f), new Vector3(2.02f, 0.75f, 0.12f), "paint");
            m.Tube(new Vector3(0f, 1.3f, -2.98f), 0.52f, 0.3f, "rubber", 12, -1f, new Vector3(90f, 0f, 0f));
            m.Tube(new Vector3(0f, 1.3f, -2.98f), 0.26f, 0.36f, "metal_light", 8, -1f, new Vector3(90f, 0f, 0f));

            // The tilted windscreen and the open cage over the seats.
            m.Box(new Vector3(0f, 1.82f, 1.06f), new Vector3(1.8f, 0.62f, 0.07f), "metal_dark", new Vector3(-18f, 0f, 0f));
            m.Box(new Vector3(0f, 1.83f, 1.08f), new Vector3(1.62f, 0.46f, 0.09f), "glass", new Vector3(-18f, 0f, 0f));
            m.Box(new Vector3(0f, 2.18f, 0.9f), new Vector3(2f, 0.1f, 0.1f), "metal_dark");
            m.Box(new Vector3(0f, 2.18f, -0.4f), new Vector3(2f, 0.1f, 0.1f), "metal_dark");

            foreach (float side in new[] { -1f, 1f })
            {
                m.Box(new Vector3(side * 0.98f, 1.2f, -1.75f), new Vector3(0.12f, 0.56f, 2f), "paint");
                m.Box(new Vector3(side * 0.98f, 1.08f, 0.15f), new Vector3(0.12f, 0.32f, 1.8f), "paint_dark");
                m.Box(new Vector3(side * 0.98f, 1.52f, -1.75f), new Vector3(0.18f, 0.08f, 2f), "metal");
                m.Box(new Vector3(side * 0.96f, 1.6f, -0.4f), new Vector3(0.1f, 1.2f, 0.1f), "metal_dark");
                m.Box(new Vector3(side * 0.96f, 2.18f, 0.25f), new Vector3(0.1f, 0.1f, 1.4f), "metal_dark");
                m.Box(new Vector3(side * 0.45f, 1.15f, 0.2f), new Vector3(0.56f, 0.3f, 0.56f), "orange");
                m.Box(new Vector3(side * 0.45f, 1.5f, -0.1f), new Vector3(0.56f, 0.6f, 0.14f), "orange");
                m.Box(new Vector3(side * 1.12f, 1.36f, 1.9f), new Vector3(0.56f, 0.1f, 1.5f), "rubber");
                m.Box(new Vector3(side * 1.12f, 1.4f, -1.85f), new Vector3(0.5f, 0.1f, 1.5f), "rubber");
                m.Tube(new Vector3(side * 0.66f, 1.26f, 2.9f), 0.17f, 0.1f, "lamp", 10, -1f, new Vector3(90f, 0f, 0f));
                m.Tube(new Vector3(side * 0.6f, 2.3f, 0.92f), 0.15f, 0.12f, "lamp", 8, -1f, new Vector3(90f, 0f, 0f));
                m.Tube(new Vector3(side * 0.2f, 2.3f, 0.92f), 0.15f, 0.12f, "lamp", 8, -1f, new Vector3(90f, 0f, 0f));
                m.Box(new Vector3(side * 0.8f, 1.02f, -2.82f), new Vector3(0.24f, 0.16f, 0.06f), "red");
                Wheel(m, side, 1.85f, 0.68f, 0.46f);
                Wheel(m, side, -1.9f, 0.68f, 0.46f);
            }
        }

        private static void Truck(KitMesh m)
        {
            m.Box(new Vector3(0f, 0.72f, -0.05f), new Vector3(1.8f, 0.42f, 5.8f), "metal_dark");
            m.Box(new Vector3(0f, 0.98f, -0.9f), new Vector3(2.1f, 0.12f, 4.1f), "wood_dark");
            // The cab stands over the front wheels and has no hood.
            m.Box(new Vector3(0f, 1.24f, 2.02f), new Vector3(2.2f, 0.72f, 1.66f), "paint");
            m.Box(new Vector3(0f, 1.94f, 1.95f), new Vector3(2.14f, 0.7f, 1.5f), "paint", default, 0.9f);
            m.Box(new Vector3(0f, 1.92f, 2.66f), new Vector3(1.76f, 0.5f, 0.12f), "glass", new Vector3(-6f, 0f, 0f));
            m.Box(new Vector3(0f, 1.6f, 2.03f), new Vector3(2.24f, 0.1f, 1.7f), "white");
            m.Box(new Vector3(0f, 1.2f, 2.88f), new Vector3(1.1f, 0.5f, 0.08f), "metal_dark");
            for (int i = 0; i < 3; i++)
                m.Box(new Vector3(0f, 1.05f + i * 0.15f, 2.94f), new Vector3(1f, 0.05f, 0.05f), "metal_light");
            m.Box(new Vector3(0f, 0.72f, 3.02f), new Vector3(2.4f, 0.36f, 0.32f), "metal");
            m.Box(new Vector3(0f, 0.72f, 3.2f), new Vector3(0.7f, 0.22f, 0.08f), "line_yellow");
            m.Box(new Vector3(0f, 2.34f, 1.8f), new Vector3(1.7f, 0.12f, 0.3f), "metal_dark");
            m.Box(new Vector3(0f, 1.35f, -3f), new Vector3(2.2f, 0.75f, 0.14f), "paint_dark");
            m.Box(new Vector3(0f, 0.72f, -3.05f), new Vector3(2.1f, 0.2f, 0.16f), "metal");

            foreach (float side in new[] { -1f, 1f })
            {
                m.Box(new Vector3(side * 1.06f, 1.38f, -0.95f), new Vector3(0.14f, 0.78f, 4.1f), "paint");
                m.Box(new Vector3(side * 1.06f, 1.8f, -0.95f), new Vector3(0.22f, 0.1f, 4.1f), "metal_light");
                for (int i = 0; i < 5; i++)
                    m.Box(new Vector3(side * 1.12f, 1.38f, 0.85f - i * 0.9f), new Vector3(0.12f, 0.78f, 0.12f), "paint_dark");
                m.Box(new Vector3(side * 1.05f, 1.92f, 1.95f), new Vector3(0.08f, 0.42f, 0.8f), "glass");
                m.Box(new Vector3(side * 1.24f, 1.9f, 2.6f), new Vector3(0.12f, 0.4f, 0.2f), "metal_dark");
                m.Box(new Vector3(side * 0.82f, 1.16f, 2.9f), new Vector3(0.32f, 0.26f, 0.08f), "lamp");
                m.Box(new Vector3(side * 0.6f, 2.38f, 1.96f), new Vector3(0.28f, 0.16f, 0.08f), "lamp");
                m.Box(new Vector3(side * 0.85f, 1f, -3.1f), new Vector3(0.26f, 0.16f, 0.06f), "red");
                m.Tube(new Vector3(side * 1.12f, 0.72f, 0.45f), 0.3f, 1.1f, "metal_light", 10, -1f, new Vector3(90f, 0f, 0f));
                m.Tube(new Vector3(side * 0.98f, 1.9f, 1.06f), 0.1f, 1.5f, "metal_light", 8);
                m.Tube(new Vector3(side * 0.98f, 2.68f, 1.06f), 0.13f, 0.12f, "metal_dark", 8);
                Wheel(m, side, 1.95f, 0.62f, 0.44f);
                Wheel(m, side, -1.02f, 0.62f, 0.44f);
                Wheel(m, side, -2.32f, 0.62f, 0.44f);
            }
        }

        private static readonly Vector3 Forward = new Vector3(90f, 0f, 0f);

        private static void ShotgunBase(KitMesh m)
        {
            m.Box(new Vector3(0f, 1.25f, 0.55f), new Vector3(0.66f, 0.46f, 0.8f), "metal_dark");
            m.Box(new Vector3(0f, 1.08f, 1.15f), new Vector3(0.62f, 0.2f, 0.7f), "wood");
            foreach (float side in new[] { -1f, 1f }) Bell(m, side * 0.2f, 1.3f, 0.17f, "metal");
        }

        // A short wide barrel that opens at the end.
        private static void Bell(KitMesh m, float x, float y, float radius, string color)
        {
            m.Tube(new Vector3(x, y, 1.2f), radius, 1.1f, color, 10, -1f, Forward);
            m.Tube(new Vector3(x, y, 1.84f), radius, 0.24f, "metal_light", 10, radius * 1.5f, Forward);
            m.Tube(new Vector3(x, y, 1.965f), radius * 1.15f, 0.02f, "black", 10, -1f, Forward);
        }

        private static void ShotgunWide(KitMesh m)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Bell(m, side * 0.6f, 1.22f, 0.17f, "orange");
                m.Box(new Vector3(side * 0.45f, 1.22f, 0.6f), new Vector3(0.4f, 0.36f, 0.5f), "metal");
            }
        }

        private static void ShotgunDrum(KitMesh m)
        {
            m.Tube(new Vector3(0f, 1.68f, 0.5f), 0.4f, 0.5f, "red", 12, -1f, Forward);
            m.Tube(new Vector3(0f, 1.68f, 0.5f), 0.16f, 0.58f, "gold", 8, -1f, Forward);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                m.Tube(new Vector3(Mathf.Cos(a) * 0.27f, 1.68f + Mathf.Sin(a) * 0.27f, 0.5f), 0.08f, 0.6f, "gold", 6, -1f, Forward);
            }

            Bell(m, 0f, 1.62f, 0.2f, "gold");
        }

        // A launch tube with the red nose of its rocket looking out.
        private static void Launcher(KitMesh m, float x, float y, float radius, string color)
        {
            m.Tube(new Vector3(x, y, 0.95f), radius, 1.7f, color, 10, -1f, Forward);
            m.Tube(new Vector3(x, y, 1.72f), radius * 1.12f, 0.16f, "line_yellow", 10, -1f, Forward);
            m.Tube(new Vector3(x, y, 0.16f), radius * 1.12f, 0.16f, "metal_dark", 10, -1f, Forward);
            m.Tube(new Vector3(x, y, 1.98f), radius * 0.8f, 0.4f, "red", 10, 0f, Forward);
        }

        private static void RocketPair(KitMesh m)
        {
            m.Box(new Vector3(0f, 0.98f, 0.7f), new Vector3(1.05f, 0.14f, 1f), "metal_dark");
            foreach (float side in new[] { -1f, 1f }) Launcher(m, side * 0.28f, 1.28f, 0.24f, "armor");
        }

        private static void RocketTop(KitMesh m)
        {
            foreach (float side in new[] { -1f, 1f }) Launcher(m, side * 0.28f, 1.8f, 0.24f, "armor_dark");
        }

        private static void RocketPods(KitMesh m)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Launcher(m, side * 0.82f, 1.5f, 0.27f, "gold");
                m.Box(new Vector3(side * 0.82f, 1.86f, 0.35f), new Vector3(0.06f, 0.36f, 0.5f), "red");
                m.Box(new Vector3(side * 0.56f, 1.5f, 0.7f), new Vector3(0.3f, 0.14f, 0.5f), "metal_dark");
            }
        }

        private static void RocketShell(KitMesh m)
        {
            // Bigger than life: it flies at 70 units a second and is seen from high above.
            m.Tube(Vector3.zero, 0.3f, 1.5f, "white", 8, -1f, Forward);
            m.Tube(new Vector3(0f, 0f, 1.1f), 0.3f, 0.7f, "red", 8, 0f, Forward);
            m.Box(new Vector3(0f, 0f, -0.6f), new Vector3(1.2f, 0.1f, 0.5f), "red");
            m.Box(new Vector3(0f, 0f, -0.6f), new Vector3(0.1f, 1.2f, 0.5f), "red");
        }

        private static void SidePipes(KitMesh m)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                m.Tube(new Vector3(side * 1.3f, 0.52f, 0f), 0.13f, 2.3f, "metal_light", 8, -1f, Forward);
                m.Tube(new Vector3(side * 1.3f, 0.52f, -1.28f), 0.18f, 0.3f, "orange", 8, -1f, Forward);
                m.Box(new Vector3(side * 1.26f, 0.72f, 0.05f), new Vector3(0.34f, 0.08f, 2.1f), "metal");
            }
        }

        private static void Wing(KitMesh m)
        {
            m.Box(new Vector3(0f, 2.12f, -3.1f), new Vector3(2.7f, 0.1f, 0.62f), "paint", new Vector3(12f, 0f, 0f));
            m.Box(new Vector3(0f, 2.2f, -3.38f), new Vector3(2.7f, 0.1f, 0.12f), "white", new Vector3(12f, 0f, 0f));
            foreach (float side in new[] { -1f, 1f })
            {
                m.Box(new Vector3(side * 0.75f, 1.66f, -3f), new Vector3(0.1f, 0.9f, 0.24f), "metal_dark");
                m.Box(new Vector3(side * 1.36f, 2.14f, -3.1f), new Vector3(0.08f, 0.44f, 0.74f), "paint_dark");
            }
        }

        private static void Stacks(KitMesh m)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                m.Tube(new Vector3(side * 1.3f, 1.6f, -0.55f), 0.13f, 1.7f, "metal_light", 8);
                m.Tube(new Vector3(side * 1.3f, 2.52f, -0.62f), 0.17f, 0.36f, "gold", 8, 0.2f, new Vector3(-22f, 0f, 0f));
                m.Tube(new Vector3(side * 1.3f, 1.35f, -0.55f), 0.19f, 0.5f, "metal_dark", 8);
            }
        }

        private static void Banners(KitMesh m)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                m.Tube(new Vector3(side * 1.28f, 2.3f, -2.5f), 0.05f, 2.6f, "gold", 6);
                m.Ball(new Vector3(side * 1.28f, 3.66f, -2.5f), Vector3.one * 0.24f, "gold", 6);
                m.Box(new Vector3(side * 1.28f, 3.1f, -2.95f), new Vector3(0.05f, 0.75f, 0.85f), "paint");
                m.Box(new Vector3(side * 1.28f, 3.1f, -2.95f), new Vector3(0.07f, 0.2f, 0.87f), "gold");
                // Gold blades along the sides.
                for (int i = 0; i < 3; i++)
                    m.Box(new Vector3(side * 1.36f, 1.3f, 0.95f - i * 0.62f), new Vector3(0.1f, 0.6f, 0.3f), "gold",
                        new Vector3(-35f, 0f, side * -14f), 0.3f);
            }
        }
    }
}
