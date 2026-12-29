using ArmorRush.Gameplay;
using ArmorRush.Meta;
using ArmorRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ArmorRush.EditorTools.UIKit;

namespace ArmorRush.EditorTools
{
    /// <summary>The full screens, built from the Figma layouts; also the parts every screen and popup shares.</summary>
    internal static class ScreenBuilder
    {
        private const float CardStep = 262f;

        /// <summary>A full screen root over the painted road; its content keeps the frame's own coordinates.</summary>
        public static T View<T>(string name, Transform parent, out RectTransform safe, string shade = null, float dim = 0f)
            where T : MonoBehaviour
        {
            var rect = Stretch(name, parent);
            var view = rect.gameObject.AddComponent<T>();
            if (shade != null) Backdrop(rect, Hex(shade), dim);

            safe = Stretch("SafeArea", rect);
            safe.gameObject.AddComponent<SafeArea>();
            return view;
        }

        /// <summary>Darkens everything drawn so far, past the safe area to the edges of the screen.</summary>
        public static void Shade(Transform view, Color color, float dim)
        {
            color.a = LinearAlpha(color, dim);
            Picture(Stretch("Shade", view), Sprite("white")).color = color;
        }

        /// <summary>
        /// Figma mixes colours in gamma and the game in linear space, where the same alpha looks much lighter:
        /// the alpha that gives Figma's result on the road's middle grey.
        /// </summary>
        public static float LinearAlpha(Color color, float alpha)
        {
            const float road = 0.35f;
            var shade = (color.r + color.g + color.b) / 3f;
            var ground = Mathf.GammaToLinearSpace(road);
            return (ground - Mathf.GammaToLinearSpace(Mathf.Lerp(road, shade, alpha))) / (ground - Mathf.GammaToLinearSpace(shade));
        }

        public static void Slide(Component element, Vector2 offset, float delay)
        {
            var slide = element.gameObject.AddComponent<UISlideIn>();
            Set(slide, "offset", offset);
            Set(slide, "delay", delay);
        }

        /// <summary>A coin before a price: they stand in the middle of the button together, or the text alone.</summary>
        public static GameObject CoinPrice(RectTransform button, RectTransform price, float height)
        {
            var row = Node("Price", button);
            row.sizeDelta = new Vector2(button.sizeDelta.x - 40f, height);
            // The text stands in the middle of the button's face, which is higher than the middle of the button.
            row.anchoredPosition = new Vector2(0f, price.anchoredPosition.y + button.sizeDelta.y * (price.anchorMin.y - 0.5f));
            var group = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            group.childAlignment = TextAnchor.MiddleCenter;
            group.spacing = 18f;

            var coin = Node("Coin", row);
            var picture = Picture(coin, FigmaScreen.Icon("coin"));
            picture.preserveAspect = true;
            var element = coin.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = element.preferredHeight = height;
            price.SetParent(row, false);
            return coin.gameObject;
        }

        public static MainMenuScreen BuildMenu(Transform canvas)
        {
            var view = View<MainMenuScreen>("main_menu_screen", canvas, out var safe);
            var ui = FigmaScreen.Build("menu_play", safe, node =>
                node.name == "art logo" || node.name == "art car" ? Pin.Top : (Pin?)null);
            Slide(ui.Rect("art logo"), new Vector2(0, 1100), 0f);
            // The live car stands in the scene behind the menu.
            Object.DestroyImmediate(ui.Rect("art car").gameObject);
            HubNavBuilder.Build(view, view.transform);
            view.gameObject.SetActive(false);
            return view;
        }

        public static DifficultyBadge Difficulty(FigmaScreen ui, string root, string plate, string text, float room,
            string hard, string superHard)
        {
            var badge = ui.Rect(root).gameObject.AddComponent<DifficultyBadge>();
            Set(badge, "background", ui.Image($"{root} > {plate}"));
            Set(badge, "label", ui.Text($"{root} > {text}", room));
            Set(badge, "hard", FigmaScreen.Skin(hard));
            Set(badge, "superHard", FigmaScreen.Skin(superHard));
            return badge;
        }

        public static void BuildLoading(Transform canvas)
        {
            var view = View<LoadingScreen>("loading_screen", canvas, out var safe, "05060F", 0.25f);
            var ui = FigmaScreen.Build("loading", safe, node =>
                node.name == "art logo" ? Pin.Top : node.name == "art car" ? Pin.Middle : Pin.Bottom);
            Set(view, "bar", ui.Bar("track_90", "fill_yellow_72"));
            Set(view, "percentText", ui.Text("percent"));
        }

