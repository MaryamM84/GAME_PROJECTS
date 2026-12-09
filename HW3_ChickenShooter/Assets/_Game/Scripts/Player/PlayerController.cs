using UnityEngine;
using UnityEngine.InputSystem;

namespace ChickenShooter
{
    [RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
    public sealed class PlayerController : MonoBehaviour
    {
        public CombatArena arena;
        public InputActionAsset controls;
        public WeaponDataSO[] weapons;
        [SerializeField] float speed = 7;
        [SerializeField] float immunityDuration = 1.65f;
        InputAction move, fire, missile, pause;
        Rigidbody2D body;
        SpriteRenderer ship;
        float nextShot, immuneUntil;
        GameManager game;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            ship = GetComponent<SpriteRenderer>();
            move = controls.FindAction("Gameplay/Move", true);
            fire = controls.FindAction("Gameplay/Fire", true);
            missile = controls.FindAction("Gameplay/Missile", true);
            pause = controls.FindAction("System/Pause", true);
        }

        void Start()
        {
            game = GameManager.Instance;
            game.OnStateChanged += SyncInput;
            pause.performed += TogglePause;
            missile.performed += LaunchMissile;
            pause.Enable();
            SyncInput();
        }

        void SyncInput()
        {
            if (arena.Playing) move.actionMap.Enable();
            else move.actionMap.Disable();
        }

        void OnDestroy()
        {
            if (game != null) game.OnStateChanged -= SyncInput;
            pause.performed -= TogglePause;
            missile.performed -= LaunchMissile;
            pause.Disable();
            move.actionMap.Disable();
        }

        void TogglePause(InputAction.CallbackContext _) => game.TogglePause();
        void LaunchMissile(InputAction.CallbackContext _) => arena.LaunchMissile(body.position);

        void FixedUpdate()
        {
            if (!arena.Playing) return;
            Vector2 direction = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
            Vector2 extent = ship.bounds.extents;
            Vector2 destination = body.position + direction * (speed * Time.fixedDeltaTime);
            float horizontal = Mathf.Max(0, arena.HalfWidth - extent.x);
            float vertical = Mathf.Max(0, arena.HalfHeight - extent.y);
            destination.x = Mathf.Clamp(destination.x, -horizontal, horizontal);
            destination.y = Mathf.Clamp(destination.y, -vertical, vertical);
            body.MovePosition(destination);
        }

        void Update()
        {
            if (!arena.Playing) return;
            ship.enabled = Time.time >= immuneUntil || Mathf.FloorToInt(Time.time * 14) % 2 == 0;
            if ((!fire.IsPressed() && !fire.WasPressedThisFrame()) || Time.time < nextShot) return;
            var weapon = weapons[game.WeaponLevel - 1];
            nextShot = Time.time + 1 / weapon.shotsPerSecond;
            foreach (var ray in weapon.pattern)
            {
                Vector2 direction = Quaternion.Euler(0, 0, ray.angle) * Vector3.up;
                arena.Spawn(weapon.projectile, body.position + new Vector2(ray.offset, .4f),
                    direction * weapon.speed, weapon.damage);
            }
            arena.Signal(Feedback.PlayerFired, body.position);
        }

        public void TakeDamage()
        {
            if (!arena.Playing || Time.time < immuneUntil) return;
            immuneUntil = Time.time + immunityDuration;
            arena.Signal(Feedback.PlayerDamaged, body.position);
            game.Damage();
        }
    }
}