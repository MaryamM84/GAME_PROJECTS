using System.Collections.Generic;
using UnityEngine;

namespace ChickenShooter
{
    internal sealed class EnemyFormation
    {
        sealed class Member
        {
            public CombatActor actor;
            public int generation;
            public Vector2 start, control, slot, diveVelocity;
            public float entry, nextEgg, nextDive;
            public bool diving;
        }

        readonly List<Member> members = new();
        readonly CombatArena arena;
        readonly PlayerController player;
        readonly WaveDataSO data;
        float age;

        public EnemyFormation(CombatArena arena, PlayerController player, WaveDataSO data)
        {
            this.arena = arena;
            this.player = player;
            this.data = data;
        }

        public CombatActor Spawn(int index)
        {
            Vector2 slot = Slot(index, data.count, data.formation, arena.HalfHeight);
            slot.x *= Mathf.Min(1, arena.HalfWidth / 4.7f);
            float side = index % 2 == 0 ? -1 : 1;
            var start = new Vector2(side * arena.HalfWidth * .85f, arena.HalfHeight + 1);
            var member = new Member
            {
                actor = arena.Spawn(data.prefab, start, health: data.health),
                start = start,
                control = new Vector2(side * -data.entryControl.x, arena.HalfHeight + data.entryControl.y),
                slot = slot,
                nextEgg = age + RandomInterval(data.fireInterval) + 2,
                nextDive = age + RandomInterval(data.diveInterval) + 2
            };
            member.generation = member.actor.Generation;
            members.Add(member);
            return member.actor;
        }

        public void Tick(float dt)
        {
            age += dt;
            foreach (var member in members)
            {
                if (!member.actor.Active || member.actor.Generation != member.generation) continue;
                if (member.diving)
                {
                    if (member.actor.Position.y < -arena.HalfHeight - 1.5f)
                        member.actor.Release();
                    else member.actor.Move(member.actor.Position + member.diveVelocity * dt);
                    continue;
                }

                Vector2 target = member.slot + new Vector2(
                    Mathf.Sin(age * data.speed * .45f) * Mathf.Min(1.05f, arena.HalfWidth * .18f),
                    Mathf.Sin(age * .9f) * .22f);
                member.entry = Mathf.MoveTowards(member.entry, 1, data.speed * .19f * dt);
                float t = member.entry;
                Vector2 a = Vector2.Lerp(member.start, member.control, t);
                Vector2 b = Vector2.Lerp(member.control, target, t);
                member.actor.Move(Vector2.Lerp(a, b, t));
                if (t < 1) continue;

                if (age >= member.nextDive && player.transform.position.y < target.y - 1)
                {
                    member.diving = true;
                    Vector2 aim = (Vector2)player.transform.position - target;
                    aim.y = Mathf.Min(aim.y, -Mathf.Abs(aim.x) * .85f - .5f);
                    member.diveVelocity = aim.normalized * (data.speed + 3.2f);
                }
                else if (age >= member.nextEgg)
                {
                    member.nextEgg = age + RandomInterval(data.fireInterval);
                    arena.DropEgg(member.actor.Position, Vector2.down * (data.speed * .5f + 2));
                }
            }
        }

        public static Vector2 Slot(int index, int count, FormationType formation, float halfHeight)
        {
            if (formation == FormationType.V)
            {
                int row = index / 9;
                int arm = index % 9;
                int offset = (arm + 1) / 2 * (arm % 2 == 0 ? 1 : -1);
                return new Vector2(offset * .82f, halfHeight - 2.9f + Mathf.Abs(offset) * .44f - row * 1.05f);
            }

            int columns = formation == FormationType.Compact ? 7 : 6;
            int first = index / columns * columns;
            int inRow = Mathf.Min(columns, count - first);
            float spacing = formation == FormationType.Compact ? .74f : .98f;
            return new Vector2((index % columns - (inRow - 1) / 2f) * spacing,
                halfHeight - 1.65f - index / columns * .74f);
        }

        static float RandomInterval(Vector2 range) => Random.Range(range.x, range.y);
    }
}