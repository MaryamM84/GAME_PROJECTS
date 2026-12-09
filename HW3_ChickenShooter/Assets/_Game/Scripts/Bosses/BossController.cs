using System.Collections.Generic;
using UnityEngine;

namespace ChickenShooter
{
    public enum BossAttackState { Cluster, Dive, Enraged, Dead }

    internal sealed class BossController
    {
        readonly CombatArena arena;
        readonly PlayerController player;
        readonly BossDataSO data;
        readonly List<CombatActor> minions = new();
        readonly CombatActor boss;
        float elapsed, attackTimer, summonTimer;
        Vector2 stateOrigin, diveTarget;
        int volley;
        public BossAttackState State { get; private set; }

        public BossController(CombatArena arena, PlayerController player, BossDataSO data)
        {
            this.arena = arena;
            this.player = player;
            this.data = data;
            boss = arena.Spawn(data.prefab, new Vector2(0, Top), health: data.health);
            arena.BossHealth(1);
            Enter(BossAttackState.Cluster);
        }

        float Top => arena.HalfHeight - 2.0f;

        public bool Tick(float dt)
        {
            if (!boss.Active)
            {
                Enter(BossAttackState.Dead);
                foreach (var minion in minions) minion.Release();
                return true;
            }

            if (State != BossAttackState.Enraged && boss.Health < boss.MaximumHealth * .30f)
                Enter(BossAttackState.Enraged);
            elapsed += dt;
            attackTimer -= dt;
            switch (State)
            {
                case BossAttackState.Cluster: Cluster(); break;
                case BossAttackState.Dive: Dive(); break;
                case BossAttackState.Enraged: Enraged(dt); break;
            }
            return false;
        }

        void Enter(BossAttackState next)
        {
            State = next;
            elapsed = 0;
            attackTimer = next == BossAttackState.Dive ? .65f : .35f;
            summonTimer = .55f;
            stateOrigin = boss.Position;
            var aim = (Vector2)player.transform.position;
            diveTarget = new Vector2(aim.x * .8f, Mathf.Clamp(aim.y + .6f, -arena.HalfHeight + 1, Top - 2));
        }

        void Cluster()
        {
            Sweep(1, .2f);
            if (attackTimer <= 0)
            {
                Volley(false, data.clusterSize, data.interval);
                if (data.style == BossStyle.Mecha) arena.DropEgg(boss.Position, Vector2.down * 6);
            }
            if (elapsed >= 4.8f) Enter(BossAttackState.Dive);
        }

        void Dive()
        {
            float duration = data.style == BossStyle.Cosmic ? 2f : 2.7f;
            float t = Mathf.Clamp01((elapsed - .38f) / duration);
            Vector2 point = t < .5f
                ? Vector2.Lerp(stateOrigin, diveTarget, Mathf.SmoothStep(0, 1, t * 2))
                : Vector2.Lerp(diveTarget, new Vector2(-diveTarget.x * .5f, Top), Mathf.SmoothStep(0, 1, t * 2 - 1));
            if (data.style == BossStyle.Cosmic) point.x += Mathf.Sin(t * Mathf.PI * 2) * 1.1f;
            boss.Move(point);
            if (attackTimer <= 0) Volley(true, data.style == BossStyle.Giant ? 3 : 5, data.interval * .55f);
            if (t >= 1) Enter(BossAttackState.Cluster);
        }

        void Enraged(float dt)
        {
            Sweep(1.7f, data.style == BossStyle.Cosmic ? 1.35f : .65f);
            if (attackTimer <= 0) Volley(volley % 2 == 0, data.clusterSize + 2, data.interval * .46f);
            summonTimer -= dt;
            if (summonTimer > 0) return;
            summonTimer = data.interval * 1.6f;
            minions.RemoveAll(actor => !actor.Active);
            if (minions.Count >= data.minionLimit) return;
            Vector2 aim = (Vector2)player.transform.position - boss.Position;
            aim.y = Mathf.Min(-1, aim.y);
            int count = data.style == BossStyle.Cosmic ? 2 : 1;
            for (int i = 0; i < count && minions.Count < data.minionLimit; i++)
            {
                Vector2 direction = Quaternion.Euler(0, 0, (i - .5f) * 24) * (Vector3)aim.normalized;
                minions.Add(arena.Spawn(data.minion, boss.Position, direction * (data.speed + 2), 1));
            }
        }

        void Sweep(float rate, float vertical)
        {
            float phase = elapsed * data.speed * .66f * rate;
            float x = Mathf.Sin(phase) * Mathf.Min(arena.HalfWidth * .62f, 4);
            boss.Move(new Vector2(x, Top - Mathf.Abs(Mathf.Sin(phase * 1.35f)) * vertical));
        }

        void Volley(bool feathers, int count, float delay)
        {
            volley++;
            attackTimer = delay;
            Vector2 origin = boss.Position + Vector2.down * .6f;
            Vector2 aim = data.style == BossStyle.Giant ? Vector2.down : (Vector2)player.transform.position - origin;
            aim.y = Mathf.Min(-.6f, aim.y);
            float spacing = data.style == BossStyle.Cosmic ? 16 : 12;
            for (int i = 0; i < count; i++)
            {
                float angle = (i - (count - 1) * .5f) * spacing;
                Vector2 direction = Quaternion.Euler(0, 0, angle) * (Vector3)aim.normalized;
                Vector2 motion = direction * (feathers ? 5 + data.speed : 3 + data.speed);
                if (feathers) arena.Spawn(arena.feather, origin, motion);
                else arena.DropEgg(origin, motion);
            }
            arena.Signal(Feedback.BossAttack, origin);
        }
    }
}