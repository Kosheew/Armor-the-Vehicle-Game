using System;
using ArmorRush.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.EditorTools
{
    /// <summary>What the builders of the hub screens share on top of FigmaScreen.</summary>
    internal static class MetaKit
    {
        /// <summary>A hidden full screen view; its parts go into the panel, which pops up when the view is a popup.</summary>
        public static T View<T>(string name, Transform parent, bool popup, out RectTransform panel) where T : UIView
        {
            var rect = UIKit.Stretch(name, parent);
            var view = rect.gameObject.AddComponent<T>();
            var safe = UIKit.Stretch("SafeArea", rect);
            safe.gameObject.AddComponent<SafeArea>();
            panel = UIKit.Stretch("Panel", safe);
            if (popup) UIKit.Set(view, "popPanel", panel);
            rect.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Moves a background out of the safe area, over the whole screen; the taps stop at it.</summary>
        public static void Cover(Component view, params RectTransform[] parts)
        {
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].SetParent(view.transform, false);
                parts[i].SetSiblingIndex(i);
                parts[i].anchorMin = Vector2.zero;
                parts[i].anchorMax = Vector2.one;
                parts[i].offsetMin = parts[i].offsetMax = Vector2.zero;
                parts[i].GetComponent<Image>().raycastTarget = true;
            }
        }

        /// <summary>The plate at the top edge goes on above the frame: a tall notch moves the header down.</summary>
        public static void Roof(RectTransform plate)
        {
            var roof = UIKit.Node("roof", plate);
            roof.anchorMin = new Vector2(0f, 1f);
            roof.anchorMax = Vector2.one;
            roof.pivot = new Vector2(0.5f, 0f);
            roof.anchoredPosition = Vector2.zero;
            roof.sizeDelta = new Vector2(0f, 200f);
            UIKit.Picture(roof, null).color = UIKit.Hex("556189"); // the first row of the plate
        }

        public static void Text(Component target, string field, string value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The coin plate every full screen has: the number grows, the plus opens the shop.</summary>
        public static void Coins(Component view, FigmaScreen screen, bool plus = true)
        {
            UIKit.Set(view, "coinsText", screen.Text("coin plate > 1 250", 180f));
            if (plus) UIKit.Set(view, "plusButton", screen.Button("coin plate > plus"));
        }

        public static void Close(Component view, FigmaScreen screen, string path = "close") =>
            UIKit.Set(view, "closeButton", screen.Button(path));

        /// <summary>The product a card sells and the parts that show it.</summary>
        public static ShopCard Card(GameObject host, string product, Button buy, TMP_Text price)
        {
            Room(price, buy.targetGraphic.rectTransform.sizeDelta.x - 80f);
            var card = host.AddComponent<ShopCard>();
            Text(card, "productId", product);
            UIKit.Set(card, "buyButton", buy);
            UIKit.Set(card, "priceText", price);
            return card;
        }

        /// <summary>A centred text whose words change: it gets this much room and shrinks when it does not fit.</summary>
        public static TMP_Text Room(TMP_Text label, float width)
        {
            label.rectTransform.sizeDelta = new Vector2(width, label.rectTransform.sizeDelta.y);
            FigmaScreen.Fit(label);
            return label;
        }

        /// <summary>The same words larger than in the frame: small captions could not be read on a phone.</summary>
        public static TMP_Text Large(TMP_Text label, float size)
        {
            label.fontSize = size;
            return label;
        }

        /// <summary>A light plate behind a dark icon that would be lost on a coloured background.</summary>
        public static void Tile(RectTransform icon, float size)
        {
            var tile = UIKit.Node("tile", icon.parent);
            tile.SetSiblingIndex(icon.GetSiblingIndex());
            tile.anchorMin = tile.anchorMax = icon.anchorMin;
            tile.sizeDelta = new Vector2(size, size);
            tile.anchoredPosition = icon.anchoredPosition;
            UIKit.Picture(tile, FigmaScreen.Skin("shop_plate_shape_2"));
            icon.sizeDelta = new Vector2(size * 0.84f, size * 0.84f);
        }

        /// <summary>Moves a part up by this many units of the frame.</summary>
        public static void Raise(RectTransform rect, float up) => rect.anchoredPosition += new Vector2(0f, up);

        /// <summary>Puts the top left corner of a part at this place of the frame; its parent has to fill the screen.</summary>
        public static void Place(RectTransform rect, float x, float y)
        {
            float anchor = rect.anchorMin.y;
            var size = rect.sizeDelta;
            rect.anchoredPosition = new Vector2(x + size.x / 2f - UIKit.Width / 2f, UIKit.Height * (1f - anchor) - (y + size.y / 2f));
        }

        /// <summary>An empty box at this place of the frame, around the middle of the screen.</summary>
        public static RectTransform Put(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = UIKit.Node(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(w, h);
            Place(rect, x, y);
            return rect;
        }

        /// <summary>Everything stands at one edge of the screen; the listed parts stay out.</summary>
        public static Func<FigmaNode, UIKit.Pin?> All(UIKit.Pin pin, params string[] without) =>
            node => Array.IndexOf(without, node.name) >= 0 ? (UIKit.Pin?)null : pin;
    }
}
