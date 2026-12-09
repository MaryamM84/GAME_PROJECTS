using UnityEngine;

namespace ChickenShooter
{
    public enum WaveType { Formation, Asteroids, Boss }
    public enum FormationType { Grid, V, Compact }

    [CreateAssetMenu(menuName = "Chicken Shooter/Wave")]
    public sealed class WaveDataSO : ScriptableObject
    {
        public WaveType type;
        public CombatActor prefab;
        public int count = 8;
        public float speed = 3;
        public float health = 2;
        public Vector2 fireInterval = new(3, 5);
        public FormationType formation;
        public Vector2 entryControl = new(4, 3);
        public Vector2 diveInterval = new(8, 14);
        public float spawnInterval = .22f;
    }
}