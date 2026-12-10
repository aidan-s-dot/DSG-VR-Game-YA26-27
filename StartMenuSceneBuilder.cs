using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace DSG.VR.EditorTools
{
    /// <summary>
    /// Menu item "DSG > Build Start Menu Scenes".
    /// Builds two scenes from code so nobody has to hand-place UI:
    ///   Assets/Scenes/StartMenu.unity  (title, Start, Settings, Quit)
    ///   Assets/Scenes/TestRoom.unity   (what Start loads, with a Back button)
    /// and puts both at the top of the build's scene list.
    /// Each scene also gets a desktop (mouse and keyboard) rig used when no headset is running.
    /// Safe to run again: it rebuilds both scenes from scratch.
    /// </summary>
    public static class StartMenuSceneBuilder
    {
        const string SceneFolder = "Assets/Scenes";
        const string MenuScenePath = SceneFolder + "/StartMenu.unity";
        const string TestScenePath = SceneFolder + "/TestRoom.unity";

        // Calm, high-contrast palette (easy to read for older visitors at the exhibition).
        static readonly Color PanelColor   = new Color(0.11f, 0.15f, 0.22f, 0.95f);
        static readonly Color TitleColor   = new Color(1.00f, 0.95f, 0.85f);
        static readonly Color BodyColor    = new Color(0.85f, 0.88f, 0.92f);
        static readonly Color ButtonColor  = new Color(0.96f, 0.74f, 0.35f);
        static readonly Color ButtonHover  = new Color(1.00f, 0.85f, 0.55f);
        static readonly Color ButtonPress  = new Color(0.80f, 0.58f, 0.22f);
        static readonly Color ButtonText   = new Color(0.12f, 0.12f, 0.14f);

        // 1 UI unit = 1.5 mm, so a 1000 x 760 canvas is 1.5 m x 1.14 m in the world.
        const float CanvasScale = 0.0015f;

        static Font uiFont;
        static Sprite roundedSprite;

        [MenuItem("DSG/Build Start Menu Scenes")]
        public static void Build()
        {
            GameObject rigPrefab = FindXrOriginPrefab();
            if (rigPrefab == null)
            {
                EditorUtility.DisplayDialog("XR Origin not found",
                    "Couldn't find the 'XR Origin (XR Rig)' prefab.\n\n" +
                    "Open Window > Package Manager > XR Interaction Toolkit > Samples and import 'Starter Assets', then run DSG > Build Start Menu Scenes again.",
                    "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.IsValidFolder(SceneFolder)) AssetDatabase.CreateFolder("Assets", "Scenes");

            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            roundedSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            BuildMenuScene(rigPrefab);
            BuildTestRoom(rigPrefab);
            PutScenesFirstInBuild();

            EditorSceneManager.OpenScene(MenuScenePath);
            EditorUtility.DisplayDialog("Start menu built",
                "Created StartMenu and TestRoom in Assets/Scenes and added them to the build (StartMenu first).\n\n" +
                "Press Play with a headset on Link/SteamVR, or without one (e.g. on a Mac) to get mouse-and-keyboard desktop mode.",
                "Nice");
        }

        // ---------------- Scenes ----------------

        static void BuildMenuScene(GameObject rigPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = CreateEnvironment(rigPrefab);

            Canvas canvas = CreateWorldCanvas("Start Menu Canvas", new Vector3(0f, 1.4f, 2f), new Vector2(1000f, 760f), cam);
            var controller = canvas.gameObject.AddComponent<StartMenuController>();

            // Main panel
            GameObject main = CreatePanel(canvas.transform, "Main Panel");
            CreateText(main.transform, "Title", "Dementia: A Care Partner's Lens", 64, TitleColor, 90, FontStyle.Bold);
            CreateText(main.transform, "Subtitle", "VR headset test build", 34, BodyColor, 50, FontStyle.Italic);
            CreateSpacer(main.transform, 20);
            CreateButton(main.transform, "Start", controller.StartGame);
            CreateButton(main.transform, "Settings", controller.OpenSettings);
            CreateButton(main.transform, "Quit", controller.Quit);
            Text status = CreateText(main.transform, "Status", "", 28, BodyColor, 70, FontStyle.Normal);

            // Settings panel (hidden until Settings is pressed)
            GameObject settings = CreatePanel(canvas.transform, "Settings Panel");
            CreateText(settings.transform, "Title", "Settings: headset check", 54, TitleColor, 80, FontStyle.Bold);
            Text info = CreateText(settings.transform, "Headset Info", "Checking headset...", 28, BodyColor, 330, FontStyle.Normal);
            info.alignment = TextAnchor.UpperLeft;
            CreateButton(settings.transform, "Recenter view", controller.Recenter);
            CreateButton(settings.transform, "Back", controller.ShowMain);
            settings.SetActive(false);

            controller.mainPanel = main;
            controller.settingsPanel = settings;
            controller.statusText = status;
            controller.headsetInfoText = info;
            EditorUtility.SetDirty(controller);

            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }

        static void BuildTestRoom(GameObject rigPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = CreateEnvironment(rigPrefab);

            // A table-height block and a box for a sense of scale.
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "Table (scale check, 75 cm high)";
            table.transform.position = new Vector3(0f, 0.375f, 1.2f);
            table.transform.localScale = new Vector3(1.2f, 0.75f, 0.6f);
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Box (20 cm)";
            box.transform.position = new Vector3(0.3f, 0.85f, 1.2f);
            box.transform.localScale = Vector3.one * 0.2f;

            Canvas canvas = CreateWorldCanvas("Test Room Canvas", new Vector3(0f, 1.6f, 2.2f), new Vector2(900f, 420f), cam);
            var back = canvas.gameObject.AddComponent<ReturnToMenu>();
            GameObject panel = CreatePanel(canvas.transform, "Panel");
            CreateText(panel.transform, "Title", "Scene loading works", 54, TitleColor, 80, FontStyle.Bold);
            CreateText(panel.transform, "Body", "This is a placeholder for the game. The table should look about waist height.", 30, BodyColor, 100, FontStyle.Normal);
            CreateButton(panel.transform, "Back to menu", back.BackToMenu);

            EditorSceneManager.SaveScene(scene, TestScenePath);
        }

        static Camera CreateEnvironment(GameObject rigPrefab)
        {
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(2f, 1f, 2f); // 20 m x 20 m

            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.transform.position = Vector3.zero;

            if (Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));

            // Mouse-and-keyboard rig for running without a headset (MacBook, or a PC with no headset).
            // Starts switched off; DesktopModeSwitcher turns it on when no headset is running.
            var desktopRig = new GameObject("Desktop Rig (no headset)", typeof(DesktopCameraController));
            var desktopCamGo = new GameObject("Desktop Camera", typeof(Camera), typeof(AudioListener));
            desktopCamGo.tag = "MainCamera";
            desktopCamGo.transform.SetParent(desktopRig.transform, false);
            desktopCamGo.transform.localPosition = new Vector3(0f, 1.6f, 0f); // standing eye height
            var desktopCam = desktopCamGo.GetComponent<Camera>();
            desktopCam.nearClipPlane = 0.05f;
            desktopCam.fieldOfView = 70f;
            desktopRig.GetComponent<DesktopCameraController>().cameraTransform = desktopCamGo.transform;
            desktopRig.SetActive(false);

            var switcher = new GameObject("VR or Desktop Mode").AddComponent<DesktopModeSwitcher>();
            switcher.xrRig = rig;
            switcher.desktopRig = desktopRig;
            switcher.desktopCamera = desktopCam;

            return rig.GetComponentInChildren<Camera>(true);
        }

        static void PutScenesFirstInBuild()
        {
            var ours = new[] { MenuScenePath, TestScenePath };
            var list = ours.Select(p => new EditorBuildSettingsScene(p, true)).ToList();
            list.AddRange(EditorBuildSettings.scenes.Where(s => !ours.Contains(s.path)));
            EditorBuildSettings.scenes = list.ToArray();
        }

        static GameObject FindXrOriginPrefab()
        {
            string[] paths = AssetDatabase.FindAssets("XR Origin t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath)
                .ToArray();

            string best = paths.FirstOrDefault(p => Path.GetFileName(p) == "XR Origin (XR Rig).prefab")
                       ?? paths.FirstOrDefault(p => p.Contains("Starter Assets"))
                       ?? paths.FirstOrDefault();
            return best == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(best);
        }

        // ---------------- UI helpers ----------------

        static Canvas CreateWorldCanvas(string name, Vector3 position, Vector2 size, Camera cam)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;

            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.position = position;
            rt.localScale = Vector3.one * CanvasScale;

            go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f; // sharper text in the headset

            // Mouse clicks in desktop mode. Off by default; DesktopModeSwitcher turns it on.
            go.AddComponent<GraphicRaycaster>().enabled = false;
            return canvas;
        }

        static GameObject CreatePanel(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform);

            var img = go.GetComponent<Image>();
            img.sprite = roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = PanelColor;

            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(50, 50, 40, 40);
            layout.spacing = 20;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return go;
        }

        static Text CreateText(Transform parent, string name, string content, int size, Color color, float height, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, false);

            var t = go.GetComponent<Text>();
            t.font = uiFont;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = height;
            le.preferredWidth = 880;
            return t;
        }

        static void CreateSpacer(Transform parent, float height)
        {
            var go = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;
        }

        static Button CreateButton(Transform parent, string label, UnityAction onClick)
        {
            var go = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            img.sprite = roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white; // tinted by the button's colour block

            var btn = go.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = ButtonColor;
            colors.highlightedColor = ButtonHover;
            colors.pressedColor = ButtonPress;
            colors.selectedColor = ButtonColor; // don't stay "lit" after a click
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            UnityEventTools.AddPersistentListener(btn.onClick, onClick);

            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = 520;
            le.preferredHeight = 100;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            Stretch((RectTransform)labelGo.transform);
            var t = labelGo.GetComponent<Text>();
            t.font = uiFont;
            t.text = label;
            t.fontSize = 48;
            t.fontStyle = FontStyle.Bold;
            t.color = ButtonText;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            return btn;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
