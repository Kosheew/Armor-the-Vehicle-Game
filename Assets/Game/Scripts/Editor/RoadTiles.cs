using System;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// The road pieces of every biome: 52.5 long, centred on zero, the surface at y = 0. The first look of a biome is
    /// calm and has nothing tall: the car, the garage and the menu cameras stand on it.
    /// </summary>
    internal static class RoadTiles
    {
        public const int Looks = 4;
        private const float Half = 26.25f;
        private const float Road = 9f;
        private const float Side = 48f;
        // The garage stands over the seam of two calm pieces, right of the road: only the middle keeps its roadside.
        private const float YardFrom = -8f;
        private const float YardTo = 9f;

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static KitMesh Draw(int biome, int look)
        {
            var k = new KitMesh();
            // The roadside a little lower than the road, so the edge catches the light.
            k.Plane(1, -Road, Road, -Half, Half, 0f, 10.5f);
            k.Plane(2, -Side, -Road, -Half, Half, -0.12f, 13.125f);
            k.Plane(2, Road, Side, -Half, Half, -0.12f, 13.125f);

            var random = new System.Random(biome * 31 + look * 7 + 1);
            switch (biome)
            {
                case 0: Highway(k, look, random); break;
                case 1: Desert(k, look, random); break;
                case 2: Frozen(k, look, random); break;
                case 3: Tunnel(k, look, random); break;
                default: City(k, look, random); break;
            }

            return k;
        }

        // ---- what lies on the road: close to the car, so it is what shows the speed

        private static void Lanes(KitMesh k, int look, string line, string edge, bool worn = false)
        {
            const int dashes = 7;
            for (int i = 0; i < dashes; i++)
            {
                float z = -Half + (i + 0.5f) * Half * 2f / dashes;
                for (int side = -1; side <= 1; side += 2)
                {
                    if (worn && (i * 5 + side) % 4 == 0) continue;
                    k.Flat(side * 3f, z, 0.28f, 3.6f, line);
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                k.Flat(side * 8.35f, 0f, 0.24f, Half * 2f, edge);
            }

            Edges(k, look, Road + 0.12f, (m, length) => m.Box(Vector3.zero, V(0.3f, 0.22f, length), "C9CBD3"));
        }

        /// <summary>The same long thing along both sides of the road; the yard of the garage stays open.</summary>
        private static void Edges(KitMesh k, int look, float x, Action<KitMesh, float> draw)
        {
            k.At(V(-x, 0f, 0f), 180f, m => draw(m, Half * 2f));
            if (look != 0) k.At(V(x, 0f, 0f), 0f, m => draw(m, Half * 2f));
            else k.At(V(x, 0f, (YardFrom + YardTo) * 0.5f), 0f, m => draw(m, YardTo - YardFrom));
        }

        private static bool InYard(int look, float side, float z) => look == 0 && side > 0f && (z < YardFrom || z > YardTo);

        private static void Patches(KitMesh k, System.Random random, int count, params string[] colors)
        {
            for (int i = 0; i < count; i++)
            {
                float x = Range(random, -7.4f, 7.4f), z = Range(random, -Half + 2f, Half - 2f);
                string color = colors[random.Next(colors.Length)];
                if (i % 2 == 0) k.Flat(x, z, Range(random, 1.2f, 3f), Range(random, 1.6f, 4.4f), color, Range(random, -8f, 8f), 0.015f);
                else k.Disc(x, z, Range(random, 0.5f, 1.3f), color, 7 + random.Next(3), 0.018f, Range(random, 0.6f, 1.2f));
            }
        }

        private static void Skids(KitMesh k, System.Random random, string color)
        {
            float x = Range(random, -5f, 5f), z = Range(random, -14f, 14f), yaw = Range(random, -7f, 7f);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Flat(x + side * 0.85f, z, 0.34f, 9f, color, yaw, 0.02f);
                k.Flat(x + side * 0.85f + yaw * 0.14f, z + 7.5f, 0.3f, 6.5f, color, yaw * 1.7f, 0.021f);
            }
        }

        private static void Crack(KitMesh k, System.Random random, string color, float width = 0.16f)
        {
            float x = Range(random, -6f, 6f), z = Range(random, -20f, 20f);
            float yaw = Range(random, 0f, 360f);
            for (int i = 0; i < 6; i++)
            {
                float length = Range(random, 0.8f, 1.8f);
                k.Flat(x, z, width * Range(random, 0.7f, 1.3f), length, color, yaw, 0.022f);
                x += Mathf.Sin(yaw * Mathf.Deg2Rad) * length * 0.9f;
                z += Mathf.Cos(yaw * Mathf.Deg2Rad) * length * 0.9f;
                yaw += Range(random, -55f, 55f);
                if (Mathf.Abs(x) > 8f) return;
            }
        }

        private static void Manhole(KitMesh k, float x, float z)
        {
            k.Disc(x, z, 0.75f, "4A4E5C", 10, 0.02f);
            k.Disc(x, z, 0.58f, "6B7080", 10, 0.026f);
            for (int i = -1; i <= 1; i++) k.Flat(x + i * 0.28f, z, 0.1f, 0.7f, "4A4E5C", 0f, 0.032f);
        }

        private static void Arrow(KitMesh k, float x, float z, string color)
        {
            k.Flat(x, z - 0.8f, 0.4f, 3f, color);
            k.Flat(x - 0.45f, z + 0.75f, 0.36f, 1.7f, color, 38f);
            k.Flat(x + 0.45f, z + 0.75f, 0.36f, 1.7f, color, -38f);
        }

        private static void Crosswalk(KitMesh k, float z, string color)
        {
            for (int i = 0; i < 9; i++) k.Flat(-7.2f + i * 1.8f, z, 0.95f, 4f, color, 0f, 0.028f);
        }

        // ---- the roadside

        /// <summary>The same thing on both sides, its front to the road.</summary>
        private static void Both(KitMesh k, float x, float z, Action<KitMesh> draw)
        {
            k.At(V(x, 0f, z), 0f, draw);
            k.At(V(-x, 0f, z), 180f, draw);
        }

        /// <summary>Scatters things over the roadside; tall ones stay away from the calm look.</summary>
        private static void Scatter(KitMesh k, int look, System.Random random, int count, float near, float far,
            Action<KitMesh, int> draw)
        {
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float z = -Half + (i + Range(random, 0.2f, 0.8f)) * Half * 2f / count;
                int index = i;
                float x = Range(random, near, far), yaw = Range(random, 0f, 360f), scale = Range(random, 0.8f, 1.25f);
                if (InYard(look, side, z)) continue;
                k.At(V(side * x, -0.1f, z), yaw, m => draw(m, index), scale);
            }
        }

        private static void Highway(KitMesh k, int look, System.Random random)
        {
            const string leaf = "8CC63F", shade = "5E9E3A", metal = "D5D9E2", post = "8A8FA0";
            Lanes(k, look, "FFFFFF", "FFD23F");
            Patches(k, random, 6, "5C6278", "666D84", "525870");
            Skids(k, random, "3C4152");
            Crack(k, random, "3C4152");
            Crack(k, random, "3C4152");
            Manhole(k, look % 2 == 0 ? 5.4f : -5.6f, 9f);
            Arrow(k, look % 2 == 0 ? 0f : 5.6f, -13f, "FFFFFF");
            Edges(k, look, 10f, (m, length) => RoadProps.Rail(m, length, metal, post));

            Scatter(k, look, random, look == 0 ? 10 : 8, 11.2f, 17f, (m, i) => RoadProps.Bush(m, leaf, shade));
            Scatter(k, look, random, 6, 11f, 26f, (m, i) => m.Disc(0f, 0f, 2.2f, i % 2 == 0 ? "7DB23C" : "A7C95E", 8, 0.02f));
            if (look == 0) return;

            Both(k, 10.6f, -14f, m => RoadProps.Lamp(m, "6B7080", "*FFE9A0"));
            Both(k, 10.6f, 12f, m => RoadProps.Lamp(m, "6B7080", "*FFE9A0"));
            Scatter(k, look, random, 10, 14f, 30f, (m, i) => RoadProps.Tree(m, "7A5236", leaf, shade, 4.5f + i % 3));
            switch (look)
            {
                case 1:
                    k.At(V(11.9f, 0f, -4f), 24f, m => RoadProps.Wreck(m, "3FA9F5", "2B6FA8"));
                    k.At(V(-12.2f, 0f, 6f), 160f, m => RoadProps.Wreck(m, "F5B53F", "A86F2B"));
                    k.At(V(-8.4f, 0f, 1.6f), 0f, RoadProps.Cone);
                    k.At(V(-8.7f, 0f, 3.8f), 20f, RoadProps.Cone);
                    k.At(V(8.6f, 0f, -8.4f), 40f, RoadProps.Cone);
                    break;
                case 2:
                    Crosswalk(k, 16f, "FFFFFF");
                    k.At(V(10.9f, 0f, 2f), 0f, m => RoadProps.Sign(m, "FFC21F", "2C2630", true));
                    k.At(V(-10.9f, 0f, -8f), 0f, m => RoadProps.Sign(m, "2FA866", "FFFFFF", false));
                    k.At(V(-12f, 0f, 2f), 78f, m => RoadProps.Barricade(m));
                    k.At(V(14.5f, 0f, 8f), 22f, m => RoadProps.Billboard(m, "7A4FD0", "FFB52E", "*FFF1B8"));
                    break;
                default:
                    k.At(V(-12.8f, 0f, -4f), 172f, m => RoadProps.Van(m, "F2C230", "4A4E5C", 8.4f));
                    k.At(V(12.2f, 0f, 3f), -30f, m => RoadProps.Wreck(m, "E2574C", "8F2F2B"));
                    k.At(V(8.7f, 0f, 0f), 0f, RoadProps.Cone);
                    break;
            }
        }

        private static void Desert(KitMesh k, int look, System.Random random)
        {
            Lanes(k, look, "FFF0CF", "F7D9A0", true);
            Patches(k, random, 5, "93806F", "A89683", "8A7768");
            // Sand blown over the edge of the road.
            for (int i = 0; i < 9; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                k.Disc(side * Range(random, 7.4f, 9.2f), -Half + 3f + i * 5.6f, Range(random, 1.4f, 2.8f), "E9B06A", 9, 0.024f, 1.5f);
            }

            Crack(k, random, "6E5D50");
            Crack(k, random, "6E5D50");
            Crack(k, random, "6E5D50");
            Skids(k, random, "6E5D50");
            Scatter(k, look, random, 10, 10.6f, 16f, (m, i) => RoadProps.Rock(m, "C9804A", "E3A266", 0.5f + i % 3 * 0.3f));
            Scatter(k, look, random, 6, 11f, 28f, (m, i) => m.Disc(0f, 0f, 3f, i % 2 == 0 ? "D9964F" : "EDB878", 9, 0.02f));
            if (look == 0) return;

            Scatter(k, look, random, 7, 10.8f, 19f, (m, i) => RoadProps.Cactus(m, 2.4f + i % 3 * 0.8f));
            Scatter(k, look, random, 5, 22f, 38f, (m, i) => RoadProps.Rock(m, "B96E42", "DB9358", 4f + i % 3 * 1.6f));
            switch (look)
            {
                case 1:
                    k.At(V(16.5f, 0f, 2f), 0f, RoadProps.GasStation);
                    k.At(V(11f, 0f, -16f), 0f, RoadProps.GasSign);
                    k.At(V(-12f, 0f, 4f), 200f, m => RoadProps.Wreck(m, "5FB8A8", "2F6B62"));
                    break;
                case 2:
                    for (int i = 0; i < 3; i++)
                    {
                        float z = 4f + i * 1.2f;
                        k.At(V(-10.6f - i % 2 * 1.1f, 0f, z), 0f, m => RoadProps.Barrel(m, "4F7FA8", "35566F"));
                    }

                    k.At(V(11f, 0f, 9f), 0f, m => RoadProps.Sign(m, "FFC21F", "2C2630", true));
                    k.At(V(-14f, 0f, -11f), 12f, m => RoadProps.Van(m, "E8DCC0", "B5452E", 7.2f));
                    k.At(V(14.5f, 0f, -8f), 24f, m => RoadProps.Billboard(m, "2FA3A0", "E23D35", "*FFF1B8"));
                    break;
                default:
                    k.At(V(12f, 0f, -4f), 150f, m => RoadProps.Wreck(m, "D98A3D", "7D4A22"));
                    k.At(V(-11.4f, 0f, 2f), 96f, m => RoadProps.Barricade(m, "E23D35"));
                    break;
            }
        }

        private static void Frozen(KitMesh k, int look, System.Random random)
        {
            Lanes(k, look, "FFFFFF", "9AD3F2", true);
            Patches(k, random, 5, "7F95B5", "92A7C4", "8CA0BE");
            // Sheets of ice with a brighter heart: this is what the car slides on.
            for (int i = 0; i < 5; i++)
            {
                float x = Range(random, -6f, 6f), z = -Half + 5f + i * 10.4f, r = Range(random, 1.6f, 3f);
                k.Disc(x, z, r, "A9E4FA", 9, 0.026f, 1.3f);
                k.Disc(x + 0.2f, z + 0.2f, r * 0.68f, "D3F5FF", 8, 0.034f, 1.2f);
            }

            Crack(k, random, "5F7596");
            Edges(k, look, 10.2f, RoadProps.SnowBank);
            Scatter(k, look, random, 8, 12f, 18f, (m, i) => RoadProps.Rock(m, "7D8FAE", "F6FBFF", 0.8f + i % 3 * 0.4f));
            if (look == 0) return;

            Scatter(k, look, random, 12, 12.6f, 32f, (m, i) => RoadProps.Pine(m, 5f + i % 4, "2F7D78", "F6FBFF"));
            Scatter(k, look, random, 4, 30f, 42f, (m, i) => RoadProps.Rock(m, "8EA2C2", "FFFFFF", 6f + i % 2 * 2f));
            switch (look)
            {
                case 1:
                    k.At(V(15f, 0f, 2f), 0f, RoadProps.Cabin);
                    k.At(V(-11f, 0f, -6f), 0f, m => RoadProps.Sign(m, "3F8FE0", "FFFFFF", true));
                    break;
                case 2:
                    k.At(V(-13f, 0f, 4f), 190f, m => RoadProps.Van(m, "F08A2E", "3E4A60", 6.8f));
                    k.At(V(12.2f, 0f, -8f), 30f, m => RoadProps.Wreck(m, "C4D3E6", "6A7D99"));
                    Both(k, 10.9f, 14f, m => RoadProps.Lamp(m, "5A6A88", "*BFF4FF"));
                    break;
                default:
                    k.At(V(-12.4f, 0f, -4f), 70f, m => RoadProps.Barricade(m, "3F8FE0"));
                    k.At(V(12.6f, 0f, 3f), 200f, m => RoadProps.Wreck(m, "5C7FE0", "33488A"));
                    break;
            }
        }

        private static void Tunnel(KitMesh k, int look, System.Random random)
        {
            string lamp = look == 2 ? "*FF5A3C" : look == 3 ? "*4FE0FF" : "*FFC659";
            Lanes(k, look, "D9DCF0", "FFC21F");
            Patches(k, random, 5, "3D4260", "474C6C", "383C58");
            Skids(k, random, "2A2D44");
            Manhole(k, look % 2 == 0 ? 0f : 6f, -6f);
            // Studs that catch the light and run past the car.
            for (int i = 0; i < 10; i++)
            {
                float z = -Half + (i + 0.5f) * 5.25f;
                Both(k, 8.35f, z, m => m.Box(V(0f, 0.08f, 0f), V(0.3f, 0.14f, 0.5f), lamp));
                if (look == 0) continue;
                Both(k, 10.4f, z, m => RoadProps.TunnelWall(m, "4A4F78", "6A70A0", lamp));
            }

            if (look == 0)
            {
                // The way in: low walls only, the cameras of the menu look over them.
                Edges(k, look, 10.3f, (m, length) => m.Box(V(0f, 0.45f, 0f), V(0.8f, 0.9f, length), "6A70A0"));
                return;
            }

            Crosswalk(k, 20f, look == 2 ? "FFC21F" : "8D93C0");
            switch (look)
            {
                case 1:
                    k.At(V(9f, 0f, 3f), 4f, RoadProps.Cone);
                    k.At(V(-8.9f, 0f, -9f), 84f, m => RoadProps.Barricade(m));
                    break;
                case 2:
                    k.At(V(-8.9f, 0f, 8f), 0f, RoadProps.Cone);
                    k.At(V(-9f, 0f, 5.6f), 0f, RoadProps.Cone);
                    Crack(k, random, "*FF5A3C", 0.1f);
                    break;
                default:
                    Both(k, 10.2f, -2f, m => m.Box(V(-0.3f, 2.4f, 0f), V(0.2f, 2.2f, 3.4f), "*2FD98A"));
                    break;
            }
        }

        private static void City(KitMesh k, int look, System.Random random)
        {
            Lanes(k, look, "E8C9A8", "FF9A3C", true);
            Patches(k, random, 6, "4A3440", "543C48", "3F2C38");
            Skids(k, random, "2A1C24");
            for (int i = 0; i < 3; i++) Crack(k, random, "*FF5A1F", 0.14f);
            Crack(k, random, "2A1C24", 0.3f);
            Scatter(k, look, random, 9, 10.4f, 15f, (m, i) => RoadProps.Rubble(m, "8A6A66", "54404A", i));
            Scatter(k, look, random, 5, 11f, 16f, (m, i) => RoadProps.Flame(m, 0.9f + i % 2 * 0.4f));
            if (look == 0) return;

            for (int i = 0; i < 4; i++)
            {
                float z = -Half + 6.5f + i * 13f;
                int seed = look * 10 + i;
                k.At(V(18f + seed % 3, 0f, z), 0f, m => RoadProps.Ruin(m, 8f, 6f + seed % 4 * 2.2f, 10.5f, seed % 2 == 0 ? "7A4E58" : "68485E", "2E1F2C", seed));
                k.At(V(-18f - seed % 2, 0f, z), 180f, m => RoadProps.Ruin(m, 8f, 7f + (seed + 2) % 4 * 2f, 10.5f, seed % 2 == 0 ? "68485E" : "85564E", "2E1F2C", seed + 5));
            }

            switch (look)
            {
                case 1:
                    k.At(V(11.6f, 0f, -5f), 28f, m => RoadProps.Wreck(m, "4A3A40", "2A2228", true));
                    k.At(V(-11.4f, 0f, 7f), 95f, m => RoadProps.Barricade(m));
                    break;
                case 2:
                    k.At(V(-11.9f, 0f, -6f), 170f, m => RoadProps.Van(m, "6B4048", "2A2228", 8f));
                    k.At(V(-11.9f, 2.5f, -8f), 0f, m => RoadProps.Flame(m, 1.6f));
                    Both(k, 10.6f, 14f, m => RoadProps.Lamp(m, "54404A", "*FF7A1F"));
                    break;
                default:
                    k.At(V(11.8f, 0f, 2f), 205f, m => RoadProps.Wreck(m, "5A4048", "2A2228", true));
                    break;
            }
        }

        private static float Range(System.Random random, float min, float max) =>
            min + (float)random.NextDouble() * (max - min);
    }
}
