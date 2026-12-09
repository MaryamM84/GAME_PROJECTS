using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ChickenShooter.Editor
{
    public static partial class ProjectSetup
    {
        static readonly Color Ink = new(.92f, .97f, 1);
        static readonly Color Panel = new(.047f, .073f, .14f, .97f);
        static readonly Color ButtonColor = new(.13f, .26f, .41f);

        static void BuildScene(string name, LevelDataSO[] levels, InputActionAsset input, LevelDataSO level,
            Action<Camera, GameUI> configure)
        {
            string path = Scenes + name + ".unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                EditorSceneManager.OpenScene(path);
                var existing = UnityEngine.Object.FindAnyObjectByType<GameManager>();
                if (existing && existing.Levels != null && existing.Levels.Length == 3 &&
                    existing.Levels.All(asset => asset)) return;
            }
            int levelIndex = name == "MainMenu" ? 0 : name[name.Length - 1] - '0';
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Creating a scene unloads assets that were only referenced by local variables.
            levels = Enumerable.Range(1, 3).Select(i => LoadData<LevelDataSO>($"Level {i}")).ToArray();
            level = levelIndex == 0 ? null : levels[levelIndex - 1];
            input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);

            var host = new GameObject("Game Manager");
            var manager = new SerializedObject(host.AddComponent<GameManager>());
            var config = manager.FindProperty("levels");
            config.arraySize = levels.Length;
            for (int i = 0; i < levels.Length; i++) config.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
            manager.ApplyModifiedPropertiesWithoutUndo();

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0, 0, -10);
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.orthographic = true;
            camera.orthographicSize = 5;
            camera.clearFlags = CameraClearFlags.SolidColor;
            Color[] backgrounds = { new(.023f, .055f, .12f), new(.105f, .057f, .04f), new(.075f, .026f, .12f) };
            camera.backgroundColor = backgrounds[level == null ? 0 : level.index - 1];
            Decorate(level == null ? 1 : level.index, camera.backgroundColor);

            var eventObject = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var module = eventObject.GetComponent<InputSystemUIInputModule>();
            module.UnassignActions();
            var moduleSettings = new SerializedObject(module);
            moduleSettings.FindProperty("m_ActionsAsset").objectReferenceValue = input;
            moduleSettings.FindProperty("m_PointAction").objectReferenceValue = ActionReference(input, "UI/Point");
            moduleSettings.FindProperty("m_LeftClickAction").objectReferenceValue = ActionReference(input, "UI/Click");
            moduleSettings.FindProperty("m_MoveAction").objectReferenceValue = ActionReference(input, "UI/Navigate");
            moduleSettings.FindProperty("m_SubmitAction").objectReferenceValue = ActionReference(input, "UI/Submit");
            moduleSettings.ApplyModifiedPropertiesWithoutUndo();

            var root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1000, 680);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var ui = root.AddComponent<GameUI>();
            if (level == null)
            {
                MakeMenu(root.transform, ui);
                eventObject.GetComponent<EventSystem>().firstSelectedGameObject = ui.newGame.gameObject;
            }
            else
            {
                MakeHud(root.transform, ui, level);
                configure(camera, ui);
            }
            EditorSceneManager.SaveScene(scene, path);
        }

        static InputActionReference ActionReference(InputActionAsset input, string name)
        {
            var actionId = input.FindAction(name, true).id;
            return AssetDatabase.LoadAllAssetsAtPath(InputPath).OfType<InputActionReference>()
                .First(reference => reference.action?.id == actionId);
        }

        static void Decorate(int level, Color background)
        {
            var decoration = new GameObject("Temporary Background");
            var star = SpriteFor("Star", Vector2.one * .12f, 0);
            var planet = SpriteFor("Planet", Vector2.one * 3.2f, 0);
            var random = new System.Random(941 + level);
            for (int i = 0; i < 95; i++)
            {
                var point = new GameObject("Star").AddComponent<SpriteRenderer>();
                point.transform.SetParent(decoration.transform);
                point.transform.position = new Vector3((float)random.NextDouble() * 24 - 12, (float)random.NextDouble() * 10 - 5);
                point.transform.localScale = Vector3.one * (.22f + (float)random.NextDouble() * .5f);
                point.sprite = star;
                point.sharedMaterial = TemporaryMaterial();
                point.color = Color.Lerp(background, Ink, .27f + (float)random.NextDouble() * .38f);
                point.sortingOrder = -8;
            }

            var body = new GameObject("Planet").AddComponent<SpriteRenderer>();
            body.transform.SetParent(decoration.transform);
            body.transform.position = new Vector3(level == 2 ? -3.4f : 3.6f, level == 3 ? -.6f : -2.35f);
            body.transform.localScale = Vector3.one * (level == 2 ? 1.65f : 1);
            body.sprite = planet;
            body.sharedMaterial = TemporaryMaterial();
            body.color = level switch
            {
                1 => new Color(.06f,.19f,.32f),
                2 => new Color(.28f,.15f,.08f),
                _ => new Color(.2f,.09f,.33f)
            };
            body.sortingOrder = -9;
        }

        static void MakeMenu(Transform root, GameUI ui)
        {
            var box = Picture(root, "Main Menu", new Vector2(0, 0), new Vector2(580, 536), Panel).transform;
            Label(box, "Chicken Shooter", 44, 203, 530);
            ui.newGame = MakeButton(box, "New Game", 123);
            ui.continueGame = MakeButton(box, "Continue", 66);
            Label(box, "Music Volume", 18, 8, 320);
            ui.music = Volume(box, "Music", -23);
            Label(box, "SFX Volume", 18, -57, 320);
            ui.sfx = Volume(box, "SFX", -88);
            ui.quit = MakeButton(box, "Exit", -151);
            Label(box, "WASD / Arrows  Move     Space  Fire     X  Missile     Esc  Pause", 18, -223, 565);
        }

        static void MakeHud(Transform root, GameUI ui, LevelDataSO level)
        {
            var top = Picture(root, "HUD Top", new Vector2(0, -33), new Vector2(690, 62), Panel);
            Anchor(top.rectTransform, new Vector2(.5f, 1));
            ui.statistics = Label(top.transform, "", 21, 12, 680);
            var foodLabel = Label(top.transform, "Food", 15, -13, 75);
            foodLabel.rectTransform.anchoredPosition = new Vector2(-125, -13);
            ui.foodFill = Meter(top.transform, "Food", new Vector2(35, -13), new Vector2(240, 13), new Color(.43f, .95f, .48f));
            var boss = Picture(root, "Boss Bar", new Vector2(0, -90), new Vector2(450, 49), Panel);
            Anchor(boss.rectTransform, new Vector2(.5f, 1));
            Label(boss.transform, level.boss.title, 19, 10, 400);
            ui.bossBar = boss.gameObject;
            ui.bossFill = Meter(boss.transform, "Boss Health", new Vector2(0, -13), new Vector2(385, 10), new Color(1, .34f, .43f));
            ui.bossBar.SetActive(false);

            ui.missileFlash = Picture(root, "Missile Flash", Vector2.zero, Vector2.zero, new Color(.55f, .88f, 1, .55f));
            ui.missileFlash.rectTransform.anchorMin = Vector2.zero;
            ui.missileFlash.rectTransform.anchorMax = Vector2.one;
            ui.missileFlash.enabled = false;
            ui.announcement = Label(root, "", 47, 28, 670);

            var pause = Picture(root, "Pause", Vector2.zero, new Vector2(450, 295), Panel).transform;
            ui.pausePanel = pause.gameObject;
            Label(pause, "Paused", 40, 88, 410);
            ui.resume = MakeButton(pause, "Resume", 8);
            ui.menu = MakeButton(pause, "Main Menu", -58);
            ui.pausePanel.SetActive(false);

            var end = Picture(root, "Campaign Result", Vector2.zero, new Vector2(450, 315), Panel).transform;
            ui.endPanel = end.gameObject;
            ui.endTitle = Label(end, "", 43, 102, 420);
            ui.endScore = Label(end, "", 22, 46, 405);
            ui.retry = MakeButton(end, "Retry", -17);
            ui.replay = MakeButton(end, "New Campaign", -17);
            ui.endMenu = MakeButton(end, "Main Menu", -80);
            ui.endPanel.SetActive(false);
        }

        static void Anchor(RectTransform item, Vector2 anchor)
        {
            Vector2 position = item.anchoredPosition;
            item.anchorMin = item.anchorMax = anchor;
            item.anchoredPosition = position;
        }

        static RectTransform Layout(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var item = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            item.SetParent(parent, false);
            item.sizeDelta = size;
            item.anchoredPosition = position;
            return item;
        }

        static Image Picture(Transform parent, string name, Vector2 center, Vector2 size, Color color)
        {
            var image = Layout(parent, name, center, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Text Label(Transform parent, string content, int fontSize, float y, float width)
        {
            var label = Layout(parent, content.Length == 0 ? "Label" : content, new Vector2(0, y),
                new Vector2(width, fontSize + 12)).gameObject.AddComponent<Text>();
            label.text = content;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.color = Ink;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        static Button MakeButton(Transform parent, string caption, float y)
        {
            var image = Picture(parent, caption + " Button", new Vector2(0, y), new Vector2(268, 46), ButtonColor);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Label(button.transform, caption, 22, 0, 258);
            return button;
        }

        static Image Meter(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var track = Picture(parent, name, position, size, ButtonColor);
            var image = Picture(track.transform, "Fill", Vector2.zero, size, color);
            image.sprite = SpriteFor("Meter", Vector2.one, 5);
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            return image;
        }

        static Slider Volume(Transform parent, string name, float y)
        {
            var track = Picture(parent, name + " Slider", new Vector2(0, y), new Vector2(265, 22), ButtonColor);
            track.raycastTarget = true;
            var area = Layout(track.transform, "Handle Area", Vector2.zero, Vector2.zero);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.sizeDelta = new Vector2(-18, 0);
            var thumb = Picture(area, "Handle", Vector2.zero, new Vector2(18, 23), Ink);
            thumb.raycastTarget = true;
            var slider = track.gameObject.AddComponent<Slider>();
            slider.handleRect = thumb.rectTransform;
            slider.targetGraphic = thumb;
            return slider;
        }
    }
}