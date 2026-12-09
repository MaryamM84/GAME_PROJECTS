using UnityEngine;
using UnityEngine.Pool;

namespace ChickenShooter
{
    public enum ActorKind { Laser, Egg, Feather, Food, Gift, Chicken, Asteroid, Boss, Minion }

    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D), typeof(Rigidbody2D))]
    public sealed class CombatActor : MonoBehaviour
    {
        public ActorKind kind;
        public float lifetime = 14;
        public int foodValue = 2;
        public int foodScore = 30;
        public bool Active { get; private set; }
        public int Generation { get; private set; }
        public float Health { get; private set; }
        public float MaximumHealth { get; private set; }
        public Vector2 Position => body.position;
        public bool IsChicken => kind is ActorKind.Chicken or ActorKind.Minion;
        public bool IsEgg => kind is ActorKind.Egg or ActorKind.Feather;
        public bool IsTarget => IsChicken || IsEgg || kind is ActorKind.Asteroid or ActorKind.Boss;

        CombatArena arena;
        ObjectPool<CombatActor> pool;
        Rigidbody2D body;
        Vector2 velocity;
        float age;

        SpriteRenderer sprite;
        MaterialPropertyBlock visual;
        static readonly int Flash = Shader.PropertyToID("_DamageFlash");
        float flashUntil;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            sprite = GetComponent<SpriteRenderer>();
            visual = new MaterialPropertyBlock();
        }

        void SetFlash(float value)
        {
            sprite.GetPropertyBlock(visual);
            visual.SetFloat(Flash, value);
            sprite.SetPropertyBlock(visual);
        }

        void LateUpdate()
        {
            if (flashUntil == 0 || Time.unscaledTime < flashUntil) return;
            flashUntil = 0;
            SetFlash(0);
        }

        public void Activate(CombatArena owner, ObjectPool<CombatActor> source, Vector2 position, Vector2 movement, float health)
        {
            arena = owner;
            pool = source;
            age = 0;
            velocity = movement;
            MaximumHealth = Health = health;
            Generation++;
            Active = true;
            transform.SetPositionAndRotation(position, velocity == Vector2.zero
                ? Quaternion.identity : Quaternion.FromToRotation(Vector3.up, velocity));
            gameObject.SetActive(true);
            flashUntil = 0;
            SetFlash(0);
            body.position = position;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0;
            arena.Register(this);
        }

        public void Move(Vector2 position) => body.MovePosition(position);

        void FixedUpdate()
        {
            if (!Active || !arena.Playing || velocity == Vector2.zero) return;
            age += Time.fixedDeltaTime;
            Move(Position + velocity * Time.fixedDeltaTime);
            if (age >= lifetime || !arena.InCleanupBounds(Position)) Release();
        }

        public void Hit(float amount)
        {
            if (!Active || !IsTarget || Health <= 0) return;
            Health = Mathf.Max(0, Health - amount);
            arena.ReportDamage(this);
            if (Health > 0)
            {
                if (!IsEgg)
                {
                    flashUntil = Time.unscaledTime + .075f;
                    SetFlash(1);
                }
                return;
            }
            arena.ReportDeath(this);
            Release();
        }

        public void Release()
        {
            if (!Active) return;
            Active = false;
            arena.Unregister(this);
            arena = null;
            var source = pool;
            pool = null;
            source.Release(this);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!Active || !arena.Playing) return;
            if (kind == ActorKind.Laser)
            {
                if (!other.TryGetComponent<CombatActor>(out var target) || !target.Active || !target.IsTarget) return;
                float damage = MaximumHealth;
                Release();
                target.Hit(damage);
                return;
            }

            if (!other.TryGetComponent<PlayerController>(out var player)) return;
            if (kind == ActorKind.Food || kind == ActorKind.Gift)
            {
                arena.Collect(this);
                Release();
            }
            else if (IsTarget)
            {
                player.TakeDamage();
                if (IsEgg || kind == ActorKind.Asteroid || kind == ActorKind.Minion) Release();
            }
        }
    }
}