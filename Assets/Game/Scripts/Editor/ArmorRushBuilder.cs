using ArmorRush.Gameplay;
using ArmorRush.Infrastructure;
using ArmorRush.Installers;
using ArmorRush.Meta;
using ArmorRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Zenject;
using static ArmorRush.EditorTools.UIKit;

namespace ArmorRush.EditorTools
{
    /// <summary>Rebuilds the UI of the game scene from the design. Hand edits under "UI" are overwritten.</summary>
    public static class ArmorRushBuilder
    {
        private const string ScenePath = "Assets/Game/Scenes/Game.unity";
        private const string BootPath = "Assets/Game/Scenes/Boot.unity";
        private const string LoadingPath = "Assets/Game/Scenes/Loading.unity";
        private const string ProjectContextPath = "Assets/Game/Resources/ProjectContext.prefab";

        [MenuItem("Armor Rush/Rebuild UI")]
        public static void Build()
        {
            // prefabs first: the scene and the rendered art are made from them
            ModelBuilder.Build();
            ZombieBuilder.Build();

            var scene = EditorSceneManager.OpenScene(ScenePath);

            ConfigBuilder.CreateMissing();
            FxBuilder.Build();
            ExplosiveKindsBuilder.Build();
            BossBuilder.Build();
            ArtRenderer.RenderMissing();
            CreateFont();
            SteelSpriteFactory.Generate();
            PerkGateBuilder.Build();

            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "UI" || root.name == "Game View" || root.name == "HintCanvas" || root.name == "Garage Stage" || root.GetComponent<EventSystem>() != null)
                    Object.DestroyImmediate(root);
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            // The armor panel of the HUD replaces the bar that floated over the car.
            var car = Object.FindFirstObjectByType<Car>(FindObjectsInactive.Include);
            foreach (var canvas in car.GetComponentsInChildren<Canvas>(true)) canvas.gameObject.SetActive(false);

