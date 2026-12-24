using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// The colours of every mesh made by <see cref="KitMesh"/>, one cell per colour in one texture. The texture itself is
    /// the list: a new colour takes the next free cell and the old ones never move. A colour written as "*FFAA00" glows.
    /// </summary>
    internal static class KitPalette
    {
        private const string PalettePath = "Assets/Game/Art/Textures/props_palette.png";
        private const string GlowPath = "Assets/Game/Art/Textures/props_glow.png";
        private const string MaterialPath = "Assets/Game/Art/Materials/Props.mat";
        private const int Cells = 32;
        private const int CellSize = 4;
        private const float GlowPower = 2.2f;

        private static readonly Color Free = new Color(1f, 0f, 1f, 1f);
        private static List<string> _colors;
        private static bool _changed;

        /// <summary>Where the colour lies in the texture.</summary>
        public static Vector2 Uv(string color)
        {
            if (_colors == null) Load();

            int index = _colors.IndexOf(color);
            if (index < 0)
            {
                index = _colors.Count;
                if (index >= Cells * Cells) throw new System.InvalidOperationException("The props palette is full");
                _colors.Add(color);
                _changed = true;
            }

            return new Vector2((index % Cells + 0.5f) / Cells, (index / Cells + 0.5f) / Cells);
        }

        /// <summary>Writes the colours used so far and returns the one material every kit mesh shares.</summary>
        public static Material Save()
        {
            if (_colors == null) Load();
            if (_changed || !File.Exists(GlowPath))
            {
                Write(PalettePath, false);
                Write(GlowPath, true);
                _changed = false;
            }

            var material = ModelBuilder.LitMaterial(MaterialPath, ModelBuilder.ImportPalette(PalettePath));
            material.SetTexture("_EmissionMap", ModelBuilder.ImportPalette(GlowPath));
            material.SetColor("_EmissionColor", Color.white * GlowPower);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // URP drops _EMISSION without an emissive flag
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Load()
        {
            _colors = new List<string>();
            if (!File.Exists(PalettePath) || !File.Exists(GlowPath)) return;

            var palette = new Texture2D(2, 2);
            var glow = new Texture2D(2, 2);
            palette.LoadImage(File.ReadAllBytes(PalettePath));
            glow.LoadImage(File.ReadAllBytes(GlowPath));
            for (int i = 0; i < Cells * Cells; i++)
            {
                int x = i % Cells * CellSize, y = i / Cells * CellSize;
                Color color = palette.GetPixel(x, y);
                if (color == Free) break;

                bool shines = glow.GetPixel(x, y).maxColorComponent > 0f;
                _colors.Add((shines ? "*" : "") + ColorUtility.ToHtmlStringRGB(color));
            }

            Object.DestroyImmediate(palette);
            Object.DestroyImmediate(glow);
        }

        private static void Write(string path, bool glow)
        {
            var texture = new Texture2D(Cells * CellSize, Cells * CellSize, TextureFormat.RGB24, false);
            for (int i = 0; i < Cells * Cells; i++)
            {
                Color color = glow ? Color.black : Free;
                if (i < _colors.Count)
                {
                    bool shines = _colors[i][0] == '*';
                    if (!glow || shines) color = UIKit.Hex(_colors[i].TrimStart('*'));
                }

                for (int p = 0; p < CellSize * CellSize; p++)
                    texture.SetPixel(i % Cells * CellSize + p % CellSize, i / Cells * CellSize + p / CellSize, color);
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }
    }
}
