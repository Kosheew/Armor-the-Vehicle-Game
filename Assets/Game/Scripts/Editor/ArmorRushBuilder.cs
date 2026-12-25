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
            LoadoutBuilder.Build();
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

        internal static GameObject CreateCanvas(string name, int order)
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
            Set(root, "look", LookScreenBuilder.Build(go.transform));
            Set(root, "win", PopupBuilder.BuildWin(go.transform));
            Set(root, "outOfArmor", PopupBuilder.BuildOutOfArmor(go.transform));
            Set(root, "settings", PopupBuilder.BuildSettings(go.transform));
            Set(root, "dailyGift", PopupBuilder.BuildDailyGift(go.transform));
            Set(root, "hub", MetaScreensBuilder.Build(go.transform, menu.GetComponentInChildren<HubNav>(true)));
            // Last, so the door covers every screen.
            var door = BuildDoor(go.transform);
            Set(root, "door", door);
            // The tutorial hand stands above the screens, below the loading canvas.
            var hint = CreateCanvas("HintCanvas", 50);
            hint.GetComponent<GraphicRaycaster>().enabled = false;
            HudBuilder.BuildHint(hint.transform, go.GetComponentInChildren<GarageScreen>(true), perks, door);
            return root;
        }

        private static TMP_Text RibbonText(RectTransform ribbon, string text, float size)
        {
            var label = Caption(ribbon, "Title", 146, -8, ribbon.sizeDelta.x - 292, ribbon.sizeDelta.y, text, size);
            label.fontSharedMaterial = Outline("6E2600");
            return label;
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

        private static DamageNumbers BuildDamageNumbers(Transform canvas)
        {
            var root = Stretch("DamageNumbers", canvas);
            var numbers = root.gameObject.AddComponent<DamageNumbers>();
            var labels = new Object[12];
            for (int i = 0; i < labels.Length; i++)
            {
                var rect = Node("Damage", root);
                rect.sizeDelta = new Vector2(220, 90);
                labels[i] = HudBuilder.Words(rect, "-20", 76f, "ffe45c", 9f);
                rect.gameObject.SetActive(false);
            }

            Set(numbers, "labels", labels);
            return numbers;
        }
    }
}
