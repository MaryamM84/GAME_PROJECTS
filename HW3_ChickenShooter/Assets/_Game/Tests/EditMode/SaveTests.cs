using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace ChickenShooter.Tests
{
    public sealed class SaveTests
    {
        [Test]
        public void RoundTripOverwriteAndRejectInvalidData()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            var manager = new SaveManager(path);
            var level = ScriptableObject.CreateInstance<LevelDataSO>();
            level.waves = new WaveDataSO[5];
            var levels = new[] { level };
            try
            {
                Assert.That(manager.Load(levels, 10), Is.Null);
                var data = new SaveData { levelIndex = 1, roundIndex = 3, score = 530,
                    lives = 2, missileCount = 1, weaponPowerLevel = 3, foodProgress = 8,
                    levelEntry = new PlayerState { score = 100 } };
                manager.Write(data);
                var read = manager.Load(levels, 10);
                Assert.That(read, Is.Not.Null);
                Assert.That(read.roundIndex, Is.EqualTo(3));
                Assert.That(read.score, Is.EqualTo(530));
                Assert.That(read.lives, Is.EqualTo(2));
                Assert.That(read.missileCount, Is.EqualTo(1));
                Assert.That(read.weaponPowerLevel, Is.EqualTo(3));
                Assert.That(read.foodProgress, Is.EqualTo(8));
                Assert.That(read.levelEntry.score, Is.EqualTo(100));
                data.roundIndex = 7;
                manager.Write(data);
                Assert.That(manager.Load(levels, 10), Is.Null);
                data.roundIndex = 1;
                data.foodProgress = 10;
                manager.Write(data);
                Assert.That(manager.Load(levels, 10), Is.Null);
                File.WriteAllText(path, "invalid JSON");
                Assert.That(manager.Load(levels, 10), Is.Null);
                manager.Clear();
                Assert.That(File.Exists(path), Is.False);
            }
            finally
            {
                manager.Clear();
                UnityEngine.Object.DestroyImmediate(level);
            }
        }
    }
}