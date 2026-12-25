using ArmorRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.EditorTools
{
    /// <summary>Builds the wheel, the league and the season pass from their Figma layouts.</summary>
    internal static class ProgressScreensBuilder
    {
        private const float PassRowStep = 250f;
        private const int PassTiers = 30;

        public static WheelScreen BuildWheel(Transform hub)
        {
            var view = MetaKit.View<WheelScreen>("lucky_wheel_screen", hub, false, out var panel);
            var s = FigmaScreen.Build("wheel", panel, node =>
                node.y < 600f ? UIKit.Pin.Top : node.y >= 1800f ? UIKit.Pin.Bottom : UIKit.Pin.Middle);
            MetaKit.Cover(view, s.Rect("background"), s.Rect("backdrop"), s.Rect("backdrop dim"));
            MetaKit.Coins(view, s, false);
            MetaKit.Close(view, s);
            s.Rect("art rays").gameObject.AddComponent<UISpin>();

            var place = MetaKit.Put("Wheel", panel, 89f, 720f, 1000f, 1000f);
            place.SetSiblingIndex(s.Rect("art bigWheel").GetSiblingIndex());
            UIKit.Set(view, "dial", Dial(s, place, 310f, 0f));
            UIKit.Set(view, "pointer", TopPivot(s.Rect("art pointer")));
            UIKit.Set(view, "ruleText", s.Text("1 free spin every day", 900f));
            UIKit.Set(view, "spinButton", s.Button("button SPIN FREE"));
            UIKit.Set(view, "againButton", s.Button("button SPIN AGAIN"));
            UIKit.Set(view, "leftText", MetaKit.Room(MetaKit.Large(s.Text("button SPIN AGAIN > 3 left today"), 42f), 360f));
            UIKit.Set(view, "nextText", s.Text("Next free spin in 08:12:40"));
            return view;
        }

        /// <summary>Puts the disc, its prizes and the hub of a wheel layout around the middle of the parent.</summary>
        public static WheelDial Dial(FigmaScreen s, RectTransform parent, float radius, float iconSize)
        {
            var disc = Centre(s.Rect("art bigWheel"), parent, 0f);
            var prizes = new Object[8];
            var icons = new Object[8];
            var amounts = new Object[8];
            for (int i = 0; i < prizes.Length; i++)
            {
                var prize = Centre(s.Rect($"prize {i + 1}"), parent, 0f);
                var icon = prize.GetComponentInChildren<Image>();
                if (iconSize > 0f) icon.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
                prizes[i] = prize;
                icons[i] = icon;
                amounts[i] = prize.GetComponentInChildren<TMP_Text>();
            }
            Centre(s.Rect("ellipse"), parent, -10f);
            Centre(s.Rect("ellipse#1"), parent, 0f);
            Centre(s.Rect("art star"), parent, 0f);

            var dial = parent.gameObject.AddComponent<WheelDial>();
            UIKit.Set(dial, "disc", disc);
            UIKit.Set(dial, "radius", radius);
            UIKit.Set(dial, "prizes", prizes);
            UIKit.Set(dial, "icons", icons);
            UIKit.Set(dial, "amounts", amounts);
            UIKit.Set(dial, "coins", FigmaScreen.Icon("coins"));
            // Segments 3, 5 and 8 hold the chests of the frame: blue, gold and red.
            UIKit.Set(dial, "chests", new Object[]
            {
                FigmaScreen.Icon("chestBlue"), FigmaScreen.Icon("chestBlue"), FigmaScreen.Icon("chestGold"), FigmaScreen.Icon("chestRed")
            });
            dial.Turn(0f);
            return dial;
        }

        private static RectTransform Centre(RectTransform rect, Transform parent, float y)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            return rect;
        }

        // The pointer swings around its upper end.
        private static RectTransform TopPivot(RectTransform rect)
        {
            rect.pivot = new Vector2(0.5f, 0.8f);
            rect.anchoredPosition += new Vector2(0f, rect.sizeDelta.y * 0.3f);
            return rect;
        }

        public static RanksScreen BuildRanks(Transform hub)
        {
            var view = MetaKit.View<RanksScreen>("leaderboard_screen", hub, false, out var panel);
            var s = FigmaScreen.Build("ranks", panel, node => node.y < 500f && node.name != "art rays" ? UIKit.Pin.Top
                : node.name == "button PLAY" ? UIKit.Pin.Bottom : UIKit.Pin.Middle);
            MetaKit.Cover(view, s.Rect("background"), s.Rect("backdrop"), s.Rect("backdrop dim"));
            MetaKit.Roof(s.Rect("header > shape"));
            UIKit.Set(view, "coinsText", s.Text("header > coin plate > 1 250", 180f));
            UIKit.Set(view, "plusButton", s.Button("header > coin plate > plus"));
            MetaKit.Close(view, s, "header > close");
            s.Rect("art rays").gameObject.AddComponent<UISpin>();

            UIKit.Set(view, "title", s.Text("header > WEEKLY LEAGUE", 900f));
            UIKit.Set(view, "endsText", MetaKit.Room(MetaKit.Large(s.Text("tag ENDS IN 2d 14h > ENDS IN 2d 14h"), 42f), 364f));
            // The line changes its width in the game and would cover the arrow.
            s.Rect("promotion line > icon arrowDown").gameObject.SetActive(false);
            MetaKit.Large(s.Text("promotion line > Top 10 move to Gold League"), 44f);
            UIKit.Set(view, "nextText", s.Text("promotion line > Top 10 move to Gold League", 780f));
            UIKit.Set(view, "podium", new Object[]
            {
                Podium(s, "podium 1", "art avatar3", "Max_UA"),
                Podium(s, "podium 2", "art avatar1", "Mila"),
                Podium(s, "podium 3", "art avatar4", "Taras")
            });
            UIKit.Set(view, "rows", new Object[]
            {
                Row(s, 4, "art avatar1", "Sofi", "870"),
                Row(s, 5, "art avatar2", "RoadKing", "815"),
                Row(s, 6, "art avatar3", "Olena", "760"),
                Row(s, 7, "art avatar4", "You", "702"),
                Row(s, 8, "art avatar1", "Andrew", "655")
            });
            // The last face is the player's, as in the frame.
            UIKit.Set(view, "avatars", new Object[]
            {
                FigmaScreen.Icon("avatar1"), FigmaScreen.Icon("avatar2"), FigmaScreen.Icon("avatar3"), FigmaScreen.Icon("avatar4")
            });
            UIKit.Set(view, "playButton", s.Button("button PLAY"));
            return view;
        }

        private static LeagueCard Podium(FigmaScreen s, string path, string avatar, string player)
        {
            var card = s.Rect(path).gameObject.AddComponent<LeagueCard>();
            UIKit.Set(card, "avatar", s.Image($"{path} > {avatar}"));
            UIKit.Set(card, "nameText", MetaKit.Room(s.Text($"{path} > {player}"), 260f));
            return card;
        }

        private static LeagueCard Row(FigmaScreen s, int place, string avatar, string player, string points)
        {
            string path = $"rank {place}";
            var card = s.Rect(path).gameObject.AddComponent<LeagueCard>();
            UIKit.Set(card, "avatar", s.Image($"{path} > {avatar}"));
            UIKit.Set(card, "nameText", s.Text($"{path} > {player}", 430f));
            UIKit.Set(card, "plate", s.Image($"{path} > plate"));
            UIKit.Set(card, "placeText", MetaKit.Room(s.Text($"{path} > {place}"), 110f));
            UIKit.Set(card, "pointsText", MetaKit.Room(s.Text($"{path} > {points}"), 170f));
            UIKit.Set(card, "other", FigmaScreen.Skin("ranks_plate"));
            UIKit.Set(card, "player", FigmaScreen.Skin("ranks_plate_2"));
            // Row 4 of the frame is written the usual way, row 7 the player's way.
            UIKit.Set(card, "otherStyles", new Object[] { Style(s, "rank 4 > 4"), Style(s, "rank 4 > Sofi"), Style(s, "rank 4 > 870") });
            UIKit.Set(card, "playerStyles", new Object[] { Style(s, "rank 7 > 7"), Style(s, "rank 7 > You"), Style(s, "rank 7 > 702") });
            return card;
        }

        private static Material Style(FigmaScreen s, string text) => s.Text(text).fontSharedMaterial;

        public static PassScreen BuildPass(Transform hub)
        {
            var view = MetaKit.View<PassScreen>("season_pass_screen", hub, false, out var panel);
            var s = FigmaScreen.Build("pass", panel, node => node.name == "tag 18 DAYS LEFT" ? UIKit.Pin.Bottom
                : node.name.StartsWith("tier ") && node.name != "tier 4" ? (UIKit.Pin?)null : UIKit.Pin.Top);
            MetaKit.Cover(view, s.Rect("background"), s.Rect("backdrop"), s.Rect("backdrop dim"));
            MetaKit.Roof(s.Rect("header > shape"));
            UIKit.Set(view, "coinsText", s.Text("header > coin plate > 1 250", 180f));
            UIKit.Set(view, "plusButton", s.Button("header > coin plate > plus"));
            MetaKit.Close(view, s, "header > close");

            UIKit.Set(view, "tierText", s.Text("TIER 5", 420f));
            UIKit.Set(view, "bar", s.Bar("progress > plate shape", "progress > plate shape#1"));
            UIKit.Set(view, "barText", MetaKit.Room(MetaKit.Large(s.Text("progress > 70 / 200"), 44f), 340f));
            UIKit.Set(view, "daysText", MetaKit.Room(MetaKit.Large(s.Text("tag 18 DAYS LEFT > 18 DAYS LEFT"), 46f), 440f));
            UIKit.Set(view, "buyButton", s.Button("button $ 5.99"));
            UIKit.Set(view, "buyText", MetaKit.Room(s.Text("button $ 5.99 > $ 5.99"), 250f));

            // The way to earn points by a video is not in the frame: the video button of the wheel below the days.
            var wheel = FigmaScreen.Build("wheel", panel, node => node.name == "button SPIN AGAIN" ? UIKit.Pin.Bottom : (UIKit.Pin?)null);
            var video = wheel.Rect("button SPIN AGAIN");
            MetaKit.Place(video, 264f, 2290f);
            MetaKit.Large(MetaKit.Room(wheel.Text("button SPIN AGAIN > 3 left today"), 400f), 42f).enableAutoSizing = false;
            wheel.Text("button SPIN AGAIN > 3 left today").text = "watch a video";
            UIKit.Set(view, "adText", MetaKit.Room(wheel.Text("button SPIN AGAIN > SPIN AGAIN"), 400f));
            UIKit.Set(view, "adButton", FigmaScreen.Button(video));

            BuildTiers(s, view, panel);
            return view;
        }

        private static void BuildTiers(FigmaScreen s, PassScreen view, RectTransform panel)
        {
            var window = UIKit.Stretch("Tiers", panel);
            window.offsetMax = new Vector2(0f, -866f);
            window.offsetMin = new Vector2(0f, UIKit.Height - 2136f);
            window.SetSiblingIndex(s.Rect("tier 4").GetSiblingIndex());
            UIKit.Picture(window, null, true).color = Color.clear;
            window.gameObject.AddComponent<RectMask2D>();

            // The rail between the tracks stands still, the tiers slide over it.
            var rail = s.Rect("plate shape");
            rail.anchorMin = new Vector2(0.5f, 0f);
            rail.offsetMax = new Vector2(rail.offsetMax.x, -850f);
            rail.offsetMin = new Vector2(rail.offsetMin.x, UIKit.Height - 2120f);

            var content = UIKit.Stretch("Content", window);
            content.anchorMin = new Vector2(0f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, PassTiers * PassRowStep);
            content.anchoredPosition = Vector2.zero;
            var scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = window;
            scroll.content = content;
            UIKit.Set(view, "scroll", scroll);

            var row = s.Rect("tier 4");
            row.SetParent(content, false);
            // 4 px under the edge of the window, so the glow of a plate is not cut in half.
            row.pivot = new Vector2(0.5f, 1f + 4f / row.sizeDelta.y);
            row.anchoredPosition = Vector2.zero;
            const string free = "tier 4 > cell 200", premium = "tier 4 > cell 30";
            var check = s.Rect($"{free} > art check");
            var closed = s.Rect($"{premium} > art lock");
            var claim = s.Rect("button CLAIM");
            claim.SetParent(s.Rect(free), false);
            claim.anchoredPosition = new Vector2(-15f, -186f);
            FigmaScreen.Button(claim);
            claim.gameObject.AddComponent<UIPulse>();

            var line = row.gameObject.AddComponent<PassRow>();
            UIKit.Set(line, "tierText", MetaKit.Room(s.Text("tier 4 > 4"), 80f));
            UIKit.Set(line, "tierPlate", s.Image("tier 4 > plate shape#2"));
            UIKit.Set(line, "reached", FigmaScreen.Skin("pass_plate_shape_9"));
            UIKit.Set(line, "ahead", FigmaScreen.Skin("pass_plate_shape_10"));
            UIKit.Set(line, "premium", Cell(s, premium, "750", FigmaScreen.Copy(check, s.Rect(premium), "check"), closed,
                FigmaScreen.Copy(claim, s.Rect(premium), "button CLAIM"), "chestGold"));
            UIKit.Set(line, "free", Cell(s, free, "200", check, FigmaScreen.Copy(closed, s.Rect(free), "lock"), claim, "chestBlue"));

            var rows = new Object[7];
            rows[0] = line;
            for (int i = 1; i < rows.Length; i++)
            {
                var copy = FigmaScreen.Copy(row, content, $"tier row {i + 1}");
                copy.anchoredPosition = new Vector2(0f, -PassRowStep * i);
                rows[i] = copy.GetComponent<PassRow>();
            }
            UIKit.Set(view, "rows", rows);
        }

        private static PassCell Cell(FigmaScreen s, string path, string amount, RectTransform check, RectTransform closed,
            RectTransform claim, string chest)
        {
            claim.SetAsLastSibling();
            var icon = s.Image($"{path} > art coins");
            // Coins are drawn at 180, a chest at 132; the cell shrinks the picture for a chest.
            icon.rectTransform.sizeDelta = new Vector2(180f, 180f);
            icon.rectTransform.anchoredPosition = new Vector2(0f, -94f);
            var cell = s.Rect(path).gameObject.AddComponent<PassCell>();
            UIKit.Set(cell, "icon", icon);
            UIKit.Set(cell, "amount", MetaKit.Room(s.Text($"{path} > {amount}"), 200f));
            UIKit.Set(cell, "check", check.gameObject);
            UIKit.Set(cell, "lockIcon", closed.gameObject);
            UIKit.Set(cell, "claimButton", claim.GetComponent<Button>());
            UIKit.Set(cell, "coins", FigmaScreen.Icon("coins"));
            UIKit.Set(cell, "chest", FigmaScreen.Icon(chest));
            return cell;
        }
    }
}
