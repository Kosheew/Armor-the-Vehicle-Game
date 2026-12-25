using ArmorRush.Gameplay;
using ArmorRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ArmorRush.EditorTools.UIKit;

namespace ArmorRush.EditorTools
{
    /// <summary>The run screen from the Figma layouts: the HUD, the perk gates, the boss parts and the tutorial hand.</summary>
    internal static class HudBuilder
    {

        private const string Ink = "0b0e1c";
        private const int Slots = 4;
        private const float SlotStep = 184f;

        public static HudScreen Build(Transform canvas, out PerkHud perks)
        {
            var view = ScreenBuilder.View<HudScreen>("gameplay_screen", canvas, out var safe);
            var ui = FigmaScreen.Build("hud", safe, node => node.name == "perk row" || node.name == "armor bar" ? Pin.Bottom : Pin.Top);

            Set(view, "pauseButton", ui.Button("btn_pause"));
            ScreenBuilder.Slide(ui.Rect("btn_pause"), new Vector2(0, 450), 0.05f);
            Set(view, "coinsText", ui.Text("coins > coins", 190f));
            ScreenBuilder.Slide(ui.Rect("coins"), new Vector2(0, 450), 0.1f);
            Set(view, "timeText", ui.Text("timer > time", 291f));
            ScreenBuilder.Slide(ui.Rect("timer"), new Vector2(0, 500), 0f);
            Set(view, "safeZone", ui.Bar("track_84", "fill_green_70"));
            Set(view, "safeZoneText", SafeZoneLabel(ui));
            ScreenBuilder.Slide(ui.Rect("safe zone bar"), new Vector2(0, 750), 0.12f);

            Set(view, "armor", ui.Bar("track_66", "fill_green_52"));
            Set(view, "armorFill", ui.Image("fill_green_52"));
            Set(view, "armorSprite", FigmaScreen.Skin("ui_fill_green_52"));
            Set(view, "lowArmorSprite", FigmaScreen.Skin("ui_fill_red_52"));
            Set(view, "armorText", ui.Text("armor bar > armor", 440f));
            ScreenBuilder.Slide(ui.Rect("armor bar"), new Vector2(0, -500), 0.06f);

            BuildBoss(safe, ui);
            perks = BuildPerks(safe, ui);
            view.gameObject.SetActive(false);
            return view;
        }

        // Half of the label lies on the bright fill and half on the dark track: only a thick edge reads on both.
        private static TMP_Text SafeZoneLabel(FigmaScreen ui)
        {
            var label = ui.Text("safe zone bar > safe zone");
            label.fontSharedMaterial = FigmaText.Style(label.fontSize, 8f, Ink, 4f, Ink);
            return label;
        }

        // The row of picked perks, the toast, and the choice itself: the gates, the time left and Reroll.
        private static PerkHud BuildPerks(Transform safe, FigmaScreen hudUi)
        {
            var root = Stretch("PerkHud", safe);
            var hud = root.gameObject.AddComponent<PerkHud>();
            BindSlots(hud, hudUi);

            var window = Stretch("GateWindow", root);
            Set(hud, "windowRoot", window.gameObject);
            var ui = FigmaScreen.Build("gates", window, node => node.name == "gate multishot" ? null : Pin.Top);

            var first = ui.Rect("gate frost");
            var icon = ui.Rect("gate frost > art perk_frost");
            var panel = GatePlate("Panel", first, "gate_panel", 0f);
            panel.transform.SetSiblingIndex(icon.GetSiblingIndex());
            GatePlate("Edge", panel.rectTransform, "gate_edge", 0.8f);
            // The panel is not a layer with a picture in Figma, so its box comes from the frame: 110,800 420x520.
            var frame = ui.Node("gate frost");
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            panel.rectTransform.sizeDelta = new Vector2(420f, 520f);
            panel.rectTransform.anchoredPosition = new Vector2(0f, frame.y - 800f - 260f);

            var card = first.gameObject.AddComponent<PerkGateCard>();
            Set(card, "panel", panel);
            Set(card, "icon", icon.GetComponent<Image>());
            Set(card, "nameText", NameText(ui));
            Set(card, "effectText", EffectText(ui, icon));
            Set(hud, "cards", new Object[]
            {
                card, FigmaScreen.Copy(first, window, "gate 2").GetComponent<PerkGateCard>(),
                FigmaScreen.Copy(first, window, "gate 3").GetComponent<PerkGateCard>()
            });

            Set(hud, "window", ui.Bar("track_44", "fill_yellow_30"));
            var toast = ui.Text("toast text", 1080f);
            toast.transform.SetParent(root, true);
            Set(hud, "toastText", toast);
            Object.DestroyImmediate(ui.Rect("toast").gameObject);
            // Above the gates: under them they covered the car and the zombies in front of it.
            ui.Rect("pick window").anchoredPosition += new Vector2(0f, 890f);

            // Beside the perk slots; its own holder makes it smaller, the press feedback owns the scale of the button.
            var corner = At("RerollCorner", root, Pin.Bottom, 957f, 2135f, 0f, 0f);
            corner.localScale = Vector3.one * 0.66f;
            var reroll = ui.Rect("reroll button");
            reroll.SetParent(corner, false);
            reroll.anchorMin = reroll.anchorMax = reroll.pivot = new Vector2(0.5f, 0.5f);
            reroll.anchoredPosition = Vector2.zero;
            var button = ui.Button("reroll button");
            button.targetGraphic.raycastPadding = Vector4.one * -30f;
            Set(hud, "rerollButton", button);
            return hud;
        }

