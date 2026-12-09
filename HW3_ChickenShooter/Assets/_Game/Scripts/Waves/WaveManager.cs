using System.Collections.Generic;
using UnityEngine;

namespace ChickenShooter
{
    public sealed class WaveManager : MonoBehaviour
    {
        public LevelDataSO level;
        public CombatArena arena;
        public PlayerController player;
        readonly List<CombatActor> targets = new();
        GameManager game;
        WaveDataSO wave;
        EnemyFormation formation;
        BossController boss;
        int spawned;
        float spawnTimer, settleTimer;

        void Start()
        {
            game = GameManager.Instance;
            game.OnRoundChanged += Prepare;
            game.EnterStage(level);
        }

        void OnDestroy()
        {
            if (game != null) game.OnRoundChanged -= Prepare;
        }

        void Prepare()
        {
            wave = level.waves[game.RoundIndex - 1];
            targets.Clear();
            boss = null;
            formation = wave.type == WaveType.Formation ? new EnemyFormation(arena, player, wave) : null;
            spawned = 0;
            spawnTimer = 0;
            settleTimer = wave.type == WaveType.Formation ? 1.25f : .15f;
            arena.BossHealth(0);
        }

        void FixedUpdate()
        {
            if (!arena.Playing || wave == null) return;
            float dt = Time.fixedDeltaTime;
            if (wave.type == WaveType.Boss)
            {
                if (boss == null) boss = new BossController(arena, player, level.boss);
                else if (boss.Tick(dt)) Finish();
                return;
            }

            spawnTimer -= dt;
            if (spawned < wave.count && spawnTimer <= 0)
            {
                var actor = formation != null ? formation.Spawn(spawned) : SpawnAsteroid();
                targets.Add(actor);
                spawned++;
                spawnTimer = wave.spawnInterval;
            }
            formation?.Tick(dt);
            if (spawned < wave.count || targets.Exists(actor => actor.Active)) return;
            settleTimer -= dt;
            if (settleTimer <= 0) Finish();
        }

        CombatActor SpawnAsteroid()
        {
            float width = arena.HalfWidth * .88f;
            var start = new Vector2(Random.Range(-width, width), arena.HalfHeight + 1);
            var movement = new Vector2(Random.Range(-.6f, .6f), -wave.speed * Random.Range(.85f, 1.15f));
            return arena.Spawn(wave.prefab, start, movement, wave.health);
        }

        void Finish()
        {
            arena.ClearHazards();
            game.CompleteRound();
        }
    }
}