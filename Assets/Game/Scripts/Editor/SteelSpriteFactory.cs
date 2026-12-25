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

            // The steel frame of the popups; its rivets are separate pictures, so that they do not stretch.
            list.Add(new SteelSpriteSpec
            {
                Name = "steel_panel_rivets", Width = 256, Height = 270, Border = new Vector4(104, 118, 104, 104), Chamfer = 60,
                Top = FrameTop, Bottom = FrameBottom, Edge = FrameLine, Lip = FrameLip, LipPx = 14f, EdgeWidth = 5f, HighlightPx = 0f,
                InnerLine = 0.35f, FrameWidth = 52f
            });
            list.Add(new SteelSpriteSpec
            {
                Name = "steel_well", Width = 128, Height = 128, Border = Border(36), Chamfer = 22, Top = WellTop, Bottom = WellBottom,
                Edge = DarkLip, EdgeWidth = 5f, HighlightPx = 0f
            });
            list.Add(Card("steel_card", CardTop, CardBottom, CardEdge));
            list.Add(Card("steel_plaque", PlateTop, PlateBottom, CardEdge));

            // A perk slot: the white frame is tinted by the game, the dark plate lies on it.
            list.Add(new SteelSpriteSpec
            {
                Name = "slot_frame", Width = 128, Height = 128, Border = Border(44), Chamfer = 36, EdgeWidth = 0f, HighlightPx = 0f
            });
            list.Add(new SteelSpriteSpec
            {
                Name = "slot_plate", Width = 128, Height = 128, Border = Border(44), Chamfer = 32, Top = SlotTop, Bottom = PlateBottom,
                Edge = DarkLip, EdgeWidth = 3f, HighlightPx = 0f, InnerLine = 0.2f
            });

            list.Add(Button("btn_orange", OrangeTop, OrangeBottom, OrangeEdge));
            list.Add(Button("btn_teal", TealTop, TealBottom, TealEdge));
            list.Add(Button("btn_red", RedTop, RedBottom, RedEdge));
            list.Add(Button("btn_green", GreenTop, GreenBottom, GreenEdge));
            list.Add(Button("btn_gold", YellowTop, YellowBottom, YellowEdge));
            list.Add(Button("btn_steel", SteelTop, SteelBottom, SteelDark));
            var disabled = Button("btn_steel_disabled", DisabledTop, DisabledBottom, DisabledEdge);
            disabled.GlossStrip = false;
            disabled.InnerLine = 0.18f;
            list.Add(disabled);

            var octagon = Button("btn_octagon", SteelTop, SteelBottom, SteelDark);
            octagon.Width = octagon.Height = 170;
            octagon.Border = new Vector4(56, 64, 56, 56);
            octagon.Chamfer = 44;
            octagon.LipPx = 12f;
            list.Add(octagon);

            list.Add(new SteelSpriteSpec
            {
                Name = "btn_close_hex", Width = 140, Height = 140, Border = new Vector4(48, 48, 48, 48), Chamfer = 42, Top = RedTop,
                Bottom = RedBottom, Edge = RedEdge, Lip = Color.Lerp(RedEdge, Color.black, 0.45f), LipPx = 10f, EdgeWidth = 5f,
                HighlightPx = 0f, InnerLine = 0.45f, CrossMark = true
            });

            list.Add(Track("bar_track_steel", TrackYellow));
            list.Add(Track("bar_track_panel", SteelEdge));
            list.Add(BarFill("bar_fill_green", GreenTop, GreenBottom));
            list.Add(BarFill("bar_fill_yellow", YellowTop, YellowBottom));
            list.Add(BarFill("bar_fill_red", RedTop, RedBottom));
            list.Add(BarFill("bar_fill_orange", OrangeTop, OrangeBottom));
            // A neutral fill for bars that the game tints itself (the boss bar).
            list.Add(BarFill("bar_fill_white", Color.white, UIKit.Hex("B8BED2")));

            list.Add(new SteelSpriteSpec { Name = "hazard_strip", Width = 64, Height = 24, Stripes = true });

            var ribbon = new SteelSpriteSpec
            {
                Name = "ribbon_orange_hazard", Width = 512, Height = 184, Border = new Vector4(144, 60, 144, 48), Chamfer = 70,
                Top = OrangeTop, Bottom = OrangeBottom, Edge = OrangeEdge, Lip = UIKit.Hex("5A2410"), LipPx = 14f, EdgeWidth = 6f,
                HighlightPx = 0f, InnerLine = 0.55f
            };
            ribbon.HazardPatches.Add(new Rect(78f, 24f, 56f, 122f));
            ribbon.HazardPatches.Add(new Rect(378f, 24f, 56f, 122f));
            list.Add(ribbon);

            // The play button of the menu: an orange button with a warning patch at each end.
            var play = new SteelSpriteSpec
            {
                Name = "btn_orange_hazard", Width = 420, Height = 184, Border = new Vector4(116, 60, 116, 48), Chamfer = 36,
                Top = OrangeTop, Bottom = OrangeBottom, Edge = OrangeEdge, Lip = UIKit.Hex("5A2410"), LipPx = 14f, EdgeWidth = 6f,
                HighlightPx = 0f, InnerLine = 0.55f
            };
            play.HazardPatches.Add(new Rect(44f, 24f, 56f, 122f));
            play.HazardPatches.Add(new Rect(320f, 24f, 56f, 122f));
            list.Add(play);

            list.Add(Pill("pill_red", RedTop, RedBottom, RedEdge));
            list.Add(Pill("pill_purple", PurpleTop, PurpleBottom, PurpleEdge));
            list.Add(Toggle("toggle_track_on", GreenTop, GreenBottom, GreenEdge));
            list.Add(Toggle("toggle_track_off", DisabledTop, DisabledBottom, DisabledEdge));
            list.Add(new SteelSpriteSpec
            {
                Name = "toggle_knob", Width = 88, Height = 84, Chamfer = 24, Top = Color.white, Bottom = KnobBottom, Edge = SteelDark,
                Lip = DarkLip, LipPx = 6f, EdgeWidth = 4f, HighlightPx = 0f
            });

            list.Add(new SteelSpriteSpec
            {
                Name = "rivet", Width = 24, Height = 24, Chamfer = 7, Top = SteelEdge, Bottom = SteelEdge,
                Edge = DisabledBottom, EdgeWidth = 2f, HighlightPx = 0f, RivetRadius = 10f, Rivets = { new Vector2(12f, 12f) }
            });

            // The days of the daily gift.
            list.Add(Card("steel_tile_teal", TealTop, TealBottom, TealEdge));
            list.Add(Card("steel_tile_grey", GreyTop, GreyBottom, SteelDark));
            list.Add(Card("steel_tile_gold", GoldTop, GoldBottom, YellowEdge));
            list.Add(Card("steel_tile_purple", PurpleTop, PurpleBottom, PurpleEdge));
            return list;
        }

        private static Vector4 Border(float all) => new Vector4(all, all, all, all);

        private static SteelSpriteSpec Card(string name, Color top, Color bottom, Color edge)
        {
            return new SteelSpriteSpec
            {
                Name = name, Width = 128, Height = 136, Border = new Vector4(40, 46, 40, 40), Chamfer = 28, Top = top, Bottom = bottom,
                Edge = edge, Lip = Color.Lerp(edge, Color.black, 0.45f), LipPx = 8f, EdgeWidth = 5f, HighlightPx = 0f, InnerLine = 0.24f
            };
        }

        private static SteelSpriteSpec Button(string name, Color top, Color bottom, Color edge)
        {
            return new SteelSpriteSpec
            {
                Name = name, Width = 192, Height = 140, Border = new Vector4(48, 60, 48, 44), Chamfer = 30, Top = top, Bottom = bottom,
                Edge = edge, Lip = Color.Lerp(edge, Color.black, 0.4f), LipPx = 14f, EdgeWidth = 5f, HighlightPx = 0f, InnerLine = 0.5f,
                GlossStrip = true
            };
        }

        private static SteelSpriteSpec Pill(string name, Color top, Color bottom, Color edge)
        {
            return new SteelSpriteSpec
            {
                Name = name, Width = 192, Height = 92, Border = new Vector4(36, 40, 36, 36), Chamfer = 24, Top = top, Bottom = bottom,
                Edge = edge, Lip = Color.Lerp(edge, Color.black, 0.4f), LipPx = 8f, EdgeWidth = 4f, HighlightPx = 0f, InnerLine = 0.45f
            };
        }

        private static SteelSpriteSpec Track(string name, Color edge)
        {
            return new SteelSpriteSpec
            {
                Name = name, Width = 128, Height = 64, Border = Border(20), Chamfer = 14, Top = DarkLip, Bottom = DarkLip, Edge = edge,
                EdgeWidth = 4f, HighlightPx = 0f
            };
        }

        // Filled images are stretched, not sliced: a long sprite keeps the cut corners from turning into a wedge.
        private static SteelSpriteSpec BarFill(string name, Color top, Color bottom)
        {
            return new SteelSpriteSpec
            {
                Name = name, Width = 768, Height = 64, Chamfer = 10, Top = top, Bottom = bottom, EdgeWidth = 0f, HighlightPx = 0f, Gloss = true
            };
        }

        private static SteelSpriteSpec Toggle(string name, Color top, Color bottom, Color edge)
        {
            return new SteelSpriteSpec
            {
                Name = name, Width = 220, Height = 104, Border = Border(44), Chamfer = 28, Top = top, Bottom = bottom, Edge = edge,
                Lip = Color.Lerp(edge, Color.black, 0.4f), LipPx = 6f, EdgeWidth = 5f, HighlightPx = 0f, InnerLine = 0.35f
            };
        }
    }
}