        public static GarageScreen BuildGarage(Transform canvas)
        {
            var view = View<GarageScreen>("garage_screen", canvas, out var safe);
            Turner(view.transform);
            var ui = FigmaScreen.Build("garage", safe, node => node.name == "card" || node.name == "play" ? Pin.Bottom :
                node.name == "art car" || node.name == "art pedestal" ? Pin.Middle : Pin.Top);

            Set(view, "coinsText", ui.Text("coins", 190f));
            Set(view, "closeButton", ui.Button("close"));
            Set(view, "playButton", ui.Button("play"));
            Set(view, "playText", ui.Text("play text", 540f));
            ui.Rect("play").gameObject.AddComponent<UIPulse>();

            var look = At("Loadout", safe, Pin.Middle, 872, 540, 280, 130);
            var face = Picture(Node("Face", look), FigmaScreen.Skin("ui_btn_teal_130"));
            face.type = Image.Type.Sliced;
            face.rectTransform.sizeDelta = new Vector2(316f, 170f);
            Label(At("Label", look, Pin.Middle, 0, 0, 230, 80), "LOADOUT", 48f).rectTransform.anchoredPosition = new Vector2(0f, 12f);
            Set(view, "lookButton", FigmaScreen.Button(look));
            var badge = Node("Badge", look);
            badge.anchoredPosition = new Vector2(128f, 58f);
            badge.sizeDelta = new Vector2(56f, 56f);
            Picture(badge, FigmaScreen.Skin("ui_badge")).preserveAspect = true;
            Set(view, "lookBadge", badge.gameObject);
            var banner = At("NewPart", safe, Pin.Middle, 211, 640, 756, 210);
            Picture(banner, FigmaScreen.Skin("ui_ribbon")).type = Image.Type.Sliced;
            var label = FigmaScreen.Copy(ui.Rect("title"), banner, "Label").GetComponent<TMP_Text>();
            label.text = "NEW PART!";
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            label.rectTransform.anchoredPosition = new Vector2(0f, 21f);
            label.rectTransform.sizeDelta = new Vector2(430f, 120f);
            FigmaScreen.Fit(label);
            banner.gameObject.SetActive(false);
            Set(view, "banner", banner.gameObject.AddComponent<NewPartBanner>());

            // The first card is the design; the others are its copies, made before anything is bound to it.
            var first = ui.Rect("card");
            CoinPrice(ui.Rect("card > buy"), ui.Rect("price"), 62.1f);
            var fireRate = Card(first, 1, "Fire Rate", "bolt");
            var armor = Card(first, 2, "Armor", "shield");
            var coins = Card(first, 3, "Coin Bonus", "coins");
            float full = ui.Rect("track_40").sizeDelta.x - 14f;
            Set(view, "rows", new Object[]
            {
                BindCard(first, 0, UpgradeType.Damage, full), BindCard(fireRate, 1, UpgradeType.FireRate, full),
                BindCard(armor, 2, UpgradeType.Armor, full), BindCard(coins, 3, UpgradeType.CoinBonus, full)
            });
            foreach (string part in new[] { "art car", "art pedestal" })
                Object.DestroyImmediate(ui.Rect(part).gameObject);
            view.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Behind everything else on the screen: a finger there turns the car on the lift.</summary>
        internal static void Turner(Transform view)
        {
            var area = Stretch("Turner", view);
            area.SetAsFirstSibling();
            Picture(area, null, true).color = Color.clear;
            area.gameObject.AddComponent<CarTurner>();
        }

        private static RectTransform Card(RectTransform first, int index, string name, string icon)
        {
            var card = FigmaScreen.Copy(first, first.parent, name);
            card.anchoredPosition -= new Vector2(0f, index * CardStep);
            card.Find("name").GetComponent<TMP_Text>().text = name;
            card.Find("art target").GetComponent<Image>().sprite = FigmaScreen.Icon(icon);
            return card;
        }

        private static UpgradeRow BindCard(RectTransform card, int index, UpgradeType type, float full)
        {
            Slide(card, new Vector2(1250, 0), 0.05f + index * 0.07f);
            var row = card.gameObject.AddComponent<UpgradeRow>();
            Set(row, "type", (int)type);
            Set(row, "levelText", card.Find("level").GetComponent<TMP_Text>());
            Set(row, "valueText", card.Find("value").GetComponent<TMP_Text>());

            var fill = (RectTransform)card.Find("fill_orange_26");
            Set(row, "progress", FigmaScreen.Bar((RectTransform)card.Find("track_40"), fill, full));
            Set(row, "progressFill", fill.GetComponent<Image>());
            Set(row, "buyingFill", FigmaScreen.Skin("ui_fill_orange_26"));
            Set(row, "maxedFill", FigmaScreen.Skin("ui_fill_green_26"));

            var buy = FigmaScreen.Button((RectTransform)card.Find("buy"));
            buy.transition = Selectable.Transition.SpriteSwap;
            Set(row, "buyButton", buy);
            Set(row, "costText", buy.transform.Find("Price/price").GetComponent<TMP_Text>());
            Set(row, "costIcon", buy.transform.Find("Price/Coin").gameObject);
            Set(row, "lockedSprite", FigmaScreen.Skin("ui_btn_off_136"));
            Set(row, "maxedSprite", FigmaScreen.Skin("ui_btn_yellow_136"));
            Set(row, "lockedStyle", FigmaText.Style(54f, 7f, "262b44", 5f, "262b44"));
            Set(row, "maxedStyle", FigmaText.Style(58f, 7f, "6b3d00", 5f, "6b3d00"));
            return row;
        }

        // The painted road, darkened so the content stands out.
        private static void Backdrop(Transform view, Color shade, float dim)
        {
            var road = Picture(Stretch("Road", view), ArtSprite("road"), true);
            var fitter = road.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = road.sprite.rect.width / road.sprite.rect.height;
            Shade(view, shade, dim);
        }
    }
}
