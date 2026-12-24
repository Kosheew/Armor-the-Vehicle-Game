using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// Things that stand by the road, each drawn at its own zero point with its front to +z. All of them are plain
    /// pictures: nothing here has a collider.
    /// </summary>
    internal static class RoadProps
    {
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>A street lamp, its arm to the -x side.</summary>
        public static void Lamp(KitMesh k, string pole, string light)
        {
            k.Tube(V(0f, 0.25f, 0f), 0.35f, 0.5f, pole, 6);
            k.Tube(V(0f, 3.6f, 0f), 0.13f, 7f, pole, 6);
            k.Box(V(-1.1f, 7.1f, 0f), V(2.4f, 0.16f, 0.16f), pole);
            k.Box(V(-2.2f, 7.05f, 0f), V(0.95f, 0.2f, 0.42f), pole);
            k.Box(V(-2.2f, 6.92f, 0f), V(0.8f, 0.1f, 0.34f), light);
        }

        public static void Rail(KitMesh k, float length, string metal, string post)
        {
            k.Box(V(0f, 0.75f, 0f), V(0.12f, 0.38f, length), metal);
            k.Box(V(0f, 0.75f, 0f), V(0.2f, 0.1f, length), post);
            int posts = Mathf.RoundToInt(length / 3.5f);
            for (int i = 0; i <= posts; i++)
                k.Box(V(0.12f, 0.4f, -length * 0.5f + i * length / posts), V(0.14f, 0.8f, 0.2f), post);
        }

        public static void Cone(KitMesh k)
        {
            k.Box(V(0f, 0.05f, 0f), V(0.75f, 0.1f, 0.75f), "3A3A44");
            k.Tube(V(0f, 0.35f, 0f), 0.3f, 0.5f, "FF6A1F", 7, 0.2f);
            k.Tube(V(0f, 0.68f, 0f), 0.2f, 0.18f, "FFFFFF", 7, 0.15f);
            k.Tube(V(0f, 0.9f, 0f), 0.15f, 0.28f, "FF6A1F", 7, 0.05f);
        }

        /// <summary>A striped road block.</summary>
        public static void Barricade(KitMesh k, string stripe = "FF6A1F")
        {
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(V(side * 1.1f, 0.6f, 0f), V(0.14f, 1.2f, 0.14f), "6B6F7C");
                k.Box(V(side * 1.1f, 0.06f, 0f), V(0.2f, 0.12f, 1.1f), "6B6F7C");
                k.Ball(V(side * 1.1f, 1.38f, 0f), V(0.3f, 0.34f, 0.3f), "*FFB52E", 6);
            }

            for (int i = 0; i < 6; i++)
            {
                string color = i % 2 == 0 ? stripe : "FFFFFF";
                k.Box(V(-1.25f + i * 0.5f, 1.02f, 0.1f), V(0.5f, 0.32f, 0.1f), color);
                k.Box(V(-1.25f + i * 0.5f, 0.55f, 0.1f), V(0.5f, 0.24f, 0.1f), i % 2 == 0 ? "FFFFFF" : stripe);
            }
        }

        /// <summary>A car left behind; burnt ones have no glass.</summary>
        public static void Wreck(KitMesh k, string body, string dark, bool burnt = false)
        {
            string glass = burnt ? "2A2228" : "5B7C93";
            k.Box(V(0f, 0.72f, 0f), V(1.9f, 0.62f, 4.3f), body);
            k.Box(V(0f, 0.5f, 0f), V(2f, 0.22f, 4.4f), dark);
            k.Box(V(0f, 1.32f, -0.25f), V(1.7f, 0.65f, 2.3f), glass, default, 0.82f);
            k.Box(V(0f, 1.67f, -0.25f), V(1.42f, 0.1f, 1.9f), body);
            k.Box(V(0.1f, 1.08f, 1.5f), V(1.7f, 0.1f, 1.25f), body, V(-14f, 3f, 0f));
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(V(side * 0.68f, 0.78f, 2.18f), V(0.36f, 0.2f, 0.08f), burnt ? "2A2228" : "FFF3C4");
                k.Box(V(side * 0.68f, 0.78f, -2.18f), V(0.4f, 0.18f, 0.08f), burnt ? "2A2228" : "C6352E");
                for (int end = -1; end <= 1; end += 2)
                {
                    k.Tube(V(side * 0.92f, 0.4f, end * 1.35f), 0.42f, 0.3f, "26242C", 9, -1f, V(0f, 0f, 90f));
                    k.Tube(V(side * 1.02f, 0.4f, end * 1.35f), 0.2f, 0.16f, "8A8D98", 6, -1f, V(0f, 0f, 90f));
                }
            }

            if (burnt) k.At(V(0.2f, 0.9f, 1.4f), 0f, m => Flame(m, 1.1f));
        }

        /// <summary>A van or a bus: the long shape between the small cars.</summary>
        public static void Van(KitMesh k, string body, string trim, float length = 6.4f)
        {
            k.Box(V(0f, 1.55f, 0f), V(2.3f, 2.1f, length), body);
            k.Box(V(0f, 0.55f, 0f), V(2.36f, 0.3f, length + 0.1f), trim);
            k.Box(V(0f, 2.66f, 0f), V(2f, 0.14f, length - 0.6f), trim);
            k.Box(V(0f, 1.95f, length * 0.5f), V(1.95f, 0.8f, 0.1f), "4C6B80");
            int windows = Mathf.FloorToInt(length / 1.5f);
            for (int i = 0; i < windows; i++)
            {
                float z = -length * 0.5f + (i + 0.5f) * length / windows;
                k.Box(V(0f, 2f, z), V(2.36f, 0.65f, length / windows * 0.7f), "4C6B80");
            }

            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                    k.Tube(V(side * 1.05f, 0.5f, end * length * 0.32f), 0.5f, 0.35f, "26242C", 9, -1f, V(0f, 0f, 90f));
            }
        }

        public static void Sign(KitMesh k, string board, string mark, bool diamond)
        {
            k.Tube(V(0f, 1.3f, 0f), 0.08f, 2.6f, "8A8D98", 6);
            var tilt = diamond ? V(0f, 0f, 45f) : V(0f, 0f, 0f);
            k.Box(V(0f, 2.9f, 0f), diamond ? V(1.35f, 1.35f, 0.08f) : V(1.9f, 1.15f, 0.08f), "FFFFFF", tilt);
            k.Box(V(0f, 2.9f, -0.03f), diamond ? V(1.15f, 1.15f, 0.08f) : V(1.7f, 0.95f, 0.08f), board, tilt);
            k.Box(V(0f, 3f, -0.07f), V(0.2f, 0.52f, 0.06f), mark);
            k.Box(V(0f, 2.58f, -0.07f), V(0.2f, 0.17f, 0.06f), mark);
        }

        /// <summary>A big board seen by the driver: three painted bands and a zombie face.</summary>
        public static void Billboard(KitMesh k, string back, string band, string light)
        {
            for (int side = -1; side <= 1; side += 2) k.Box(V(side * 2.4f, 2f, 0.2f), V(0.3f, 4f, 0.3f), "5C5F6B");
            k.Box(V(0f, 5.6f, 0f), V(7.6f, 3.9f, 0.3f), "3F424D");
            k.Box(V(0f, 5.6f, -0.12f), V(7.2f, 3.5f, 0.2f), back);
            k.Box(V(0f, 4.4f, -0.2f), V(7.2f, 0.8f, 0.12f), band);
            k.Box(V(-2f, 6f, -0.2f), V(1.7f, 1.7f, 0.14f), "8FD14F");
            k.Box(V(-2.35f, 6.25f, -0.28f), V(0.42f, 0.42f, 0.1f), "FFFFFF");
            k.Box(V(-1.65f, 6.25f, -0.28f), V(0.42f, 0.42f, 0.1f), "FFFFFF");
            k.Box(V(-2f, 5.55f, -0.28f), V(0.95f, 0.22f, 0.1f), "3A2430");
            for (int i = 0; i < 3; i++) k.Box(V(1.4f, 6.65f - i * 0.6f, -0.2f), V(3.2f - i * 0.6f, 0.34f, 0.12f), "FFFFFF");
            for (int i = -1; i <= 1; i++) k.Box(V(i * 2.4f, 7.75f, -0.5f), V(0.7f, 0.16f, 0.4f), light);
        }

        public static void Tree(KitMesh k, string trunk, string leaf, string shade, float height = 5f)
        {
            k.Tube(V(0f, height * 0.25f, 0f), 0.3f, height * 0.5f, trunk, 6, 0.2f);
            k.Ball(V(0f, height * 0.62f, 0f), V(3f, 2.6f, 3f), shade, 7);
            k.Ball(V(0.35f, height * 0.8f, -0.25f), V(2.3f, 2.2f, 2.3f), leaf, 7);
            k.Ball(V(-0.8f, height * 0.7f, 0.5f), V(1.7f, 1.6f, 1.7f), leaf, 6);
        }

        public static void Bush(KitMesh k, string leaf, string shade)
        {
            k.Ball(V(0f, 0.4f, 0f), V(1.8f, 1.2f, 1.7f), shade, 7);
            k.Ball(V(0.55f, 0.5f, 0.3f), V(1.2f, 1.1f, 1.2f), leaf, 6);
            k.Ball(V(-0.5f, 0.35f, -0.4f), V(1.1f, 0.9f, 1.1f), leaf, 6);
        }

        public static void Rock(KitMesh k, string stone, string top, float size)
        {
            k.Ball(V(0f, size * 0.3f, 0f), V(size * 1.5f, size * 1.1f, size * 1.2f), stone, 6);
            k.Ball(V(size * 0.5f, size * 0.2f, size * 0.35f), V(size * 0.8f, size * 0.7f, size * 0.8f), stone, 5);
            k.Ball(V(0f, size * 0.62f, 0f), V(size * 1.05f, size * 0.52f, size * 0.85f), top, 6);
        }

        public static void Cactus(KitMesh k, float height)
        {
            const string skin = "4FA35B";
            k.Tube(V(0f, height * 0.5f, 0f), 0.42f, height, skin, 7, 0.36f);
            k.Ball(V(0f, height, 0f), V(0.76f, 0.6f, 0.76f), "6CC06F", 7);
            Arm(1f, 0.4f, 1.3f);
            Arm(-1f, 0.58f, 0.95f);

            void Arm(float side, float at, float up)
            {
                k.Tube(V(side * 0.65f, height * at, 0f), 0.24f, 0.9f, skin, 6, -1f, V(0f, 0f, 90f));
                k.Tube(V(side * 1.05f, height * at + up * 0.5f, 0f), 0.25f, up, skin, 6);
                k.Ball(V(side * 1.05f, height * at + up, 0f), V(0.48f, 0.42f, 0.48f), "FF6FA0", 6);
            }
        }

        /// <summary>The canopy, the pumps and the shop of a petrol station; the open side looks to -x.</summary>
        public static void GasStation(KitMesh k)
        {
            k.Box(V(0f, 0.08f, 0f), V(9f, 0.16f, 17f), "B9B2A6");
            for (int end = -1; end <= 1; end += 2)
            {
                k.Box(V(-1f, 2.6f, end * 5.4f), V(0.5f, 5f, 0.5f), "F2EDE2");
                k.Box(V(-1f, 0.35f, end * 3f), V(1.5f, 0.4f, 3f), "8D877C");
                k.Box(V(-1f, 1.35f, end * 3f), V(0.9f, 1.7f, 1.3f), "E23D35");
                k.Box(V(-1.42f, 1.75f, end * 3f), V(0.1f, 0.55f, 0.9f), "*BFF4FF");
                k.Box(V(-1f, 2.28f, end * 3f), V(1f, 0.2f, 1.4f), "FFFFFF");
            }

            k.Box(V(-1.2f, 5.3f, 0f), V(6.2f, 0.75f, 13.5f), "FFFFFF");
            k.Box(V(-1.2f, 5.3f, 0f), V(6.35f, 0.3f, 13.65f), "E23D35");
            k.Box(V(-1.2f, 4.9f, 0f), V(4.6f, 0.08f, 11f), "*FFF6D8");
            k.Box(V(4.2f, 1.8f, 0f), V(3.4f, 3.4f, 11f), "E9DCC0");
            k.Box(V(4.2f, 3.6f, 0f), V(3.8f, 0.3f, 11.4f), "B5452E");
            k.Box(V(2.46f, 1.7f, -2.6f), V(0.1f, 1.7f, 4f), "*FFD98A");
            k.Box(V(2.46f, 1.5f, 2.4f), V(0.1f, 2.6f, 1.5f), "5A3B32");
        }

        /// <summary>The tall price board of the station.</summary>
        public static void GasSign(KitMesh k)
        {
            k.Box(V(0f, 3f, 0f), V(0.5f, 6f, 0.5f), "F2EDE2");
            k.Box(V(0f, 7f, 0f), V(3.4f, 2.6f, 0.5f), "E23D35");
            k.Box(V(0f, 7.45f, -0.28f), V(2.8f, 0.9f, 0.1f), "*FFF1B8");
            k.Box(V(0f, 6.35f, -0.28f), V(2.8f, 0.6f, 0.1f), "2C2630");
            k.Box(V(-0.5f, 6.35f, -0.34f), V(1.1f, 0.24f, 0.06f), "*FFB52E");
        }

        public static void Barrel(KitMesh k, string color, string band)
        {
            k.Tube(V(0f, 0.65f, 0f), 0.46f, 1.3f, color, 10);
            k.Tube(V(0f, 0.65f, 0f), 0.49f, 0.24f, band, 10);
            k.Tube(V(0f, 0.12f, 0f), 0.5f, 0.1f, band, 10);
            k.Tube(V(0f, 1.24f, 0f), 0.5f, 0.1f, band, 10);
        }

        public static void Pine(KitMesh k, float height, string leaf, string snow)
        {
            k.Tube(V(0f, 0.6f, 0f), 0.28f, 1.2f, "6B4A3C", 6);
            for (int i = 0; i < 3; i++)
            {
                float radius = 1.75f - i * 0.45f, y = height * (0.3f + i * 0.24f), h = height * 0.36f;
                k.Tube(V(0f, y, 0f), radius, h, leaf, 7, 0f);
                k.Tube(V(0f, y + h * 0.17f, 0f), radius * 0.72f, h * 0.7f, snow, 7, 0f);
            }
        }

        public static void SnowBank(KitMesh k, float length)
        {
            int parts = Mathf.RoundToInt(length / 2.4f);
            for (int i = 0; i < parts; i++)
            {
                float z = -length * 0.5f + (i + 0.5f) * length / parts;
                float wide = 1.9f + i * 37 % 5 * 0.2f;
                k.Ball(V(i % 2 * 0.3f, 0.1f, z), V(wide, 1.25f + i * 53 % 4 * 0.2f, 3.1f), i % 3 == 0 ? "DCEBFA" : "F6FBFF", 6);
            }
        }

        /// <summary>A small mountain house with a warm window, the door side to -x.</summary>
        public static void Cabin(KitMesh k)
        {
            k.Box(V(0f, 1.6f, 0f), V(5f, 3.2f, 6f), "8A5A3F");
            for (int i = 0; i < 4; i++) k.Box(V(0f, 0.5f + i * 0.8f, 0f), V(5.12f, 0.12f, 6.12f), "6B4331");
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(V(side * 1.55f, 4.1f, 0f), V(4.2f, 0.35f, 7f), "F6FBFF", V(0f, 0f, side * -36f));
                k.Box(V(side * 1.5f, 3.86f, 0f), V(4f, 0.2f, 6.8f), "5A3B32", V(0f, 0f, side * -36f));
                k.Box(V(-2.55f, 1.8f, side * 1.7f), V(0.1f, 1.1f, 1.2f), "*FFC659");
            }

            k.Box(V(0f, 3.7f, 0f), V(2.6f, 1.4f, 5.8f), "8A5A3F");
            k.Box(V(-2.55f, 1.2f, 0f), V(0.1f, 2.1f, 1.1f), "4A2F28");
            k.Box(V(1f, 5f, 1.8f), V(0.8f, 2f, 0.8f), "7D7F8A");
        }

        /// <summary>One wall section of the tunnel, 5.2 long, its light side to -x.</summary>
        public static void TunnelWall(KitMesh k, string wall, string rib, string lamp)
        {
            k.Box(V(0.7f, 2.4f, 0f), V(1.4f, 4.8f, 5.25f), wall);
            k.Box(V(-0.15f, 0.45f, 0f), V(0.5f, 0.9f, 5.25f), rib);
            k.Box(V(-0.12f, 5.2f, -2.3f), V(1.7f, 0.5f, 0.5f), rib, V(0f, 0f, -18f));
            k.Box(V(0f, 2.6f, -2.3f), V(0.4f, 5.2f, 0.6f), rib);
            k.Box(V(-0.06f, 3.6f, 0.4f), V(0.14f, 0.24f, 2.6f), lamp);
        }

        /// <summary>A house with its top broken off and fires inside.</summary>
        public static void Ruin(KitMesh k, float width, float height, float depth, string wall, string dark, int seed)
        {
            var random = new System.Random(seed);
            k.Box(V(0f, height * 0.5f, 0f), V(width, height, depth), wall);
            for (int i = 0; i < 4; i++)
            {
                float z = -depth * 0.5f + (i + 0.5f) * depth / 4f, up = 0.6f + (float)random.NextDouble() * 2.4f;
                k.Box(V(0f, height + up * 0.5f, z), V(width * 0.96f, up, depth / 4f), i % 2 == 0 ? wall : dark);
            }

            int floors = Mathf.FloorToInt(height / 2.4f);
            for (int floor = 0; floor < floors; floor++)
            {
                for (int i = 0; i < 3; i++)
                {
                    string light = random.Next(5) < 2 ? "*FF7A1F" : dark;
                    float z = -depth * 0.5f + (i + 0.5f) * depth / 3f;
                    k.Box(V(-width * 0.5f, 1.5f + floor * 2.4f, z), V(0.12f, 1.3f, depth / 3f * 0.55f), light);
                    k.Box(V(-width * 0.5f + (i + 0.5f) * width / 3f, 1.5f + floor * 2.4f, -depth * 0.5f),
                        V(width / 3f * 0.55f, 1.3f, 0.12f), random.Next(5) < 2 ? "*FFB52E" : dark);
                }
            }
        }

        public static void Rubble(KitMesh k, string stone, string dark, int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < 9; i++)
            {
                float size = 0.35f + (float)random.NextDouble() * 0.75f;
                k.Box(V((float)random.NextDouble() * 3f - 1.5f, size * 0.35f, (float)random.NextDouble() * 3f - 1.5f),
                    V(size, size * 0.8f, size * 1.2f), i % 3 == 0 ? dark : stone,
                    V(random.Next(40), random.Next(180), random.Next(40)));
            }
        }

        /// <summary>Three glowing tongues of fire.</summary>
        public static void Flame(KitMesh k, float size)
        {
            k.Tube(V(0f, size * 0.6f, 0f), size * 0.42f, size * 1.2f, "*FF6A1F", 6, 0f);
            k.Tube(V(size * 0.35f, size * 0.36f, size * 0.12f), size * 0.28f, size * 0.72f, "*FF8A1F", 5, 0f);
            k.Tube(V(-size * 0.32f, size * 0.42f, -size * 0.1f), size * 0.28f, size * 0.84f, "*FF4A1F", 5, 0f);
            k.Tube(V(0f, size * 0.42f, -size * 0.2f), size * 0.24f, size * 0.7f, "*FFE07A", 5, 0f);
        }

        /// <summary>A thin frame across the whole road with a board on it.</summary>
        public static void Gantry(KitMesh k, float halfWidth, string metal, string board, string mark)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(V(side * halfWidth, 4f, 0f), V(0.4f, 8f, 0.4f), metal);
                k.Box(V(side * halfWidth, 0.3f, 0f), V(1f, 0.6f, 1f), metal);
            }

            k.Box(V(0f, 8f, 0f), V(halfWidth * 2f, 0.3f, 0.3f), metal);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(V(side * 4.6f, 8f, -0.2f), V(5.4f, 1.9f, 0.16f), "FFFFFF");
                k.Box(V(side * 4.6f, 8f, -0.28f), V(5.1f, 1.6f, 0.12f), board);
                k.Box(V(side * 4.6f, 8.3f, -0.36f), V(3.4f, 0.3f, 0.08f), mark);
                k.Box(V(side * 4.6f, 7.7f, -0.36f), V(2.2f, 0.3f, 0.08f), mark);
            }
        }
    }
}
