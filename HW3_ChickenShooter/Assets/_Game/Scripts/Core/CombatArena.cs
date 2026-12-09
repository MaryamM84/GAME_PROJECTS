using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChickenShooter
{
    public enum Feedback { PlayerFired, EggDropped, EnemyDamaged, EnemyDied, EggDestroyed,
        FoodCollected, GiftCollected, MissileActivated, PlayerDamaged, BossAttack }

    public sealed class CombatArena : MonoBehaviour
    {
        public Camera playCamera;
        public ActorPool pool;
        public CombatActor egg, feather, food, alternateFood, gift;
        [Range(.15f,.20f)] public float missileBossFraction = .18f;
        [Range(0,1)] public float giftChance = .19f;
        public event Action<Feedback, Vector2> OnFeedback;
        public event Action<float> OnBossHealthChanged;
        readonly HashSet<CombatActor> active = new();
        readonly List<CombatActor> buffer = new();

        public bool Playing => GameManager.Instance != null && GameManager.Instance.State == GameState.Playing;
        public float HalfHeight => playCamera.orthographicSize;
        public float HalfWidth => HalfHeight * playCamera.aspect;

        public void Register(CombatActor actor) => active.Add(actor);
        public void Unregister(CombatActor actor) => active.Remove(actor);
        public CombatActor Spawn(CombatActor prefab, Vector2 position, Vector2 velocity = default, float health = 1)
            => pool.Rent(prefab, position, this, velocity, health);
        public bool InCleanupBounds(Vector2 position) =>
            Mathf.Abs(position.x) < HalfWidth + 4 && Mathf.Abs(position.y) < HalfHeight + 4;
        public void Signal(Feedback feedback, Vector2 position) => OnFeedback?.Invoke(feedback, position);
        public void BossHealth(float fraction) => OnBossHealthChanged?.Invoke(fraction);

        public void DropEgg(Vector2 position, Vector2 velocity)
        {
            Spawn(egg, position, velocity);
            Signal(Feedback.EggDropped, position);
        }

        public void ReportDamage(CombatActor actor)
        {
            if (actor.kind == ActorKind.Boss) BossHealth(actor.Health / actor.MaximumHealth);
            if (!actor.IsEgg) Signal(Feedback.EnemyDamaged, actor.Position);
        }

        public void ReportDeath(CombatActor actor)
        {
            if (actor.IsEgg)
            {
                Signal(Feedback.EggDestroyed, actor.Position);
                return;
            }

            GameManager.Instance.AwardScore(actor.kind == ActorKind.Boss ? 1000 : 100);
            Signal(Feedback.EnemyDied, actor.Position);
            if (!actor.IsChicken) return;
            Spawn(UnityEngine.Random.value < .5f ? food : alternateFood, actor.Position, Vector2.down * 2.4f);
            if (UnityEngine.Random.value < giftChance) Spawn(gift, actor.Position + Vector2.right * .32f, Vector2.down * 2);
        }

        public void Collect(CombatActor actor)
        {
            if (actor.kind == ActorKind.Food)
            {
                GameManager.Instance.AwardFood(actor.foodScore, actor.foodValue);
                Signal(Feedback.FoodCollected, actor.Position);
            }
            else
            {
                GameManager.Instance.Upgrade();
                Signal(Feedback.GiftCollected, actor.Position);
            }
        }

        public void ClearHazards()
        {
            Snapshot();
            foreach (var actor in buffer)
                if (actor.IsEgg || actor.kind is ActorKind.Laser or ActorKind.Minion) actor.Release();
        }

        public void LaunchMissile(Vector2 position)
        {
            if (!GameManager.Instance.SpendMissile()) return;
            Snapshot();
            foreach (var actor in buffer)
            {
                if (actor.IsChicken || actor.IsEgg) actor.Hit(actor.Health);
                else if (actor.kind == ActorKind.Boss) actor.Hit(actor.MaximumHealth * missileBossFraction);
            }
            Signal(Feedback.MissileActivated, position);
        }

        void Snapshot()
        {
            buffer.Clear();
            buffer.AddRange(active);
        }
    }
}