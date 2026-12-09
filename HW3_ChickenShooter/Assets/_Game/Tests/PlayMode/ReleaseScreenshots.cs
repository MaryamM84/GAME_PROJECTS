using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ChickenShooter.Tests
{
    public sealed class ReleaseScreenshots
    {
        [UnityTest]
        public IEnumerator CaptureReleaseScreens()
        {
            string folder = Environment.GetEnvironmentVariable("CHICKEN_SHOOTER_SCREENSHOTS");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("Set CHICKEN_SHOOTER_SCREENSHOTS to capture QA screenshots.");
            Directory.CreateDirectory(folder);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var game = GameManager.Instance;
            var saves = new SaveManager(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json"));
            typeof(GameManager).GetField("saves", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(game, saves);
            try
            {
                var menu = Object.FindAnyObjectByType<GameUI>();
                menu.continueGame.interactable = false;
                Capture(folder, "MainMenu");
                Capture(folder, "MainMenu-720p", 1280, 720);

                foreach (var (stage, round, name) in new[]
                {
                    (1, 1, "Level1"), (1, 3, "Asteroids"), (1, 5, "GiantChicken"),
                    (2, 1, "Level2"), (2, 7, "MechaChicken"),
                    (3, 1, "Level3"), (3, 10, "CosmicEmperor")
                })
                {
                    saves.Write(new SaveData { levelIndex = stage, roundIndex = round, lives = 3,
                        missileCount = 2, weaponPowerLevel = 1, levelEntry = new PlayerState() });
                    var previousScene = SceneManager.GetActiveScene().handle;
                    game.Continue();
                    yield return Until(() => SceneManager.GetActiveScene().handle != previousScene &&
                        SceneManager.GetActiveScene().name == "Level" + stage &&
                        game.State == GameState.Playing);
                    var arena = Object.FindAnyObjectByType<CombatArena>();
                    var ship = Object.FindAnyObjectByType<PlayerController>();
                    ship.GetComponent<Collider2D>().enabled = false;
                    yield return new WaitForSeconds(name.StartsWith("Level", StringComparison.Ordinal) ? 2.8f : 1.15f);
                    if (name.StartsWith("Level", StringComparison.Ordinal))
                    {
                        var laser = ship.weapons[0].projectile;
                        for (int i = 0; i < 4; i++)
                            arena.Spawn(laser, new Vector2(0, -2.7f + .8f * i), Vector2.up * 12);
                    }
                    Capture(folder, name);
                    if (name == "Level1")
                    {
                        Capture(folder, "Level1-720p", 1280, 720);
                        arena.LaunchMissile(ship.transform.position);
                        yield return new WaitForSeconds(.14f);
                        Capture(folder, "MissileShockwave");
                        game.TogglePause();
                        yield return null;
                        Capture(folder, "Pause");
                        game.TogglePause();
                        game.Damage();
                        game.Damage();
                        game.Damage();
                        yield return null;
                        Capture(folder, "GameOver");
                    }
                    if (name == "CosmicEmperor")
                    {
                        var boss = arena.GetComponentsInChildren<CombatActor>()
                            .Single(actor => actor.Active && actor.kind == ActorKind.Boss);
                        boss.Hit(boss.Health);
                        yield return Until(() => game.State == GameState.Victory);
                        Capture(folder, "Victory");
                    }
                }
            }
            finally
            {
                saves.Clear();
                Time.timeScale = 1;
                Object.Destroy(game.gameObject);
            }
            yield return null;
        }

        static IEnumerator Until(Func<bool> ready)
        {
            float until = Time.realtimeSinceStartup + 15;
            while (!ready())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(until), "Timed out waiting for QA scene");
                yield return null;
            }
        }

        static void Capture(string folder, string name, int width = 1920, int height = 1080)
        {
            var camera = Camera.main;
            var ui = Object.FindAnyObjectByType<GameUI>().GetComponent<Canvas>();
            var target = RenderTexture.GetTemporary(width, height, 24);
            var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
            var oldActive = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                ui.renderMode = RenderMode.ScreenSpaceCamera;
                ui.worldCamera = camera;
                ui.planeDistance = .5f;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                shot.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), shot.EncodeToPNG());
            }
            finally
            {
                ui.renderMode = RenderMode.ScreenSpaceOverlay;
                ui.worldCamera = null;
                camera.targetTexture = null;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(shot);
            }
        }
    }
}
