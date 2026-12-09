using UnityEngine;

namespace ChickenShooter
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioManager : MonoBehaviour
    {
        public CombatArena arena;
        public LevelDataSO level;
        public AudioClip[] effects;
        AudioSource music, sfx;
        float nextCluck;

        public static float Volume(string channel) => PlayerPrefs.GetFloat("ChickenShooter." + channel, .8f);

        void Awake()
        {
            music = GetComponent<AudioSource>();
            sfx = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = Volume("music") * .38f;
            sfx.volume = Volume("sfx");
            if (level && level.music)
            {
                music.clip = level.music;
                music.Play();
            }
        }

        void OnEnable() { if (arena) arena.OnFeedback += Play; }
        void OnDisable() { if (arena) arena.OnFeedback -= Play; }

        void Play(Feedback cue, Vector2 position)
        {
            int index = (int)cue;
            if (index >= effects.Length || !effects[index]) return;
            if (cue == Feedback.EggDropped)
            {
                if (Time.unscaledTime < nextCluck) return;
                nextCluck = Time.unscaledTime + .12f;
            }
            float gain = cue switch
            {
                Feedback.PlayerFired => .23f,
                Feedback.EggDropped or Feedback.EnemyDied => .34f,
                Feedback.MissileActivated => .92f,
                _ => .55f
            };
            sfx.PlayOneShot(effects[index], gain);
        }
    }
}
