using System.IO;
using ArmorRush.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.EditorTools
{
    /// <summary>Helpers that place UI by the coordinates of the 1179x2556 design frame.</summary>
    internal static class UIKit
    {
        public const float Width = 1179f;
        public const float Height = 2556f;
        private const string Sprites = "Assets/Game/Art/UI/Sprites";
        private const string Art = "Assets/Game/Art/UI/Art";
        private const string Fonts = "Assets/Game/Art/UI/Fonts";

        public enum Pin { Top, Middle, Bottom }

        private static TMP_FontAsset _font;
        private static Material _outline;
        private static readonly System.Collections.Generic.Dictionary<string, Material> Outlines =
            new System.Collections.Generic.Dictionary<string, Material>();

        public static Sprite Sprite(string name) => Load($"{Sprites}/{name}.png");

        public static Sprite ArtSprite(string name) => Load($"{Art}/{name}.png");

        private static Sprite Load(string path)
        {
            if (!File.Exists(path)) return null;

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path);
                importer = (TextureImporter)AssetImporter.GetAtPath(path);
            }

            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            // The generated steel sprites are 9-sliced; the border is set again here when the importer lost it.
            if (SteelSpriteFactory.TryGetBorder(Path.GetFileNameWithoutExtension(path), out var border) && importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static void CreateFont()
        {
            string assetPath = $"{Fonts}/Nunito-Black SDF.asset";
            string materialPath = $"{Fonts}/Nunito-Black Outline.mat";
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);

            if (_font == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>($"{Fonts}/Nunito-Black.ttf");
                _font = TMP_FontAsset.CreateFontAsset(source, 90, 12, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
                _font.name = "Nunito-Black SDF";
                AssetDatabase.CreateAsset(_font, assetPath);

                var characters = "";
                for (char c = ' '; c <= '~'; c++) characters += c;
                _font.TryAddCharacters(characters);

                _font.atlasTexture.name = "Nunito-Black Atlas";
                _font.material.name = "Nunito-Black Material";
                AssetDatabase.AddObjectToAsset(_font.atlasTexture, _font);
                AssetDatabase.AddObjectToAsset(_font.material, _font);
                EditorUtility.SetDirty(_font);
                AssetDatabase.SaveAssets();
            }

            _outline = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (_outline != null) return;

            _outline = new Material(_font.material) { name = "Nunito-Black Outline" };
            _outline.SetFloat(ShaderUtilities.ID_FaceDilate, 0.15f);
            _outline.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
            _outline.SetColor(ShaderUtilities.ID_OutlineColor, Hex("1A1460"));
            _outline.EnableKeyword("UNDERLAY_ON");
            _outline.SetColor(ShaderUtilities.ID_UnderlayColor, Hex("1A1460"));
            _outline.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
            _outline.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.35f);
            AssetDatabase.CreateAsset(_outline, materialPath);
        }

        /// <summary>The shared white text style with the outline in another colour.</summary>
        public static Material Outline(string hex)
        {
            if (Outlines.TryGetValue(hex, out var cached) && cached != null) return cached;

            string path = $"{Fonts}/Nunito-Black Outline {hex}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(_outline);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor(ShaderUtilities.ID_OutlineColor, Hex(hex));
            material.SetColor(ShaderUtilities.ID_UnderlayColor, Hex(hex));
            EditorUtility.SetDirty(material);
            Outlines[hex] = material;
            return material;
        }

        private static string OutlineFor(string sprite)
        {
            if (sprite == "btn_orange") return "5A2410";
            if (sprite == "btn_teal") return "05535F";
            if (sprite == "btn_red") return "6A000C";
            if (sprite == "btn_green") return "0E6A12";
            if (sprite == "btn_steel_disabled" || sprite == "btn_octagon") return "0B0E1C";
            if (sprite == "btn_home" || sprite == "btn_wide_blue" || sprite == "btn_card_blue") return "0A4FA8";
            if (sprite == "btn_card_yellow") return "8A4A00";
            return "0E6A12";
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var rect = Node(name, parent);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        /// <summary>Places a child of a fixed-size element; x and y are its top left corner inside the parent.</summary>
        public static RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = Node(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
            return rect;
        }

        /// <summary>Places a screen element by its frame coordinates, pinned to an edge so other aspects work.</summary>
        public static RectTransform At(string name, Transform parent, Pin pin, float x, float y, float w, float h)
        {
            var rect = Node(name, parent);
            float anchor = pin == Pin.Top ? 1f : pin == Pin.Middle ? 0.5f : 0f;
            float frame = pin == Pin.Top ? 0f : pin == Pin.Middle ? Height / 2f : Height;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, anchor);
            rect.sizeDelta = new Vector2(w, h);
            // The design reserves 100 units above for the status bar; the safe area handles that here.
            float shift = pin == Pin.Top ? -100f : pin == Pin.Bottom ? 100f : 0f;
            rect.anchoredPosition = new Vector2(x + w / 2f - Width / 2f, frame - (y + shift + h / 2f));
            return rect;
        }

        public static Image Picture(RectTransform rect, Sprite sprite, bool raycast = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = raycast;
            return image;
        }

        /// <summary>A 9-sliced sprite: the corners keep their size, the middle stretches.</summary>
        public static Image Sliced(RectTransform rect, string sprite, bool raycast = false)
        {
            var image = Picture(rect, Sprite(sprite), raycast);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            return image;
        }

        /// <summary>A sprite drawn at its own size; the extra rows of the lower lip hang under the box.</summary>
        public static Image Skin(RectTransform rect, string sprite, bool raycast = false)
        {
            var graphic = Sprite(sprite);
            // Sprites with a border are the generated steel ones; they stretch, they have no lip to hang.
            if (graphic.border != Vector4.zero) return Sliced(rect, sprite, raycast);

            var image = Picture(rect, graphic, raycast);
            float lip = graphic.rect.height - rect.sizeDelta.y;
            if (lip > 0 && lip < 30)
            {
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, graphic.rect.height);
                rect.anchoredPosition += Vector2.down * (lip / 2f);
            }

            return image;
        }

        public static Image Fill(string name, RectTransform bar, string sprite, float inset)
        {
            var rect = Stretch(name, bar);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            var image = Picture(rect, Sprite(sprite));
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillAmount = 0.5f;
            return image;
        }

        public static TMP_Text Label(RectTransform rect, string text, float size, Color? color = null,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool gold = false)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _font;
            label.fontSharedMaterial = Outline("0B0E1C");
            label.text = text;
            label.color = color ?? Color.white;
            if (gold)
            {
                label.color = Color.white;
                label.enableVertexGradient = true;
                var top = Hex("FFE34A");
                var bottom = Hex("FF8A1A");
                label.colorGradient = new VertexGradient(top, top, bottom, bottom);
            }

            label.alignment = align;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.5f;
            label.fontSizeMax = size;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        public static TMP_Text Caption(Transform parent, string name, float x, float y, float w, float h, string text, float size,
            Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.Center, bool gold = false)
        {
            return Label(Box(name, parent, x, y, w, h), text, size, color, align, gold);
        }

        /// <summary>Turns a skinned rect into a button with the shared press feedback.</summary>
        public static Button Button(Image image)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.6f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            button.colors = colors;
            image.gameObject.AddComponent<ButtonFeedback>();
            return button;
        }

        public static Button TextButton(RectTransform rect, string sprite, string text, float size, out TMP_Text label)
        {
            float w = rect.sizeDelta.x, h = rect.sizeDelta.y;
            var image = Skin(rect, sprite);
            bool steel = image.type == Image.Type.Sliced;
            if (sprite == "btn_orange" || sprite == "btn_teal") Rivets(image.transform, w, h);
            label = Caption(image.transform, "Label", 20, steel ? -6 : -8, w - 40, h, text, size);
            label.fontSharedMaterial = Outline(OutlineFor(sprite));
            var button = Button(image);
            if (steel && sprite != "btn_steel_disabled") DisabledLook(button, "btn_steel_disabled");
            return button;
        }

        /// <summary>Two small rivets on the sides of a steel button.</summary>
        public static void Rivets(Transform button, float w, float h)
        {
            float y = (h - 8f) / 2f - 7f;
            Picture(Box("RivetLeft", button, 22, y, 14, 14), Sprite("rivet"));
            Picture(Box("RivetRight", button, w - 36, y, 14, 14), Sprite("rivet"));
        }

        /// <summary>The button swaps to a steel sprite when it is not interactable (spec 0.5).</summary>
        public static void DisabledLook(Button button, string sprite)
        {
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { disabledSprite = Sprite(sprite) };
        }

        public static void Set(Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null) throw new System.InvalidOperationException($"{target.GetType().Name} has no field {field}");

            if (value is Object[] array)
            {
                property.arraySize = array.Length;
                for (int i = 0; i < array.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
            }
            else if (value is int number) property.intValue = number;
            else if (value is float real) property.floatValue = real;
            else if (value is Vector2 vector) property.vector2Value = vector;
            else property.objectReferenceValue = (Object)value;

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
