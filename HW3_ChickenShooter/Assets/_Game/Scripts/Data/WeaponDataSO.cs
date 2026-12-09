using UnityEngine;

namespace ChickenShooter
{
    [System.Serializable]
    public struct LaserRay
    {
        public float offset;
        public float angle;
        public LaserRay(float offset, float angle)
        {
            this.offset = offset;
            this.angle = angle;
        }
    }

    [CreateAssetMenu(menuName = "Chicken Shooter/Weapon")]
    public sealed class WeaponDataSO : ScriptableObject
    {
        public string title;
        public Sprite sprite;
        public CombatActor projectile;
        public float damage = 1;
        public float speed = 13;
        public float shotsPerSecond = 6;
        public LaserRay[] pattern;
    }
}