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
            var rect = At("LiveCar", screen, Pin.Middle, 90, 440, 1000, 750);
            rect.SetSiblingIndex(screen.Find("Pedestal").GetSiblingIndex() + 1);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;

            var preview = rect.gameObject.AddComponent<GaragePreview>();
            Set(preview, "stage", stage);
            Set(preview, "turntable", turntable);
            Set(preview, "kit", model.GetComponent<CarKit>());

            var banner = At("NewPart", screen, Pin.Middle, 239, 560, 700, 184);
            Sliced(banner, "ribbon_orange_hazard");
            RibbonText(banner, "NEW PART!", 76);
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
            caption.textWrappingMode = TextWrappingModes.Normal;
            caption.rectTransform.sizeDelta = new Vector2(1060, 180);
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

        private static void Art(Transform parent, string name, float x, float y, float size)
        {
            var sprite = ArtSprite(name);
            if (sprite != null) Picture(At(name, parent, Pin.Middle, x, y, size, size), sprite).preserveAspect = true;
        }

        private static MainMenuScreen BuildMenu(Transform canvas)
        {
            // No background: the road and the car behind it are the menu's picture.
            var view = View<MainMenuScreen>("main_menu_screen", canvas, out var safe);
            Shade(view.transform, "TopShade", true, 920f, 0.85f);
            Shade(view.transform, "BottomShade", false, 900f, 0.8f);

            var coins = CoinPlate(safe, 50, 150);
            Set(view, "coinsText", coins);
            Slide(coins.transform.parent, new Vector2(-500, 0), 0.05f);
            var settings = RoundButton(safe, "Settings", 969, 130, Icon("gear"), 104);
            Set(view, "settingsButton", settings);
            Slide(settings.transform, new Vector2(320, 0), 0.05f);

            var logo = At("Logo", safe, Pin.Top, 274, 330, 630, 630);
            if (ArtSprite("logo") != null) Picture(Stretch("Picture", logo), ArtSprite("logo")).preserveAspect = true;
            else
            {
                Caption(logo, "Armor", -150, 40, 930, 240, "ARMOR", 230, Hex("FFE14A"));
                Caption(logo, "Rush", -150, 250, 930, 250, "RUSH", 250, Hex("FF8A1A"));
            }

            Slide(logo, new Vector2(0, 1100), 0f);

            var garage = SideTile(safe, "Garage", 40, "btn_octagon", ArtSprite("car"), "GARAGE");
            Set(view, "garageButton", garage);
            Slide(garage.transform, new Vector2(-560, 0), 0.1f);
            var daily = SideTile(safe, "Daily", 939, "btn_orange", Icon("calendar"), "DAILY");
            var badge = Skin(Box("Badge", daily.transform, 96, -30, 130, 74), "pill_red");
            Set(view, "dailyButton", daily);
            Set(view, "dailyBadge", badge.gameObject);
            Set(view, "dailyText", Caption(badge.transform, "Reward", 10, -2, 110, 70, "+50", 40));
            Slide(daily.transform, new Vector2(560, 0), 0.14f);

            // The steel frame is the button, the orange plate with the warning patches lies on it.
            var frame = Sliced(At("Play", safe, Pin.Bottom, 217, 2040, 745, 250), "btn_steel");
            var face = Sliced(Box("Face", frame.transform, 24, 20, 697, 194), "btn_orange_hazard").transform;
            var level = Caption(face, "Label", 112, -8, 473, 194, "LEVEL 1", 104);
            level.fontSharedMaterial = Outline("6E2600");
            var play = Button(frame);
            Set(view, "playButton", play);
            Set(view, "levelText", level);
            Slide(play.transform, new Vector2(0, -620), 0.08f);
            play.gameObject.AddComponent<UIPulse>();
            var difficulty = Badge(safe, 429, 1984);
            Set(view, "difficulty", difficulty);
            Slide(difficulty, new Vector2(0, -620), 0.08f);
            return view;
        }

        // A side entry of the main menu: a picture on a steel or orange plate and a label strip under it.
        private static Button SideTile(Transform safe, string name, float x, string sprite, Sprite picture, string text)
        {
            var image = Skin(At(name, safe, Pin.Top, x, 400, 200, 200), sprite);
            Picture(Box("Picture", image.transform, 28, 14, 144, 144), picture).preserveAspect = true;
            var strip = Sliced(Box("Strip", image.transform, -14, 172, 228, 74), "steel_plaque", true).transform;
            Caption(strip, "Label", 14, -4, 200, 74, text, 42);
            return Button(image);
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
            return Generated(top ? "shade_top" : "shade_bottom", 4, 128, (x, y) => Smooth(top ? y : 1f - y));
        }

        // Clear in the middle, opaque in the corners.
        private static Sprite DangerEdge()
        {
            return Generated("danger_edge", 128, 256, (x, y) =>
                Smooth(Mathf.InverseLerp(0.75f, 1.35f, new Vector2(x * 2f - 1f, y * 2f - 1f).magnitude)));
        }

        private static float Smooth(float k) => k * k * (3f - 2f * k);

        // A white picture whose alpha is given by a formula of 0..1 coordinates; drawn once.
        private static Sprite Generated(string name, int width, int height, System.Func<float, float, float> alpha)
        {
            string path = $"Assets/Game/Art/UI/Sprites/{name}.png";
            if (!System.IO.File.Exists(path))
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(x / (width - 1f), y / (height - 1f))));
                }

                System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }

            return UIKit.Sprite(name);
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

        private static HudScreen BuildHud(Transform canvas)
        {
            var view = View<HudScreen>("gameplay_screen", canvas, out var safe);

            var pause = RoundButton(safe, "Pause", 40, 150, Sprite("icon_pause"), 96);
            Set(view, "pauseButton", pause);
            Slide(pause.transform, new Vector2(0, 450), 0.05f);
            var coins = CoinPlate(safe, 799, 170);
            Set(view, "coinsText", coins);
            Slide(coins.transform.parent, new Vector2(0, 450), 0.1f);

            // The clock makes room for the perk choice; on a boss level its two parts are hidden for good.
            var clock = Stretch("Clock", safe);
            var plaque = Sliced(At("TimePlaque", clock, Pin.Top, 424, 140, 331, 230), "steel_plaque").transform;
            Slide(plaque, new Vector2(0, 500), 0f);
            Caption(plaque, "Title", 0, 18, 331, 56, "TIME", 42, Hex("FCDF3F"));
            Set(view, "timeText", Caption(plaque, "Value", 20, 68, 291, 140, "30", 116));

            var zone = At("SafeZone", clock, Pin.Top, 140, 420, 899, 84);
            Sliced(zone, "bar_track_steel");
            Slide(zone, new Vector2(0, 750), 0.12f);
            Set(view, "safeZoneFill", Fill("Fill", zone, "bar_fill_green", 9));
            Set(view, "safeZoneText", Label(Stretch("Text", zone), "SAFE ZONE 0%", 50));

            var hint = At("AimHint", safe, Pin.Bottom, 39, 1950, 1101, 90);
            Label(hint, "Drag to aim the turret", 60);
            Set(view, "aimHint", hint.gameObject);

            var panel = Sliced(At("ArmorPanel", safe, Pin.Bottom, 70, 2250, 1039, 220), "steel_plaque").transform;
            Slide(panel, new Vector2(0, -500), 0.06f);
            Picture(Box("Icon", panel, 28, 20, 90, 90), Icon("shield")).preserveAspect = true;
            Caption(panel, "Title", 134, 28, 360, 74, "ARMOR", 52, align: TextAlignmentOptions.Left);
            Set(view, "armorText", Caption(panel, "Value", 500, 28, 505, 74, "150 / 150", 54, align: TextAlignmentOptions.Right));
            var bar = Box("Bar", panel, 30, 122, 979, 66);
            Sliced(bar, "bar_track_panel");
            Set(view, "armorFill", Fill("Fill", bar, "bar_fill_green", 8));
            Set(view, "armorSprite", Sprite("bar_fill_green"));
            Set(view, "lowArmorSprite", Sprite("bar_fill_red"));
            BuildBossHud(safe, plaque, zone);
            BuildPerkHud(safe, clock.gameObject);
            return view;
        }

        // The toast, the row of picked perks, and the choice itself: a card per gate, the time left and Reroll.
        private static void BuildPerkHud(Transform safe, GameObject clock)
        {
            var root = Stretch("PerkHud", safe);
            var hud = root.gameObject.AddComponent<PerkHud>();
            Set(hud, "clockRoot", clock);

            var window = Stretch("GateWindow", root);
            Set(hud, "windowRoot", window.gameObject);
            const int count = 3;
            var cards = new Object[count];
            var cardFrames = new Object[count];
            var cardIcons = new Object[count];
            var cardNames = new Object[count];
            var cardEffects = new Object[count];
            for (int i = 0; i < count; i++)
            {
                var card = At("Card", window, Pin.Top, 409.5f, 560, 360, 300);
                cards[i] = card;
                Sliced(card, "slot_frame").color = Hex("D8DEF5");
                cardFrames[i] = Sliced(Box("Plate", card, 6, 6, 348, 288), "slot_frame");
                var icon = Picture(Box("Icon", card, 110, 14, 140, 140), null);
                icon.preserveAspect = true;
                cardIcons[i] = icon;
                cardNames[i] = Caption(card, "Name", 26, 156, 308, 64, "", 46);
                cardEffects[i] = Caption(card, "Effect", 26, 220, 308, 56, "", 40);
            }

            Set(hud, "cards", cards);
            Set(hud, "cardFrames", cardFrames);
            Set(hud, "cardIcons", cardIcons);
            Set(hud, "cardNames", cardNames);
            Set(hud, "cardEffects", cardEffects);

            Label(At("Hint", window, Pin.Top, 89, 880, 1001, 70), "Shoot a gate to take its perk", 50);
            var bar = At("Time", window, Pin.Top, 290, 960, 600, 46);
            Sliced(bar, "bar_track_steel");
            Set(hud, "windowFill", Fill("Fill", bar, "bar_fill_yellow", 7));

            const int slots = 3;
            var row = At("PerkRow", root, Pin.Bottom, 70, 2060, 540, 164);
            var roots = new Object[slots];
            var frames = new Object[slots];
            var icons = new Object[slots];
            var names = new Object[slots];
            var stacks = new Object[slots];
            for (int i = 0; i < slots; i++)
            {
                var slot = Box("Slot", row, i * 184, 0, 164, 164);
                roots[i] = slot.gameObject;
                frames[i] = Sliced(Box("Frame", slot, 0, 0, 164, 164), "slot_frame");
                Sliced(Box("Inner", slot, 6, 6, 152, 152), "slot_plate");
                var icon = Picture(Box("Icon", slot, 17, 12, 130, 130), null);
                icon.preserveAspect = true;
                icon.enabled = false;
                icons[i] = icon;
                names[i] = Caption(slot, "Name", 12, 37, 140, 90, "", 34);
                stacks[i] = Caption(slot, "Stack", 54, 112, 100, 48, "", 42, align: TextAlignmentOptions.Right);
                slot.gameObject.SetActive(false);
            }

            Set(hud, "slotRoots", roots);
            Set(hud, "slotFrames", frames);
            Set(hud, "slotIcons", icons);
            Set(hud, "slotNames", names);
            Set(hud, "slotStacks", stacks);

            var toast = At("PerkToast", root, Pin.Top, 90, 540, 1000, 110);
            Set(hud, "toastText", Label(toast, "", 76, Hex("FCDF3F")));
            toast.gameObject.SetActive(false);

            var reroll = TextButton(At("RerollButton", root, Pin.Bottom, 340, 1870, 500, 150), "btn_teal", "REROLL", 62,
                out _, "playAd");
            Set(hud, "rerollButton", reroll);
            reroll.gameObject.SetActive(false);
        }

        // The boss bar replaces the time plaque and the safe zone bar on a boss level.
        private static void BuildBossHud(Transform safe, Transform plaque, RectTransform zone)
        {
            var root = Stretch("BossHud", safe);
            var hud = root.gameObject.AddComponent<BossHud>();

            // Behind the bar, and past the safe area to the edges of the screen.
            var vignette = Picture(Stretch("Vignette", safe.parent), DangerEdge());
            vignette.transform.SetAsFirstSibling();
            vignette.color = Hex("E8142A");
            Set(hud, "vignette", vignette);

            var bar = At("BossBar", root, Pin.Top, 170, 400, 939, 100);
            Sliced(bar, "bar_track_panel");
            Set(hud, "barRoot", bar);
            // The boss bar is tinted by the script (calm or stunned), so its fills are the neutral white sprite.
            var ghost = Fill("Ghost", bar, "bar_fill_white", 10);
            ghost.color = Hex("FFD43A");
            Set(hud, "ghost", ghost);
            var bossFill = Fill("Fill", bar, "bar_fill_white", 10);
            bossFill.color = Hex("FF5A68");
            Set(hud, "fill", bossFill);
            var name = Sliced(Box("Name", bar, 330, -80, 280, 84), "steel_plaque").transform;
            Caption(name, "Label", 20, 0, 240, 74, "BOSS", 54, Hex("FF5A68"));
            Picture(Box("Skull", bar, -120, -34, 170, 170), Icon("skull")).preserveAspect = true;

            var meter = At("SlamMeter", root, Pin.Middle, 330, 1050, 520, 60);
            Sliced(meter, "bar_track_panel");
            Set(hud, "meterRoot", meter.gameObject);
            Set(hud, "meterFill", Fill("Fill", meter, "bar_fill_orange", 6));
            Label(Box("Hint", meter, 0, 70, 520, 70), "SHOOT IT TO STOP THE SLAM!", 40, Hex("FFD43A"));

            var banner = At("Banner", root, Pin.Top, 160, 1060, 859, 200);
            Sliced(banner, "ribbon_orange_hazard");
            Set(hud, "bannerRoot", banner.gameObject.AddComponent<CanvasGroup>());
            Set(hud, "bannerText", RibbonText(banner, "BOSS!", 110));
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

        private static GarageScreen BuildGarage(Transform canvas)
        {
            var view = View<GarageScreen>("garage_screen", canvas, out var safe);
            Backdrop(view.transform, 0.35f);

            Set(view, "coinsText", CoinPlate(safe, 40, 140));
            Set(view, "closeButton", Button(Skin(At("Close", safe, Pin.Top, 999, 135, 140, 140), "btn_close_hex")));
            var ribbon = At("Title", safe, Pin.Top, 230, 300, 720, 184);
            Sliced(ribbon, "ribbon_orange_hazard");
            RibbonText(ribbon, "GARAGE", 92);

            // The car area gives way on short screens: it hangs from the middle, the rows from the bottom.
            Picture(At("Pedestal", safe, Pin.Middle, 174, 850, 830, 358), Icon("pedestal")).preserveAspect = true;

            var rows = new Object[]
            {
                UpgradeCard(safe, 0, UpgradeType.Damage, "Turret Damage", "turret"),
                UpgradeCard(safe, 1, UpgradeType.FireRate, "Fire Rate", "bolt"),
                UpgradeCard(safe, 2, UpgradeType.Armor, "Armor", "shield"),
                UpgradeCard(safe, 3, UpgradeType.CoinBonus, "Coin Bonus", "coins")
            };
            Set(view, "rows", rows);
            return view;
        }

        private static UpgradeRow UpgradeCard(Transform safe, int index, UpgradeType type, string name, string icon)
        {
            var card = Sliced(At(name, safe, Pin.Bottom, 40, 1310 + index * 262, 1099, 236), "steel_card").transform;
            Sliced(Box("Well", card, 26, 24, 180, 180), "steel_well");
            Picture(Box("Icon", card, 41, 39, 150, 150), Icon(icon)).preserveAspect = true;
            Caption(card, "Name", 230, 20, 490, 70, name, 54, align: TextAlignmentOptions.Left);
            var level = Caption(card, "Level", 230, 92, 140, 60, "LV 0", 42, Hex("FCDF3F"), TextAlignmentOptions.Left);
            var value = Caption(card, "Value", 376, 92, 344, 60, "", 42, Hex("7CFF4A"), TextAlignmentOptions.Left);
            var bar = Box("Bar", card, 230, 160, 490, 42);
            Sliced(bar, "bar_track_panel");
            var fill = Fill("Fill", bar, "bar_fill_orange", 6);
            var buy = TextButton(Box("Buy", card, 742, 46, 330, 140), "btn_green", "0", 60, out var cost, "coin");

            Slide(card, new Vector2(1250, 0), 0.5f + index * 0.07f);
            var row = card.gameObject.AddComponent<UpgradeRow>();
            Set(row, "type", (int)type);
            Set(row, "levelText", level);
            Set(row, "valueText", value);
            Set(row, "costText", cost);
            Set(row, "costIcon", buy.transform.Find("Content/Icon").gameObject);
            Set(row, "progressFill", fill);
            Set(row, "buyingFill", Sprite("bar_fill_orange"));
            Set(row, "maxedFill", Sprite("bar_fill_green"));
            Set(row, "lockedSprite", Sprite("btn_steel_disabled"));
            Set(row, "maxedSprite", Sprite("btn_gold"));
            Set(row, "buyButton", buy);
            return row;
        }

        private static LoadingScreen BuildLoading(Transform canvas)
        {
            var root = Stretch("loading_screen", canvas);
            var view = root.gameObject.AddComponent<LoadingScreen>();
            Backdrop(root, 0.25f);
            var safe = Stretch("SafeArea", root);
            safe.gameObject.AddComponent<SafeArea>();

            if (ArtSprite("logo") != null) Art(safe, "logo", 139, 300, 900);
            else
            {
                var logo = At("Logo", safe, Pin.Middle, 89, 420, 1000, 520);
                Caption(logo, "Armor", 0, 0, 1000, 260, "ARMOR", 240, Hex("FFE14A"));
                Caption(logo, "Rush", 0, 240, 1000, 280, "RUSH", 270, Hex("FF8A1A"));
            }

            Art(safe, "car", 214, 1150, 750);
            var bar = At("Bar", safe, Pin.Bottom, 140, 2080, 899, 90);
            Sliced(bar, "bar_track_steel");
            Set(view, "barFill", Fill("Fill", bar, "bar_fill_yellow", 9));
            Set(view, "percentText", Label(Stretch("Percent", bar), "0%", 50));
            Label(At("Loading", safe, Pin.Bottom, 189, 2190, 800, 80), "Loading...", 54);
            Label(At("Tip", safe, Pin.Bottom, 89, 2290, 1001, 70), "Tip: shoot a gate to take its perk", 42, Hex("C9C4D8"));
            return view;
        }
    }
}
