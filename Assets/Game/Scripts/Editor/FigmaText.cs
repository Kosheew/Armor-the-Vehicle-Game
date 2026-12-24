using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ArmorRush.EditorTools
{
    /// <summary>TMP styles that match a Figma text: an outside stroke of N px and a hard shadow under it.</summary>
    internal static class FigmaText
    {
        private const string Fonts = "Assets/Game/Art/UI/Fonts";
        private const string Styles = Fonts + "/Styles";
        private const int Sampling = 72;

        // Wide enough for the thickest stroke with its shadow, so the neighbour glyphs of the atlas never show.
        private const int Padding = 18;

        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static TMP_FontAsset _font;

        public static TMP_FontAsset Font
        {
            get
            {
                if (_font != null) return _font;

                string path = $"{Fonts}/Nunito-Black Wide SDF.asset";
                _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (_font != null) return _font;

                var source = AssetDatabase.LoadAssetAtPath<Font>($"{Fonts}/Nunito-Black.ttf");
                _font = TMP_FontAsset.CreateFontAsset(source, Sampling, Padding, GlyphRenderMode.SDFAA, 1024, 1024);
                _font.name = "Nunito-Black Wide SDF";
                AssetDatabase.CreateAsset(_font, path);
                var characters = "";
                for (char c = ' '; c <= '~'; c++) characters += c;
                if (!_font.TryAddCharacters(characters, out string missing, true)) Debug.LogError($"No room in the font atlas for {missing}");
                _font.atlasTexture.name = "Nunito-Black Wide Atlas";
                _font.material.name = "Nunito-Black Wide Material";
                AssetDatabase.AddObjectToAsset(_font.atlasTexture, _font);
                AssetDatabase.AddObjectToAsset(_font.material, _font);
                EditorUtility.SetDirty(_font);
                AssetDatabase.SaveAssets();
                return _font;
            }
        }

        public static TMP_Text Create(RectTransform rect, FigmaNode node)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = Font;
            label.fontSharedMaterial = Style(node.size, node.stroke, node.strokeColor, node.shadow, node.shadowColor);
            label.text = node.text;
            label.color = Alpha(UIKit.Hex(node.color), node.alpha);
            label.fontSize = node.size;
            label.alignment = node.align == "LEFT" ? TextAlignmentOptions.Left
                : node.align == "RIGHT" ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>The style depends on the stroke relative to the letters, so one material serves many sizes.</summary>
        public static Material Style(float size, float stroke, string strokeColor, float shadow, string shadowColor)
        {
            // In atlas pixels.
            float width = Mathf.Round(stroke * Sampling / size * 2f) / 2f;
            float offset = Mathf.Round(shadow * Sampling / size * 2f) / 2f;
            string name = $"Nunito {width:0.0}-{strokeColor} {offset:0.0}-{shadowColor}";
            if (Materials.TryGetValue(name, out var cached) && cached != null) return cached;

            string path = $"{Styles}/{name}.mat";
            if (!AssetDatabase.IsValidFolder(Styles)) AssetDatabase.CreateFolder(Fonts, "Styles");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Font.material) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            // The outline is centred on the edge: half of it is the thickness, the dilate moves it all outside.
            float reach = width / (2f * Padding);
            // TMP scales the shadow values down when the letters are dilated; this undoes it.
            float shadowScale = Padding * (1f - reach) / (Padding + 1f);
            material.SetFloat(ShaderUtilities.ID_FaceDilate, reach);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, reach);
            material.SetColor(ShaderUtilities.ID_OutlineColor, UIKit.Hex(strokeColor));
            material.EnableKeyword("OUTLINE_ON");
            if (offset > 0f)
            {
                material.EnableKeyword("UNDERLAY_ON");
                material.SetColor(ShaderUtilities.ID_UnderlayColor, UIKit.Hex(shadowColor));
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -offset / ((Padding + 1f) * shadowScale));
                material.SetFloat(ShaderUtilities.ID_UnderlayDilate, reach / (1f - reach));
                material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            }

            ShaderUtilities.UpdateShaderRatios(material);
            EditorUtility.SetDirty(material);
            Materials[name] = material;
            return material;
        }

        private static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
