using System;
using System.IO;
using UnityEngine;

namespace ChickenShooter
{
    [Serializable]
    public sealed class PlayerState
    {
        public int score;
        public int lives = 3;
        public int missileCount = 2;
        public int weaponPowerLevel = 1;
        public int foodProgress;
        public PlayerState Copy() => (PlayerState)MemberwiseClone();
    }

    [Serializable]
    public sealed class SaveData
    {
        public int format = 1;
        public int levelIndex;
        public int roundIndex;
        public int score;
        public int lives;
        public int missileCount;
        public int weaponPowerLevel;
        public int foodProgress;
        public PlayerState levelEntry;

        public PlayerState ToPlayer() => new()
        {
            score = score, lives = lives, missileCount = missileCount,
            weaponPowerLevel = weaponPowerLevel, foodProgress = foodProgress
        };
    }

    public sealed class SaveManager
    {
        readonly string path;
        public SaveManager(string path) => this.path = path;

        public SaveData Load(LevelDataSO[] levels, int foodThreshold)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data == null || data.format != 1 || data.levelIndex < 1 ||
                    data.levelIndex > levels.Length || data.roundIndex < 1 ||
                    data.roundIndex > levels[data.levelIndex - 1].waves.Length ||
                    !Valid(data.ToPlayer(), foodThreshold) || !Valid(data.levelEntry, foodThreshold))
                    return null;
                return data;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning($"Cannot read checkpoint: {error.Message}");
                return null;
            }
        }

        static bool Valid(PlayerState player, int threshold) => player != null &&
            player.score >= 0 && player.lives >= 1 && player.lives <= 3 &&
            player.missileCount >= 0 && player.weaponPowerLevel >= 1 &&
            player.weaponPowerLevel <= 3 && player.foodProgress >= 0 &&
            player.foodProgress < threshold;

        public void Write(SaveData data)
        {
            string temporary = path + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Cannot write checkpoint: {error.Message}");
            }
        }

        public void Clear()
        {
            try { File.Delete(path); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Cannot clear checkpoint: {error.Message}");
            }
        }
    }
}