        // A long name takes two lines instead of shrinking to half the size of its neighbours.
        private static TMP_Text NameText(FigmaScreen ui)
        {
            var label = ui.Text("gate frost > gate name", 376f);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.lineSpacing = -34f;
            label.rectTransform.sizeDelta = new Vector2(376f, 136f);
            return label;
        }

        // Two lines of large words: with three gates the whole card is a quarter smaller.
        private static TMP_Text EffectText(FigmaScreen ui, RectTransform icon)
        {
            icon.anchoredPosition += new Vector2(0f, 14f);
            var label = ui.Text("gate frost > gate text");
            label.fontSize = 52f;
            label.fontSharedMaterial = FigmaText.Style(52f, 5f, Ink, 4f, Ink);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.lineSpacing = -22f;
            label.rectTransform.sizeDelta = new Vector2(376f, 128f);
            label.rectTransform.anchoredPosition -= new Vector2(0f, 20f);
            label.fontSizeMax = 52f;
            label.fontSizeMin = 30f;
            label.enableAutoSizing = true;
            return label;
        }

        private static void BindSlots(PerkHud hud, FigmaScreen ui)
        {
            ui.Text("slot > stacks", 110f);
            var first = ui.Rect("perk row > slot");
            var frames = new Object[Slots];
            var icons = new Object[Slots];
            var stacks = new Object[Slots];
            for (int i = 0; i < Slots; i++)
            {
                var slot = i == 0 ? first : FigmaScreen.Copy(first, first.parent, $"slot {i + 1}");
                slot.anchoredPosition = first.anchoredPosition + new Vector2(i * SlotStep, 0f);
                var frame = slot.Find("slot_on").GetComponent<Image>();
                frame.sprite = FigmaScreen.Skin("ui_slot_off");
                frames[i] = frame;
                icons[i] = slot.Find("art perk_rapid_fire").GetComponent<Image>();
                stacks[i] = slot.Find("stacks").GetComponent<TMP_Text>();
            }

            Set(hud, "slotFrames", frames);
            Set(hud, "slotIcons", icons);
            Set(hud, "slotStacks", stacks);
            Set(hud, "emptySlot", FigmaScreen.Skin("ui_slot_off"));
            Set(hud, "takenSlot", FigmaScreen.Skin("ui_slot_on"));
        }

        private const float BossTrack = 470f;

