using ArmorRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.EditorTools
{
    /// <summary>The entries of the hub on the main menu: the bar at the bottom, the side tiles and the win chest.</summary>
    internal static class HubNavBuilder
    {
        private static readonly string[] Left = { "coin plate", "entry NO ADS", "entry OFFER", "entry TASKS" };
        private static readonly string[] Right = { "round wrench", "entry DAILY", "entry SPIN" };

        public static HubNav Build(MainMenuScreen menu, Transform parent)
        {
            var root = UIKit.Stretch("HubNav", parent);
            root.gameObject.AddComponent<SafeArea>();
            var nav = root.gameObject.AddComponent<HubNav>();
            var s = FigmaScreen.Build("menu", root, node =>
                node.name == "win chest" || node.name == "play" || node.name == "nav bar" ? UIKit.Pin.Bottom : UIKit.Pin.Top);
            foreach (string part in Left) Slide(s.Rect(part), new Vector2(-560f, 0f), 0.08f);
            foreach (string part in Right) Slide(s.Rect(part), new Vector2(560f, 0f), 0.08f);

            // Copies first, while the parts are still plain pictures.
            // The menu frame has no way to the season pass: a copy of the daily tile closes the right column.
            var pass = FigmaScreen.Copy(s.Rect("entry DAILY"), root, "entry PASS");
            MetaKit.Place(pass, 931f, 900f);
            pass.Find("art calendar").GetComponent<Image>().sprite = FigmaScreen.Icon("crown");
            pass.Find("DAILY").GetComponent<TMP_Text>().text = "PASS";
            // The frame knows no events either: they close the bottom of the two columns.
            var dailyRun = FigmaScreen.Copy(s.Rect("entry DAILY"), root, "entry DAILY RUN");
            MetaKit.Place(dailyRun, 931f, 1160f);
            dailyRun.Find("art calendar").GetComponent<Image>().sprite = FigmaScreen.Icon("target");
            dailyRun.Find("DAILY").GetComponent<TMP_Text>().text = "DAILY RUN";
            var bossRush = FigmaScreen.Copy(s.Rect("entry DAILY"), root, "entry BOSS RUSH");
            MetaKit.Place(bossRush, 21f, 1160f);
            // The copy comes from the right column and would leave through the car.
            UIKit.Set(bossRush.GetComponent<UISlideIn>(), "offset", new Vector2(-560f, 0f));
            bossRush.Find("art calendar").GetComponent<Image>().sprite = FigmaScreen.Icon("skull");
            bossRush.Find("DAILY").GetComponent<TMP_Text>().text = "BOSS RUSH";
            // The odds have to be a tap away from the chest; the frame does not show how, so it is a small "i" on the plate.
            var info = FigmaScreen.Copy(s.Rect("coin plate > plus"), s.Rect("win chest"), "info");
            info.anchoredPosition = s.Rect("win chest > WIN CHEST").anchoredPosition + new Vector2(425f, 4f);
            info.localScale = Vector3.one * 0.8f;
            info.GetComponentInChildren<TMP_Text>().text = "i";

            UIKit.Set(menu, "coinsText", s.Text("coin plate > 1 250", 180f));
            UIKit.Set(nav, "plusButton", s.Button("coin plate > plus"));
            UIKit.Set(menu, "settingsButton", s.Button("round wrench"));
            UIKit.Set(nav, "noAds", Entry(s.Rect("entry NO ADS"), "art noAds", "NO ADS"));
            UIKit.Set(nav, "offer", Entry(s.Rect("entry OFFER"), "art chestRed", "OFFER"));
            UIKit.Set(nav, "tasks", Entry(s.Rect("entry TASKS"), "art tasks", "TASKS"));
            UIKit.Set(nav, "daily", Entry(s.Rect("entry DAILY"), "art calendar", "DAILY"));
            UIKit.Set(nav, "spin", Entry(s.Rect("entry SPIN"), "art wheel", "SPIN"));
            UIKit.Set(nav, "pass", Entry(pass, "art calendar", "DAILY"));
            UIKit.Set(nav, "dailyRun", Entry(dailyRun, "art calendar", "DAILY"));
            UIKit.Set(nav, "bossRush", Entry(bossRush, "art calendar", "DAILY"));
            UIKit.Set(nav, "oddsButton", FigmaScreen.Button(info));

            MetaKit.Tile(s.Rect("entry NO ADS > art noAds"), 146f);

            BuildChest(s, nav);
            BuildPlay(s, menu);
            BuildBar(s, nav);
            return nav;
        }

        private static HubButton Entry(RectTransform rect, string art, string label)
        {
            var text = MetaKit.Room(MetaKit.Large(rect.Find(label).GetComponent<TMP_Text>(), 38f), 206f);
            var badge = rect.Find("badge");
            var icon = rect.Find(art).GetComponent<Image>();
            var entry = Make(rect, text, icon, 64f);
            if (badge == null) return entry;

            badge.SetAsLastSibling();
            badge.gameObject.AddComponent<UIPulse>();
            UIKit.Set(entry, "badge", badge.gameObject);
            UIKit.Set(entry, "badgeText", MetaKit.Room(badge.GetComponentInChildren<TMP_Text>(), 56f));
            return entry;
        }

        private static HubButton Make(RectTransform rect, TMP_Text label, Image icon, float lockSize)
        {
            var entry = rect.gameObject.AddComponent<HubButton>();
            UIKit.Set(entry, "button", FigmaScreen.Button(rect));
            UIKit.Set(entry, "label", label);
            UIKit.Set(entry, "icon", icon);

            var place = UIKit.Node("lock", rect);
            place.anchorMin = place.anchorMax = icon.rectTransform.anchorMin;
            place.sizeDelta = new Vector2(lockSize, lockSize);
            place.anchoredPosition = icon.rectTransform.anchoredPosition;
            UIKit.Picture(place, FigmaScreen.Icon("lock")).preserveAspect = true;
            place.gameObject.SetActive(false);
            UIKit.Set(entry, "lockIcon", place.gameObject);
            return entry;
        }

        private static void BuildChest(FigmaScreen s, HubNav nav)
        {
            var chest = s.Rect("win chest");
            Slide(chest, new Vector2(0f, -1100f), 0.04f);
            UIKit.Set(nav, "chestButton", s.Button("win chest"));
            UIKit.Set(nav, "chestBar", s.Bar("win chest > progress > plate shape", "win chest > progress > plate shape#1"));
            UIKit.Set(nav, "chestText", MetaKit.Room(MetaKit.Large(s.Text("win chest > progress > 3 / 5"), 44f), 440f));

            var pulse = s.Rect("win chest > art chestGold").gameObject.AddComponent<UIPulse>();
            UIKit.Set(pulse, "amount", 0.08f);
            UIKit.Set(nav, "chestPulse", pulse);
            var badge = FigmaScreen.Copy(s.Rect("entry DAILY > badge"), chest, "badge");
            badge.anchoredPosition = s.Rect("win chest > art chestGold").anchoredPosition + new Vector2(70f, 60f);
            UIKit.Set(nav, "chestBadge", badge.gameObject);
            UIKit.Set(nav, "chestBadgeText", badge.GetComponentInChildren<TMP_Text>());
        }

        private static void BuildPlay(FigmaScreen s, MainMenuScreen menu)
        {
            var play = s.Rect("play");
            Slide(play, new Vector2(0f, -900f), 0.08f);
            play.gameObject.AddComponent<UIPulse>();
            UIKit.Set(menu, "levelText", s.Text("play > LEVEL 12", 400f));

            var tag = s.Rect("play > tag HARD");
            var badge = tag.gameObject.AddComponent<DifficultyBadge>();
            UIKit.Set(badge, "background", s.Image("play > tag HARD > plate shape#1"));
            UIKit.Set(badge, "label", MetaKit.Room(s.Text("play > tag HARD > HARD"), 270f));
            UIKit.Set(badge, "hard", FigmaScreen.Skin("menu_plate_shape_6"));
            UIKit.Set(badge, "superHard", FigmaScreen.Skin("pass_plate_shape_7"));
            UIKit.Set(menu, "difficulty", badge);
            UIKit.Set(menu, "playButton", s.Button("play"));
        }

        private static void BuildBar(FigmaScreen s, HubNav nav)
        {
            var bar = s.Rect("nav bar");
            Slide(bar, new Vector2(0f, -700f), 0f);
            // The bar goes on to the edge of a screen with a home line.
            var under = FigmaScreen.Copy(s.Rect("nav bar > shape"), bar, "Under");
            under.SetAsFirstSibling();
            under.anchoredPosition -= new Vector2(0f, 300f);

            UIKit.Set(nav, "shopTab", Tab(s, "SHOP", "art cart", "SHOP"));
            UIKit.Set(nav, "garageTab", Tab(s, "GARAGE", "art car", "GARAGE"));
            UIKit.Set(nav, "homeTab", Tab(s, "BATTLE", "art swords", "HOME"));
            UIKit.Set(nav, "roadTab", Tab(s, "ROAD", "art map", "ROAD"));
            UIKit.Set(nav, "ranksTab", Tab(s, "RANKS", "art trophy", "RANKS"));
        }

        private static HubButton Tab(FigmaScreen s, string tab, string art, string label)
        {
            string path = $"nav bar > tab {tab}";
            var icon = s.Image($"{path} > {art}");
            var text = MetaKit.Room(s.Text($"{path} > {label}"), 170f);
            var entry = Make(s.Rect(path), text, icon, 60f);

            var badge = FigmaScreen.Copy(s.Rect("entry DAILY > badge"), s.Rect(path), "badge");
            badge.anchoredPosition = icon.rectTransform.anchoredPosition + new Vector2(56f, 48f);
            badge.gameObject.SetActive(false);
            UIKit.Set(entry, "badge", badge.gameObject);
            UIKit.Set(entry, "badgeText", badge.GetComponentInChildren<TMP_Text>());

            // The whole width of the tab catches the finger, not only the picture.
            var touch = UIKit.Node("Touch", s.Rect(path));
            touch.SetAsFirstSibling();
            touch.anchorMin = touch.anchorMax = icon.rectTransform.anchorMin;
            touch.sizeDelta = new Vector2(180f, 220f);
            touch.anchoredPosition = icon.rectTransform.anchoredPosition - new Vector2(0f, 30f);
            UIKit.Picture(touch, null, true).color = Color.clear;
            return entry;
        }

        private static void Slide(RectTransform part, Vector2 offset, float delay)
        {
            var slide = part.gameObject.AddComponent<UISlideIn>();
            UIKit.Set(slide, "offset", offset);
            UIKit.Set(slide, "delay", delay);
        }
    }
}
