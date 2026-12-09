using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ChickenShooter.Tests
{
    public sealed class CampaignTests
    {
        GameManager game;
        SaveManager saves;
        Keyboard keyboard;
        InputSettings.EditorInputBehaviorInPlayMode previousInputRouting;
        InputSettings.BackgroundBehavior previousBackgroundBehavior;

        [UnitySetUp]
        public IEnumerator OpenMenu()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game = GameManager.Instance;
            Assert.That(game, Is.Not.Null);
            saves = new SaveManager(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json"));
            typeof(GameManager).GetField("saves", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(game, saves);
            previousInputRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
            previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode = previousInputRouting;
            InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            saves?.Clear();
            if (game != null) Object.Destroy(game.gameObject);
            Time.timeScale = 1;
            yield return null;
        }

        [UnityTest]
        public IEnumerator CampaignClearsAllConfiguredWavesAndExercisesBossAttacks()
        {
            game.NewGame();
            int[] counts = { 5, 7, 10 };
            int rounds = 0;
            for (int level = 1; level <= counts.Length; level++)
            {
                string scene = "Level" + level;
                yield return Until(() => SceneManager.GetActiveScene().name == scene);
                var arena = Object.FindAnyObjectByType<CombatArena>();
                var director = Object.FindAnyObjectByType<WaveManager>();
                director.player.GetComponent<Collider2D>().enabled = false;
                Assert.That(game, Is.SameAs(GameManager.Instance));
                for (int round = 1; round <= counts[level - 1]; round++)
                {
                    if (game.State == GameState.Transition) Time.timeScale = 8;
                    yield return Until(() => game.State == GameState.Playing && game.RoundIndex == round);
                    Time.timeScale = 8;
                    var save = saves.Load(game.Levels, game.FoodThreshold);
                    Assert.That(save.levelIndex, Is.EqualTo(level));
                    Assert.That(save.roundIndex, Is.EqualTo(round));
                    rounds++;
                    if (round == counts[level - 1])
                    {
                        yield return Until(() => Actors(arena, ActorKind.Boss).Length == 1);
                        var boss = Actors(arena, ActorKind.Boss)[0];
                        Assert.That(Actors(arena, ActorKind.Boss)[0].Health, Is.EqualTo(director.level.boss.health));
                        yield return Until(() => Actors(arena, ActorKind.Egg).Length > 0);
                        yield return Until(() => Actors(arena, ActorKind.Feather).Length > 0);
                        if (level == 1)
                        {
                            arena.LaunchMissile(Vector2.zero);
                            Assert.That(boss.Health, Is.EqualTo(boss.MaximumHealth * (1 - arena.missileBossFraction)).Within(.01f));
                        }
                        boss.Hit(boss.Health - boss.MaximumHealth * .28f);
                        yield return Until(() => Actors(arena, ActorKind.Minion).Length > 0);
                        boss.Hit(boss.Health);
                    }
                    else
                    {
                        var wave = director.level.waves[round - 1];
                        var kind = wave.type == WaveType.Asteroids ? ActorKind.Asteroid : ActorKind.Chicken;
                        float timeout = Time.realtimeSinceStartup + 10;
                        while (game.State == GameState.Playing && game.RoundIndex == round)
                        {
                            Assert.That(Time.realtimeSinceStartup, Is.LessThan(timeout), $"Level {level}, round {round}");
                            foreach (var actor in Actors(arena, kind)) actor.Hit(actor.Health);
                            // The director must finish spawning before it completes the round.
                            yield return null;
                        }
                    }
                    yield return Until(() => game.State == GameState.Transition || game.State == GameState.Victory);
                    if (round == counts[level - 1] && game.State == GameState.Transition) Time.timeScale = 8;
                }
            }

            yield return Until(() => game.State == GameState.Victory);
            Assert.That(rounds, Is.EqualTo(22));
            Assert.That(saves.Load(game.Levels, game.FoodThreshold), Is.Null);
            Assert.That(game.Score, Is.GreaterThanOrEqualTo(3000));
            Assert.That(Object.FindAnyObjectByType<GameUI>().endTitle.text, Is.EqualTo("Victory"));
        }

        [UnityTest]
        public IEnumerator PauseContinueGameOverRetryAndCombatRewards()
        {
            Object.FindAnyObjectByType<GameUI>().newGame.onClick.Invoke();
            yield return Until(() => game.State == GameState.Playing);
            var arena = Object.FindAnyObjectByType<CombatArena>();
            var ship = Object.FindAnyObjectByType<PlayerController>();
            Assert.That(game.Lives, Is.EqualTo(3));
            Assert.That(game.Missiles, Is.EqualTo(2));
            Assert.That(game.WeaponLevel, Is.EqualTo(1));
            Assert.That(game.Score, Is.Zero);
            Assert.That(game.Food, Is.Zero);
            yield return Press(Key.Escape);
            Assert.That(game.State, Is.EqualTo(GameState.Paused));
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Object.FindAnyObjectByType<GameUI>().pausePanel.activeSelf, Is.True);
            Object.FindAnyObjectByType<GameUI>().resume.onClick.Invoke();
            Assert.That(game.State, Is.EqualTo(GameState.Playing));

            var oldEgg = arena.Spawn(arena.egg, Vector2.zero);
            oldEgg.Release();
            oldEgg.Release();
            var egg = arena.Spawn(arena.egg, new Vector2(0, 2));
            Assert.That(egg, Is.SameAs(oldEgg));
            Assert.That(egg.Health, Is.EqualTo(1));
            Assert.That(egg.Position, Is.EqualTo(new Vector2(0, 2)));
            yield return Press(Key.X);
            Assert.That(game.Missiles, Is.EqualTo(1));
            Assert.That(egg.Active, Is.False);

            for (int i = 0; i < 3; i++)
            {
                arena.Spawn(arena.gift, ship.transform.position);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Assert.That(game.WeaponLevel, Is.EqualTo(Mathf.Min(3, i + 2)));
            }
            for (int i = 0; i < 5; i++)
            {
                arena.Spawn(arena.food, ship.transform.position);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
            }
            Assert.That(game.Missiles, Is.EqualTo(2));
            Assert.That(game.Food, Is.Zero);
            Assert.That(game.Score, Is.GreaterThan(0));
            game.CompleteRound();
            yield return Until(() => game.State == GameState.Playing);
            Assert.That(game.RoundIndex, Is.EqualTo(2));
            game.MainMenu();
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu");
            yield return null;
            var menu = Object.FindAnyObjectByType<GameUI>();
            Assert.That(menu.continueGame.interactable, Is.True);
            menu.continueGame.onClick.Invoke();
            yield return Until(() => game.State == GameState.Playing);
            Assert.That(game.RoundIndex, Is.EqualTo(2));
            Assert.That(game.WeaponLevel, Is.EqualTo(3));

            ship = Object.FindAnyObjectByType<PlayerController>();
            ship.TakeDamage();
            ship.TakeDamage();
            Assert.That(game.Lives, Is.EqualTo(2));
            Assert.That(game.WeaponLevel, Is.EqualTo(2));
            game.Damage();
            game.Damage();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            var retry = saves.Load(game.Levels, game.FoodThreshold);
            Assert.That(retry.roundIndex, Is.EqualTo(1));
            Assert.That(retry.lives, Is.EqualTo(3));
            Object.FindAnyObjectByType<GameUI>().retry.onClick.Invoke();
            yield return Until(() => game.State == GameState.Playing);
            Assert.That(game.RoundIndex, Is.EqualTo(1));
            Assert.That(game.Lives, Is.EqualTo(3));
            Assert.That(game.Score, Is.Zero);
        }

        [UnityTest]
        public IEnumerator KeyboardMovementAndLaserPatterns()
        {
            game.NewGame();
            yield return Until(() => game.State == GameState.Playing);
            var player = Object.FindAnyObjectByType<PlayerController>();
            var body = player.GetComponent<Rigidbody2D>();
            var arena = Object.FindAnyObjectByType<CombatArena>();
            Vector2 start = body.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.D));
            yield return null;
            for (int i = 0; i < 8; i++) yield return new WaitForFixedUpdate();
            Vector2 delta = body.position - start;
            Assert.That(delta.x, Is.GreaterThan(0));
            Assert.That(delta.y, Is.EqualTo(delta.x).Within(.045f));
            Assert.That(delta.x / delta.magnitude, Is.EqualTo(.707f).Within(.03f));
            body.position = new Vector2(arena.HalfWidth, -3.4f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(body.position.x, Is.LessThan(arena.HalfWidth - .2f));

            for (int level = 1; level <= 3; level++)
            {
                body.position = new Vector2(0, -3.4f);
                yield return Press(Key.Space);
                var shots = Actors(arena, ActorKind.Laser);
                Assert.That(shots.Length, Is.EqualTo(level));
                foreach (var shot in shots) shot.Release();
                game.Upgrade();
                yield return new WaitForSeconds(.19f);
            }
        }

        [UnityTest]
        public IEnumerator DiveWaveResolvesAndContinueUsesStageEntryAfterLoss()
        {
            WriteCheckpoint(3, 1);
            game.Continue();
            yield return Until(() => game.State == GameState.Playing);
            var arena = Object.FindAnyObjectByType<CombatArena>();
            var ship = Object.FindAnyObjectByType<PlayerController>();
            ship.GetComponent<Collider2D>().enabled = false;
            Time.timeScale = 5;
            yield return Until(() => Actors(arena, ActorKind.Chicken).Length > 0);
            var first = Actors(arena, ActorKind.Chicken)[0];
            float startX = first.Position.x;
            yield return Until(() => first.Position.y < arena.HalfHeight - .65f);
            Assert.That(Mathf.Abs(first.Position.x - startX), Is.GreaterThan(.3f));
            yield return Until(() => Actors(arena, ActorKind.Egg).Length > 0);
            yield return Until(() => Actors(arena, ActorKind.Chicken).Any(actor => actor.Position.y < -1f));
            yield return Until(() => game.RoundIndex == 2, "missed divers resolve the wave");

            game.MainMenu();
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu");
            yield return null;
            WriteCheckpoint(2, 4);
            game.Continue();
            yield return Until(() => game.State == GameState.Playing);
            Assert.That(game.LevelIndex, Is.EqualTo(2));
            Assert.That(game.RoundIndex, Is.EqualTo(4));
            Assert.That(game.Score, Is.EqualTo(500));
            Assert.That(game.Lives, Is.EqualTo(2));

            arena = Object.FindAnyObjectByType<CombatArena>();
            ship = Object.FindAnyObjectByType<PlayerController>();
            var egg = arena.Spawn(arena.egg, (Vector2)ship.transform.position + new Vector2(ship.weapons[1].pattern[1].offset, 1.65f));
            yield return Press(Key.Space);
            yield return Until(() => !egg.Active, "laser hits the egg");
            Assert.That(game.Lives, Is.EqualTo(2));

            arena.Spawn(arena.egg, ship.transform.position);
            yield return Until(() => game.Lives == 1, "egg collision removes one life");
            Assert.That(game.WeaponLevel, Is.EqualTo(1));
            game.Damage();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            game.MainMenu();
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu");
            yield return null;
            Object.FindAnyObjectByType<GameUI>().continueGame.onClick.Invoke();
            yield return Until(() => game.State == GameState.Playing);
            Assert.That(game.LevelIndex, Is.EqualTo(2));
            Assert.That(game.RoundIndex, Is.EqualTo(1));
            Assert.That(game.Lives, Is.EqualTo(3));
            Assert.That(game.Score, Is.EqualTo(180));
            Assert.That(game.Missiles, Is.EqualTo(7));
            Assert.That(game.Food, Is.EqualTo(4));
        }

        void WriteCheckpoint(int level, int round)
        {
            saves.Write(new SaveData
            {
                levelIndex = level, roundIndex = round, score = 500, lives = 2,
                missileCount = 4, weaponPowerLevel = 2, foodProgress = 6,
                levelEntry = new PlayerState { score = 180, missileCount = 7, foodProgress = 4 }
            });
        }

        IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        static CombatActor[] Actors(CombatArena arena, ActorKind kind) =>
            arena.GetComponentsInChildren<CombatActor>().Where(actor => actor.Active && actor.kind == kind).ToArray();

        static IEnumerator Until(Func<bool> condition, string step = "gameplay state")
        {
            float deadline = Time.realtimeSinceStartup + 10;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), $"Timed out waiting for {step}");
                yield return null;
            }
        }
    }
}