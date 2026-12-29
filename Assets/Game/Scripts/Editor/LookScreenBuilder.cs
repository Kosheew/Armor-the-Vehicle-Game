using System.Linq;
using ArmorRush.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static ArmorRush.EditorTools.UIKit;

namespace ArmorRush.EditorTools
{
    /// <summary>The loadout screen: the real car above, tabs, a row of items and one button below.</summary>
    internal static class LookScreenBuilder
    {
        private const int TileCount = 20;
        private const float PanelTop = 1380f;

        private static readonly string[] Tabs = { "WEAPON", "CAR", "PAINT", "TRAIL" };

        public static LookScreen Build(Transform canvas)
        {
            var view = MetaKit.View<LookScreen>("look_screen", canvas, false, out var panel);
            ScreenBuilder.Turner(view.transform);
            var ui = FigmaScreen.Build("garage", panel, node => node.name == "card" ? Pin.Bottom : Pin.Top);
            Set(view, "coinsText", ui.Text("coins", 190f));
            Set(view, "closeButton", ui.Button("close"));
            ui.Text("title", 390f).text = "LOADOUT";

            var band = At("Band", panel, Pin.Bottom, -500, PanelTop, Width + 1000f, Height - PanelTop + 400f);
            Picture(band, Sprite("white"), true).color = Hex("171B30");
            var edge = At("Edge", panel, Pin.Bottom, -500, PanelTop - 14f, Width + 1000f, 14f);
            Picture(edge, Sprite("white")).color = Hex("F2A81D");

            Set(view, "tabs", Tabs.Select((name, i) => (Object)Tab(panel, name, i)).ToArray());
            Set(view, "tabIdle", FigmaScreen.Skin("ui_btn_steel_130"));
            Set(view, "tabActive", FigmaScreen.Skin("ui_btn_teal_130"));

            BuildRow(view, panel);
            Set(view, "swatch", Disc());
            Set(view, "nameText", Label(At("Name", panel, Pin.Bottom, 90, 1890, 999, 90), "MACHINE GUN", 68f));
            Set(view, "infoText", Label(At("Info", panel, Pin.Bottom, 90, 1980, 999, 70), "", 44f, Hex("AEB8DC")));
            BuildAction(view, panel, ui);

            foreach (string part in new[] { "card", "play", "art car", "art pedestal" })
                Object.DestroyImmediate(ui.Rect(part).gameObject);
            return view;
        }

        private static Sprite Disc() => Generated("swatch", 128, 128,
            (x, y) => Mathf.Clamp01(63f - 127f * Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.5f))));

        private static Button Tab(RectTransform panel, string name, int index)
        {
            var rect = At(name, panel, Pin.Bottom, 44 + index * 275, PanelTop + 40f, 266, 130);
            var face = Picture(rect, FigmaScreen.Skin("ui_btn_steel_130"));
            face.type = Image.Type.Sliced;
            // The skins carry their shadow around the button.
            rect.sizeDelta = new Vector2(302f, 170f);
            Label(At("Label", rect, Pin.Middle, 0, 0, 210, 80), name, 46f).rectTransform.anchoredPosition = new Vector2(0f, 12f);
            return FigmaScreen.Button(rect);
        }

        private static void BuildRow(LookScreen view, RectTransform panel)
        {
            var viewport = At("Items", panel, Pin.Bottom, 0, 1600, Width, 270);
            viewport.gameObject.AddComponent<RectMask2D>();
            // Something has to catch the finger between the tiles.
            Picture(viewport, null, true).color = Color.clear;

            var content = Node("Content", viewport);
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            content.sizeDelta = Vector2.zero;
            var group = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.childControlWidth = group.childControlHeight = false;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            group.childAlignment = TextAnchor.MiddleLeft;
            group.spacing = 24f;
            group.padding = new RectOffset(56, 56, 0, 0);
            content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.vertical = false;
            Set(view, "scroll", scroll);

            var tiles = new Object[TileCount];
            for (int i = 0; i < TileCount; i++) tiles[i] = Tile(content, i);
            Set(view, "tiles", tiles);
        }

        private static LookTile Tile(RectTransform content, int index)
        {
            var rect = Node($"Tile{index}", content);
            rect.sizeDelta = new Vector2(250f, 250f);
            var tile = rect.gameObject.AddComponent<LookTile>();
            Set(tile, "frame", Sliced(rect, "steel_tile_grey", true));
            Set(tile, "idleFrame", Sprite("steel_tile_grey"));
            Set(tile, "selectedFrame", Sprite("steel_tile_gold"));

            var picture = Node("Picture", rect);
            picture.sizeDelta = new Vector2(210f, 210f);
            var image = Picture(picture, Sprite("white"));
            image.preserveAspect = true;
            Set(tile, "picture", image);
            Set(tile, "lockIcon", Mark(rect, "lock"));
            Set(tile, "checkIcon", Mark(rect, "check"));
            Set(tile, "button", FigmaScreen.Button(rect));
            return tile;
        }

        private static GameObject Mark(RectTransform tile, string icon)
        {
            var rect = Node(icon, tile);
            rect.sizeDelta = new Vector2(76f, 76f);
            rect.anchoredPosition = new Vector2(78f, -78f);
            Picture(rect, FigmaScreen.Icon(icon)).preserveAspect = true;
            return rect.gameObject;
        }

        // The Buy button of an upgrade card, made wider.
        private static void BuildAction(LookScreen view, RectTransform panel, FigmaScreen ui)
        {
            const float width = 640f;
            var place = At("Action", panel, Pin.Bottom, (Width - width) / 2f, 2130, width, 152);
            var buy = ui.Rect("card > buy");
            buy.SetParent(place, false);
            buy.anchorMin = buy.anchorMax = buy.pivot = new Vector2(0.5f, 0.5f);
            buy.anchoredPosition = Vector2.zero;
            var face = ui.Rect("btn_green_136");
            face.sizeDelta += new Vector2(width - buy.sizeDelta.x, 0f);
            buy.sizeDelta = new Vector2(width, buy.sizeDelta.y);
            var price = ui.Text("price", 520f);
            Set(view, "actionCoin", ScreenBuilder.CoinPrice(buy, price.rectTransform, 66f));

            var button = FigmaScreen.Button(buy);
            button.transition = Selectable.Transition.SpriteSwap;
            Set(view, "actionButton", button);
            Set(view, "actionText", price);
            Set(view, "lockedSprite", FigmaScreen.Skin("ui_btn_off_136"));
            Set(view, "chosenSprite", FigmaScreen.Skin("ui_btn_yellow_136"));
            Set(view, "lockedStyle", FigmaText.Style(54f, 7f, "262b44", 5f, "262b44"));
            Set(view, "chosenStyle", FigmaText.Style(58f, 7f, "6b3d00", 5f, "6b3d00"));
        }
    }
}
