using ArmorRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// Builds the shared reward show from the reward frames. The frames are pictures of single moments, so the parts that
    /// move (lid, body, coins, confetti) are separate pictures here, at the places of the frames.
    /// </summary>
    internal static class RewardSequenceBuilder
    {
        private const float Centre = 589.5f;
        private const float Height = 1250f;

        public static RewardSequence Build(Transform hub)
        {
            var view = MetaKit.View<RewardSequence>("reward_sequence", hub, false, out var panel);
            var idle = FigmaScreen.Build("chest_idle", panel, node => node.name == "background" || node.name == "dim" ||
                node.name == "title" || node.name == "button_open" ? UIKit.Pin.Bottom : (UIKit.Pin?)null);
            MetaKit.Cover(view, idle.Rect("background"), idle.Rect("dim"));

            var tap = UIKit.Stretch("TapArea", panel);
            tap.SetAsFirstSibling();
            var tapImage = UIKit.Picture(tap, null, true);
            tapImage.color = Color.clear;
            var tapButton = tap.gameObject.AddComponent<Button>();
            tapButton.transition = Selectable.Transition.None;
            UIKit.Set(view, "tapArea", tapButton);

            var rays = MetaKit.Put("Rays", panel, Centre - 850f, Height - 850f, 1700f, 1700f);
            UIKit.Picture(rays, FigmaScreen.Icon("rays"));
            rays.gameObject.AddComponent<UISpin>();
            UIKit.Set(view, "rays", rays);
            UIKit.Set(view, "raysGroup", rays.gameObject.AddComponent<CanvasGroup>());
            var glow = MetaKit.Put("Glow", panel, Centre - 250f, Height - 250f, 500f, 500f);
            UIKit.Picture(glow, FigmaScreen.Skin("chest_idle_back_glow"));
            UIKit.Set(view, "glow", glow);

            // In the order of RewardKind.
            UIKit.Set(view, "props", new Object[] { BuildChest(panel), BuildGift(panel), BuildWin(panel), BuildWheel(panel, view) });
            BuildStars(panel, view);
            BuildBurst(panel, view);

            var flash = MetaKit.Put("Flash", panel, Centre - 5f, Height - 5f, 10f, 10f);
            Part(flash, FigmaScreen.Skin("chest_burst_flash"), 139f, 720f, 900f, 900f);
            var flashGroup = flash.gameObject.AddComponent<CanvasGroup>();
            flashGroup.blocksRaycasts = false;
            UIKit.Set(view, "flash", flashGroup);

            BuildTitle(idle, panel, view);
            BuildCard(panel, view);
            var open = idle.Rect("button_open");
            open.SetAsLastSibling();
            UIKit.Set(view, "openText", MetaKit.Room(idle.Text("button_open > button OPEN > OPEN"), 560f));
            var openButton = idle.Button("button_open > button OPEN");
            openButton.gameObject.AddComponent<UIPulse>();
            UIKit.Set(view, "openButton", openButton);
            return view;
        }

        private static RewardProp Prop(string name, Transform panel, float middle)
        {
            var rect = MetaKit.Put(name, panel, Centre - 5f, middle - 5f, 10f, 10f);
            return rect.gameObject.AddComponent<RewardProp>();
        }

        // A picture at its place of the frame, inside a prop or any other box that stands in the frame.
        private static RectTransform Part(RectTransform parent, Sprite sprite, float x, float y, float w, float h, float middle = Height)
        {
            var rect = UIKit.Node(sprite.name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x + w / 2f - Centre, middle - y - h / 2f);
            UIKit.Picture(rect, sprite).preserveAspect = true;
            return rect;
        }

        private static RectTransform Group(string name, RectTransform parent)
        {
            var rect = UIKit.Node(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(10f, 10f);
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private static CanvasGroup Seam(RectTransform parent, float x, float y, float size)
        {
            var seam = Part(parent, FigmaScreen.Skin("chest_idle_back_glow"), x, y, size, size);
            var group = seam.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            return group;
        }

        private static RewardProp BuildChest(RectTransform panel)
        {
            var prop = Prop("Chest", panel, Height);
            var root = (RectTransform)prop.transform;
            Part(root, FigmaScreen.Icon("pedestal"), 157f, 1408f, 864f, 360f);
            var opened = Group("Opened", root);
            Part(opened, FigmaScreen.Icon("chestLidOpen"), 229f, 890f, 720f, 720f);
            Part(opened, FigmaScreen.Icon("chestBody"), 229f, 890f, 720f, 720f);
            Part(opened, FigmaScreen.Icon("chestCoins"), 229f, 890f, 720f, 720f);
            opened.gameObject.SetActive(false);
            var closed = Group("Closed", root);
            Part(closed, FigmaScreen.Icon("chestBody"), 229f, 890f, 720f, 720f);
            var seam = Seam(closed, 265f, 940f, 648f);
            var lid = Part(closed, FigmaScreen.Icon("chestLid"), 229f, 890f, 720f, 720f);

            UIKit.Set(prop, "body", closed);
            UIKit.Set(prop, "lid", lid);
            UIKit.Set(prop, "seam", seam);
            UIKit.Set(prop, "closed", new Object[] { closed.gameObject });
            UIKit.Set(prop, "opened", new Object[] { opened.gameObject });
            UIKit.Set(prop, "lean", -5f);
            UIKit.Set(prop, "lidLift", 26f);
            UIKit.Set(prop, "lidLean", -5f);
            return prop;
        }

        private static RewardProp BuildGift(RectTransform panel)
        {
            var prop = Prop("Gift", panel, Height);
            var root = (RectTransform)prop.transform;
            Part(root, FigmaScreen.Icon("pedestal"), 157f, 1430f, 864f, 360f);
            var body = Part(root, FigmaScreen.Icon("giftBody"), 229f, 890f, 720f, 720f);
            var seam = Seam(root, 229f, 854f, 720f);
            var lid = Part(root, FigmaScreen.Icon("giftLid"), 229f, 890f, 720f, 720f);
            UIKit.Set(prop, "body", body);
            UIKit.Set(prop, "lid", lid);
            UIKit.Set(prop, "seam", seam);
            UIKit.Set(prop, "lean", 4f);
            UIKit.Set(prop, "lidLift", 30f);
            UIKit.Set(prop, "lidLean", 6f);
            UIKit.Set(prop, "lidFly", new Vector2(159f, 396f));
            UIKit.Set(prop, "lidFlyAngle", -28f);
            return prop;
        }

        private static RewardProp BuildWin(RectTransform panel)
        {
            var prop = Prop("Win", panel, Height);
            var root = (RectTransform)prop.transform;
            Part(root, FigmaScreen.Icon("pedestal"), 157f, 1322f, 864f, 360f);
            UIKit.Set(prop, "body", Part(root, FigmaScreen.Icon("car"), 265f, 962f, 648f, 576f));
            return prop;
        }

        private static RewardProp BuildWheel(RectTransform panel, RewardSequence view)
        {
            const float middle = 1180f;
            var prop = Prop("Wheel", panel, middle);
            var root = (RectTransform)prop.transform;
            var place = Group("Dial", root);
            place.localScale = Vector3.one * 0.94f;
            var s = FigmaScreen.Build("wheel", place, node => node.name == "art bigWheel" || node.name == "art star" ||
                node.name.StartsWith("prize ") || node.name == "ellipse" ? UIKit.Pin.Middle : (UIKit.Pin?)null);
            UIKit.Set(view, "wheelDial", ProgressScreensBuilder.Dial(s, place, 340f, 150f));
            Part(root, FigmaScreen.Icon("wheelPointer"), 519f, 660f, 140f, 140f, middle);
            UIKit.Set(prop, "smallScale", 0.553f);
            UIKit.Set(prop, "smallDrop", 570f);
            return prop;
        }

        private static void BuildStars(RectTransform panel, RewardSequence view)
        {
            var root = MetaKit.Put("Stars", panel, Centre - 5f, Height - 5f, 10f, 10f);
            var star = FigmaScreen.Icon("star");
            var places = new[]
            {
                Part(root, star, 274f, 804f, 170f, 170f),
                Part(root, star, 479f, 754f, 220f, 220f),
                Part(root, star, 734f, 804f, 170f, 170f)
            };
            UIKit.Set(view, "starsRoot", root);
            UIKit.Set(view, "stars", System.Array.ConvertAll(places, part => (Object)part.gameObject.AddComponent<CanvasGroup>()));
        }

        private static void BuildBurst(RectTransform panel, RewardSequence view)
        {
            var sparkles = UIKit.Stretch("Sparkles", panel);
            var glints = FigmaScreen.Build("burst", sparkles, node => node.name == "sparkle" ? UIKit.Pin.Middle : (UIKit.Pin?)null);
            for (int i = 0; glints.Has($"sparkle#{i}"); i++) glints.Rect($"sparkle#{i}").gameObject.AddComponent<UIPulse>();
            UIKit.Set(view, "sparkles", sparkles.gameObject.AddComponent<CanvasGroup>());

            var root = UIKit.Stretch("Burst", panel);
            var burst = root.gameObject.AddComponent<RewardBurst>();
            var confetti = FigmaScreen.Build("burst", root, node => node.name.StartsWith("confetti") ? UIKit.Pin.Middle : (UIKit.Pin?)null);
            var group = UIKit.Stretch("Coins", root);
            var coins = FigmaScreen.Build("burst", group, node => node.name == "coin" ? UIKit.Pin.Middle : (UIKit.Pin?)null);

            var rest = All(confetti, "confetti_rest");
            SetPositions(burst, "rest", rest);
            foreach (RectTransform mark in rest) Object.DestroyImmediate(mark.gameObject);
            UIKit.Set(burst, "confetti", All(confetti, "confetti"));
            UIKit.Set(burst, "coins", All(coins, "coin"));
            UIKit.Set(burst, "coinsGroup", group.gameObject.AddComponent<CanvasGroup>());
            root.gameObject.SetActive(false);
            UIKit.Set(view, "burst", burst);
        }

        private static Object[] All(FigmaScreen s, string name)
        {
            var parts = new System.Collections.Generic.List<Object>();
            for (int i = 0; s.Has($"{name}#{i}"); i++) parts.Add(s.Rect($"{name}#{i}"));
            return parts.ToArray();
        }

        private static void SetPositions(Component target, string field, Object[] parts)
        {
            var serialized = new UnityEditor.SerializedObject(target);
            var array = serialized.FindProperty(field);
            array.arraySize = parts.Length;
            for (int i = 0; i < parts.Length; i++)
                array.GetArrayElementAtIndex(i).vector2Value = ((RectTransform)parts[i]).anchoredPosition;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // The frame draws the title letter by letter; the words change here, so it is one text of the same style.
        private static void BuildTitle(FigmaScreen idle, RectTransform panel, RewardSequence view)
        {
            var node = JsonUtility.FromJson<FigmaNode>(JsonUtility.ToJson(idle.Node("title > letter_01_B")));
            Object.DestroyImmediate(idle.Rect("title").gameObject);
            node.text = "BOSS CHEST";
            var rect = MetaKit.Put("Title", panel, 59f, 300f, 1061f, 175f);
            FigmaText.Create(rect, node);
            var label = rect.GetComponent<TMP_Text>();
            FigmaScreen.Fit(label);
            UIKit.Set(view, "title", label);
        }

        private static void BuildCard(RectTransform panel, RewardSequence view)
        {
            var s = FigmaScreen.Build("chest_claim", panel, node => node.name == "reward card" ? UIKit.Pin.Middle
                : node.name.StartsWith("button_") ? UIKit.Pin.Bottom : (UIKit.Pin?)null);
            var card = s.Rect("reward card");
            // It pops up from the middle of the plate, not of the screen.
            const float middle = 970f / UIKit.Height;
            card.pivot = new Vector2(0.5f, 1f - middle);
            card.anchoredPosition = new Vector2(0f, UIKit.Height * (0.5f - middle));
            UIKit.Set(view, "card", card);

            var icon = s.Image("reward card > reward icon");
            icon.preserveAspect = true;
            UIKit.Set(view, "icon", icon);
            UIKit.Set(view, "coinsIcon", icon.sprite);
            UIKit.Set(view, "chestIcon", FigmaScreen.Icon("chestGold"));
            UIKit.Set(view, "amountText", MetaKit.Room(s.Text("reward card > amount"), 620f));
            UIKit.Set(view, "captionText", MetaKit.Room(s.Text("reward card > Coins"), 620f));

            UIKit.Set(view, "upperText", MetaKit.Room(s.Text("button_claim_x2 > button CLAIM X2 > CLAIM X2"), 430f));
            UIKit.Set(view, "upperButton", s.Button("button_claim_x2 > button CLAIM X2"));
            UIKit.Set(view, "claimButton", s.Button("button_claim > button CLAIM"));
        }
    }
}
