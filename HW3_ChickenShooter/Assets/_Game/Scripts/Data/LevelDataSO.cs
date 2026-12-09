using UnityEngine;

namespace ChickenShooter
{
    [CreateAssetMenu(menuName = "Chicken Shooter/Level")]
    public sealed class LevelDataSO : ScriptableObject
    {
        public int index;
        public string sceneName;
        public string theme;
        public AudioClip music;
        public WaveDataSO[] waves;
        public BossDataSO boss;
    }
}