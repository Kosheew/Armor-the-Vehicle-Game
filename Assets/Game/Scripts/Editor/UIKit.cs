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
        private const string Icons = "Assets/Game/Art/UI/Icons";
        private const string Fonts = "Assets/Game/Art/UI/Fonts";

        // A larger shadow reaches into the neighbour glyph of the atlas and draws dashes over the text.
        private const float UnderlayOffset = -0.4f;
        private const float UnderlayDilate = 0.2f;

        public enum Pin { Top, Middle, Bottom }

        private static TMP_FontAsset _font;
        private static Material _outline;
        private static readonly System.Collections.Generic.Dictionary<string, Material> Outlines =
            new System.Collections.Generic.Dictionary<string, Material>();

        public static Sprite Sprite(string name) => Load($"{Sprites}/{name}.png");

        /// <summary>A white picture whose alpha is given by a formula of 0..1 coordinates; drawn once.</summary>
        public static Sprite Generated(string name, int width, int height, System.Func<float, float, float> alpha,
            float border = 0f)
        {
            string path = $"{Sprites}/{name}.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(x / (width - 1f), y / (height - 1f))));
                }

                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }

            var sprite = Sprite(name);
            if (sprite.border.x == border) return sprite;

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.spriteBorder = Vector4.one * border;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Sprite ArtSprite(string name) => Load($"{Art}/{name}.png");

        /// <summary>A rendered icon. The files are swapped by name, so the layout never depends on their size.</summary>
        public static Sprite Icon(string name)
        {
            // These two are drawn larger than a slot icon.
            bool large = name == "coins" || name == "pedestal";
            var sprite = Load($"{Icons}/{name}.png", large ? 1024 : 256);
            if (sprite == null) throw new FileNotFoundException($"No icon {name} in {Icons}");
            return sprite;
        }

        private static Sprite Load(string path, int maxSize = 2048)
        {
            if (!File.Exists(path)) return null;

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path);
                importer = (TextureImporter)AssetImporter.GetAtPath(path);
            }

            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
                importer.maxTextureSize != maxSize)
            {
                importer.maxTextureSize = maxSize;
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
            if (_outline == null)
            {
                _outline = new Material(_font.material) { name = "Nunito-Black Outline" };
                AssetDatabase.CreateAsset(_outline, materialPath);
            }

            _outline.SetFloat(ShaderUtilities.ID_FaceDilate, 0.15f);
            _outline.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
            _outline.SetColor(ShaderUtilities.ID_OutlineColor, Hex("1A1460"));
            _outline.EnableKeyword("UNDERLAY_ON");
            _outline.SetColor(ShaderUtilities.ID_UnderlayColor, Hex("1A1460"));
            _outline.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, UnderlayOffset);
            _outline.SetFloat(ShaderUtilities.ID_UnderlayDilate, UnderlayDilate);
            EditorUtility.SetDirty(_outline);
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

            material.CopyPropertiesFromMaterial(_outline);
            material.SetColor(ShaderUtilities.ID_OutlineColor, Hex(hex));
            material.SetColor(ShaderUtilities.ID_UnderlayColor, Hex(hex));
            EditorUtility.SetDirty(material);
            Outlines[hex] = material;
            return material;
        }

        private static string OutlineFor(string sprite)
        {
            switch (sprite)
            {
                case "btn_orange": return "6E2600";
                case "btn_teal": return "05535F";
                case "btn_red": return "6A000C";
                case "btn_green": return "0E6A12";
                default: return "1C2240";
            }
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
            rect.anchoredPosition = new Vector2(x + w / 2f - Width / 2f, frame - (y + h / 2f));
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
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _font;
            label.fontSharedMaterial = Outline("0B0E1C");
            label.text = text;
            label.color = color ?? Color.white;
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
            Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            return Label(Box(name, parent, x, y, w, h), text, size, color, align);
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

        /// <summary>A steel button. With an icon, the icon and the text stand together in the middle.</summary>
        public static Button TextButton(RectTransform rect, string sprite, string text, float size, out TMP_Text label,
            string icon = null)
        {
            float w = rect.sizeDelta.x, h = rect.sizeDelta.y;
            var image = Skin(rect, sprite);
            if (w >= 420f) Rivets(image.transform, w, h);
            if (icon == null) label = Caption(image.transform, "Label", 50, -6, w - 100, h, text, size);
            else IconText(Box("Content", image.transform, 40, -6, w - 80, h), icon, size * 1.15f, text, size, out label);
            label.fontSharedMaterial = Outline(OutlineFor(sprite));
            var button = Button(image);
            DisabledLook(button, "btn_steel_disabled");
            return button;
        }

        /// <summary>An icon and a text side by side, centred together whatever the text is.</summary>
        public static Image IconText(RectTransform row, string icon, float iconSize, string text, float size, out TMP_Text label)
        {
            var group = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.childControlWidth = group.childControlHeight = true;
            group.childAlignment = TextAnchor.MiddleCenter;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            group.spacing = 18f;

            var picture = Picture(Node("Icon", row), Icon(icon));
            picture.preserveAspect = true;
            var element = picture.gameObject.AddComponent<LayoutElement>();
            element.minWidth = element.minHeight = element.preferredWidth = element.preferredHeight = iconSize;
            label = Label(Node("Label", row), text, size);
            return picture;
        }

        /// <summary>A rivet at each end of a wide button.</summary>
        private static void Rivets(Transform button, float w, float h)
        {
            float y = (h - 14f) / 2f - 9f;
            Picture(Box("RivetLeft", button, 21, y, 18, 18), Sprite("rivet"));
            Picture(Box("RivetRight", button, w - 39, y, 18, 18), Sprite("rivet"));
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
