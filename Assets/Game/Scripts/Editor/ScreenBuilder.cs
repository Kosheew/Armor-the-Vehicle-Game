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
            var view = View<MainMenuScreen>("main_menu_screen", canvas, out var safe, "171B30", 0.15f);
            var ui = FigmaScreen.Build("menu_play", safe, node =>
                node.name == "play" || node.name == "nav bar" ? Pin.Bottom : node.name == "art car" ? Pin.Middle : Pin.Top);

            Set(view, "coinsText", ui.Text("coin plate > coins", 150f));
            Set(view, "coinsButton", ui.Button("coin plate > plus"));
            Slide(ui.Rect("coin plate"), new Vector2(-500, 0), 0.05f);
            Set(view, "settingsButton", ui.Button("settings"));
            Slide(ui.Rect("settings"), new Vector2(320, 0), 0.05f);
            Slide(ui.Rect("art logo"), new Vector2(0, 1100), 0f);
            Slide(ui.Rect("art car"), new Vector2(-1100, 0), 0.02f);

            Set(view, "dailyButton", ui.Button("daily"));
            Set(view, "dailyBadge", ui.Rect("daily > badge").gameObject);
            Slide(ui.Rect("daily"), new Vector2(560, 0), 0.14f);

            Set(view, "garageButton", ui.Button("nav bar > garage"));
            Slide(ui.Rect("nav bar"), new Vector2(0, -620), 0.1f);

            Set(view, "playButton", ui.Button("play"));
            Set(view, "levelText", ui.Text("play text", 520f));
            Set(view, "difficulty", Difficulty(ui, "tag", "tag_hard", "tag text", 250f, "ui_tag_hard", "ui_tag_super"));
            Slide(ui.Rect("play"), new Vector2(0, -620), 0.08f);
            ui.Rect("play").gameObject.AddComponent<UIPulse>();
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

        public static GarageScreen BuildGarage(Transform canvas, CarKit kit)
        {
            var view = View<GarageScreen>("garage_screen", canvas, out var safe, "05060F", 0.35f);
            var ui = FigmaScreen.Build("garage", safe, node => node.name == "card" || node.name == "play" ? Pin.Bottom :
                node.name == "art car" || node.name == "art pedestal" ? Pin.Middle : Pin.Top);

            Set(view, "coinsText", ui.Text("coins", 190f));
            Set(view, "closeButton", ui.Button("close"));
            Set(view, "playButton", ui.Button("play"));
            Set(view, "playText", ui.Text("play text", 540f));
            ui.Rect("play").gameObject.AddComponent<UIPulse>();

            var car = ui.Rect("art car");
            var preview = car.gameObject.AddComponent<GaragePreview>();
            Set(preview, "kit", kit);
            var banner = At("NewPart", safe, Pin.Middle, 211, 640, 756, 210);
            Picture(banner, FigmaScreen.Skin("ui_ribbon")).type = Image.Type.Sliced;
            var label = FigmaScreen.Copy(ui.Rect("title"), banner, "Label").GetComponent<TMP_Text>();
            label.text = "NEW PART!";
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            label.rectTransform.anchoredPosition = new Vector2(0f, 21f);
            label.rectTransform.sizeDelta = new Vector2(430f, 120f);
            FigmaScreen.Fit(label);
            banner.gameObject.SetActive(false);
            Set(preview, "banner", banner);
            Set(view, "preview", preview);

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
            view.gameObject.SetActive(false);
            return view;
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
            Slide(card, new Vector2(1250, 0), 0.5f + index * 0.07f);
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
