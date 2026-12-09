using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChickenShooter
{
    public enum GameState { Menu, Playing, Paused, Transition, GameOver, Victory }

    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        [SerializeField] LevelDataSO[] levels;
        [SerializeField, Min(1)] int foodThreshold = 10;
        public LevelDataSO[] Levels => levels;
        public int FoodThreshold => foodThreshold;
        public int LevelIndex { get; private set; } = 1;
        public int RoundIndex { get; private set; } = 1;
        public int Score => player.score;
        public int Lives => player.lives;
        public int Missiles => player.missileCount;
        public int WeaponLevel => player.weaponPowerLevel;
        public int Food => player.foodProgress;
        public GameState State { get; private set; }
        public string Message { get; private set; }
        public bool CanContinue => saves.Load(levels, foodThreshold) != null;

        public event Action OnStatisticsChanged, OnRoundChanged, OnLevelChanged;
        public event Action OnGameOver, OnLevelCompleted, OnVictory, OnStateChanged;
        public event Action OnScoreChanged, OnLivesChanged, OnMissileCountChanged;
        public event Action OnWeaponLevelChanged, OnFoodProgressChanged;

        PlayerState player = new();
        PlayerState entry = new();
        SaveManager saves;
        SaveData retry;

        void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            saves = new SaveManager(Path.Combine(Application.persistentDataPath, "savegame.json"));
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void SetState(GameState state, string message = "")
        {
            State = state;
            Message = message;
            Time.timeScale = state is GameState.Paused or GameState.GameOver or GameState.Victory ? 0 : 1;
            OnStateChanged?.Invoke();
        }

        public void NewGame()
        {
            Apply(new SaveData { levelIndex = 1, roundIndex = 1, lives = 3,
                missileCount = 2, weaponPowerLevel = 1, levelEntry = new PlayerState() });
            Save();
            LoadLevel();
        }

        public void Continue()
        {
            var data = saves.Load(levels, foodThreshold);
            if (data == null) return;
            Apply(data);
            LoadLevel();
        }

        public void Retry()
        {
            if (State != GameState.GameOver || retry == null) return;
            Apply(retry);
            LoadLevel();
        }

        void Apply(SaveData data)
        {
            LevelIndex = data.levelIndex;
            RoundIndex = data.roundIndex;
            player = data.ToPlayer();
            entry = data.levelEntry.Copy();
        }

        void LoadLevel()
        {
            SetState(GameState.Transition);
            SceneManager.LoadScene(levels[LevelIndex - 1].sceneName);
        }

        public void EnterStage(LevelDataSO level)
        {
            // Supports starting a stage directly in the editor.
            if (State == GameState.Menu)
            {
                LevelIndex = level.index;
                RoundIndex = 1;
                player = new PlayerState();
                entry = player.Copy();
            }
            OnLevelChanged?.Invoke();
            Intro();
        }

        void Intro()
        {
            OnRoundChanged?.Invoke();
            var level = levels[LevelIndex - 1];
            string encounter = level.waves[RoundIndex - 1].type switch
            {
                WaveType.Boss => $"Round {RoundIndex}  /  {level.boss.title}",
                WaveType.Asteroids => $"Round {RoundIndex}  /  Asteroid Belt",
                _ => $"Round {RoundIndex}"
            };
            SetState(GameState.Transition, encounter);
            StartCoroutine(After(1, () => SetState(GameState.Playing)));
        }

        IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSeconds(seconds);
            action();
        }

        public void CompleteRound()
        {
            if (State != GameState.Playing) return;
            if (RoundIndex < levels[LevelIndex - 1].waves.Length)
            {
                RoundIndex++;
                Save();
                Intro();
                return;
            }

            SetState(GameState.Transition, "Level Complete");
            OnLevelCompleted?.Invoke();
            bool final = LevelIndex == levels.Length;
            if (!final)
            {
                LevelIndex++;
                RoundIndex = 1;
                entry = player.Copy();
                Save();
            }
            else saves.Clear();

            StartCoroutine(After(1.7f, () =>
            {
                if (!final) { LoadLevel(); return; }
                SetState(GameState.Victory);
                OnVictory?.Invoke();
            }));
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) SetState(GameState.Paused);
            else if (State == GameState.Paused) SetState(GameState.Playing);
        }

        public void MainMenu()
        {
            StopAllCoroutines();
            SetState(GameState.Menu);
            SceneManager.LoadScene("MainMenu");
        }

        public void Damage()
        {
            if (State != GameState.Playing) return;
            player.lives--;
            player.weaponPowerLevel = Mathf.Max(1, player.weaponPowerLevel - 1);
            OnLivesChanged?.Invoke();
            OnWeaponLevelChanged?.Invoke();
            OnStatisticsChanged?.Invoke();
            if (player.lives > 0) return;

            var restored = entry.Copy();
            restored.lives = 3;
            retry = Snapshot(restored, 1);
            saves.Write(retry);
            SetState(GameState.GameOver);
            OnGameOver?.Invoke();
        }

        public bool SpendMissile()
        {
            if (State != GameState.Playing || Missiles == 0) return false;
            player.missileCount--;
            OnMissileCountChanged?.Invoke();
            OnStatisticsChanged?.Invoke();
            return true;
        }

        public void AwardScore(int amount)
        {
            player.score = (int)Math.Min(int.MaxValue, (long)player.score + amount);
            OnScoreChanged?.Invoke();
            OnStatisticsChanged?.Invoke();
        }

        public void AwardFood(int score, int value)
        {
            player.foodProgress += value;
            if (player.foodProgress >= foodThreshold)
            {
                player.foodProgress = 0;
                if (player.missileCount < int.MaxValue) player.missileCount++;
                OnMissileCountChanged?.Invoke();
            }
            OnFoodProgressChanged?.Invoke();
            AwardScore(score);
        }

        public void Upgrade()
        {
            player.weaponPowerLevel = Mathf.Min(3, player.weaponPowerLevel + 1);
            OnWeaponLevelChanged?.Invoke();
            OnStatisticsChanged?.Invoke();
        }

        void Save() => saves.Write(Snapshot(player, RoundIndex));
        SaveData Snapshot(PlayerState state, int round) => new()
        {
            levelIndex = LevelIndex, roundIndex = round, score = state.score, lives = state.lives,
            missileCount = state.missileCount, weaponPowerLevel = state.weaponPowerLevel,
            foodProgress = state.foodProgress, levelEntry = entry.Copy()
        };
    }
}