using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChickenShooter.Editor
{
    public static partial class ProjectSetup
    {
        const string Art = Root + "Art/";
        const string Audio = Root + "Audio/";

        [MenuItem("Tools/Chicken Shooter/Integrate Presentation")]
        public static void IntegratePresentation()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AssetDatabase.Refresh();
            foreach (string name in new[] { "Sector 1", "Sector 2", "Sector 3", "Shockwave", "Life", "Missile" })
            {
                var importer = AssetImporter.GetAtPath(Art + name + ".png") as TextureImporter;
                Require(importer != null, name + " texture");
                if (importer.textureType == TextureImporterType.Sprite) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "Arcade Sprites.mat");
            if (!material)
            {
                var shader = Shader.Find("ChickenShooter/Arcade Sprite");
                Require(shader != null, "Arcade Sprite shader");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, Art + "Arcade Sprites.mat");
            }
            var laser = AssetDatabase.LoadAssetAtPath<Material>(Art + "Laser HDR.mat");
            if (!laser)
            {
                laser = new Material(material);
                laser.SetFloat("_Intensity", 3);
                AssetDatabase.CreateAsset(laser, Art + "Laser HDR.mat");
            }
            foreach (string path in Directory.GetFiles(Prefabs, "*.prefab"))
            {
                var prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var renderer = prefab.GetComponent<SpriteRenderer>();
                    renderer.color = Color.white;
                    renderer.sharedMaterial = prefab.name == "Laser" ? laser : material;
                    PrefabUtility.SaveAsPrefabAsset(prefab, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }

            var particles = AssetDatabase.LoadAssetAtPath<Material>(Art + "Arcade Particles.mat");
            if (!particles)
            {
                particles = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                particles.SetFloat("_Surface", 1);
                particles.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                particles.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                particles.SetFloat("_ZWrite", 0);
                particles.renderQueue = (int)RenderQueue.Transparent;
                particles.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                AssetDatabase.CreateAsset(particles, Art + "Arcade Particles.mat");
            }
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Art + "Arcade Bloom.asset");
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, Art + "Arcade Bloom.asset");
                var bloom = profile.Add<Bloom>();
                bloom.threshold.Override(1.05f);
                bloom.intensity.Override(.62f);
                bloom.scatter.Override(.59f);
                AssetDatabase.AddObjectToAsset(bloom, profile);
                EditorUtility.SetDirty(profile);
            }

            var original = SceneManager.GetActiveScene().path;
            for (int i = 0; i < Names.Length; i++)
            {
                var scene = EditorSceneManager.OpenScene(Scenes + Names[i] + ".unity");
                var camera = Camera.main;
                var wave = UnityEngine.Object.FindAnyObjectByType<WaveManager>();
                var ui = UnityEngine.Object.FindAnyObjectByType<GameUI>();
                var level = wave ? wave.level : null;
                if (level)
                {
                    level.music = Clip("Sector " + i);
                    EditorUtility.SetDirty(level);
                }
                var temporary = GameObject.Find("Temporary Background");
                if (temporary) temporary.SetActive(false);
                camera.allowHDR = true;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                var host = GameObject.Find("Arcade Presentation") ?? new GameObject("Arcade Presentation");
                var volume = host.GetComponent<Volume>() ?? host.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = profile;
                var visuals = host.GetComponent<SpacePresentation>() ?? host.AddComponent<SpacePresentation>();
                visuals.view = camera;
                visuals.ship = wave ? wave.player.transform : null;
                visuals.arena = wave ? wave.arena : null;
                visuals.backdrop = SpriteAsset("Sector " + Mathf.Max(i, 1));
                visuals.star = SpriteAsset("Star");
                visuals.shell = SpriteAsset("Egg");
                visuals.feather = SpriteAsset("Energy Feather");
                visuals.shockwave = SpriteAsset("Shockwave");
                visuals.particleMaterial = particles;
                var audio = host.GetComponent<AudioManager>() ?? host.AddComponent<AudioManager>();
                audio.arena = visuals.arena;
                audio.level = level;
                audio.effects = Enum.GetValues(typeof(Feedback)).Cast<Feedback>()
                    .Select(cue => cue == Feedback.EnemyDamaged ? null : Clip(cue.ToString())).ToArray();
                var source = host.GetComponent<AudioSource>();
                source.playOnAwake = false;

                foreach (var button in ui.GetComponentsInChildren<Button>(true))
                {
                    ColorBlock colors = button.colors;
                    colors.normalColor = new Color(.56f, .72f, .88f);
                    colors.highlightedColor = new Color(.67f, .98f, 1);
                    colors.selectedColor = new Color(.59f, .94f, 1);
                    colors.pressedColor = new Color(.32f, .69f, .82f);
                    colors.disabledColor = new Color(.32f, .36f, .48f);
                    button.colors = colors;
                    button.targetGraphic.color = Color.white;
                    var text = button.GetComponentInChildren<Text>(true);
                    text.color = new Color(.045f, .10f, .20f);
                    text.fontStyle = FontStyle.Bold;
                }
                foreach (var text in ui.GetComponentsInChildren<Text>(true))
                    if (text.fontSize >= 35) text.fontStyle = FontStyle.Bold;
                if (!wave)
                {
                    var title = ui.transform.Find("Main Menu/Chicken Shooter").GetComponent<Text>();
                    title.text = "CHICKEN SHOOTER";
                    title.color = new Color(.52f, .95f, 1);
                    title.fontSize = 46;
                    var panel = title.transform.parent.GetComponent<Image>();
                    panel.color = new Color(.025f, .049f, .105f, .91f);
                }
                else
                {
                    var top = ui.statistics.transform.parent;
                    ui.lifeIcons = Enumerable.Range(0, 3).Select(slot =>
                        HudIcon(top, "Life " + (slot + 1), SpriteAsset("Life"), -316 + slot * 23)).ToArray();
                    HudIcon(top, "Missile icon", SpriteAsset("Missile"), 309);
                    ui.announcement.gameObject.AddComponentIfMissingShadow();
                }
                Require(EditorSceneManager.SaveScene(scene), scene.name + " save");
            }

            EditorBuildSettings.scenes = Names.Select(name => new EditorBuildSettingsScene(Scenes + name + ".unity", true)).ToArray();
            AssetDatabase.SaveAssets();
            if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original);
            Debug.Log("Arcade presentation integrated into four scenes.");
        }

        static AudioClip Clip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + name + ".wav");
            Require(clip && clip.samples > 0, name + " audio");
            return clip;
        }

        static Sprite SpriteAsset(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

        static Image HudIcon(Transform parent, string name, Sprite sprite, float x)
        {
            var existing = parent.Find(name);
            var icon = existing ? existing.GetComponent<Image>() :
                Picture(parent, name, new Vector2(x, 11), new Vector2(22, 22), Color.white);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            return icon;
        }

        [MenuItem("Tools/Chicken Shooter/Build Windows Release")]
        public static void BuildWindows()
        {
            Validate();
            string output = Path.GetFullPath("Builds/Windows/ChickenShooter.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Names.Select(name => Scenes + name + ".unity").ToArray(),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            Require(report.summary.result == BuildResult.Succeeded && File.Exists(output),
                "Windows build: " + report.summary.result);
            Debug.Log($"Windows x64 release: {output}, {report.summary.totalSize} bytes.");
        }

        static void AddComponentIfMissingShadow(this GameObject gameObject)
        {
            if (!gameObject.TryGetComponent<Shadow>(out var shadow)) shadow = gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, .02f, .055f, .92f);
            shadow.effectDistance = new Vector2(2, -3);
        }
    }
}