        // The boss bar replaces the timer and the safe zone bar on a boss level.
        private static void BuildBoss(Transform safe, FigmaScreen hudUi)
        {
            var root = Stretch("BossHud", safe);
            var hud = root.gameObject.AddComponent<BossHud>();

            // Behind the bars, and past the safe area to the edges of the screen.
            var vignette = Picture(Stretch("Vignette", safe.parent), Generated("boss_edge", 128, 256, (x, y) =>
                Mathf.Clamp01((new Vector2(x * 2f - 1f, y * 2f - 1f).magnitude - 0.75f) / 0.65f)));
            vignette.transform.SetAsFirstSibling();
            vignette.color = new Color(0.9f, 0.05f, 0.05f, 0.45f);
            Set(hud, "vignette", vignette);

            var ui = FigmaScreen.Build("boss", root, _ => Pin.Top);
            Set(hud, "barRoot", ui.Rect("boss health"));
            var fill = ui.Rect("fill_red_86");
            // Between the pause and the coins, where the timer stands on other levels: lower it covered the face of the boss.
            Shift(ui.Rect("boss health"), 0f, 205f, 1059f);
            Shift(ui.Rect("track_100"), -112.5f, 0f, BossTrack);
            Shift(fill, -65f, 0f, 200f);
            Shift(ui.Rect("boss name"), -112.5f, 0f, 540f);
            var skull = ui.Rect("art skull");
            Shift(skull, 150f, 0f, 120f);
            skull.sizeDelta = Vector2.one * 120f;
            var ghost = FigmaScreen.Copy(fill, fill.parent, "ghost");
            ghost.SetSiblingIndex(fill.GetSiblingIndex());
            ghost.GetComponent<Image>().sprite = FigmaScreen.Skin("ui_fill_yellow_86");
            var bar = ui.Bar("track_100", "fill_red_86");
            Set(hud, "health", bar);
            Set(hud, "healthFill", fill.GetComponent<Image>());
            Set(hud, "ghost", FigmaScreen.Bar(ghost, ghost, BossTrack - 2f * (ui.Node("fill_red_86").x - ui.Node("track_100").x)));

            // Under the boss and the gates, above the car.
            var banner = ui.Rect("boss banner");
            Shift(banner, 0f, -670f, banner.sizeDelta.x);
            Set(hud, "bannerRoot", banner.gameObject.AddComponent<CanvasGroup>());
            Set(hud, "bannerText", ui.Text("boss title", 560f));
            Set(hud, "nameText", ui.Text("boss name"));
            Set(hud, "hiddenOnBoss", new Object[] { hudUi.Rect("timer").gameObject, hudUi.Rect("safe zone bar").gameObject });

            // Not in the Figma frame: the slam can be stopped only while this meter is on screen.
            var meter = At("SlamMeter", root, Pin.Middle, 290, 1050, 599, 44);
            Picture(meter, FigmaScreen.Skin("ui_track_44")).type = Image.Type.Sliced;
            var charge = Box("Fill", meter, 7, 7, 585, 30);
            Picture(charge, FigmaScreen.Skin("ui_fill_yellow_30")).type = Image.Type.Sliced;
            Set(hud, "meter", FigmaScreen.Bar(meter, charge, 585f));
            Set(hud, "hint", Words(At("BossHint", root, Pin.Middle, 140, 1105, 899, 90), "HIT THE TARGET!", 56f, "ffd43a", 4f));

            // Where a phase ends: a light notch across the bar, above the fill.
            float inset = ui.Node("fill_red_86").x - ui.Node("track_100").x;
            foreach (float floor in BossPhases.Floors)
            {
                var notch = Box("Phase", ui.Rect("track_100"), 0f, 0f, 8f, 76f);
                notch.anchorMin = notch.anchorMax = new Vector2(0f, 0.5f);
                notch.pivot = new Vector2(0.5f, 0.5f);
                notch.anchoredPosition = new Vector2(inset + (BossTrack - 2f * inset) * floor, 0f);
                Picture(notch, null).color = Color.white;
                notch.SetParent(fill.parent, true);
            }
        }

        private static void Shift(RectTransform rect, float x, float y, float width)
        {
            rect.anchoredPosition += new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
        }

