using ArmorRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ArmorRush.EditorTools.ScreenBuilder;
using static ArmorRush.EditorTools.UIKit;

namespace ArmorRush.EditorTools
{
    /// <summary>The result screens and popups, built from the Figma layouts.</summary>
    internal static class PopupBuilder
    {
        private const string Night = "05060F";
        private const float RowStep = 200f;
        private const float DayStepX = 306f;
        private const float DayStepY = 330f;

        public static WinOverlay BuildWin(Transform canvas)
        {
            var view = View<WinOverlay>("win_overlay", canvas, out var safe, Night, 0.55f);
            var ui = FigmaScreen.Build("win", safe, node =>
                node.name == "claim" || node.name == "next" || node.name == "home" ? Pin.Bottom : Pin.Middle);

            Rays(ui, 0.46f).gameObject.AddComponent<UISpin>();
            Set(view, "difficulty", Difficulty(ui, "hard", "pill_hard", "hard text", 340f, "ui_pill_hard", "ui_pill_super"));
            Set(view, "rewardText", ui.Text("reward", 480f));
            Set(view, "bossBonusText", ui.Text("bonus"));
            Set(view, "claimButton", ui.Button("claim"));
            Set(view, "nextButton", ui.Button("next"));
            Set(view, "nextText", ui.Text("next > next text", 560f));
            ui.Rect("next").gameObject.AddComponent<UIPulse>();
            Set(view, "homeButton", ui.Button("home"));
            view.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Light rays glow too much in linear space: the alpha is fitted to Figma's result on the same ground.</summary>
        private static Image Rays(FigmaScreen ui, float alpha)
        {
            var rays = ui.Image("art rays");
            rays.color = new Color(1f, 1f, 1f, alpha);
            return rays;
        }

        public static OutOfArmorPopup BuildOutOfArmor(Transform canvas)
        {
            var view = View<OutOfArmorPopup>("out_of_armor_popup", canvas, out var safe, Night, 0.65f);
            var popup = Panel(view, safe);
            var ui = FigmaScreen.Build("wrecked", popup, node => Pin.Middle);

            Set(view, "survivedText", ui.Text("survived"));
            Set(view, "cheerText", ui.Text("cheer"));
            Set(view, "progressBar", ui.Bar("track_80", "fill_green_66"));
            Set(view, "rewardText", ui.Text("reward", 340f));
            Set(view, "orText", ui.Text("or"));
            Set(view, "coinReviveText", ui.Text("coin revive > coin revive text", 440f));
            Set(view, "adReviveText", ui.Text("free revive > REVIVE FREE"));
            Set(view, "disabledStyle", FigmaText.Style(70f, 7f, "262b44", 6f, "262b44"));
            Set(view, "coinReviveButton", Greyed(ui.Button("coin revive")));
            Set(view, "adReviveButton", Greyed(ui.Button("free revive")));
            Set(view, "retryButton", ui.Button("retry"));
            Set(view, "garageButton", ui.Button("garage"));
            Set(view, "closeButton", ui.Button("close"));
            view.gameObject.SetActive(false);
            return view;
        }

        public static SettingsPopup BuildSettings(Transform canvas)
        {
            var view = View<SettingsPopup>("setting_popup", canvas, out var safe, Night, 0.65f);
            var popup = Panel(view, safe);

            var paused = Stretch("Paused", popup);
            var ui = FigmaScreen.Build("pause", paused, node => node.name == "row" ? (Pin?)null : Pin.Middle);
            Set(view, "pausedPanel", paused.gameObject);
            Set(view, "pausedVersion", ui.Text("version"));
            Set(view, "continueButton", ui.Button("continue"));
            Set(view, "homeButton", ui.Button("quit"));

            var settings = Stretch("Settings", popup);
            ui = FigmaScreen.Build("settings", settings, node => Pin.Middle);
            Set(view, "settingsPanel", settings.gameObject);
            Set(view, "settingsVersion", ui.Text("version"));
            Set(view, "closeButton", ui.Button("close"));
            Set(view, "privacyButton", ui.Button("privacy"));

            // Both panels show the same three rows at the same height; copied before anything is bound to them.
            var sound = FigmaScreen.Build("pause", popup, node => node.name == "row" ? Pin.Middle : (Pin?)null).Rect("row");
            var music = Row(sound, 1, "Music");
            var vibration = Row(sound, 2, "Vibration");
            Set(view, "soundToggle", Toggle(sound));
            Set(view, "musicToggle", Toggle(music));
            Set(view, "vibrationToggle", Toggle(vibration));
            view.gameObject.SetActive(false);
            return view;
        }

        public static DailyGiftPopup BuildDailyGift(Transform canvas)
        {
            var view = View<DailyGiftPopup>("daily_gift_popup", canvas, out var safe, "171B30", 0.2f);
            Shade(view.transform, Hex("080A14"), 0.84f);
            safe.SetAsLastSibling();
            var popup = Panel(view, safe);
            var ui = FigmaScreen.Build("daily", popup, node => Pin.Middle);
            Rays(ui, 0.12f);

            // Day 1 is the design of the small tiles; the copies are made before anything is bound to it.
            var first = ui.Rect("day");
            var days = new RectTransform[6];
            for (int i = 0; i < days.Length; i++)
            {
                days[i] = i == 0 ? first : FigmaScreen.Copy(first, first.parent, $"day {i + 1}");
                days[i].anchoredPosition = first.anchoredPosition + new Vector2(i % 3 * DayStepX, -(i / 3) * DayStepY);
                days[i].Find("day title").GetComponent<TMP_Text>().text = $"DAY {i + 1}";
                // The frame draws the coins of these three a little smaller.
                if (i == 2 || i > 3) ((RectTransform)days[i].Find("art coins")).sizeDelta = new Vector2(150f, 150f);
            }

            var last = ui.Rect("day 7");
            var check = FigmaScreen.Copy(ui.Rect("day > art check"), last, "art check");
            check.anchoredPosition = new Vector2(396f, -120f);

            var tiles = new Object[7];
            for (int i = 0; i < days.Length; i++)
                tiles[i] = DayTile(days[i], "tile_grey", "day value", 230f, "ui_tile_teal", "ui_tile_yellow", "ui_tile_grey");
            tiles[6] = DayTile(last, "tile_purple", "day value 7", 480f, "ui_tile_purple", "ui_tile_purple", "ui_tile_purple");
            Set(tiles[6], "format", "{0} COINS");
            Set(view, "tiles", tiles);

            Set(view, "claimButton", ui.Button("claim"));
            Set(view, "claimText", ui.Text("claim > claim text", 480f));
            Set(view, "doubleButton", ui.Button("claim x2"));
            Set(view, "closeButton", ui.Button("popup DAILY GIFT > close_daily"));
            Set(view, "nextGiftText", ui.Text("next gift"));
            view.gameObject.SetActive(false);
            return view;
        }

        // What pops in; the dark road behind it stands still.
        private static RectTransform Panel(UIView view, Transform safe)
        {
            var popup = Stretch("Popup", safe);
            Set(view, "popPanel", popup);
            return popup;
        }

        private static Button Greyed(Button button)
        {
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { disabledSprite = FigmaScreen.Skin("ui_btn_off_196") };
            return button;
        }

        private static RectTransform Row(RectTransform first, int index, string name)
        {
            var row = FigmaScreen.Copy(first, first.parent, name);
            row.anchoredPosition = first.anchoredPosition - new Vector2(0f, index * RowStep);
            row.Find("label").GetComponent<TMP_Text>().text = name;
            return row;
        }

        private static SettingToggle Toggle(RectTransform row)
        {
            var track = (RectTransform)row.Find("toggle_on");
            var word = (RectTransform)row.Find("state");
            var knob = (RectTransform)row.Find("knob");
            OnTrack(word, track);
            OnTrack(knob, track);

            var toggle = track.gameObject.AddComponent<SettingToggle>();
            Set(toggle, "button", FigmaScreen.Button(track));
            Set(toggle, "track", track.GetComponent<Image>());
            Set(toggle, "knob", knob);
            Set(toggle, "label", word.GetComponent<TMP_Text>());
            Set(toggle, "onSprite", FigmaScreen.Skin("ui_toggle_on"));
            Set(toggle, "offSprite", FigmaScreen.Skin("ui_toggle_off"));
            Set(toggle, "knobOffset", 56f);
            Set(toggle, "labelOffset", 45f);
            return toggle;
        }

        // The word and the knob belong to the track, so they move with it when it is pressed.
        private static void OnTrack(RectTransform part, RectTransform track)
        {
            var place = part.anchoredPosition - track.anchoredPosition;
            part.SetParent(track, false);
            part.anchorMin = part.anchorMax = new Vector2(0.5f, 0.5f);
            part.anchoredPosition = place;
        }

        private static DailyDayTile DayTile(RectTransform rect, string plate, string value, float room, string idle,
            string current, string claimed)
        {
            var label = rect.Find(value).GetComponent<TMP_Text>();
            label.rectTransform.sizeDelta = new Vector2(room, label.rectTransform.sizeDelta.y);
            FigmaScreen.Fit(label);

            var tile = rect.gameObject.AddComponent<DailyDayTile>();
            Set(tile, "background", rect.Find(plate).GetComponent<Image>());
            Set(tile, "idleSprite", FigmaScreen.Skin(idle));
            Set(tile, "currentSprite", FigmaScreen.Skin(current));
            Set(tile, "claimedSprite", FigmaScreen.Skin(claimed));
            Set(tile, "check", rect.Find("art check").gameObject);
            Set(tile, "valueText", label);
            return tile;
        }
    }
}
