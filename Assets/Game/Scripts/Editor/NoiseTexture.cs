using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>Grey seamless textures for the road and the roadside; the material gives them their colour.</summary>
    internal static class NoiseTexture
    {
        private const int Size = 256;

        /// <summary>Patches is how strong the big soft spots are, grain how strong the small dots are.</summary>
        public static Texture2D Build(string name, int seed, float patches, float grain, float cracks)
        {
            string path = $"Assets/Game/Art/Textures/{name}.png";
            var random = new System.Random(seed);
            var coarse = Grid(random, 4);
            var middle = Grid(random, 16);
            var fine = Grid(random, 64);
            var texture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float soft = Sample(coarse, x, y) * 0.6f + Sample(middle, x, y) * 0.4f;
                    float dots = Sample(fine, x, y) * 0.5f + (float)random.NextDouble() * 0.5f;
                    // A crack is where the smooth noise crosses its middle value.
                    float line = Mathf.Clamp01(1f - Mathf.Abs(Sample(middle, x, y) - 0.5f) * 22f) *
                                 Mathf.Clamp01(Sample(coarse, y, x) * 3f - 1.6f);
                    float value = 0.94f - (1f - soft) * patches - (1f - dots) * grain - line * cracks;
                    texture.SetPixel(x, y, new Color(value, value, value));
                }
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static float[,] Grid(System.Random random, int cells)
        {
            var grid = new float[cells, cells];
            for (int i = 0; i < cells * cells; i++) grid[i % cells, i / cells] = (float)random.NextDouble();
            return grid;
        }

        private static float Sample(float[,] grid, int x, int y)
        {
            int cells = grid.GetLength(0);
            float u = (float)x / Size * cells, v = (float)y / Size * cells;
            int x0 = (int)u, y0 = (int)v;
            float tx = Mathf.SmoothStep(0f, 1f, u - x0), ty = Mathf.SmoothStep(0f, 1f, v - y0);
            int x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
            return Mathf.Lerp(Mathf.Lerp(grid[x0, y0], grid[x1, y0], tx), Mathf.Lerp(grid[x0, y1], grid[x1, y1], tx), ty);
        }
    }
}