            DressWorld();
            var ui = BuildCanvas(car.GetComponentInChildren<CarKit>(true));
            var installer = Object.FindFirstObjectByType<GameSceneInstaller>(FindObjectsInactive.Include);
            Set(installer, "ui", ui);
            Set(installer, "cameraRig", Camera.main.GetComponent<CameraRig>());
            AddSceneContext(installer.gameObject, installer);
            if (!installer.TryGetComponent(out SceneInitializator _)) installer.gameObject.AddComponent<SceneInitializator>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            PlayerSettings.companyName = "Kosheew";
            PlayerSettings.productName = "Armor Rush";
            PlayerSettings.bundleVersion = "0.3.0";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.kosheew.armorrush");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.kosheew.armorrush");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            BuildProjectContext();
            BuildBootScene();
            BuildLoadingScene();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootPath, true),
                new EditorBuildSettingsScene(LoadingPath, true),
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[ArmorRush] UI rebuilt");
        }

        private static void DressWorld()
        {
            var haze = Hex("B992EE");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = haze;
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 240f;

            var camera = Camera.main;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = haze;
        }

        private static void BuildProjectContext()
        {
            var root = new GameObject("ProjectContext");
            var context = root.AddComponent<ProjectContext>();
            context.Installers = new MonoInstaller[]
            {
                Installer<ServicesInstaller>(root.transform),
                Installer<AppFlowInstaller>(root.transform),
                Installer<GameFlowStateMachineInstaller>(root.transform)
            };
            PrefabUtility.SaveAsPrefabAsset(root, ProjectContextPath);
            Object.DestroyImmediate(root);
        }

        private static T Installer<T>(Transform parent) where T : MonoInstaller
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }

        private static void AddSceneContext(GameObject go, params MonoInstaller[] installers)
        {
            if (!go.TryGetComponent(out SceneContext context)) context = go.AddComponent<SceneContext>();
            context.Installers = installers;
            EditorUtility.SetDirty(context);
        }

        // Without a SceneContext in the first scene the ProjectContext is never built.
        private static void BuildBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Boot Camera", typeof(Camera)).GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Hex("1E1188");
            camera.cullingMask = 0;
            camera.depth = -100;

            AddSceneContext(new GameObject("SceneContext"));
            var bootstrap = new GameObject("Bootstrap").AddComponent<Bootstrap>();
            Set(bootstrap, "bootCamera", camera);
            EditorSceneManager.SaveScene(scene, BootPath);
        }

        private static void BuildLoadingScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var canvas = CreateCanvas("LoadingCanvas", 100);
            ScreenBuilder.BuildLoading(canvas.transform);
            EditorSceneManager.SaveScene(scene, LoadingPath);
        }

        private static GameObject CreateCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = LayerMask.NameToLayer("UI");

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal |
                                              AdditionalCanvasShaderChannels.Tangent;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            // Expand: shorter (tablet) and narrower screens both keep the whole design on screen.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return go;
        }

        private static UIRoot BuildCanvas(CarKit kit)
        {
            var go = CreateCanvas("UI", 0);
            var root = go.AddComponent<UIRoot>();
            var damage = BuildDamageNumbers(go.transform);
            Set(root, "damageNumbers", damage);
            Set(root, "hud", HudBuilder.Build(go.transform, out var perks));
            var menu = ScreenBuilder.BuildMenu(go.transform);
            Set(root, "menu", menu);
            Set(root, "garage", ScreenBuilder.BuildGarage(go.transform, kit));
            Set(root, "win", BuildWin(go.transform));
            Set(root, "outOfArmor", BuildOutOfArmor(go.transform));
            Set(root, "settings", BuildSettings(go.transform));
            Set(root, "dailyGift", BuildDailyGift(go.transform));
            Set(root, "hub", MetaScreensBuilder.Build(go.transform, menu.GetComponentInChildren<HubNav>(true)));
            // Last, so the door covers every screen.
            Set(root, "door", BuildDoor(go.transform));
            // The tutorial hand stands above the screens, below the loading canvas.
            var hint = CreateCanvas("HintCanvas", 50);
            hint.GetComponent<GraphicRaycaster>().enabled = false;
            HudBuilder.BuildHint(hint.transform, go.GetComponentInChildren<GarageScreen>(true), perks);
            return root;
        }

        // A view is a full screen root; its background bleeds past the safe area, its content stays inside.
        private static T View<T>(string name, Transform parent, out RectTransform safe, Color? dim = null, string background = null)
            where T : UIView
        {
            var rect = Stretch(name, parent);
            var view = rect.gameObject.AddComponent<T>();

            if (dim.HasValue) Picture(Stretch("Dim", rect), Sprite("white"), true).color = dim.Value;
            if (background != null) Picture(Stretch("Background", rect), Sprite(background), true);

            safe = Stretch("SafeArea", rect);
            safe.gameObject.AddComponent<SafeArea>();
            rect.gameObject.SetActive(false);
            return view;
        }

        private static readonly Color Dim = new Color(0.02f, 0.024f, 0.059f, 0.65f);

        private static TMP_Text CoinPlate(Transform safe, float x, float y)
        {
            var root = At("CoinPlate", safe, Pin.Top, x, y, 340, 130);
            Sliced(Box("Plate", root, 50, 16, 270, 98), "steel_plaque");
            var text = Caption(root, "Coins", 128, 20, 180, 86, "0", 54);
            Picture(Box("Coin", root, 0, 0, 130, 130), Icon("coin"));
            return text;
        }

        private static Button RoundButton(Transform safe, string name, float x, float y, Sprite icon, float iconSize)
        {
            var image = Skin(At(name, safe, Pin.Top, x, y, 170, 170), "btn_octagon");
            float inset = (170f - iconSize) / 2f;
            Picture(Box("Icon", image.transform, inset, inset - 6f, iconSize, iconSize), icon).preserveAspect = true;
            return Button(image);
        }

        private static Button CloseButton(Transform popup)
        {
            return Button(Skin(Box("Close", popup, 940, -42, 140, 140), "btn_close_hex"));
        }

        private static TMP_Text RibbonText(RectTransform ribbon, string text, float size)
        {
            var label = Caption(ribbon, "Title", 146, -8, ribbon.sizeDelta.x - 292, ribbon.sizeDelta.y, text, size);
            label.fontSharedMaterial = Outline("6E2600");
            return label;
        }

        /// <summary>The road picture behind a screen without the live scene, darkened so the content stands out.</summary>
        private static void Backdrop(Transform view, float dim)
        {
            var shade = Picture(Stretch("Dim", view), Sprite("white"));
            shade.color = new Color(0.02f, 0.024f, 0.059f, dim);
            shade.transform.SetAsFirstSibling();
            var road = Picture(Stretch("Road", view), ArtSprite("road"), true);
            Envelope(road);
            road.transform.SetAsFirstSibling();
        }

        private static DifficultyBadge Badge(Transform safe, float x, float y)
        {
            var image = Skin(At("Difficulty", safe, Pin.Bottom, x, y, 320, 92), "pill_red");
            var label = Caption(image.transform, "Label", 20, -2, 280, 88, "HARD", 48);
            var badge = image.gameObject.AddComponent<DifficultyBadge>();
            Set(badge, "background", image);
            Set(badge, "label", label);
            Set(badge, "hard", Sprite("pill_red"));
            Set(badge, "superHard", Sprite("pill_purple"));
            return badge;
        }

        // The yellow and black warning strip that closes the steel popups; it follows the lower edge.
        private static void Hazard(RectTransform popup)
        {
            var strip = Bottom(Box("Hazard", popup, 126, 0, popup.sizeDelta.x - 252, 24), 58);
            var image = Picture(strip, Sprite("hazard_strip"));
            image.type = Image.Type.Tiled;
            image.pixelsPerUnitMultiplier = 1f;
        }

        // Hangs a box on the lower edge of its parent, so that the parent can change its height.
        private static RectTransform Bottom(RectTransform rect, float distance)
        {
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, distance + rect.sizeDelta.y / 2f);
            return rect;
        }

        private static void Slide(Component element, Vector2 offset, float delay)
        {
            var slide = element.gameObject.AddComponent<UISlideIn>();
            Set(slide, "offset", offset);
            Set(slide, "delay", delay);
        }

        private static GarageDoor BuildDoor(Transform canvas)
        {
            var root = Stretch("GarageDoor", canvas);
            var view = root.gameObject.AddComponent<GarageDoor>();
            var door = Stretch("Door", root);
            Set(view, "door", door);

            const int slats = 15;
            for (int i = 0; i <= slats; i++)
            {
                var slat = Band(door, "Slat", i / (float)slats, (i + 1f) / slats);
                Picture(slat, Sprite("white"), true).color = Hex(i % 2 == 0 ? "3A4268" : "333A5C");
                var groove = Band(slat, "Groove", 0f, 0f);
                groove.sizeDelta = new Vector2(0f, 16f);
                Picture(groove, Sprite("white")).color = Hex("0B0E1C");
                var shine = Band(slat, "Shine", 1f, 1f);
                shine.sizeDelta = new Vector2(0f, 8f);
                Picture(shine, Sprite("white")).color = new Color(1f, 1f, 1f, 0.22f);
            }

            // The striped lower edge of the door.
            var edge = Band(door, "Edge", 0f, 0f);
            edge.pivot = new Vector2(0.5f, 0f);
            edge.sizeDelta = new Vector2(0f, 120f);
            Picture(edge, Sprite("white")).color = SteelPalette.HazardYellow;
            edge.gameObject.AddComponent<RectMask2D>();
            for (int i = -9; i <= 9; i++)
            {
                var stripe = Node("Stripe", edge);
                stripe.sizeDelta = new Vector2(62f, 220f);
                stripe.anchoredPosition = new Vector2(i * 140f, 0f);
                stripe.localRotation = Quaternion.Euler(0f, 0f, -35f);
                Picture(stripe, Sprite("white")).color = SteelPalette.HazardDark;
            }

            var sign = At("Sign", door, Pin.Middle, 185, 1130, 808, 190);
            Sliced(sign, "ribbon_orange_hazard");
            RibbonText(sign, "GARAGE", 110);
            root.gameObject.SetActive(false);
            return view;
        }

        // A horizontal strip of the parent between two heights, as shares of it.
        private static RectTransform Band(Transform parent, string name, float from, float to)
        {
            var rect = Node(name, parent);
            rect.anchorMin = new Vector2(0f, from);
            rect.anchorMax = new Vector2(1f, to);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        /// <summary>Fills the parent and keeps the picture's proportions, cropping what does not fit.</summary>
        private static void Envelope(Image image)
        {
            var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;
        }

        private static DamageNumbers BuildDamageNumbers(Transform canvas)
        {
            var root = Stretch("DamageNumbers", canvas);
            var numbers = root.gameObject.AddComponent<DamageNumbers>();
            var labels = new Object[12];
            for (int i = 0; i < labels.Length; i++)
            {
                var rect = Node("Damage", root);
                rect.sizeDelta = new Vector2(220, 90);
                labels[i] = Label(rect, "-20", 72, Hex("FFD43A"));
                rect.gameObject.SetActive(false);
            }

            Set(numbers, "labels", labels);
            return numbers;
        }

        // The steel panel of every popup: a hazard ribbon over its top edge, rivets on the frame, a strip at the bottom.
        private static RectTransform Popup(Transform safe, float y, float height, string title, out TMP_Text titleText)
        {
            const float width = 1072f;
            var popup = At("Popup", safe, Pin.Middle, 54, y, width, height);
            Sliced(popup, "steel_panel_rivets", true);
            foreach (float x in new[] { 28f, width - 28f })
            {
                Rivet(popup, x, 1f, -110f);
                Rivet(popup, x, 0.5f, 0f);
                Rivet(popup, x, 0f, 110f);
            }

            Hazard(popup);
            var ribbon = Box("Ribbon", popup, 126, -64, 820, 184);
            Sliced(ribbon, "ribbon_orange_hazard");
            titleText = RibbonText(ribbon, title, 84);
            return popup;
        }

        private static void Rivet(Transform popup, float x, float anchor, float y)
        {
            var rect = Node("Rivet", popup);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, anchor);
            rect.sizeDelta = new Vector2(24, 24);
            rect.anchoredPosition = new Vector2(x, y);
            Picture(rect, Sprite("rivet"));
        }

        private static SettingsPopup BuildSettings(Transform canvas)
        {
            var view = View<SettingsPopup>("setting_popup", canvas, out var safe, Dim);
            var popup = Popup(safe, 600, 1400, "PAUSED", out var title);
            Set(view, "popPanel", popup);
            Set(view, "panel", popup);
            Set(view, "titleText", title);
            Set(view, "closeButton", CloseButton(popup));

            Set(view, "soundToggle", Row(popup, 0, "Sound", "sound"));
            Set(view, "musicToggle", Row(popup, 1, "Music", "music"));
            Set(view, "vibrationToggle", Row(popup, 2, "Vibration", "vibrate"));

            var resume = TextButton(Box("Continue", popup, 161, 800, 750, 200), "btn_orange", "CONTINUE", 84, out _);
            Set(view, "continueButton", resume);
            Set(view, "homeButton", TextButton(Box("Home", popup, 261, 1030, 550, 150), "btn_red", "QUIT TO MENU", 52, out _));
            var version = Bottom(Box("Version", popup, 236, 0, 600, 50), 100);
            Set(view, "versionText", Label(version, "Version", 38, Hex("C9C4D8")));
            return view;
        }

        private static SettingToggle Row(Transform popup, int index, string name, string icon)
        {
            var row = Sliced(Box(name, popup, 86, 170 + index * 200, 899, 170), "steel_card").transform;
            Picture(Box("Icon", row, 36, 28, 108, 108), Icon(icon)).preserveAspect = true;
            Caption(row, "Name", 172, 35, 440, 90, name, 58, align: TextAlignmentOptions.Left);

            var track = Sliced(Box("Toggle", row, 640, 29, 220, 104), "toggle_track_on", true);
            var word = Middle(Node("Word", track.transform), 110, 80);
            var knob = Middle(Node("Knob", track.transform), 88, 84);
            Picture(knob, Sprite("toggle_knob"));

            var toggle = track.gameObject.AddComponent<SettingToggle>();
            Set(toggle, "button", Button(track));
            Set(toggle, "track", track);
            Set(toggle, "knob", knob);
            Set(toggle, "knobOffset", 54f);
            Set(toggle, "label", Label(word, "ON", 40));
            Set(toggle, "onSprite", Sprite("toggle_track_on"));
            Set(toggle, "offSprite", Sprite("toggle_track_off"));
            return toggle;
        }

        private static RectTransform Middle(RectTransform rect, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(0f, 4f);
            return rect;
        }

        private static WinOverlay BuildWin(Transform canvas)
        {
            var view = View<WinOverlay>("win_overlay", canvas, out var safe, Dim);
            var rays = At("Rays", safe, Pin.Middle, -31, 340, 1240, 1240);
            Picture(rays, Sprite("rays"));
            rays.gameObject.AddComponent<UISpin>();
            Picture(Stretch("Confetti", safe), Sprite("confetti"));
            Set(view, "coinsText", CoinPlate(safe, 50, 150));

            var ribbon = At("Title", safe, Pin.Middle, 139, 400, 900, 200);
            Sliced(ribbon, "ribbon_orange_hazard");
            RibbonText(ribbon, "YOU WIN!", 108);
            Picture(At("Coins", safe, Pin.Middle, 264, 660, 650, 650), Icon("coins")).preserveAspect = true;

            var plate = Sliced(At("RewardPlate", safe, Pin.Middle, 190, 1330, 799, 240), "steel_plaque").transform;
            IconText(Box("Reward", plate, 30, -4, 739, 240), "coin", 130, "+90", 110, out var reward);
            reward.color = Hex("7CFF4A");
            Set(view, "rewardText", reward);
            var bonus = At("BossBonus", safe, Pin.Middle, 139, 1584, 901, 80);
            Set(view, "bossBonusText", Label(bonus, "BOSS BONUS +0", 54, Hex("FCDF3F")));

            var claim = TextButton(At("Claim", safe, Pin.Bottom, 214, 1710, 750, 206), "btn_teal", "CLAIM X2", 84, out _, "playAd");
            Set(view, "claimButton", claim);
            var next = TextButton(At("Next", safe, Pin.Bottom, 264, 2010, 650, 190), "btn_orange", "LEVEL 2", 80, out var level);
            Set(view, "nextButton", next);
            Set(view, "nextText", level);
            next.gameObject.AddComponent<UIPulse>();
            Set(view, "difficulty", Badge(safe, 429, 1950));
            Set(view, "homeButton", TextButton(At("Home", safe, Pin.Bottom, 419, 2250, 340, 140), "btn_steel", "HOME", 52, out _));
            return view;
        }

        private static DailyGiftPopup BuildDailyGift(Transform canvas)
        {
            var view = View<DailyGiftPopup>("daily_gift_popup", canvas, out var safe, Dim);
            var popup = Popup(safe, 470, 1560, "DAILY GIFT", out _);
            Set(view, "popPanel", popup);
            Set(view, "closeButton", CloseButton(popup));
            Caption(popup, "Hint", 86, 146, 900, 64, "Come back every day - day 7 is huge!", 44, Hex("3FE0D0"));

            var tiles = new Object[7];
            for (int i = 0; i < 6; i++)
            {
                var rect = Box($"Day{i + 1}", popup, 96 + i % 3 * 305, 236 + i / 3 * 325, 270, 300);
                tiles[i] = DayTile(rect, i + 1, false);
            }

            tiles[6] = DayTile(Box("Day7", popup, 96, 890, 880, 300), 7, true);
            Set(view, "tiles", tiles);

            Set(view, "claimButton", TextButton(Box("Claim", popup, 211, 1236, 650, 180), "btn_orange", "CLAIM", 80, out var claim));
            Set(view, "claimText", claim);
            return view;
        }

        // One day of the strip: coin, reward, a glow under it when it is today's and a check when it is claimed.
        private static DailyDayTile DayTile(RectTransform rect, int day, bool wide)
        {
            var glow = Picture(Box("Highlight", rect, -30, -30, rect.sizeDelta.x + 60, rect.sizeDelta.y + 60), Sprite("glow"));
            glow.color = Hex("FFE14A");
            glow.gameObject.SetActive(false);

            string idle = wide ? "steel_tile_purple" : "steel_tile_teal";
            var background = Sliced(Stretch("Background", rect), idle);
            var tile = rect.gameObject.AddComponent<DailyDayTile>();
            Set(tile, "background", background);
            Set(tile, "idleSprite", Sprite(idle));
            Set(tile, "currentSprite", Sprite("steel_tile_gold"));
            Set(tile, "claimedSprite", Sprite("steel_tile_grey"));
            Set(tile, "highlight", glow.gameObject);

            TMP_Text value;
            if (wide)
            {
                Picture(Box("Coins", rect, 70, 20, 260, 250), Icon("coins")).preserveAspect = true;
                Caption(rect, "Day", 370, 50, 440, 96, "DAY 7", 72);
                value = Caption(rect, "Value", 370, 148, 440, 96, "0", 72, Hex("FCDF3F"));
            }
            else
            {
                Caption(rect, "Day", 15, 12, 240, 56, $"DAY {day}", 44);
                Picture(Box("Coins", rect, 60, 70, 150, 150), Icon("coins")).preserveAspect = true;
                value = Caption(rect, "Value", 15, 220, 240, 60, "0", 52);
            }

            var check = Box("Check", rect, rect.sizeDelta.x - 92, wide ? 24 : 56, 80, 80);
            Picture(check, Icon("check")).preserveAspect = true;
            check.gameObject.SetActive(false);

            Set(tile, "check", check.gameObject);
            Set(tile, "valueText", value);
            return tile;
        }

        private static OutOfArmorPopup BuildOutOfArmor(Transform canvas)
        {
            var view = View<OutOfArmorPopup>("out_of_armor_popup", canvas, out var safe, Dim);
            Set(view, "coinsText", CoinPlate(safe, 50, 150));
            var popup = Popup(safe, 540, 1460, "WRECKED!", out _);
            Set(view, "popPanel", popup);

            Picture(Box("Skull", popup, 426, 150, 220, 220), Icon("skull")).preserveAspect = true;
            Set(view, "survivedText", Caption(popup, "Survived", 86, 386, 900, 84, "You survived 0 / 30 s", 60));
            var bar = Box("Bar", popup, 106, 486, 859, 80);
            Sliced(bar, "bar_track_panel");
            Set(view, "progressFill", Fill("Fill", bar, "bar_fill_green", 9));
            Set(view, "cheerText", Caption(popup, "Cheer", 86, 584, 900, 70, "So close to the safe zone!", 46, Hex("3FE0D0")));

            // The buttons close ranks around the middle when there is no revive to offer.
            var buttons = Box("Buttons", popup, 86, 690, 900, 660);
            var group = buttons.gameObject.AddComponent<VerticalLayoutGroup>();
            group.childAlignment = TextAnchor.MiddleCenter;
            group.childControlWidth = group.childControlHeight = false;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            group.spacing = 32f;
            var revive = TextButton(Box("Revive", buttons, 0, 0, 750, 196), "btn_teal", "REVIVE", 72, out var reviveText, "playAd");
            Set(view, "reviveButton", revive);
            Set(view, "reviveText", reviveText);
            Set(view, "reviveIcon", revive.transform.Find("Content/Icon").GetComponent<Image>());
            Set(view, "adIcon", Icon("playAd"));
            Set(view, "coinIcon", Icon("coin"));
            Set(view, "retryButton", TextButton(Box("Retry", buttons, 0, 0, 550, 170), "btn_orange", "RETRY", 68, out _));
            Set(view, "homeButton", TextButton(Box("Home", buttons, 0, 0, 550, 146), "btn_steel", "HOME", 54, out _));
            return view;
        }

    }
}
