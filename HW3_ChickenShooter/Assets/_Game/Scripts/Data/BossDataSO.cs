using UnityEngine;

namespace ChickenShooter
{
    public enum BossStyle { Giant, Mecha, Cosmic }

    [CreateAssetMenu(menuName = "Chicken Shooter/Boss")]
    public sealed class BossDataSO : ScriptableObject
    {
        public string title;
        public CombatActor prefab;
        public CombatActor minion;
        public BossStyle style;
        public float health = 100;
        public float interval = 1.6f;
        public float speed = 2;
        public int clusterSize = 3;
        public int minionLimit = 3;
    }
}