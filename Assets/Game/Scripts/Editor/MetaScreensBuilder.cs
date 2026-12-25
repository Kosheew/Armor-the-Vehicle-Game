using System;
using ArmorRush.Meta;
using ArmorRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// Builds the hub over the menu from the layouts of Tools/figma_layout. Places come from the Figma frames; what a frame
    /// does not have is marked in a comment.
    /// </summary>
    internal static class MetaScreensBuilder
    {
        public static MetaUI Build(Transform canvas, HubNav nav)
        {
            var root = UIKit.Stretch("Hub", canvas);
            var hub = root.gameObject.AddComponent<MetaUI>();
            UIKit.Set(hub, "nav", nav);
            UIKit.Set(hub, "shop", BuildShop(root));
            UIKit.Set(hub, "starter", BuildStarter(root));
            UIKit.Set(hub, "noAds", BuildNoAds(root));
            UIKit.Set(hub, "tasks", BuildTasks(root));
            UIKit.Set(hub, "wheel", ProgressScreensBuilder.BuildWheel(root));
            UIKit.Set(hub, "road", RoadMapBuilder.Build(root));
            UIKit.Set(hub, "ranks", ProgressScreensBuilder.BuildRanks(root));
            UIKit.Set(hub, "pass", ProgressScreensBuilder.BuildPass(root));
            UIKit.Set(hub, "odds", BuildOdds(root));
            UIKit.Set(hub, "runEvent", BuildEvent(root));
            UIKit.Set(hub, "overlay", BuildOverlay(root));
            UIKit.Set(hub, "sequence", RewardSequenceBuilder.Build(root));
            UIKit.Set(hub, "toast", BuildToast(root));
            return hub;
        }

        private static ShopScreen BuildShop(Transform hub)
        {
            var view = MetaKit.View<ShopScreen>("shop_screen", hub, false, out var panel);
            var s = FigmaScreen.Build("shop", panel, MetaKit.All(UIKit.Pin.Top));
            MetaKit.Cover(view, s.Rect("background"), s.Rect("backdrop"), s.Rect("backdrop dim"));
            MetaKit.Roof(s.Rect("header > shape"));
            // The plate and the cross stand on the header.
            UIKit.Set(view, "coinsText", s.Text("header > coin plate > 1 250", 180f));
            MetaKit.Close(view, s, "header > close");
            // The plus would open the shop that is already open.
            s.Rect("header > coin plate > plus").gameObject.SetActive(false);

            var starter = MetaKit.Card(s.Rect("starter bundle").gameObject, ShopConfig.StarterId,
                s.Button("starter bundle > button $ 2.99"), s.Text("starter bundle > button $ 2.99 > $ 2.99"));
            UIKit.Set(starter, "coinsText", MetaKit.Room(s.Text("starter bundle > reward 5000 > 5000"), 140f));
            UIKit.Set(starter, "chestsText", s.Text("starter bundle > reward x2 > x2"));
            // No fake discount and no day without ads: the offer is one honest price.
            s.Rect("starter bundle > badge -80%").gameObject.SetActive(false);
            s.Rect("starter bundle > reward 24h").gameObject.SetActive(false);
            UIKit.Set(view, "starterCard", starter);
            UIKit.Set(view, "starterOdds", Info(s, "starter bundle > reward 24h", "header > coin plate > plus"));
            UIKit.Set(view, "starterTime", MetaKit.Room(s.Text("starter bundle > tag ONE TIME ONLY > ONE TIME ONLY"), 290f));

            var rest = UIKit.Stretch("Rest", panel);
            foreach (string part in new[] { "no ads", "free coins", "COINS", "pack 2 000", "pack 12 000", "pack 30 000", "shape#3",
                         "shape#4", "shape#5", "art chestPink", "WEEKEND DEAL", "art lock", "SOON" })
                s.Rect(part).SetParent(rest, false);
            UIKit.Set(view, "rest", rest);
            UIKit.Set(view, "starterHeight", 502f);

            // The heading stood tight against the tags of the packs, and BEST VALUE was wider than its tag.
            foreach (string pack in new[] { "pack 2 000", "pack 12 000", "pack 30 000" }) MetaKit.Raise(s.Rect(pack), -42f);
            foreach (string plate in new[] { "plate shape", "plate shape#1" })
            {
                var tag = s.Rect($"pack 30 000 > tag BEST VALUE > {plate}");
                tag.sizeDelta = new Vector2(284f, tag.sizeDelta.y);
            }

            MetaKit.Tile(s.Rect("no ads > art noAds"), 170f);
            UIKit.Set(view, "noAdsCard", MetaKit.Card(s.Rect("no ads").gameObject, ShopConfig.NoAdsId,
                s.Button("no ads > button $ 4.99"), s.Text("no ads > button $ 4.99 > $ 4.99")));
            // The game has no banner, so it does not promise to remove one.
            var promise = MetaKit.Large(s.Text("no ads > No banner or pop-up ads Reward videos stay optional", 470f), 34f);
            promise.enableAutoSizing = false;
            promise.text = "No more pop-up ads\nReward videos stay optional";
            UIKit.Set(view, "packs", new UnityEngine.Object[]
            {
                Pack(s, "pack 2 000", "2 000", "$ 0.99", "coins_small"),
                Pack(s, "pack 12 000", "12 000", "$ 4.99", "coins_medium"),
                Pack(s, "pack 30 000", "30 000", "$ 9.99", "coins_large")
            });

            UIKit.Set(view, "freeButton", s.Button("free coins > button WATCH"));
            s.Rect("free coins > button WATCH > play video").anchoredPosition += new Vector2(-14f, 0f);
            UIKit.Set(view, "freeText", s.Text("free coins > FREE +100", 460f));
            s.Rect("free coins > FREE +100").anchoredPosition += new Vector2(0f, 14f);
            // The count of videos left is not in the frame: the sub line of the No Ads card in its place.
            var left = FigmaScreen.Copy(s.Rect("no ads > No banner or pop-up ads Reward videos stay optional"),
                s.Rect("free coins"), "Left").GetComponent<TMP_Text>();
            MetaKit.Large(left, 38f);
            left.rectTransform.anchoredPosition = s.Rect("free coins > FREE +100").anchoredPosition + new Vector2(0f, -58f);
            left.rectTransform.sizeDelta = new Vector2(460f, 44f);
            UIKit.Set(view, "freeLeftText", left);
            return view;
        }

        // The "i" in place of a reward tile that the real pack does not have.
        private static Button Info(FigmaScreen s, string tile, string plus)
        {
            var place = s.Rect(tile);
            var info = FigmaScreen.Copy(s.Rect(plus), place.parent, "info");
            info.gameObject.SetActive(true);
            info.anchoredPosition = place.anchoredPosition + new Vector2(-30f, 0f);
            info.GetComponentInChildren<TMP_Text>().text = "i";
            return FigmaScreen.Button(info);
        }

        private static ShopCard Pack(FigmaScreen s, string path, string amount, string price, string product)
        {
            var card = MetaKit.Card(s.Rect(path).gameObject, product, s.Button($"{path} > button {price}"),
                s.Text($"{path} > button {price} > {price}"));
            UIKit.Set(card, "coinsText", MetaKit.Room(s.Text($"{path} > {amount}"), 270f));
            return card;
        }

        private static StarterPopup BuildStarter(Transform hub)
        {
            var view = MetaKit.View<StarterPopup>("starter_offer_popup", hub, true, out var panel);
            // The menu stays behind the popup; the discount and the struck price were samples.
            var s = FigmaScreen.Build("starter", panel,
                MetaKit.All(UIKit.Pin.Middle, "background", "badge -80%", "$ 14.99", "shape"));
            MetaKit.Cover(view, s.Rect("dim"));
            MetaKit.Close(view, s, "popup STARTER PACK > close");
            s.Rect("art rays").gameObject.AddComponent<UISpin>();

            var card = MetaKit.Card(panel.gameObject, ShopConfig.StarterId, s.Button("button $ 2.99"),
                s.Text("button $ 2.99 > $ 2.99"));
            s.Rect("button $ 2.99").gameObject.AddComponent<UIPulse>();
            UIKit.Set(card, "coinsText", MetaKit.Room(s.Text("reward 5000 > 5000"), 170f));
            UIKit.Set(card, "chestsText", s.Text("reward x2 > x2"));
            UIKit.Set(view, "card", card);
            UIKit.Set(view, "timeText", s.Text("tag ENDS IN 23:59:10 > ENDS IN 23:59:10", 400f));

            var shop = FigmaScreen.Build("shop", panel, node => node.name == "header" ? UIKit.Pin.Middle : (UIKit.Pin?)null);
            UIKit.Set(view, "oddsButton", Borrow(shop, panel, 880f, 1484f));
            return view;
        }

        // Takes the plus of the shop's coin plate as the "i" of a popup, which has no such part.
        private static Button Borrow(FigmaScreen shop, Transform panel, float x, float y)
        {
            var info = shop.Rect("header > coin plate > plus");
            info.SetParent(panel, false);
            info.anchorMin = info.anchorMax = new Vector2(0.5f, 0.5f);
            MetaKit.Place(info, x, y);
            info.name = "info";
            info.GetComponentInChildren<TMP_Text>().text = "i";
            UnityEngine.Object.DestroyImmediate(shop.Rect("header").gameObject);
            return FigmaScreen.Button(info);
        }

        private static NoAdsPopup BuildNoAds(Transform hub)
        {
            var view = MetaKit.View<NoAdsPopup>("no_ads_popup", hub, true, out var panel);
            var s = FigmaScreen.Build("noads", panel, MetaKit.All(UIKit.Pin.Middle, "background"));
            MetaKit.Cover(view, s.Rect("dim"));
            MetaKit.Close(view, s, "popup REMOVE ADS > close");
            s.Rect("art rays").gameObject.AddComponent<UISpin>();
            // The game shows no banners, so the second line says what else is true.
            s.Text("No banner ads > No banner ads", 640f).text = "One payment, forever";
            s.Image("No banner ads > art noBanner").sprite = FigmaScreen.Icon("check");

            UIKit.Set(view, "card", MetaKit.Card(panel.gameObject, ShopConfig.NoAdsId, s.Button("button $ 4.99"),
                s.Text("button $ 4.99 > $ 4.99")));
            RaiseRows(s);
            var restore = Footer(s, 620f);
            restore.raycastTarget = true;
            var button = restore.gameObject.AddComponent<Button>();
            button.targetGraphic = restore;
            restore.gameObject.AddComponent<ButtonFeedback>();
            UIKit.Set(view, "restoreButton", button);
            return view;
        }

        // In the frame the last line stands on the hazard strip, left of the middle: everything above it moves up a little.
        private static void RaiseRows(FigmaScreen s)
        {
            MetaKit.Raise(s.Rect("No pop-up ads"), 16f);
            MetaKit.Raise(s.Rect("No banner ads"), 30f);
            MetaKit.Raise(s.Rect("Reward videos stay optional"), 44f);
            MetaKit.Raise(s.Rect("button $ 4.99"), 66f);
        }

        private static TMP_Text Footer(FigmaScreen s, float width)
        {
            var label = MetaKit.Room(s.Text("Restore purchases"), width);
            label.alignment = TextAlignmentOptions.Center;
            MetaKit.Place(label.rectTransform, (UIKit.Width - width) / 2f, 1898f - label.rectTransform.sizeDelta.y / 2f);
            return label;
        }

        // The frames have no popup of an event: it is the plate of NO ADS with other words.
        private static RunEventPopup BuildEvent(Transform hub)
        {
            var view = MetaKit.View<RunEventPopup>("run_event_popup", hub, true, out var panel);
            var s = FigmaScreen.Build("noads", panel, MetaKit.All(UIKit.Pin.Middle, "background"));
            MetaKit.Cover(view, s.Rect("dim"));
            MetaKit.Close(view, s, "popup REMOVE ADS > close");
            s.Rect("art rays").gameObject.AddComponent<UISpin>();

            UIKit.Set(view, "title", s.Text("popup REMOVE ADS > title plate > REMOVE ADS", 547f));
            UIKit.Set(view, "art", s.Image("art noAds"));
            UIKit.Set(view, "dailyArt", FigmaScreen.Icon("target"));
            UIKit.Set(view, "rushArt", FigmaScreen.Icon("skull"));
            s.Image("No pop-up ads > art noAds").sprite = FigmaScreen.Icon("road");
            UIKit.Set(view, "road", s.Text("No pop-up ads > No pop-up ads", 640f));
            UIKit.Set(view, "ruleIcon", s.Image("No banner ads > art noBanner"));
            UIKit.Set(view, "rule", s.Text("No banner ads > No banner ads", 640f));
            UIKit.Set(view, "prizeIcon", s.Image("Reward videos stay optional > art playAd"));
            UIKit.Set(view, "chestIcon", FigmaScreen.Icon("chestGold"));
            UIKit.Set(view, "paintIcon", FigmaScreen.Icon("gift"));
            UIKit.Set(view, "prize", s.Text("Reward videos stay optional > Reward videos stay optional", 640f));
            s.Text("button $ 4.99 > $ 4.99").text = "PLAY";
            UIKit.Set(view, "playButton", s.Button("button $ 4.99"));
            RaiseRows(s);
            UIKit.Set(view, "timer", Footer(s, 800f));
            return view;
        }

        private static DailyTasksPopup BuildTasks(Transform hub)
        {
            var view = MetaKit.View<DailyTasksPopup>("daily_tasks_popup", hub, true, out var panel);
            var s = FigmaScreen.Build("tasks", panel,
                MetaKit.All(UIKit.Pin.Middle, "background", "Upgrade your car", "Watch 2 reward videos"));
            MetaKit.Cover(view, s.Rect("dim"));
            MetaKit.Close(view, s, "popup DAILY TASKS > close");

            // The first card has the claim button, the second one the reward: one template gets both.
            const string card = "Destroy 100 zombies";
            var tile = s.Rect("Win 3 battles > reward 5");
            tile.SetParent(s.Rect(card), false);
            var done = UIKit.Node("Done", s.Rect(card));
            done.anchorMin = done.anchorMax = new Vector2(0.5f, 1f);
            done.sizeDelta = new Vector2(96f, 96f);
            done.anchoredPosition = tile.anchoredPosition + new Vector2(56f, 50f);
            UIKit.Picture(done, FigmaScreen.Icon("check"));

            var first = s.Rect(card).gameObject.AddComponent<DailyTaskCard>();
            UIKit.Set(first, "icon", s.Image($"{card} > art skull"));
            UIKit.Set(first, "title", s.Text($"{card} > Destroy 100 zombies", 470f));
            UIKit.Set(first, "bar", s.Bar($"{card} > progress > plate shape", $"{card} > progress > plate shape#1"));
            UIKit.Set(first, "progressText", MetaKit.Room(MetaKit.Large(s.Text($"{card} > progress > 100 / 100"), 40f), 400f));
            var points = MetaKit.Large(s.Text($"{card} > +20 pts"), 40f);
            points.color = UIKit.Hex("1c2440"); // the grey of the frame was lost on the pale card
            UIKit.Set(first, "pointsText", s.Text($"{card} > +20 pts", 440f));
            var claim = s.Button($"{card} > button CLAIM");
            claim.gameObject.AddComponent<UIPulse>();
            UIKit.Set(first, "claimButton", claim);
            UIKit.Set(first, "reward", tile.gameObject);
            UIKit.Set(first, "rewardText", MetaKit.Room(tile.GetComponentInChildren<TMP_Text>(), 130f));
            UIKit.Set(first, "doneMark", done.gameObject);

            var cards = new UnityEngine.Object[4];
            cards[0] = first;
            for (int i = 1; i < cards.Length; i++)
            {
                var copy = FigmaScreen.Copy(s.Rect(card), panel, i < 3 ? $"task {i + 1}" : "all tasks");
                copy.anchoredPosition += new Vector2(0f, -260f * i);
                cards[i] = copy.GetComponent<DailyTaskCard>();
            }
            UnityEngine.Object.DestroyImmediate(s.Rect("Win 3 battles").gameObject);
            UIKit.Set(view, "cards", new[] { cards[0], cards[1], cards[2] });
            UIKit.Set(view, "bonusCard", cards[3]);
            ((DailyTaskCard)cards[3]).transform.Find("art skull").GetComponent<Image>().sprite = FigmaScreen.Icon("gift");

            UIKit.Set(view, "resetText", MetaKit.Room(MetaKit.Large(s.Text("tag RESET IN 08:12 > RESET IN 08:12"), 40f), 306f));
            UIKit.Set(view, "bar", s.Bar("progress > plate shape", "progress > plate shape#1"));
            UIKit.Set(view, "barText", MetaKit.Room(MetaKit.Large(s.Text("progress > 40 / 100 pts"), 42f), 500f));
            // The gold chest of the frame would promise a chest; the full set pays coins.
            s.Image("art chestGold").sprite = FigmaScreen.Icon("coins");
            var second = FigmaScreen.Copy(s.Rect("art check"), panel, "check 2");
            MetaKit.Place(second, 665f, 710f);
            var third = FigmaScreen.Copy(s.Rect("art check"), panel, "check 3");
            MetaKit.Place(third, 940f, 710f);
            UIKit.Set(view, "marks", new UnityEngine.Object[] { s.Rect("art check").gameObject, second.gameObject, third.gameObject });

            // In the order of DailyTaskKind.
            string[] icons = { "skull", "trophy", "target", "bolt", "wrench", "crown", "shield", "wheel", "coins" };
            if (icons.Length != Enum.GetValues(typeof(DailyTaskKind)).Length) throw new InvalidOperationException("A task has no icon");
            UIKit.Set(view, "icons", Array.ConvertAll(icons, name => (UnityEngine.Object)FigmaScreen.Icon(name)));
            return view;
        }

        // There is no frame for the odds: the popup and the rows of REMOVE ADS with other words.
        private static ChestOddsPopup BuildOdds(Transform hub)
        {
            var view = MetaKit.View<ChestOddsPopup>("chest_odds_popup", hub, true, out var panel);
            var s = FigmaScreen.Build("noads", panel, node => node.name == "background" || node.name == "button $ 4.99" ||
                node.name == "No banner ads" || node.name == "Reward videos stay optional" ? (UIKit.Pin?)null : UIKit.Pin.Middle);
            MetaKit.Cover(view, s.Rect("dim"));
            MetaKit.Close(view, s, "popup REMOVE ADS > close");
            s.Text("popup REMOVE ADS > title plate > REMOVE ADS").text = "WIN CHEST";
            s.Rect("art rays").gameObject.AddComponent<UISpin>();
            s.Image("art noAds").sprite = FigmaScreen.Icon("chestGold");

            const string row = "No pop-up ads";
            MetaKit.Raise(s.Rect(row), 16f);
            s.Image($"{row} > art noAds").sprite = FigmaScreen.Icon("coins");
            var coins = s.Text($"{row} > No pop-up ads", 400f);
            var chance = FigmaScreen.Copy(coins.rectTransform, s.Rect(row), "chance").GetComponent<TMP_Text>();
            chance.alignment = TextAlignmentOptions.Right;
            chance.rectTransform.sizeDelta = new Vector2(220f, coins.rectTransform.sizeDelta.y);
            chance.rectTransform.anchoredPosition = new Vector2(290f, coins.rectTransform.anchoredPosition.y);

            var coinTexts = new UnityEngine.Object[] { coins, null, null, null, null };
            var chanceTexts = new UnityEngine.Object[] { chance, null, null, null, null };
            for (int i = 1; i < coinTexts.Length; i++)
            {
                var copy = FigmaScreen.Copy(s.Rect(row), panel, $"row {i + 1}");
                copy.anchoredPosition += new Vector2(0f, -122f * i);
                coinTexts[i] = copy.Find("No pop-up ads").GetComponent<TMP_Text>();
                chanceTexts[i] = copy.Find("chance").GetComponent<TMP_Text>();
            }
            UIKit.Set(view, "coinTexts", coinTexts);
            UIKit.Set(view, "chanceTexts", chanceTexts);
            UIKit.Set(view, "hintText", Footer(s, 800f));
            return view;
        }

        private static RewardOverlay BuildOverlay(Transform hub)
        {
            var view = MetaKit.View<RewardOverlay>("chest_reward_overlay", hub, false, out var panel);
            // Nothing here can be doubled: the button for the video stays out.
            var s = FigmaScreen.Build("overlay", panel, MetaKit.All(UIKit.Pin.Middle, "button CLAIM X2"));
            MetaKit.Cover(view, s.Rect("background"), s.Rect("backdrop"), s.Rect("backdrop dim"));
            s.Rect("art rays").gameObject.AddComponent<UISpin>();
            for (int i = 0; i < 5; i++) s.Rect($"art sparkle#{i}").gameObject.AddComponent<UIPulse>();

            UIKit.Set(view, "title", MetaKit.Room(s.Text("title plate > REWARDS!"), 610f));
            var coins = s.Rect("reward +450");
            MetaKit.Room(s.Text("reward +450 > +450"), 230f);
            var chests = FigmaScreen.Copy(coins, panel, "reward chest");
            chests.Find("art coins").GetComponent<Image>().sprite = FigmaScreen.Icon("chestGold");
            UIKit.Set(view, "coins", coins.gameObject);
            UIKit.Set(view, "coinsAmount", coins.GetComponentInChildren<TMP_Text>());
            UIKit.Set(view, "chests", chests.gameObject);
            UIKit.Set(view, "chestsAmount", chests.GetComponentInChildren<TMP_Text>());
            UIKit.Set(view, "claimButton", s.Button("button CLAIM"));
            return view;
        }

        // A line over everything, not in the frames: a plate of the REMOVE ADS rows.
        private static Toast BuildToast(Transform hub)
        {
            var root = UIKit.Stretch("Toast", hub);
            var toast = root.gameObject.AddComponent<Toast>();
            var group = root.GetComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            var place = MetaKit.Put("Place", root, 150f, 1160f, 879f, 118f);
            var panel = UIKit.Stretch("Panel", place);
            UIKit.Picture(panel, FigmaScreen.Skin("noads_plate_shape_3"));
            var s = FigmaScreen.Build("noads", panel, node => node.name == "Restore purchases" ? UIKit.Pin.Middle : (UIKit.Pin?)null);
            var label = MetaKit.Room(s.Text("Restore purchases"), 800f);
            label.rectTransform.anchoredPosition = Vector2.zero;
            UIKit.Set(toast, "panel", panel);
            UIKit.Set(toast, "label", label);
            root.gameObject.SetActive(false);
            return toast;
        }
    }
}
