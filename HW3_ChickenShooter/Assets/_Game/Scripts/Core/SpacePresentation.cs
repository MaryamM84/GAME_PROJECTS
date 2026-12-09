using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace ChickenShooter
{
    public sealed class SpacePresentation : MonoBehaviour
    {
        public Camera view;
        public CombatArena arena;
        public Transform ship;
        public Sprite backdrop, star, shockwave, feather, shell;
        public Material particleMaterial;
        readonly List<(Transform point, float speed)> stars = new();
        ObjectPool<ParticleSystem> effects;
        readonly List<(ParticleSystem particles, float until)> bursts = new();
        SpriteRenderer background, ring;
        ParticleSystem exhaust;
        Vector3 home;
        float shockTime;
        const float Duration = .62f;

        void Awake()
        {
            home = view.transform.localPosition;
            background = SpriteObject("Space backdrop", backdrop, -30);
            ring = SpriteObject("Missile shockwave", shockwave, 9);
            ring.enabled = false;
            var random = new System.Random(769);
            for (int i = 0; i < 104; i++)
            {
                var point = SpriteObject("Parallax star", star, -25 + i % 2);
                bool near = i % 2 == 0;
                point.color = new Color(.65f, .84f, 1, near ? .64f : .27f);
                point.transform.localScale = Vector3.one * (near ? .42f : .22f);
                point.transform.localPosition = new Vector3((float)random.NextDouble() * 40 - 20,
                    (float)random.NextDouble() * 10 - 5);
                stars.Add((point.transform, near ? .58f : .16f));
            }

            effects = new ObjectPool<ParticleSystem>(() => MakeParticles("Burst", transform),
                particles => particles.gameObject.SetActive(true),
                particles => { particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); particles.gameObject.SetActive(false); },
                particles => { if (particles) Destroy(particles.gameObject); }, maxSize: 64);
            if (ship)
            {
                exhaust = MakeParticles("Engine exhaust", ship);
                exhaust.transform.localPosition = new Vector3(0, -.32f);
                exhaust.transform.localRotation = Quaternion.Euler(90, 0, 0);
                var main = exhaust.main;
                main.loop = true;
                main.startLifetime = .26f;
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.3f, 2.8f);
                main.startSize = new ParticleSystem.MinMaxCurve(.045f, .13f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(.1f, .65f, 1), new Color(.75f, 1, 1));
                var shape = exhaust.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 12;
                shape.radius = .025f;
                var emission = exhaust.emission;
                emission.rateOverTime = 48;
                exhaust.Play();
            }
        }

        SpriteRenderer SpriteObject(string label, Sprite sprite, int order)
        {
            var item = new GameObject(label).AddComponent<SpriteRenderer>();
            item.transform.SetParent(transform, false);
            item.sprite = sprite;
            item.sortingOrder = order;
            return item;
        }

        ParticleSystem MakeParticles(string label, Transform parent)
        {
            var item = new GameObject(label);
            item.SetActive(false);
            item.transform.SetParent(parent, false);
            var particles = item.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;
            var emission = particles.emission;
            emission.rateOverTime = 0;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = .06f;
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .32f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var renderer = item.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.sortingOrder = 8;
            item.SetActive(true);
            return particles;
        }

        void OnEnable() { if (arena) arena.OnFeedback += OnFeedback; }
        void OnDisable()
        {
            if (arena) arena.OnFeedback -= OnFeedback;
            if (view) view.transform.localPosition = home;
        }

        void OnFeedback(Feedback cue, Vector2 position)
        {
            var (sprite, color, count, speed) = cue switch
            {
                Feedback.EnemyDied => (feather, new Color(1, .76f, .46f), 15, 2.8f),
                Feedback.EggDestroyed => (shell, new Color(1, .9f, .66f), 10, 2.2f),
                Feedback.MissileActivated => (star, new Color(.42f, .9f, 1), 75, 12f),
                Feedback.PlayerDamaged => (star, new Color(1, .34f, .24f), 13, 3f),
                Feedback.FoodCollected or Feedback.GiftCollected => (star, new Color(.52f, 1, .6f), 9, 1.8f),
                _ => (null, Color.clear, 0, 0f)
            };
            if (count == 0) return;
            if (cue == Feedback.MissileActivated)
            {
                ring.transform.position = position;
                shockTime = Time.unscaledTime + Duration;
            }
            var particles = effects.Get();
            particles.transform.position = position;
            var main = particles.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.22f, .58f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(.07f, .23f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.startColor = color;
            var sheet = particles.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            if (sheet.spriteCount == 0) sheet.AddSprite(sprite);
            else sheet.SetSprite(0, sprite);
            particles.Play();
            particles.Emit(count);
            bursts.Add((particles, Time.unscaledTime + .7f));
        }

        void OnDestroy() => effects?.Dispose();

        void LateUpdate()
        {
            float height = view.orthographicSize * 2 + .75f;
            float width = Mathf.Max(view.aspect, 16f / 9f) * height;
            var size = backdrop.bounds.size;
            background.transform.localScale = Vector3.one * Mathf.Max(width / size.x, height / size.y);
            foreach (var (point, speed) in stars)
            {
                Vector3 p = point.localPosition;
                p.y = Mathf.Repeat(p.y - Time.deltaTime * speed + height * .5f, height) - height * .5f;
                point.localPosition = p;
            }
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                if (Time.timeScale == 0 || bursts[i].until > Time.unscaledTime) continue;
                effects.Release(bursts[i].particles);
                bursts.RemoveAt(i);
            }
            float strength = Mathf.Clamp01((shockTime - Time.unscaledTime) / Duration);
            if (arena && !arena.Playing) strength = 0;
            ring.enabled = strength > 0;
            if (ring.enabled)
            {
                ring.transform.localScale = Vector3.one * Mathf.Lerp(width * 2, .4f, strength);
                ring.color = new Color(.4f, .92f, 1, strength * .76f);
            }
            float phase = Time.unscaledTime * 89;
            view.transform.localPosition = home + new Vector3(Mathf.Sin(phase), Mathf.Cos(phase * 1.31f)) * (.16f * strength);
        }
    }
}
