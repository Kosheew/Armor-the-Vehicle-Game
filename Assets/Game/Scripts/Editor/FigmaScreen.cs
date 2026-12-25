using System;
using System.IO;
using ArmorRush.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// Builds a screen from a layout exported by Tools/figma_layout (plates.py or export.mjs): the same boxes, texts and sprites as in the
    /// Figma frame. A builder then finds the parts by their Figma names and binds the components.
    /// </summary>
    internal sealed class FigmaScreen
    {
        private const string Layouts = "Tools/figma_layout";
        private const string Skins = "Assets/Game/Art/UI/Meta";
        private const string Icons = "Assets/Game/Art/UI/Icons";

        private readonly FigmaNode[] _nodes;
        private readonly RectTransform[] _rects;

        private FigmaScreen(FigmaNode[] nodes)
        {
            _nodes = nodes;
            _rects = new RectTransform[nodes.Length];
        }

        /// <summary>The place decides the screen edge of every top level part; null leaves the part out.</summary>
        public static FigmaScreen Build(string layout, Transform parent, Func<FigmaNode, UIKit.Pin?> place)
        {
            var screen = new FigmaScreen(JsonUtility.FromJson<FigmaLayout>(File.ReadAllText($"{Layouts}/{layout}.json")).nodes);
            for (int i = 0; i < screen._nodes.Length; i++)
            {
                var node = screen._nodes[i];
                if (node.parent >= 0)
                {
                    if (screen._rects[node.parent] != null) screen.Create(i, screen._rects[node.parent], UIKit.Pin.Top, screen._nodes[node.parent]);
                    continue;
                }

                var pin = place(node);
                if (pin.HasValue) screen.Create(i, parent, pin.Value, null);
            }

            return screen;
        }

        /// <summary>Finds a part by its name; "a > b" looks for b inside a, "name#1" takes the second one of that name.</summary>
        public RectTransform Rect(string path)
        {
            int at = Find(path);
            if (at < 0) throw new InvalidOperationException($"No part {path} in the layout");
            return _rects[at];
        }

        public bool Has(string path) => Find(path) >= 0;

        public FigmaNode Node(string path) => _nodes[Find(path)];

        public Image Image(string path) => Rect(path).GetComponent<Image>();

        public TMP_Text Text(string path) => Rect(path).GetComponent<TMP_Text>();

        /// <summary>A text that changes in the game: it gets this much room and shrinks when it does not fit.</summary>
        public TMP_Text Text(string path, float width)
        {
            var label = Text(path);
            var rect = label.rectTransform;
            float grow = width - rect.sizeDelta.x;
            if (label.alignment == TextAlignmentOptions.Left) rect.anchoredPosition += new Vector2(grow / 2f, 0f);
            if (label.alignment == TextAlignmentOptions.Right) rect.anchoredPosition -= new Vector2(grow / 2f, 0f);
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            Fit(label);
            return label;
        }

        public static void Fit(TMP_Text label)
        {
            // A line needs more height than the Figma box gives, or the text would shrink to fit it.
            var rect = label.rectTransform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, Mathf.Max(rect.sizeDelta.y, label.fontSize * 1.5f));
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = label.fontSize * 0.5f;
            label.enableAutoSizing = true;
        }

        /// <summary>Makes a part tappable with the shared press feedback.</summary>
        public Button Button(string path) => Button(Rect(path));

        public static Button Button(RectTransform rect)
        {
            var graphic = rect.GetComponent<Image>();
            if (graphic == null) graphic = rect.GetComponentInChildren<Image>(true);
            graphic.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            var colors = button.colors;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.56f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            button.colors = colors;
            rect.gameObject.AddComponent<ButtonFeedback>();
            return button;
        }

        /// <summary>The bar fill keeps its round ends and changes its width.</summary>
        public ProgressBar Bar(string track, string fill)
        {
            var rect = Rect(fill);
            float full = Rect(track).sizeDelta.x - 2f * (Node(fill).x - Node(track).x);
            if (Image(fill).type == UnityEngine.UI.Image.Type.Sliced) return Bar(Rect(track), rect, full);

            // A whole picture of the fill: its round ends stay, and the light on it stretches along.
            float end = Mathf.Floor(rect.sizeDelta.y / 2f);
            Slice(Image(fill), new Vector4(end, 0f, end, 0f));
            int shine = Find(fill) + 1;
            if (shine < _nodes.Length && _nodes[shine].kind == "color" && _nodes[shine].parent == Node(fill).parent)
            {
                float side = _nodes[shine].x - Node(fill).x;
                var child = _rects[shine];
                child.SetParent(rect, true);
                child.anchorMin = new Vector2(0f, child.anchorMin.y);
                child.anchorMax = new Vector2(1f, child.anchorMax.y);
                child.offsetMin = new Vector2(side, child.offsetMin.y);
                child.offsetMax = new Vector2(-side, child.offsetMax.y);
            }

            var bar = Bar(Rect(track), rect, full);
            UIKit.Set(bar, "least", rect.sizeDelta.y);
            return bar;
        }

        public static void Slice(Image image, Vector4 border)
        {
            SetBorder(AssetDatabase.GetAssetPath(image.sprite), border);
            image.type = UnityEngine.UI.Image.Type.Sliced;
        }

        private static void SetBorder(string path, Vector4 border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.spriteBorder == border) return;

            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }

        public static ProgressBar Bar(RectTransform track, RectTransform fill, float full)
        {
            // It grows to the right from its left end.
            fill.anchoredPosition -= new Vector2(fill.sizeDelta.x / 2f, 0f);
            fill.pivot = new Vector2(0f, 0.5f);

            var bar = track.gameObject.AddComponent<ProgressBar>();
            UIKit.Set(bar, "fill", fill);
            UIKit.Set(bar, "full", full);
            UIKit.Set(bar, "least", fill.GetComponent<Image>().sprite.rect.width);
            return bar;
        }

        /// <summary>Another part of the same look: the copy keeps every style and only gets a new place.</summary>
        public static RectTransform Copy(RectTransform source, Transform parent, string name)
        {
            var copy = Object.Instantiate(source, parent, false);
            copy.name = name;
            return copy;
        }

        /// <summary>A plate from Figma. The wide ones of plates.py ("ui_") are cut to their two ends and stretch from the middle.</summary>
        public static Sprite Skin(string name)
        {
            string path = $"{Skins}/{name}.png";
            var sprite = Import(path, 2048);
            if (!name.StartsWith("ui_")) return sprite;

            float end = Mathf.Floor((sprite.rect.width - 2f) / 2f);
            SetBorder(path, new Vector4(end, 0f, end, 0f));
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Sprite Icon(string name)
        {
            string path = $"{Icons}/{name}.png";
            // An icon the older screens already import keeps its size.
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            return Import(path, importer != null && importer.textureType == TextureImporterType.Sprite ? importer.maxTextureSize : 1024);
        }

        private static Sprite Import(string path, int maxSize)
        {
            if (!File.Exists(path)) throw new FileNotFoundException(path);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path);
                importer = (TextureImporter)AssetImporter.GetAtPath(path);
            }

            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
                importer.maxTextureSize != maxSize)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = maxSize;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private void Create(int index, Transform parent, UIKit.Pin pin, FigmaNode box)
        {
            var node = _nodes[index];
            var rect = UIKit.Node(node.name, parent);
            _rects[index] = rect;
            Place(rect, node, pin, box);
            // Figma turns counter-clockwise like Unity, and the box here is the one before the turn.
            if (node.angle != 0f) rect.localRotation = Quaternion.Euler(0f, 0f, node.angle);

            switch (node.kind)
            {
                case "text":
                    FigmaText.Create(rect, node);
                    break;
                case "art":
                    Picture(rect, Icon(node.sprite), Color.white, node.alpha).preserveAspect = true;
                    break;
                case "image":
                    var skin = Picture(rect, Skin(node.sprite), Color.white, node.alpha);
                    if (node.sprite.StartsWith("ui_") && skin.sprite.rect.width < node.w - 1f) skin.type = UnityEngine.UI.Image.Type.Sliced;
                    break;
                case "color":
                    Picture(rect, null, UIKit.Hex(node.color), node.alpha);
                    break;
                default:
                    if (node.alpha < 1f) rect.gameObject.AddComponent<CanvasGroup>().alpha = node.alpha;
                    break;
            }
        }

        private static Image Picture(RectTransform rect, Sprite sprite, Color color, float alpha)
        {
            var image = UIKit.Picture(rect, sprite);
            image.color = Blend(color, alpha);
            return image;
        }

        /// <summary>
        /// Figma mixes colours as they are written, the game (linear colour space) mixes light: the same alpha looks paler for a
        /// dark shade and stronger for a bright one. This gives the alpha that ends at the Figma colour over a usual background.
        /// </summary>
        public static Color Blend(Color color, float alpha)
        {
            color.a = alpha;
            if (alpha <= 0f || alpha >= 1f || PlayerSettings.colorSpace != ColorSpace.Linear) return color;

            float front = color.grayscale;
            float back = front < 0.5f ? 0.5f : 0.2f;
            float from = Mathf.GammaToLinearSpace(back);
            color.a = (Mathf.GammaToLinearSpace(Mathf.Lerp(back, front, alpha)) - from) / (Mathf.GammaToLinearSpace(front) - from);
            return color;
        }

        // Everything hangs on the middle of its parent, so a part that is as wide as the frame can grow with a wide screen.
        private static void Place(RectTransform rect, FigmaNode node, UIKit.Pin pin, FigmaNode box)
        {
            float anchor = pin == UIKit.Pin.Top ? 1f : pin == UIKit.Pin.Middle ? 0.5f : 0f;
            float parentTop = box == null ? 0f : box.y;
            float parentHeight = box == null ? UIKit.Height : box.h;
            float parentMiddle = box == null ? UIKit.Width / 2f : box.x + box.w / 2f;
            bool wide = node.x <= 0f && node.x + node.w >= UIKit.Width;

            rect.anchorMin = new Vector2(wide ? 0f : 0.5f, anchor);
            rect.anchorMax = new Vector2(wide ? 1f : 0.5f, anchor);
            rect.sizeDelta = new Vector2(wide ? node.w - UIKit.Width : node.w, node.h);
            rect.anchoredPosition = new Vector2(node.x + node.w / 2f - parentMiddle,
                parentHeight * (1f - anchor) - (node.y - parentTop + node.h / 2f));
        }

        private int Find(string path)
        {
            int inside = -1;
            foreach (string step in path.Split(new[] { " > " }, StringSplitOptions.None))
            {
                string name = step;
                int skip = 0;
                int mark = step.LastIndexOf('#');
                if (mark > 0 && int.TryParse(step.Substring(mark + 1), out skip)) name = step.Substring(0, mark);

                int found = -1;
                for (int i = inside + 1; i < _nodes.Length && found < 0; i++)
                    if (_nodes[i].name == name && _rects[i] != null && IsInside(i, inside) && skip-- == 0) found = i;
                if (found < 0) return -1;
                inside = found;
            }

            return inside;
        }

        private bool IsInside(int index, int ancestor)
        {
            if (ancestor < 0) return true;
            for (int i = _nodes[index].parent; i >= 0; i = _nodes[i].parent)
                if (i == ancestor) return true;
            return false;
        }
    }
}