        /// <summary>The tutorial hand and its words live on their own canvas above the screens.</summary>
        public static void BuildHint(Transform canvas, GarageScreen garage, PerkHud perks, GarageDoor door)
        {
            var guide = canvas.gameObject.AddComponent<FtueGuide>();
            var aim = Stretch("Aim", canvas);
            aim.gameObject.AddComponent<SafeArea>();
            var dim = Stretch("Dim", aim);
            dim.offsetMin = new Vector2(0f, Height - 2020f);
            dim.offsetMax = new Vector2(0f, -520f);
            var night = Hex("05060F");
            night.a = ScreenBuilder.LinearAlpha(night, 0.35f);
            Picture(dim, null).color = night;
            var line = At("Line", aim, Pin.Bottom, 380, 1716, 420, 18);
            Picture(line, null).color = new Color(1f, 1f, 1f, ScreenBuilder.LinearAlpha(Color.white, 0.6f));

            var ui = FigmaScreen.Build("hint", aim, _ => Pin.Bottom);
            var pointer = ui.Rect("art pointer");
            var node = ui.Node("art pointer");
            var picture = pointer.GetComponent<Image>();
            // The fingertip in the picture, from its top left corner; the box around it is a square.
            var size = picture.sprite.rect.size;
            float scale = node.h / size.y;
            float share = size.x / 342f;
            var tip = new Vector2((node.w - size.x * scale) / 2f + 156f * share * scale, 37f * share * scale);
            var to = At("DragEnd", aim, Pin.Bottom, node.x + tip.x, node.y + tip.y, 0, 0);
            var from = At("DragStart", aim, Pin.Bottom, node.x + tip.x - 570f, node.y + tip.y, 0, 0);

            var caption = FigmaScreen.Copy(ui.Rect("hint text"), canvas, "Caption").GetComponent<TMP_Text>();
            caption.gameObject.SetActive(false);
            var finger = Node("Finger", canvas);
            finger.sizeDelta = Vector2.zero;
            var hint = finger.gameObject.AddComponent<HintFinger>();
            var ring = Node("Ring", finger);
            ring.sizeDelta = new Vector2(150, 150);
            var ringImage = Picture(ring, FigmaScreen.Skin("ui_ring_on"));
            ringImage.enabled = false;
            pointer.SetParent(finger, false);
            pointer.anchorMin = pointer.anchorMax = new Vector2(0.5f, 0.5f);
            pointer.pivot = new Vector2(tip.x / node.w, 1f - tip.y / node.h);
            pointer.anchoredPosition = Vector2.zero;
            Set(hint, "hand", pointer);
            Set(hint, "handGroup", pointer.gameObject.AddComponent<CanvasGroup>());
            Set(hint, "ring", ring);
            Set(hint, "ringImage", ringImage);
            finger.gameObject.SetActive(false);

            Set(guide, "finger", hint);
            Set(guide, "caption", caption);
            Set(guide, "garage", garage);
            Set(guide, "perks", perks);
            Set(guide, "door", door);
            Set(guide, "aimRoot", aim.gameObject);
            Set(guide, "aimFrom", from);
            Set(guide, "aimTo", to);
            aim.gameObject.SetActive(false);
        }

        internal static TMP_Text Words(RectTransform rect, string text, float size, string color, float stroke)
        {
            return FigmaText.Create(rect, new FigmaNode
            {
                text = text, size = size, color = color, align = "CENTER", alpha = 1f,
                stroke = stroke, strokeColor = Ink, shadow = stroke, shadowColor = Ink
            });
        }

        // A white rounded plate of the gate, radius 24: filled, or only its 5 px edge.
        private static Image GatePlate(string name, RectTransform parent, string sprite, float alpha)
        {
            const int size = 72;
            const float radius = 24f;
            bool edge = sprite == "gate_edge";
            var picture = Generated(sprite, size, size, (x, y) =>
            {
                const float half = size / 2f;
                float dx = Mathf.Max(Mathf.Abs(x * (size - 1) + 0.5f - half) - (half - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(y * (size - 1) + 0.5f - half) - (half - radius), 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                return Mathf.Clamp01(0.5f - distance) * (edge ? Mathf.Clamp01(distance + 5.5f) : 1f);
            }, 32);
            var image = Picture(Stretch(name, parent), picture);
            image.type = Image.Type.Sliced;
            image.color = new Color(1f, 1f, 1f, alpha);
            return image;
        }
    }
}
