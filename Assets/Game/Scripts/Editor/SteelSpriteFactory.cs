using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static ArmorRush.EditorTools.SteelPalette;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// Draws the sprites of the "Steel and Hazard" restyle (spec 2026-12-07, section 0.4) into Art/UI/Sprites and sets
    /// their import settings: Sprite, no mipmaps, 9-slice borders. Files that did not change are left alone.
    /// </summary>
    public static class SteelSpriteFactory
    {
        private const string Folder = "Assets/Game/Art/UI/Sprites";

        private static List<SteelSpriteSpec> _specs;

        private static List<SteelSpriteSpec> Specs => _specs ??= BuildSpecs();

        [MenuItem("Armor Rush/Generate Steel Sprites")]
        public static void Generate()
        {
            Directory.CreateDirectory(Folder);
            foreach (var spec in Specs)
            {
                string path = $"{Folder}/{spec.Name}.png";
                var texture = new Texture2D(spec.Width, spec.Height, TextureFormat.RGBA32, false);
                texture.SetPixels32(SteelShape.Render(spec));
                byte[] bytes = texture.EncodeToPNG();
                Object.DestroyImmediate(texture);

                bool changed = !File.Exists(path) || !SameBytes(File.ReadAllBytes(path), bytes);
                if (changed)
                {
                    File.WriteAllBytes(path, bytes);
                    AssetDatabase.ImportAsset(path);
                }

                Configure(spec, path);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[ArmorRush] {Specs.Count} steel sprites generated");
        }

        /// <summary>The 9-slice border of a generated sprite, so that UIKit can keep it when it loads the sprite.</summary>
        internal static bool TryGetBorder(string name, out Vector4 border)
        {
            foreach (var spec in Specs)
            {
                if (spec.Name != name) continue;

                border = spec.Border;
                return true;
            }

            border = Vector4.zero;
            return false;
        }

        private static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i]) return false;
            }

            return true;
        }

        private static void Configure(SteelSpriteSpec spec, string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;

            bool dirty = importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
                         importer.mipmapEnabled || !importer.alphaIsTransparency || importer.spriteBorder != spec.Border ||
                         importer.textureCompression != TextureImporterCompression.Uncompressed ||
                         importer.filterMode != FilterMode.Bilinear;
            if (!dirty) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = spec.Stripes ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = spec.Border;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static List<SteelSpriteSpec> BuildSpecs()
        {
            var list = new List<SteelSpriteSpec>();

            var panel = Panel("steel_panel", 256, 56, 28);
            list.Add(panel);
            var rivets = Panel("steel_panel_rivets", 256, 56, 28);
            rivets.RivetRadius = 9f;
            float far = 256f - 30f, near = 30f, low = 250f - 30f;
            rivets.Rivets.AddRange(new[] { new Vector2(near, near), new Vector2(far, near), new Vector2(near, low), new Vector2(far, low) });
            list.Add(rivets);

            list.Add(new SteelSpriteSpec
            {
                Name = "steel_well", Width = 128, Height = 128, Border = Border(32), Chamfer = 16, Top = Well,
                Bottom = UIKit.Hex("171C36"), Edge = DarkLip, EdgeWidth = 3f, HighlightPx = 0f
            });
            list.Add(Card("steel_card", CardTop, CardBottom, SteelEdge));

            var plaque = Panel("steel_plaque", 192, 48, 24);
            plaque.RivetRadius = 5f;
            plaque.Rivets.AddRange(new[] { new Vector2(27, 27), new Vector2(165, 27), new Vector2(27, 159), new Vector2(165, 159) });
            list.Add(plaque);

            list.Add(Button("btn_orange", OrangeTop, OrangeBottom, OrangeEdge));
            list.Add(Button("btn_teal", TealTop, TealBottom, TealEdge));
            list.Add(Button("btn_red", RedTop, RedBottom, RedEdge));
            list.Add(Button("btn_green", GreenTop, GreenBottom, GreenEdge));
            var disabled = Button("btn_steel_disabled", DisabledTop, DisabledBottom, DisabledEdge);
            disabled.Gloss = false;
            list.Add(disabled);

            var octagon = Panel("btn_octagon", 170, 56, 44);
            octagon.Border = new Vector4(56, 56, 56, 64);
            octagon.LipPx = 8f;
            octagon.Top = UIKit.Hex("3E4670");
            octagon.Bottom = UIKit.Hex("1B2038");
            list.Add(octagon);

            list.Add(new SteelSpriteSpec
            {
                Name = "btn_close_hex", Width = 140, Height = 140, Border = new Vector4(40, 40, 40, 46), Chamfer = 46, Top = RedTop,
                Bottom = RedBottom, Edge = RedEdge, Lip = Color.Lerp(RedEdge, Color.black, 0.45f), LipPx = 8f, EdgeWidth = 5f,
                HighlightPx = 3f, Gloss = true, CrossMark = true
            });

            list.Add(Track("bar_track_steel", 128, 64, 24, 12, TrackYellow, 4f));
            list.Add(Track("bar_track_panel", 128, 56, 22, 10, SteelEdge, 3f));
            list.Add(BarFill("bar_fill_green", GreenTop, GreenBottom));
            list.Add(BarFill("bar_fill_yellow", YellowTop, YellowBottom));
            list.Add(BarFill("bar_fill_red", RedTop, RedBottom));
            list.Add(BarFill("bar_fill_orange", OrangeTop, OrangeBottom));
            list.Add(BarFill("bar_fill_teal", TealTop, TealBottom));
            // A neutral fill for bars that the game tints itself (the boss bar).
            list.Add(BarFill("bar_fill_white", Color.white, UIKit.Hex("B8BED2")));

            list.Add(new SteelSpriteSpec { Name = "hazard_strip", Width = 64, Height = 24, Stripes = true });

            var ribbon = new SteelSpriteSpec
            {
                Name = "ribbon_orange_hazard", Width = 512, Height = 160, Border = new Vector4(96, 48, 96, 48), Chamfer = 70,
                Top = OrangeTop, Bottom = OrangeBottom, Edge = OrangeEdge, Lip = DarkLip, LipPx = 10f, EdgeWidth = 5f,
                HighlightPx = 3f, Gloss = true
            };
            ribbon.HazardPatches.Add(new Rect(50f, 26f, 46f, 98f));
            ribbon.HazardPatches.Add(new Rect(416f, 26f, 46f, 98f));
            list.Add(ribbon);

            list.Add(new SteelSpriteSpec
            {
                Name = "pill_red", Width = 192, Height = 80, Border = Border(36), Chamfer = 18, Top = RedTop, Bottom = RedBottom,
                Edge = RedEdge, Lip = Color.Lerp(RedEdge, Color.black, 0.4f), LipPx = 5f, EdgeWidth = 4f, Gloss = true
            });
            var superHard = Button("pill_purple", PurpleTop, PurpleBottom, PurpleEdge);
            superHard.Width = 192;
            superHard.Height = 80;
            superHard.Border = Border(36);
            superHard.Chamfer = 18;
            superHard.LipPx = 5f;
            list.Add(superHard);
            list.Add(Toggle("toggle_track_on", GreenTop, GreenBottom, GreenEdge));
            list.Add(Toggle("toggle_track_off", DisabledBottom, UIKit.Hex("2B3050"), DisabledEdge));
            list.Add(new SteelSpriteSpec
            {
                Name = "toggle_knob", Width = 96, Height = 96, Chamfer = 28, Top = Color.white, Bottom = KnobBottom, Edge = SteelEdge,
                Lip = DarkLip, LipPx = 5f, EdgeWidth = 3f, HighlightPx = 0f
            });

            list.Add(new SteelSpriteSpec
            {
                Name = "rivet", Width = 24, Height = 24, Chamfer = 7, Top = SteelEdge, Bottom = SteelEdge,
                Edge = DisabledBottom, EdgeWidth = 2f, HighlightPx = 0f, RivetRadius = 10f, Rivets = { new Vector2(12f, 12f) }
            });

            // Coloured tiles: the days of the daily gift and the stat tiles of the garage.
            list.Add(Card("steel_tile_teal", TealTop, TealBottom, TealEdge));
            list.Add(Card("steel_tile_gold", GoldTop, GoldBottom, GoldEdge));
            list.Add(Card("steel_tile_purple", PurpleTop, PurpleBottom, PurpleEdge));
            list.Add(Card("steel_tile_red", RedTop, RedBottom, RedEdge));
            list.Add(Card("steel_tile_green", GreenTop, GreenBottom, GreenEdge));
            return list;
        }

        private static Vector4 Border(float all) => new Vector4(all, all, all, all);

        private static SteelSpriteSpec Panel(string name, int size, float border, float chamfer)
        {
            return new SteelSpriteSpec
            {
                Name = name, Width = size, Height = size, Border = Border(border), Chamfer = chamfer, Top = PanelTop, Bottom = PanelBottom,
                Edge = SteelEdge, Lip = DarkLip, LipPx = 6f, EdgeWidth = 4f, BottomShade = true
            };
        }

        private static SteelSpriteSpec Card(string name, Color top, Color bottom, Color edge)
        {
            return new SteelSpriteSpec
            {
                Name = name, Width = 128, Height = 128, Border = Border(32), Chamfer = 16, Top = top, Bottom = bottom, Edge = edge,
                Lip = Color.Lerp(edge, Color.black, 0.6f), LipPx = 5f, EdgeWidth = 3f
            };
        }

        private static SteelSpriteSpec Button(string name, Color top, Color bottom, Color edge)
        {
            return new SteelSpriteSpec
            {
                Name = name, Width = 192, Height = 112, Border = new Vector4(44, 44, 44, 52), Chamfer = 22, Top = top, Bottom = bottom,
                Edge = edge, Lip = Color.Lerp(edge, Color.black, 0.4f), LipPx = 8f, EdgeWidth = 4f, HighlightPx = 3f, Gloss = true
            };
        }

        private static SteelSpriteSpec Track(string name, int w, int h, float border, float chamfer, Color edge, float edgeWidth)
        {
            return new SteelSpriteSpec
            {
                Name = name, Width = w, Height = h, Border = Border(border), Chamfer = chamfer, Top = DarkLip,
                Bottom = UIKit.Hex("14182C"), Edge = edge, EdgeWidth = edgeWidth, HighlightPx = 0f
            };
        }

        private static SteelSpriteSpec BarFill(string name, Color top, Color bottom)
        {
            return new SteelSpriteSpec
            {
                Name = name, Width = 64, Height = 48, Border = Border(16), Chamfer = 8, Top = top, Bottom = bottom, EdgeWidth = 0f,
                HighlightPx = 4f, Gloss = true
            };
        }

        private static SteelSpriteSpec Toggle(string name, Color top, Color bottom, Color edge)
        {
            return new SteelSpriteSpec
            {
                Name = name, Width = 256, Height = 112, Border = Border(44), Chamfer = 20, Top = top, Bottom = bottom, Edge = edge,
                Lip = Color.Lerp(edge, Color.black, 0.4f), LipPx = 5f, EdgeWidth = 4f, HighlightPx = 3f
            };
        }
    }
}
