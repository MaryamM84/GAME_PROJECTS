using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace ChickenShooter
{
    public sealed class ActorPool : MonoBehaviour
    {
        readonly Dictionary<CombatActor, ObjectPool<CombatActor>> pools = new();

        void OnDestroy()
        {
            foreach (var pool in pools.Values) pool.Dispose();
            pools.Clear();
        }

        public CombatActor Rent(CombatActor prefab, Vector2 position, CombatArena arena, Vector2 velocity, float health = 1)
        {
            if (!pools.TryGetValue(prefab, out var pool))
            {
                pool = new ObjectPool<CombatActor>(
                    () => Instantiate(prefab, transform),
                    actionOnRelease: actor => actor.gameObject.SetActive(false),
                    actionOnDestroy: actor =>
                    {
                        if (actor) Destroy(actor.gameObject);
                    });
                pools.Add(prefab, pool);
            }

            var instance = pool.Get();
            instance.Activate(arena, pool, position, velocity, health);
            return instance;
        }
    }
}