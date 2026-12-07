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
                if (root.name == "UI" || root.name == "Game View" || root.name == "HintCanvas" || root.GetComponent<EventSystem>() != null)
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
            var ui = BuildCanvas();
            BuildGarageStage(car, ui.GetComponentInChildren<GarageScreen>(true));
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

        // A copy of the car without gameplay on it, filmed into the garage screen.
        private static void BuildGarageStage(Car car, GarageScreen garage)
        {
            foreach (var root in car.gameObject.scene.GetRootGameObjects())
            {
                if (root.name == "Garage Stage") Object.DestroyImmediate(root);
            }

            var stage = new GameObject("Garage Stage");
            stage.transform.position = new Vector3(600f, 0f, 0f);
            var turntable = new GameObject("Turntable").transform;
            turntable.SetParent(stage.transform, false);

            var source = car.GetComponentInChildren<CarKit>(true).gameObject;
            var model = Object.Instantiate(source, turntable);
            model.name = "Preview Car";
            model.transform.SetPositionAndRotation(
                turntable.position + (source.transform.position - car.transform.position), source.transform.rotation);
            model.transform.localScale = source.transform.lossyScale;
            foreach (var behaviour in model.GetComponentsInChildren<Turret>(true)) Object.DestroyImmediate(behaviour);
            foreach (var renderer in model.GetComponentsInChildren<ParticleSystem>(true))
                Object.DestroyImmediate(renderer.gameObject);

            var texturePath = "Assets/Game/Art/UI/GaragePreview.renderTexture";
            var texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(texturePath);
            if (texture == null)
            {
                texture = new RenderTexture(1024, 768, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                AssetDatabase.CreateAsset(texture, texturePath);
            }

            var camera = new GameObject("Preview Camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(stage.transform, false);
            camera.transform.localPosition = new Vector3(-8.2f, 5.4f, 9.2f);
            camera.transform.LookAt(stage.transform.position + new Vector3(0f, 1.35f, 0f));
            camera.fieldOfView = 31f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.farClipPlane = 60f;
            camera.targetTexture = texture;

            var screen = (RectTransform)garage.transform.Find("SafeArea");
            var rect = At("LiveCar", screen, Pin.Middle, 90, 400, 1000, 750);
            rect.SetSiblingIndex(screen.Find("Pedestal").GetSiblingIndex() + 1);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;

            var preview = rect.gameObject.AddComponent<GaragePreview>();
            Set(preview, "stage", stage);
            Set(preview, "turntable", turntable);
            Set(preview, "kit", model.GetComponent<CarKit>());

            var banner = At("NewPart", screen, Pin.Middle, 285, 380, 610, 144);
            Sliced(banner, "ribbon_orange_hazard");
            var news = Caption(banner, "Text", 100, 0, 410, 144, "NEW PART!", 76, gold: true);
            news.fontSharedMaterial = Outline("5A2410");
            banner.gameObject.SetActive(false);
            Set(preview, "banner", banner);
            Set(garage, "preview", preview);
            stage.SetActive(false);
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
            BuildLoading(canvas.transform);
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

        private static UIRoot BuildCanvas()
        {
            var go = CreateCanvas("UI", 0);
            var root = go.AddComponent<UIRoot>();
            var damage = BuildDamageNumbers(go.transform);
            Set(root, "damageNumbers", damage);
            Set(root, "hud", BuildHud(go.transform));
            Set(root, "menu", BuildMenu(go.transform));
            Set(root, "garage", BuildGarage(go.transform));
            Set(root, "win", BuildWin(go.transform));
            Set(root, "outOfArmor", BuildOutOfArmor(go.transform));
            Set(root, "settings", BuildSettings(go.transform));
            Set(root, "dailyGift", BuildDailyGift(go.transform));
            // Last, so the door covers every screen.
            Set(root, "door", BuildDoor(go.transform));
            BuildHintCanvas(go.GetComponentInChildren<GarageScreen>(true));
            return root;
        }

        // The tutorial hand and its caption live on their own canvas above the screens, below the loading canvas.
        private static void BuildHintCanvas(GarageScreen garage)
        {
            var go = CreateCanvas("HintCanvas", 50);
            go.GetComponent<GraphicRaycaster>().enabled = false;
            var guide = go.AddComponent<FtueGuide>();

            var caption = Label(Node("Caption", go.transform), "", 64);
            caption.rectTransform.sizeDelta = new Vector2(900, 120);
            caption.gameObject.SetActive(false);

            var fingerRect = Node("Finger", go.transform);
            fingerRect.sizeDelta = Vector2.zero;
            var finger = fingerRect.gameObject.AddComponent<HintFinger>();

            var ring = Node("Ring", fingerRect);
            ring.sizeDelta = new Vector2(120, 120);
            var ringImage = Picture(ring, Sprite("glow"));
            ringImage.enabled = false;

            // The hand is 512 px; its pivot is the fingertip (215, 90 from the top left), tilted around the tip.
            var hand = Node("Hand", fingerRect);
            hand.sizeDelta = new Vector2(256, 256);
            hand.pivot = new Vector2(215f / 512f, 1f - 90f / 512f);
            hand.localRotation = Quaternion.Euler(0f, 0f, -25f);
            var group = hand.gameObject.AddComponent<CanvasGroup>();
            Picture(hand, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Sprites/Hand.png"));

            Set(finger, "hand", hand);
            Set(finger, "handGroup", group);
            Set(finger, "ring", ring);
            Set(finger, "ringImage", ringImage);
            Set(guide, "finger", finger);
            Set(guide, "caption", caption);
            Set(guide, "garage", garage);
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

        private static readonly Color Dim = new Color(0.02f, 0.024f, 0.059f, 0.8f);

        private static TMP_Text CoinPlate(Transform safe, float x, float y)
        {
            var root = At("CoinPlate", safe, Pin.Top, x, y, 340, 130);
            Sliced(Box("Plate", root, 50, 18, 286, 94), "bar_track_panel");
            var text = Caption(root, "Coins", 140, 22, 180, 86, "0", 54);
            Skin(Box("Coin", root, 0, 0, 130, 130), "coin");
            return text;
        }

        private static Button RoundButton(Transform safe, string name, Pin pin, float x, float y, string icon)
        {
            var image = Skin(At(name, safe, pin, x, y, 170, 170), "btn_octagon");
            Skin(Box("Icon", image.transform, 37, 37, 96, 96), icon);
            return Button(image);
        }

        private static Button CloseButton(Transform parent, float x, float y)
        {
            return Button(Skin(Box("Close", parent, x, y, 132, 132), "btn_close_hex"));
        }

        private static DifficultyBadge Badge(Transform parent, float x, float y, float w)
        {
            var image = Skin(Box("Difficulty", parent, x, y, w, 84), "pill_red");
            var label = Caption(image.transform, "Label", 20, 0, w - 40, 84, "HARD", 44);
            var badge = image.gameObject.AddComponent<DifficultyBadge>();
            Set(badge, "background", image);
            Set(badge, "label", label);
            Set(badge, "hard", Sprite("pill_red"));
            Set(badge, "superHard", Sprite("pill_purple"));
            return badge;
        }

        // The yellow and black warning strip that closes the steel popups.
        private static Image Hazard(Transform parent, float x, float y, float w)
        {
            var image = Picture(Box("Hazard", parent, x, y, w, 24), Sprite("hazard_strip"));
            image.type = Image.Type.Tiled;
            image.pixelsPerUnitMultiplier = 1f;
            return image;
        }

        // A white X made of two rotated bars, centred on the parent.
        private static void CrossIcon(Transform parent, float size)
        {
            for (int i = 0; i < 2; i++)
            {
                var bar = Node("Cross", parent);
                bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0.5f);
                bar.sizeDelta = new Vector2(size * 0.18f, size);
                bar.anchoredPosition = Vector2.zero;
                bar.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 45f : -45f);
                Picture(bar, Sprite("white"));
            }
        }

        private static void Art(Transform parent, Pin pin, string name, float x, float y, float size)
        {
            var sprite = ArtSprite(name);
            if (sprite != null) Picture(At(name, parent, pin, x, y, size, size), sprite).preserveAspect = true;
        }

        private static MainMenuScreen BuildMenu(Transform canvas)
        {
            // No background: the road and the car behind it are the menu's picture.
            var view = View<MainMenuScreen>("main_menu_screen", canvas, out var safe);
            Shade(view.transform, "TopShade", true, 920f, 0.85f);
            Shade(view.transform, "BottomShade", false, 1150f, 0.92f);

            var coins = CoinPlate(safe, 60, 170);
            Set(view, "coinsText", coins);
            Slide(coins.transform.parent, new Vector2(-500, 0), 0.05f);
            var settings = RoundButton(safe, "Settings", Pin.Top, 960, 150, "icon_gear");
            Set(view, "settingsButton", settings);
            Slide(settings.transform, new Vector2(320, 0), 0.05f);

            var logo = At("Logo", safe, Pin.Top, 239, 330, 700, 700);
            if (ArtSprite("logo") != null) Picture(Stretch("Picture", logo), ArtSprite("logo")).preserveAspect = true;
            else
            {
                Caption(logo, "Armor", -150, 40, 1000, 240, "ARMOR", 230, Hex("FFE14A"));
                Caption(logo, "Rush", -150, 250, 1000, 250, "RUSH", 250, Hex("FF8A1A"));
            }

            Slide(logo, new Vector2(0, 1100), 0f);

            var garage = Card(safe, "Garage", 70, ArtSprite("car"), "steel_plaque", "GARAGE", out _);
            Set(view, "garageButton", garage);
            Slide(garage.transform, new Vector2(-560, 0), 0.1f);
            var claim = Card(safe, "Daily", 769, Sprite("coins_pile"), "btn_orange", "+50", out var daily);
            Set(view, "dailyButton", claim);
            Set(view, "dailyText", daily);
            Slide(claim.transform, new Vector2(560, 0), 0.14f);

            var play = TextButton(At("Play", safe, Pin.Bottom, 210, 2074, 760, 190), "btn_orange", "LEVEL 1", 108, out var level);
            Set(view, "playButton", play);
            Slide(play.transform, new Vector2(0, -620), 0.08f);
            play.gameObject.AddComponent<UIPulse>();
            Set(view, "levelText", level);
            var badge = At("BadgeSlot", safe, Pin.Bottom, 437, 2020, 304, 84);
            Set(view, "difficulty", Badge(badge, 0, 0, 304));
            Slide(badge, new Vector2(0, -620), 0.08f);
            return view;
        }

        private static void Shade(Transform view, string name, bool top, float height, float alpha)
        {
            var rect = Node(name, view);
            rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rect.sizeDelta = new Vector2(0f, height);
            rect.SetAsFirstSibling();

            var image = Picture(rect, Gradient(top));
            var color = Hex("1B1260");
            color.a = alpha;
            image.color = color;
        }

        // Opaque at the edge of the screen, gone towards the car.
        private static Sprite Gradient(bool top)
        {
            string path = $"Assets/Game/Art/UI/Sprites/{(top ? "shade_top" : "shade_bottom")}.png";
            if (!System.IO.File.Exists(path))
            {
                var texture = new Texture2D(4, 128, TextureFormat.RGBA32, false);
                for (int y = 0; y < 128; y++)
                {
                    float k = top ? y / 127f : 1f - y / 127f;
                    for (int x = 0; x < 4; x++) texture.SetPixel(x, y, new Color(1f, 1f, 1f, k * k * (3f - 2f * k)));
                }

                System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }

            return UIKit.Sprite(top ? "shade_top" : "shade_bottom");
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
            var title = Caption(sign, "Title", 100, -6, 608, 190, "GARAGE", 110, gold: true);
            title.fontSharedMaterial = Outline("5A2410");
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

        // A side entry of the main menu: a steel card with a picture in a well and a label strip under it.
        private static Button Card(Transform safe, string name, float x, Sprite picture, string strip, string text,
            out TMP_Text label)
        {
            var image = Sliced(At(name, safe, Pin.Bottom, x, 1530, 340, 434), "steel_card");
            Sliced(Box("Well", image.transform, 24, 24, 292, 270), "steel_well");
            Picture(Box("Picture", image.transform, 44, 34, 252, 250), picture).preserveAspect = true;
            var pill = Sliced(Box("Pill", image.transform, 24, 306, 292, 100), strip);
            label = Caption(pill.transform, "Label", 14, -4, 264, 100, text, 48);
            label.fontSharedMaterial = Outline(strip == "btn_orange" ? "5A2410" : "0B0E1C");
            return Button(image);
        }

        /// <summary>Fills the parent and keeps the picture's proportions, cropping what does not fit.</summary>
        private static void Envelope(Image image)
        {
            var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;
        }

        private static HudScreen BuildHud(Transform canvas)
        {
            var view = View<HudScreen>("gameplay_screen", canvas, out var safe);

            var pause = RoundButton(safe, "Pause", Pin.Top, 50, 170, "icon_pause");
            Set(view, "pauseButton", pause);
            Slide(pause.transform, new Vector2(0, 450), 0.05f);
            var coins = CoinPlate(safe, 800, 190);
            Set(view, "coinsText", coins);
            Slide(coins.transform.parent, new Vector2(0, 450), 0.1f);

            var plaque = Sliced(At("TimePlaque", safe, Pin.Top, 429, 150, 320, 260), "steel_plaque").transform;
            Slide(plaque, new Vector2(0, 500), 0f);
            Caption(plaque, "Title", 0, 22, 320, 60, "TIME", 50, Hex("9AA4C8"));
            Set(view, "timeText", Caption(plaque, "Value", 0, 80, 320, 160, "30", 130));

            var zone = At("SafeZone", safe, Pin.Top, 150, 470, 880, 76);
            Sliced(zone, "bar_track_steel");
            Slide(zone, new Vector2(0, 750), 0.12f);
            Set(view, "safeZoneFill", Fill("Fill", zone, "bar_fill_green", 10));
            Set(view, "safeZoneText", Label(Stretch("Text", zone), "SAFE ZONE 0%", 40));

            var hint = At("AimHint", safe, Pin.Bottom, 89, 2030, 1000, 80);
            Label(hint, "Drag to aim the turret", 48);
            Set(view, "aimHint", hint.gameObject);

            var panel = Sliced(At("ArmorPanel", safe, Pin.Bottom, 90, 2130, 1000, 200), "steel_plaque").transform;
            Slide(panel, new Vector2(0, -500), 0.06f);
            Caption(panel, "Title", 50, 22, 400, 70, "ARMOR", 54, Hex("9AA4C8"), TextAlignmentOptions.Left);
            Set(view, "armorText", Caption(panel, "Value", 450, 22, 500, 70, "150 / 150", 54, align: TextAlignmentOptions.Right));
            var bar = Box("Bar", panel, 46, 106, 908, 62);
            Sliced(bar, "bar_track_panel");
            Set(view, "armorFill", Fill("Fill", bar, "bar_fill_green", 8));
            BuildBossHud(safe, plaque, zone);
            BuildPerkHud(safe);
            return view;
        }

        // The toast, the row of picked perks, the time to choose and the Reroll button above the armor panel.
        private static void BuildPerkHud(Transform safe)
        {
            var root = Stretch("PerkHud", safe);
            var hud = root.gameObject.AddComponent<PerkHud>();

            var bar = At("GateWindow", root, Pin.Top, 290, 600, 600, 50);
            Sliced(bar, "bar_track_panel");
            Set(hud, "windowRoot", bar.gameObject);
            Set(hud, "windowFill", Fill("Fill", bar, "bar_fill_teal", 6));

            const int slots = 3;
            var row = At("PerkRow", root, Pin.Top, 90, 680, 1000, 170);
            var roots = new Object[slots];
            var frames = new Object[slots];
            var icons = new Object[slots];
            var names = new Object[slots];
            var stacks = new Object[slots];
            for (int i = 0; i < slots; i++)
            {
                var slot = Box("Slot", row, i * 180, 0, 170, 170);
                roots[i] = slot.gameObject;
                frames[i] = Picture(Box("Frame", slot, 0, 0, 170, 170), Sprite("white"));
                Sliced(Box("Inner", slot, 6, 6, 158, 158), "steel_card");
                var icon = Picture(Box("Icon", slot, 25, 10, 120, 120), null);
                icon.enabled = false;
                icons[i] = icon;
                names[i] = Caption(slot, "Name", 8, 40, 154, 90, "", 34);
                stacks[i] = Caption(slot, "Stack", 90, 118, 76, 44, "", 36, Hex("FFD43A"), TextAlignmentOptions.Right);
                slot.gameObject.SetActive(false);
            }

            Set(hud, "slotRoots", roots);
            Set(hud, "slotFrames", frames);
            Set(hud, "slotIcons", icons);
            Set(hud, "slotNames", names);
            Set(hud, "slotStacks", stacks);

            var toast = At("PerkToast", root, Pin.Middle, 90, 1000, 1000, 160);
            Set(hud, "toastText", Label(toast, "", 100));
            toast.gameObject.SetActive(false);

            var reroll = TextButton(At("RerollButton", root, Pin.Bottom, 380, 1880, 420, 128), "btn_teal", "REROLL (AD)", 52,
                out _);
            Set(hud, "rerollButton", reroll);
            reroll.gameObject.SetActive(false);
        }

        // The boss bar replaces the time plaque and the safe zone bar on a boss level.
        private static void BuildBossHud(Transform safe, Transform plaque, RectTransform zone)
        {
            var root = Stretch("BossHud", safe);
            var hud = root.gameObject.AddComponent<BossHud>();

            var bar = At("BossBar", root, Pin.Top, 90, 300, 1000, 76);
            Sliced(bar, "bar_track_panel");
            Set(hud, "barRoot", bar);
            // The boss bar is tinted by the script (calm or stunned), so its fills are the neutral white sprite.
            var ghost = Fill("Ghost", bar, "bar_fill_white", 8);
            ghost.color = Hex("FFD43A");
            Set(hud, "ghost", ghost);
            var bossFill = Fill("Fill", bar, "bar_fill_white", 8);
            bossFill.color = Hex("FF5A68");
            Set(hud, "fill", bossFill);
            Label(Stretch("Name", bar), "BOSS", 44).fontSharedMaterial = Outline("6A000C");

            var meter = At("SlamMeter", root, Pin.Middle, 330, 1050, 520, 60);
            Sliced(meter, "bar_track_panel");
            Set(hud, "meterRoot", meter.gameObject);
            Set(hud, "meterFill", Fill("Fill", meter, "bar_fill_orange", 6));
            Label(Box("Hint", meter, 0, 70, 520, 70), "SHOOT IT TO STOP THE SLAM!", 40, Hex("FFD43A"));

            var banner = At("Banner", root, Pin.Middle, 90, 640, 1000, 200);
            Set(hud, "bannerText", Label(banner, "BOSS!", 150, Hex("E53333")));

            var vignette = Picture(Stretch("Vignette", root), Sprite("white"));
            vignette.color = new Color(0.9f, 0.1f, 0.1f, 0.2f);
            Set(hud, "vignette", vignette);
            Set(hud, "hiddenOnBoss", new Object[] { plaque.gameObject, zone.gameObject });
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

        // The steel panel of every popup: an orange hazard ribbon over its top edge, rivets in the corners.
        private static RectTransform Popup(Transform safe, float y, float height, string title, out TMP_Text titleText)
        {
            var popup = At("Popup", safe, Pin.Middle, 56, y, 1067, height);
            Sliced(popup, "steel_panel_rivets", true);
            var ribbon = Sliced(Box("Ribbon", popup, 93, -85, 880, 170), "ribbon_orange_hazard").transform;
            titleText = Caption(ribbon, "Title", 100, -8, 680, 170, title, 92, gold: true);
            titleText.fontSharedMaterial = Outline("5A2410");
            return popup;
        }

        private static SettingsPopup BuildSettings(Transform canvas)
        {
            var view = View<SettingsPopup>("setting_popup", canvas, out var safe, Dim);
            var popup = Popup(safe, 640, 1230, "PAUSED", out var title);
            Set(view, "popPanel", popup);
            Set(view, "titleText", title);
            Set(view, "closeButton", CloseButton(popup, 930, -70));

            var inner = Sliced(Box("Inner", popup, 70, 150, 927, 680), "steel_well").transform;
            Set(view, "soundToggle", Row(inner, 0, "Sound"));
            Set(view, "musicToggle", Row(inner, 1, "Music"));
            Set(view, "vibrationToggle", Row(inner, 2, "Haptic"));

            Set(view, "homeButton", TextButton(Box("Home", popup, 90, 880, 410, 170), "btn_orange", "HOME", 68, out _));
            Set(view, "continueButton", TextButton(Box("Continue", popup, 567, 880, 410, 170), "btn_green", "CONTINUE", 62, out _));
            Set(view, "versionText", Caption(popup, "Version", 233, 1075, 600, 60, "Version", 40, Hex("9AA4C8")));
            Hazard(popup, 133, 1150, 800);
            return view;
        }

        private static SettingToggle Row(Transform inner, int index, string name)
        {
            var row = Sliced(Box(name, inner, 40, 60 + index * 200, 847, 160), "steel_card").transform;
            Caption(row, "Name", 175, 30, 380, 100, name, 66, align: TextAlignmentOptions.Left);
            Skin(Box("Icon", row, 46, 30, 96, 96), name == "Sound" ? "icon_sound" : name == "Music" ? "icon_music" : "icon_haptic");

            var track = Sliced(Box("Toggle", row, 575, 24, 234, 112), "toggle_track_on");
            var knob = Box("Knob", track.transform, 71, 10, 92, 92);
            knob.anchorMin = knob.anchorMax = new Vector2(0.5f, 0.5f);
            knob.anchoredPosition = new Vector2(60, 0);
            Picture(knob, Sprite("toggle_knob"));

            var toggle = track.gameObject.AddComponent<SettingToggle>();
            Set(toggle, "button", Button(track));
            Set(toggle, "track", track);
            Set(toggle, "knob", knob);
            Set(toggle, "onSprite", Sprite("toggle_track_on"));
            Set(toggle, "offSprite", Sprite("toggle_track_off"));
            return toggle;
        }

        private static WinOverlay BuildWin(Transform canvas)
        {
            var view = View<WinOverlay>("win_overlay", canvas, out var safe, Dim);
            Set(view, "coinsText", CoinPlate(safe, 60, 170));
            var rays = At("Rays", safe, Pin.Middle, -133, 460, 1446, 1373);
            Picture(rays, Sprite("rays"));
            rays.gameObject.AddComponent<UISpin>();
            Picture(Stretch("Confetti", safe), Sprite("confetti"));
            Picture(At("Title", safe, Pin.Middle, 69, 520, 1040, 281), Sprite("you_win"));
            Skin(At("Coins", safe, Pin.Middle, 230, 830, 720, 620), "coins_pile");
            Set(view, "rewardText", Label(At("Reward", safe, Pin.Middle, 189, 1480, 800, 180), "+90", 150, Hex("7CFF4A")));
            Set(view, "bossBonusText", Label(At("BossBonus", safe, Pin.Middle, 189, 1650, 800, 90), "BOSS BONUS +0", 62, Hex("FFD43A")));

            Set(view, "homeButton", TextButton(At("Home", safe, Pin.Top, 799, 175, 330, 130), "btn_octagon", "HOME", 52, out _));
            var claim = TextButton(At("Claim", safe, Pin.Bottom, 264, 1730, 650, 200), "btn_teal", "AD  CLAIM X2", 68, out _);
            Set(view, "claimButton", claim);
            Set(view, "nextButton", TextButton(At("Next", safe, Pin.Bottom, 330, 2040, 520, 160), "btn_green", "LEVEL 2", 86, out var next));
            Set(view, "nextText", next);
            view.transform.Find("SafeArea/Next").gameObject.AddComponent<UIPulse>();
            Set(view, "difficulty", Badge(At("BadgeSlot", safe, Pin.Bottom, 390, 1975, 400, 84), 0, 0, 400));
            return view;
        }

        private static DailyGiftPopup BuildDailyGift(Transform canvas)
        {
            var view = View<DailyGiftPopup>("daily_gift_popup", canvas, out var safe, Dim);
            // The panel ends right under the claim button and the hazard strip: no empty gap.
            var popup = Popup(safe, 683, 1190, "DAILY GIFT", out _);
            Set(view, "popPanel", popup);
            Set(view, "closeButton", CloseButton(popup, 930, -70));

            var inner = Sliced(Box("Inner", popup, 60, 110, 947, 990), "steel_well").transform;
            Caption(inner, "Hint", 40, 24, 867, 56, "Come back every day - day 7 is huge!", 40, Hex("3FE0D0"));

            var tiles = new Object[7];
            for (int i = 0; i < 6; i++)
            {
                var rect = Box($"Day{i + 1}", inner, 48 + i % 3 * 290, 100 + i / 3 * 255, 270, 235);
                tiles[i] = DayTile(rect, i + 1, false);
            }

            tiles[6] = DayTile(Box("Day7", inner, 48, 620, 851, 170), 7, true);
            Set(view, "tiles", tiles);

            Set(view, "claimButton", TextButton(Box("Claim", inner, 173, 810, 600, 150), "btn_orange", "CLAIM", 80, out var claim));
            Set(view, "claimText", claim);
            Hazard(popup, 133, 1130, 800);
            return view;
        }

        // One day of the strip: coin, reward, a glow under it when it is today's and a check when it is claimed.
        private static DailyDayTile DayTile(RectTransform rect, int day, bool wide)
        {
            var glow = Picture(Box("Highlight", rect, -30, -30, rect.sizeDelta.x + 60, rect.sizeDelta.y + 60), Sprite("glow"));
            glow.color = Hex("FFE14A");
            glow.gameObject.SetActive(false);

            string idle = wide ? "steel_tile_purple" : "steel_tile_teal";
            string current = wide ? "steel_tile_purple" : "steel_tile_gold";
            var background = Sliced(Stretch("Background", rect), idle);
            var tile = rect.gameObject.AddComponent<DailyDayTile>();
            Set(tile, "background", background);
            Set(tile, "idleSprite", Sprite(idle));
            Set(tile, "currentSprite", Sprite(current));
            Set(tile, "highlight", glow.gameObject);

            TMP_Text value;
            if (wide)
            {
                var title = Caption(rect, "Day", 40, 14, 460, 80, "DAY 7", 64, align: TextAlignmentOptions.Left);
                title.fontSharedMaterial = Outline("0B0E1C");
                value = Caption(rect, "Value", 40, 96, 460, 60, "0", 54, Hex("FFE14A"), TextAlignmentOptions.Left);
                Picture(Box("Coin", rect, 560, 30, 110, 110), Sprite("coin"));
                Picture(Box("Coin2", rect, 660, 30, 110, 110), Sprite("coin"));
            }
            else
            {
                Caption(rect, "Day", 10, 10, 250, 50, $"DAY {day}", 42);
                Picture(Box("Coin", rect, 80, 62, 110, 110), Sprite("coin"));
                value = Caption(rect, "Value", 10, 172, 250, 56, "0", 54);
            }

            var check = Node("Check", rect);
            check.anchorMin = check.anchorMax = new Vector2(1, 1);
            check.sizeDelta = new Vector2(60, 60);
            check.anchoredPosition = new Vector2(-30, -34);
            var circle = Picture(Stretch("Disc", check), Sprite("toggle_knob"));
            circle.color = Hex("2FC83A");
            var shortBar = Picture(Box("Short", check, 14, 30, 12, 24), Sprite("white"));
            shortBar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            var longBar = Picture(Box("Long", check, 30, 16, 12, 40), Sprite("white"));
            longBar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            check.gameObject.SetActive(false);

            Set(tile, "check", check.gameObject);
            Set(tile, "valueText", value);
            return tile;
        }

        private static OutOfArmorPopup BuildOutOfArmor(Transform canvas)
        {
            var view = View<OutOfArmorPopup>("out_of_armor_popup", canvas, out var safe, Dim);
            Set(view, "coinsText", CoinPlate(safe, 60, 170));
            var popup = Popup(safe, 620, 1370, "WRECKED!", out _);
            Set(view, "popPanel", popup);

            var inner = Sliced(Box("Inner", popup, 70, 150, 927, 730), "steel_well").transform;
            var zombie = ArtSprite("zombie");
            if (zombie != null) Picture(Box("Zombie", inner, 264, 20, 400, 400), zombie).preserveAspect = true;
            Set(view, "survivedText", Caption(inner, "Survived", 40, 440, 847, 80, "You survived 0 / 30 s", 58));
            var bar = Box("Bar", inner, 110, 550, 707, 70);
            Sliced(bar, "bar_track_panel");
            Set(view, "progressFill", Fill("Fill", bar, "bar_fill_red", 10));
            Set(view, "cheerText", Caption(inner, "Cheer", 40, 640, 847, 64, "So close to the safe zone!", 44, Hex("7CFF4A")));

            Set(view, "reviveButton", TextButton(Box("Revive", popup, 233, 905, 600, 180), "btn_teal", "REVIVE", 68, out var revive));
            Set(view, "reviveText", revive);
            Set(view, "retryButton", TextButton(Box("Retry", popup, 233, 1105, 600, 170), "btn_orange", "RETRY", 72, out _));
            Hazard(popup, 133, 1310, 800);
            Set(view, "homeButton", TextButton(At("Home", safe, Pin.Bottom, 384, 2120, 410, 180), "btn_octagon", "HOME", 68, out _));
            return view;
        }

        private static GarageScreen BuildGarage(Transform canvas)
        {
            var view = View<GarageScreen>("garage_screen", canvas, out var safe, Hex("10142A"));

            Sliced(At("Header", safe, Pin.Top, 0, -200, 1179, 600), "steel_panel");
            Hazard(At("HazardHolder", safe, Pin.Top, 0, 400, 1179, 24), 0, 0, 1179);
            Caption(At("Title", safe, Pin.Top, 390, 215, 520, 110), "Text", 0, 0, 520, 110, "GARAGE", 80);
            Set(view, "coinsText", CoinPlate(safe, 50, 210));
            var close = Skin(At("Close", safe, Pin.Top, 980, 205, 150, 150), "btn_octagon");
            CrossIcon(close.transform, 70);
            Set(view, "closeButton", Button(close));

            // The car area gives way on short screens: it hangs from the middle, the rows from the bottom.
            Picture(At("Glow", safe, Pin.Middle, 140, 520, 900, 640), Sprite("glow")).color = Hex("5C7CFF");
            Skin(At("Pedestal", safe, Pin.Middle, 210, 930, 760, 200), "pedestal");

            var rows = new Object[]
            {
                UpgradeCard(safe, 0, UpgradeType.Damage, "Turret Damage", "steel_tile_red"),
                UpgradeCard(safe, 1, UpgradeType.FireRate, "Fire Rate", "steel_tile_gold"),
                UpgradeCard(safe, 2, UpgradeType.Armor, "Armor", "steel_tile_green"),
                UpgradeCard(safe, 3, UpgradeType.CoinBonus, "Coin Bonus", "steel_tile_purple")
            };
            Set(view, "rows", rows);
            return view;
        }

        private static UpgradeRow UpgradeCard(Transform safe, int index, UpgradeType type, string name, string tile)
        {
            var card = Sliced(At(name, safe, Pin.Bottom, 50, 1190 + index * 292, 1079, 260), "steel_card").transform;
            var icon = Sliced(Box("Tile", card, 36, 40, 176, 176), tile).transform;
            var level = Caption(icon, "Level", 10, 40, 156, 96, "LV 0", 48);
            Caption(card, "Name", 245, 20, 480, 74, name, 52, align: TextAlignmentOptions.Left);
            var value = Caption(card, "Value", 245, 96, 480, 60, "", 38, Hex("7CFF4A"), TextAlignmentOptions.Left);
            var bar = Box("Bar", card, 245, 170, 440, 52);
            Sliced(bar, "bar_track_panel");
            var fill = Fill("Fill", bar, "bar_fill_orange", 8);
            var buy = TextButton(Box("Buy", card, 735, 55, 306, 140), "btn_green", "0", 60, out var cost);

            Slide(card, new Vector2(1250, 0), 0.5f + index * 0.07f);
            var row = card.gameObject.AddComponent<UpgradeRow>();
            Set(row, "type", (int)type);
            Set(row, "levelText", level);
            Set(row, "valueText", value);
            Set(row, "costText", cost);
            Set(row, "progressFill", fill);
            Set(row, "buyButton", buy);
            return row;
        }

        private static LoadingScreen BuildLoading(Transform canvas)
        {
            var root = Stretch("loading_screen", canvas);
            var view = root.gameObject.AddComponent<LoadingScreen>();
            Picture(Stretch("Background", root), Sprite("white"), true).color = Hex("0B0E1C");
            var overlay = Picture(Stretch("Gradient", root), Gradient(false));
            overlay.color = Hex("1C2240");
            var safe = Stretch("SafeArea", root);
            safe.gameObject.AddComponent<SafeArea>();

            var places = new[] { new Vector3(-30, 300, 300), new Vector3(950, 700, 260), new Vector3(60, 1500, 200),
                new Vector3(900, 1700, 330), new Vector3(120, 2250, 150) };
            foreach (var place in places)
                Picture(At("Gear", safe, Pin.Middle, place.x, place.y, place.z, place.z), Sprite("gear_bg")).color = new Color(0.56f, 0.59f, 0.72f, 0.08f);

            if (ArtSprite("logo") != null) Art(safe, Pin.Middle, "logo", 139, 260, 900);
            else
            {
                var logo = At("Logo", safe, Pin.Middle, 89, 420, 1000, 520);
                Caption(logo, "Armor", 0, 0, 1000, 260, "ARMOR", 240, Hex("FFE14A"));
                Caption(logo, "Rush", 0, 240, 1000, 280, "RUSH", 270, Hex("FF8A1A"));
            }

            Picture(At("Glow", safe, Pin.Middle, 190, 1300, 800, 480), Sprite("glow"));
            Art(safe, Pin.Middle, "car", 239, 1050, 700);
            Label(At("Loading", safe, Pin.Bottom, 189, 1850, 800, 110), "Loading..", 84);
            var bar = At("Bar", safe, Pin.Bottom, 82, 2004, 1014, 134);
            Sliced(bar, "bar_track_steel");
            Set(view, "barFill", Fill("Fill", bar, "bar_fill_green", 14));
            return view;
        }
    }
}
