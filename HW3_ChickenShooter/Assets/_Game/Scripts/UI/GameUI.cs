using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ChickenShooter
{
    public sealed class GameUI : MonoBehaviour
    {
        public Button newGame, continueGame, quit, resume, menu, retry, endMenu, replay;
        public Slider music, sfx;
        public CombatArena arena;
        public Text statistics, announcement, endTitle, endScore;
        public Image[] lifeIcons;
        public Image foodFill, bossFill, missileFlash;
        public GameObject pausePanel, endPanel, bossBar;
        GameManager game;
        float flashUntil;

        void Start()
        {
            game = GameManager.Instance;
            if (arena == null)
            {
                newGame.onClick.AddListener(game.NewGame);
                continueGame.onClick.AddListener(game.Continue);
                quit.onClick.AddListener(Application.Quit);
                continueGame.interactable = game.CanContinue;
                BindVolume(music, "music");
                BindVolume(sfx, "sfx");
                return;
            }

            resume.onClick.AddListener(game.TogglePause);
            menu.onClick.AddListener(game.MainMenu);
            endMenu.onClick.AddListener(game.MainMenu);
            retry.onClick.AddListener(game.Retry);
            replay.onClick.AddListener(game.NewGame);
            game.OnStateChanged += RefreshState;
            game.OnStatisticsChanged += RefreshStats;
            game.OnRoundChanged += RefreshStats;
            game.OnLevelChanged += RefreshStats;
            arena.OnBossHealthChanged += ShowBoss;
            arena.OnFeedback += ShowFeedback;
            RefreshStats();
            RefreshState();
            ShowBoss(0);
        }

        void OnDestroy()
        {
            if (ReferenceEquals(game, null)) return;
            game.OnStateChanged -= RefreshState;
            game.OnStatisticsChanged -= RefreshStats;
            game.OnRoundChanged -= RefreshStats;
            game.OnLevelChanged -= RefreshStats;
            if (ReferenceEquals(arena, null)) return;
            arena.OnBossHealthChanged -= ShowBoss;
            arena.OnFeedback -= ShowFeedback;
        }

        static void BindVolume(Slider slider, string channel)
        {
            string key = "ChickenShooter." + channel;
            slider.SetValueWithoutNotify(AudioManager.Volume(channel));
            slider.onValueChanged.AddListener(value =>
            {
                PlayerPrefs.SetFloat(key, value);
                PlayerPrefs.Save();
            });
        }

        void RefreshStats()
        {
            string lives = lifeIcons == null || lifeIcons.Length == 0 ? $"   Lives {game.Lives}" : "";
            statistics.text = $"Level {game.LevelIndex}   Round {game.RoundIndex}{lives}   " +
                $"Score {game.Score:N0}   Missiles {game.Missiles}   Laser {game.WeaponLevel}";
            if (lifeIcons != null)
                for (int i = 0; i < lifeIcons.Length; i++)
                    lifeIcons[i].color = i < game.Lives ? Color.white : new Color(.38f, .43f, .58f, .5f);
            foodFill.fillAmount = (float)game.Food / game.FoodThreshold;
        }

        void RefreshState()
        {
            announcement.text = game.Message;
            announcement.gameObject.SetActive(!string.IsNullOrEmpty(game.Message));
            pausePanel.SetActive(game.State == GameState.Paused);
            bool lost = game.State == GameState.GameOver;
            bool won = game.State == GameState.Victory;
            endPanel.SetActive(lost || won);
            retry.gameObject.SetActive(lost);
            replay.gameObject.SetActive(won);
            endTitle.text = won ? "Victory" : "Game Over";
            endScore.text = $"Score {game.Score}";
            if (EventSystem.current == null) return;
            var selected = game.State switch
            {
                GameState.Paused => resume,
                GameState.GameOver => retry,
                GameState.Victory => replay,
                _ => null
            };
            EventSystem.current.SetSelectedGameObject(selected == null ? null : selected.gameObject);
        }

        void ShowBoss(float fraction)
        {
            bossBar.SetActive(fraction > 0);
            bossFill.fillAmount = fraction;
        }

        void ShowFeedback(Feedback feedback, Vector2 _)
        {
            if (feedback != Feedback.MissileActivated) return;
            flashUntil = Time.unscaledTime + .28f;
            missileFlash.enabled = true;
        }

        void Update()
        {
            if (missileFlash == null || !missileFlash.enabled) return;
            float remaining = flashUntil - Time.unscaledTime;
            var color = missileFlash.color;
            color.a = Mathf.Clamp01(remaining / .28f) * .55f;
            missileFlash.color = color;
            if (remaining <= 0) missileFlash.enabled = false;
        }
    }
}