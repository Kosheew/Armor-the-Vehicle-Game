using ArmorRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// Builds the road map. The frame shows seven levels of a chapter; the list above it holds the other three, and the
    /// lower end of the list looks exactly like the frame.
    /// </summary>
    internal static class RoadMapBuilder
    {
        private const float Above = 100f;
        // The road is seen between the header and the button and fades at both, so no level is cut by an edge.
        private const float ViewTop = 560f, ViewBottom = 2140f;
        private const float PlateW = 196f, PlateH = 194f;

        // The top left corners of the level plates. The first seven are from the frame.
        private static readonly Vector2[] Plates =
        {
            new Vector2(542f, 1850f), new Vector2(312f, 1660f), new Vector2(502f, 1450f), new Vector2(752f, 1290f),
            new Vector2(592f, 1070f), new Vector2(322f, 920f), new Vector2(462f, 710f), new Vector2(760f, 520f),
            new Vector2(600f, 330f), new Vector2(380f, 150f)
        };

        // Where the car waits before each level; the second one is from the frame, none covers the stars of a passed level.
        private static readonly Vector2[] Cars =
        {
            new Vector2(740f, 1800f), new Vector2(20f, 1640f), new Vector2(690f, 1480f), new Vector2(860f, 1470f),
            new Vector2(290f, 1110f), new Vector2(20f, 890f), new Vector2(650f, 690f), new Vector2(860f, 690f),
            new Vector2(300f, 310f), new Vector2(80f, 130f)
        };

        public static RoadMapScreen Build(Transform hub)
        {
            var view = MetaKit.View<RoadMapScreen>("road_map_screen", hub, false, out var panel);
            var s = FigmaScreen.Build("road", panel, node => node.name == "button LEVEL 12" ? UIKit.Pin.Bottom : UIKit.Pin.Top);
            MetaKit.Cover(view, s.Rect("background"), s.Rect("backdrop"), s.Rect("backdrop dim"));
            MetaKit.Roof(s.Rect("shape"));
            MetaKit.Coins(view, s);
            MetaKit.Close(view, s);
            UIKit.Set(view, "title", s.Text("ZOMBIE HIGHWAY", 720f));
            UIKit.Set(view, "bar", s.Bar("progress > plate shape", "progress > plate shape#1"));
            UIKit.Set(view, "progressText", MetaKit.Room(s.Text("progress > AREA 2 - 11 / 20"), 600f));
            UIKit.Set(view, "playText", MetaKit.Room(s.Text("button LEVEL 12 > LEVEL 12"), 540f));

            // Copies of the frame's parts first, while they are still plain.
            var label = s.Rect("progress > AREA 2 - 11 / 20");
            var previous = Arrow(s, panel, "previous", "<", 110f);
            var next = Arrow(s, panel, "next", ">", 965f);

            var content = BuildScroll(view, panel);
            BuildRoad(s, view, content);

            var blue = s.Rect("art chestBlue");
            var second = FigmaScreen.Copy(blue, content, "art chestBlue 2");
            UIKit.Set(view, "nodeChests", new Object[]
            {
                Chest(ToRoad(blue, content, 880f, 1000f), label, -118f, 40f),
                Chest(ToRoad(second, content, 760f, 80f), label, -118f)
            });
            UIKit.Set(view, "starChests", new Object[]
            {
                Chest(ToRoad(s.Rect("art chestGold"), content, 80f, 640f), label, -126f),
                Chest(s.Rect("art chestPurple"), label, -76f)
            });

            UIKit.Set(view, "playButton", s.Button("button LEVEL 12"));
            UIKit.Set(view, "previousButton", FigmaScreen.Button(previous));
            UIKit.Set(view, "nextButton", FigmaScreen.Button(next));
            return view;
        }

        // The pages of the chapters are not in the frame: the small orange plate of the coin counter with an arrow.
        private static RectTransform Arrow(FigmaScreen s, Transform panel, string name, string sign, float x)
        {
            var arrow = FigmaScreen.Copy(s.Rect("coin plate > plus"), panel, name);
            Object.DestroyImmediate(arrow.GetComponent<ButtonFeedback>());
            Object.DestroyImmediate(arrow.GetComponent<Button>());
            arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 0f);
            MetaKit.Place(arrow, x, 2205f);
            arrow.localScale = Vector3.one * 1.5f;
            arrow.GetComponentInChildren<TMP_Text>().text = sign;
            return arrow;
        }

        private static RectTransform BuildScroll(RoadMapScreen view, RectTransform panel)
        {
            var window = UIKit.Stretch("Road", panel);
            window.SetAsFirstSibling();
            window.offsetMax = new Vector2(0f, -ViewTop);
            window.offsetMin = new Vector2(0f, UIKit.Height - ViewBottom);
            // A long fade under the header, so a level is never cut by it; the padding keeps the bottom sharp.
            var mask = window.gameObject.AddComponent<RectMask2D>();
            mask.softness = new Vector2Int(0, 220);
            mask.padding = new Vector4(0f, -130f, 0f, 0f);
            UIKit.Picture(window, null, true).color = Color.clear;
            var content = UIKit.Stretch("Content", window);
            content.anchorMax = new Vector2(1f, 0f);
            content.pivot = new Vector2(0.5f, 0f);
            content.sizeDelta = new Vector2(0f, ViewBottom + Above);
            content.anchoredPosition = Vector2.zero;
            var scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = window;
            scroll.content = content;
            UIKit.Set(view, "scroll", scroll);
            return content;
        }

        private static RectTransform ToRoad(RectTransform rect, Transform content, float x, float y)
        {
            rect.SetParent(content, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(x + rect.sizeDelta.x / 2f - UIKit.Width / 2f, -(y + Above + rect.sizeDelta.y / 2f));
            return rect;
        }

        private static void BuildRoad(FigmaScreen s, RoadMapScreen view, RectTransform content)
        {
            var dot = s.Rect("ellipse");
            for (int i = 0; i < 24; i++)
            {
                var node = s.Node($"ellipse#{i}");
                ToRoad(s.Rect($"ellipse#{i}"), content, node.x, node.y);
            }
            for (int i = 6; i < Plates.Length - 1; i++)
            for (int step = 1; step <= 4; step++)
            {
                var middle = Vector2.Lerp(Plates[i], Plates[i + 1], step * 0.2f) + new Vector2(PlateW / 2f, PlateH / 2f - 16f);
                ToRoad(FigmaScreen.Copy(dot, content, "ellipse"), content, middle.x - 18f, middle.y - 15f);
            }

            var nodes = new Object[Plates.Length];
            var first = Level(s, content);
            for (int i = 0; i < nodes.Length; i++)
            {
                var node = i == 0 ? first : FigmaScreen.Copy(first, content, "");
                node.name = $"level {i + 1}";
                ToRoad(node, content, Plates[i].x, Plates[i].y);
                var car = (RectTransform)node.Find("CarSpot");
                car.anchoredPosition = new Vector2(Cars[i].x + 155f - Plates[i].x - PlateW / 2f, Plates[i].y + PlateH / 2f - Cars[i].y - 155f);
                nodes[i] = node.GetComponent<RoadNode>();
            }

            var boss = s.Rect("node 15 > boss");
            Boss(nodes[9], FigmaScreen.Copy(boss, content, "boss"));
            Boss(nodes[4], boss);
            for (int i = 11; i <= 17; i++) Object.DestroyImmediate(s.Rect($"node {i}").gameObject);
            UIKit.Set(view, "nodes", nodes);
            UIKit.Set(view, "car", ToRoad(s.Rect("art car"), content, 20f, 1640f));
        }

        // One level out of the parts of the frame: the stars of a passed one and the lock of a closed one.
        private static RectTransform Level(FigmaScreen s, Transform content)
        {
            var root = UIKit.Node("level", content);
            root.sizeDelta = new Vector2(PlateW, PlateH);
            var plate = Inside(s.Rect("node 11 > plate"), root, 0f, 0f);
            var number = Inside(s.Rect("node 11 > 11"), root, 58f, 34f);
            var row = UIKit.Stretch("Stars", root);
            var stars = new Object[3];
            for (int i = 0; i < stars.Length; i++)
                stars[i] = Inside(s.Rect($"node 11 > art star#{i}"), row, 26f + 50f * i, -44f).GetComponent<Image>();
            var closed = Inside(s.Rect("node 13 > art lock"), root, 128f, 90f);
            var car = UIKit.Node("CarSpot", root);
            car.anchorMin = car.anchorMax = new Vector2(0.5f, 0.5f);

            var node = root.gameObject.AddComponent<RoadNode>();
            UIKit.Set(node, "plate", plate.GetComponent<Image>());
            UIKit.Set(node, "levelText", MetaKit.Room(number.GetComponent<TMP_Text>(), 130f));
            UIKit.Set(node, "starsRow", row.gameObject);
            UIKit.Set(node, "stars", stars);
            UIKit.Set(node, "lockIcon", closed.gameObject);
            UIKit.Set(node, "carSpot", car);
            UIKit.Set(node, "passed", FigmaScreen.Skin("road_plate"));
            UIKit.Set(node, "current", FigmaScreen.Skin("road_plate_2"));
            UIKit.Set(node, "locked", FigmaScreen.Skin("road_plate_3"));
            UIKit.Set(node, "button", FigmaScreen.Button(root));
            return root;
        }

        private static RectTransform Inside(RectTransform rect, Transform parent, float x, float y)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x + rect.sizeDelta.x / 2f - PlateW / 2f, PlateH / 2f - y - rect.sizeDelta.y / 2f);
            return rect;
        }

        private static void Boss(Object level, RectTransform boss)
        {
            var node = (RoadNode)level;
            Inside(boss, node.transform, 158f, -20f);
            Object.DestroyImmediate(node.transform.Find("art lock").gameObject);
            UIKit.Set(node, "lockIcon", null);
            UIKit.Set(node, "locked", FigmaScreen.Skin("road_plate_4"));
        }

        private static RoadChest Chest(RectTransform rect, RectTransform label, float labelY, float labelX = 0f)
        {
            var text = FigmaScreen.Copy(label, rect, "label");
            text.anchorMin = text.anchorMax = new Vector2(0.5f, 0.5f);
            text.anchoredPosition = new Vector2(labelX, labelY);
            text.sizeDelta = new Vector2(220f, text.sizeDelta.y);
            var check = UIKit.Node("check", rect);
            check.anchorMin = check.anchorMax = new Vector2(1f, 0f);
            check.sizeDelta = rect.sizeDelta * 0.4f;
            check.anchoredPosition = new Vector2(-10f, 10f);
            UIKit.Picture(check, FigmaScreen.Icon("check"));

            var chest = rect.gameObject.AddComponent<RoadChest>();
            UIKit.Set(chest, "group", rect.gameObject.AddComponent<CanvasGroup>());
            UIKit.Set(chest, "label", text.GetComponent<TMP_Text>());
            UIKit.Set(chest, "check", check.gameObject);
            var pulse = rect.gameObject.AddComponent<UIPulse>();
            UIKit.Set(pulse, "amount", 0.08f);
            UIKit.Set(chest, "pulse", pulse);
            UIKit.Set(chest, "button", FigmaScreen.Button(rect));
            return chest;
        }
    }
}
