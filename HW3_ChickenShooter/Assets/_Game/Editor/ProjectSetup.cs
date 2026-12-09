using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ChickenShooter.Editor
{
    public static partial class ProjectSetup
    {
        const string Root = "Assets/_Game/";
        const string Scenes = Root + "Scenes/";
        const string Data = Root + "ScriptableObjects/";
        const string Prefabs = Root + "Prefabs/";
        const string InputPath = Root + "Input/ChickenShooter.inputactions";
        static readonly string[] Names = { "MainMenu", "Level1", "Level2", "Level3" };

        [MenuItem("Tools/Chicken Shooter/Setup Project")]
        public static void Setup()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (string folder in new[] { Scenes, Data, Prefabs, Root + "Art/", Root + "Input/" })
                Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            ConfigureLayers();
            var input = CreateInput();
            var laser = Actor("Laser", ActorKind.Laser, new Color(.3f, 1, .9f), new Vector2(.13f, .43f), 1);
            var egg = Actor("Egg", ActorKind.Egg, new Color(1, .8f, .57f), new Vector2(.23f, .32f), 0);
            var feather = Actor("Energy Feather", ActorKind.Feather, new Color(.94f, .36f, 1), new Vector2(.16f, .5f), 1);
            var food = Actor("Drumstick", ActorKind.Food, new Color(1, .56f, .22f), Vector2.one * .32f, 2);
            var burger = Actor("Burger", ActorKind.Food, new Color(.89f, .94f, .34f), new Vector2(.42f, .3f), 3);
            var gift = Actor("Gift", ActorKind.Gift, new Color(.37f, 1, .59f), Vector2.one * .4f, 3);
            var asteroid = Actor("Asteroid", ActorKind.Asteroid, new Color(.64f, .53f, .5f), Vector2.one * .69f, 4);
            var ship = Ship();
            var weapons = new WeaponDataSO[3];
            LaserRay[][] rays =
            {
                new[] { new LaserRay(0, 0) },
                new[] { new LaserRay(-.19f, 0), new LaserRay(.19f, 0) },
                new[] { new LaserRay(-.16f, 14), new LaserRay(0, 0), new LaserRay(.16f, -14) }
            };
            for (int i = 0; i < weapons.Length; i++)
            {
                int index = i;
                weapons[i] = Asset<WeaponDataSO>($"Weapon {i + 1}", asset =>
                {
                    asset.title = new[] { "Single Laser", "Parallel Double Laser", "Triple Spread Laser" }[index];
                    asset.projectile = laser;
                    asset.sprite = laser.GetComponent<SpriteRenderer>().sprite;
                    asset.pattern = rays[index];
                });
            }

            var levels = new LevelDataSO[3];
            Color[] accents = { new(1, .68f, .24f), new(.40f, .75f, 1), new(.88f, .39f, .97f) };
            for (int i = 0; i < levels.Length; i++)
            {
                int index = i;
                var chicken = Actor($"Chicken {i + 1}", ActorKind.Chicken, accents[i],
                    new Vector2(.67f, .58f), i + 2);
                var boss = Actor($"Boss {i + 1}", ActorKind.Boss, accents[i], new Vector2(1.7f, 1.35f), i + 2);
                var minion = Actor($"Minion {i + 1}", ActorKind.Minion, accents[i], Vector2.one * .4f, i + 2);
                var bossData = Asset<BossDataSO>($"Boss {i + 1}", asset =>
                {
                    asset.title = new[] { "Giant Chicken", "Mecha-Chicken", "Cosmic Emperor" }[index];
                    asset.prefab = boss;
                    asset.minion = minion;
                    asset.style = (BossStyle)index;
                    asset.health = 58 + index * 32;
                    asset.interval = 1.72f - index * .26f;
                    asset.speed = 1.5f + index * .65f;
                    asset.clusterSize = 3 + index;
                });

                int count = new[] { 5, 7, 10 }[i];
                var waves = new WaveDataSO[count];
                for (int j = 0; j < count; j++)
                {
                    int round = j + 1;
                    waves[j] = Asset<WaveDataSO>($"Level {i + 1} Round {round:D2}", asset =>
                    {
                        asset.type = round == count ? WaveType.Boss :
                            round == 3 || (index == 2 && round == 7) ? WaveType.Asteroids : WaveType.Formation;
                        asset.prefab = asset.type == WaveType.Asteroids ? asteroid : chicken;
                        asset.count = asset.type == WaveType.Asteroids ? 9 + index * 4 : 7 + index * 3 + (round - 1) / 2;
                        asset.health = 1 + index + (asset.type == WaveType.Asteroids ? 1 : 0);
                        asset.formation = (FormationType)index;
                        asset.speed = 3.2f + index * .65f;
                        asset.entryControl = new Vector2(4 - index * 3, 1 + index);
                        asset.fireInterval = new Vector2(3.2f - index * .55f, 5.2f - index * .85f);
                        asset.diveInterval = new Vector2(11 - index * 3, 18 - index * 4);
                        asset.spawnInterval = asset.type == WaveType.Asteroids ? .47f : .19f;
                    });
                }

                levels[i] = Asset<LevelDataSO>($"Level {i + 1}", asset =>
                {
                    asset.index = index + 1;
                    asset.sceneName = Names[index + 1];
                    asset.theme = new[] { "Earth Orbit", "Jupiter and Asteroid Belt", "Deep Galaxy" }[index];
                    asset.waves = waves;
                    asset.boss = bossData;
                });
            }

            BuildScene("MainMenu", levels, input, null, null);
            for (int i = 0; i < levels.Length; i++)
            {
                int index = i;
                BuildScene(Names[i + 1], levels, input, levels[i], (camera, ui) =>
                {
                    var root = new GameObject("Combat");
                    var arena = root.AddComponent<CombatArena>();
                    arena.pool = root.AddComponent<ActorPool>();
                    arena.playCamera = camera;
                    arena.egg = LoadActor("Egg");
                    arena.feather = LoadActor("Energy Feather");
                    arena.food = LoadActor("Drumstick");
                    arena.alternateFood = LoadActor("Burger");
                    arena.gift = LoadActor("Gift");
                    ui.arena = arena;
                    var player = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"))).GetComponent<PlayerController>();
                    player.transform.position = new Vector3(0, -3.4f);
                    player.arena = arena;
                    player.controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
                    player.weapons = Enumerable.Range(1, 3).Select(n => LoadData<WeaponDataSO>($"Weapon {n}")).ToArray();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(player);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                    var waveManager = root.AddComponent<WaveManager>();
                    waveManager.arena = arena;
                    waveManager.player = player;
                    waveManager.level = LoadData<LevelDataSO>($"Level {index + 1}");
                });
            }

            var campaign = Names.Select(name => Scenes + name + ".unity").ToArray();
            EditorBuildSettings.scenes = campaign.Select(path => new EditorBuildSettingsScene(path, true))
                .ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Scenes + "MainMenu.unity");
            if (!AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(Art + "Arcade Bloom.asset") ||
                !levels.All(level => level && level.music))
                IntegratePresentation();
            Validate();
        }

        static T LoadData<T>(string name) where T : ScriptableObject =>
            AssetDatabase.LoadAssetAtPath<T>(Data + name + ".asset");

        static CombatActor LoadActor(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + ".prefab").GetComponent<CombatActor>();

        static T Asset<T>(string name, Action<T> configure) where T : ScriptableObject
        {
            string path = Data + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            configure(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void ConfigureLayers()
        {
            var layersAsset = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = layersAsset.FindProperty("layers");
            string[] names = { "CS Player", "CS Laser", "CS Enemy", "CS Hazard", "CS Pickup" };
            foreach (string name in names)
            {
                if (LayerMask.NameToLayer(name) >= 0) continue;
                int index = Enumerable.Range(8, 24).First(i => string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue));
                layers.GetArrayElementAtIndex(index).stringValue = name;
            }
            layersAsset.ApplyModifiedPropertiesWithoutUndo();
            for (int i = 0; i < names.Length; i++)
            for (int j = i; j < names.Length; j++)
            {
                bool interact = (i == 0 || i == 1) && (j == 2 || j == 3) || i == 0 && j == 4;
                Physics2D.IgnoreLayerCollision(LayerMask.NameToLayer(names[i]), LayerMask.NameToLayer(names[j]), !interact);
            }
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("activeInputHandler").intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        static InputActionAsset CreateInput()
        {
            var existing = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (existing != null) return existing;
            var input = ScriptableObject.CreateInstance<InputActionAsset>();
            var gameplay = new InputActionMap("Gameplay");
            var move = gameplay.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            gameplay.AddAction("Fire", InputActionType.Button, "<Keyboard>/space");
            gameplay.AddAction("Missile", InputActionType.Button, "<Keyboard>/x");
            input.AddActionMap(gameplay);
            var system = new InputActionMap("System");
            system.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            input.AddActionMap(system);
            var ui = new InputActionMap("UI");
            ui.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position", expectedControlLayout: "Vector2");
            ui.AddAction("Click", InputActionType.PassThrough, "<Mouse>/leftButton", expectedControlLayout: "Button");
            ui.AddAction("Submit", InputActionType.Button, "<Keyboard>/enter");
            var navigate = ui.AddAction("Navigate", InputActionType.PassThrough, expectedControlLayout: "Vector2");
            navigate.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            input.AddActionMap(ui);
            File.WriteAllText(InputPath, input.ToJson());
            Object.DestroyImmediate(input);
            AssetDatabase.ImportAsset(InputPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
        }

        static GameObject Ship()
        {
            string path = Prefabs + "Player.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var item = MakeBody("Player", "CS Player", new Color(.23f, .95f, .96f), new Vector2(.73f, .65f), 1);
            item.AddComponent<PlayerController>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(item, path);
            Object.DestroyImmediate(item);
            return prefab;
        }

        static CombatActor Actor(string name, ActorKind kind, Color color, Vector2 size, int shape)
        {
            string path = Prefabs + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path)?.GetComponent<CombatActor>();
            if (existing != null) return existing;
            string layer = kind switch
            {
                ActorKind.Laser => "CS Laser",
                ActorKind.Egg or ActorKind.Feather => "CS Hazard",
                ActorKind.Food or ActorKind.Gift => "CS Pickup",
                _ => "CS Enemy"
            };
            var item = MakeBody(name, layer, color, size, shape);
            var actor = item.AddComponent<CombatActor>();
            actor.kind = kind;
            actor.foodValue = name == "Burger" ? 3 : 2;
            actor.foodScore = name == "Burger" ? 45 : 30;
            var prefab = PrefabUtility.SaveAsPrefabAsset(item, path).GetComponent<CombatActor>();
            Object.DestroyImmediate(item);
            return prefab;
        }

        static GameObject MakeBody(string name, string layer, Color color, Vector2 size, int shape)
        {
            var item = new GameObject(name) { layer = LayerMask.NameToLayer(layer) };
            var sprite = item.AddComponent<SpriteRenderer>();
            sprite.sprite = SpriteFor(name, size, shape);
            sprite.color = color;
            sprite.sortingOrder = 2;
            sprite.sharedMaterial = TemporaryMaterial();
            var body = item.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var hitbox = item.AddComponent<BoxCollider2D>();
            hitbox.isTrigger = true;
            hitbox.size = size * .82f;
            return item;
        }

        static Material TemporaryMaterial()
        {
            string path = Root + "Art/Temporary Sprites.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Sprite SpriteFor(string name, Vector2 size, int shape)
        {
            string path = Root + "Art/" + name + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            const int ppu = 64;
            int width = Mathf.Max(4, Mathf.RoundToInt(size.x * ppu));
            int height = Mathf.Max(4, Mathf.RoundToInt(size.y * ppu));
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = (x + .5f) / width * 2 - 1;
                float v = (y + .5f) / height * 2 - 1;
                float a = Mathf.Abs(u), b = Mathf.Abs(v);
                bool inside = shape switch
                {
                    0 => u * u + v * v <= .95f,
                    1 => a < (.97f - v) * .5f && v > -.92f + .46f * (1 - a),
                    2 => u * u + (v + .14f) * (v + .14f) < .75f || a < .29f && v > .3f && v < .92f,
                    3 => a < .90f && b < .81f,
                    5 => true,
                    _ => a + b * .72f < 1.1f && b < .89f && a < .90f
                };
                float shade = shape > 1 && (a < .13f || Mathf.Abs(v - .2f) < .08f) ? .55f : 1;
                texture.SetPixel(x, y, inside ? new Color(shade, shade, shade, 1) : Color.clear);
            }
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var settings = (TextureImporter)AssetImporter.GetAtPath(path);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteImportMode = SpriteImportMode.Single;
            settings.spritePixelsPerUnit = ppu;
            settings.alphaIsTransparency = true;
            settings.filterMode = FilterMode.Point;
            settings.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        [MenuItem("Tools/Chicken Shooter/Validate Project")]
        public static void Validate()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Require(EditorBuildSettings.scenes.Where(scene => scene.enabled)
                .Select(scene => Path.GetFileNameWithoutExtension(scene.path)).SequenceEqual(Names), "Build scene order");
            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            foreach (string action in new[] { "Gameplay/Move", "Gameplay/Fire", "Gameplay/Missile", "System/Pause", "UI/Point", "UI/Click" })
                Require(input != null && input.FindAction(action) != null, action);
            var original = SceneManager.GetActiveScene().path;
            try
            {
                foreach (string sceneName in Names)
                {
                    var scene = EditorSceneManager.OpenScene(Scenes + sceneName + ".unity");
                    var objects = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                    Require(objects.All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), sceneName + " missing scripts");
                    var manager = Object.FindAnyObjectByType<GameManager>();
                    Require(manager && manager.Levels.Length == 3 && manager.Levels.All(level => level), sceneName + " GameManager");
                    input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
                    Require(Object.FindAnyObjectByType<InputSystemUIInputModule>()?.point != null, sceneName + " UI input");
                    var ui = Object.FindAnyObjectByType<GameUI>();
                    Require(ui != null, sceneName + " UI");
                    var visual = Object.FindAnyObjectByType<SpacePresentation>();
                    var audio = Object.FindAnyObjectByType<AudioManager>();
                    Require(visual && visual.view && visual.backdrop && visual.shockwave &&
                        audio && audio.effects.Length == Enum.GetValues(typeof(Feedback)).Length &&
                        audio.effects.Where((clip, index) => index != (int)Feedback.EnemyDamaged).All(clip => clip),
                        sceneName + " presentation wiring");
                    if (sceneName == "MainMenu")
                    {
                        Require(ui.newGame && ui.continueGame && ui.music && ui.sfx && ui.quit, "Menu wiring");
                        continue;
                    }
                    var wave = Object.FindAnyObjectByType<WaveManager>();
                    Require(wave && wave.player && wave.arena && wave.level && ui.arena == wave.arena, sceneName + " integration");
                    Require(wave.player.controls == input && wave.player.weapons.Length == 3 &&
                        wave.player.weapons.All(weapon => weapon && weapon.projectile && weapon.pattern.Length > 0),
                        sceneName + " player wiring");
                    var level = wave.level;
                    Require(level.music && audio.level == level && audio.arena == wave.arena &&
                        ui.lifeIcons.Length == 3 && ui.lifeIcons.All(icon => icon && icon.sprite), sceneName + " stage presentation");
                    int count = new[] { 5, 7, 10 }[level.index - 1];
                    Require(level.sceneName == sceneName && level.waves.Length == count && level.boss &&
                        level.boss.prefab && level.boss.minion, sceneName + " level configuration");
                    Require(level.waves.All(config => config && config.prefab && config.health > 0 && config.count > 0) &&
                        level.waves[^1].type == WaveType.Boss && level.waves.Count(config => config.type == WaveType.Boss) == 1 &&
                        level.waves.Count(config => config.type == WaveType.Asteroids) is 1 or 2, sceneName + " waves");
                    Require(ui.resume && ui.menu && ui.retry && ui.endMenu && ui.replay &&
                        ui.statistics && ui.foodFill && ui.bossFill, sceneName + " HUD wiring");
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original);
            }
            Debug.Log("Chicken Shooter validation passed: four scenes, 22 rounds, three bosses, input and references.");
        }

        static void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("Chicken Shooter validation failed: " + label);
        }
    }
}