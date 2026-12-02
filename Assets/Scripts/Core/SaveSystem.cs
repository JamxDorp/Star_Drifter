using System;
using System.IO;
using UnityEngine;

namespace StarDrifter.Core
{
    /// <summary>
    /// Serializable local save payload persisted to JSON on the player's device.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int TotalLevelCount = 10;

        public int highestUnlockedLevel = 1;
        public bool gameCompleted;
        public int[] bestStars = new int[TotalLevelCount];
        public int[] bestMoves = new int[TotalLevelCount];
        public float musicVolume = 0.65f;
        public float sfxVolume = 0.85f;

        public void EnsureValidShape()
        {
            if (highestUnlockedLevel < 1) highestUnlockedLevel = 1;
            if (highestUnlockedLevel > TotalLevelCount) highestUnlockedLevel = TotalLevelCount;

            if (bestStars == null || bestStars.Length != TotalLevelCount)
            {
                int[] resized = new int[TotalLevelCount];
                if (bestStars != null)
                {
                    Array.Copy(bestStars, resized, Mathf.Min(bestStars.Length, TotalLevelCount));
                }
                bestStars = resized;
            }

            if (bestMoves == null || bestMoves.Length != TotalLevelCount)
            {
                int[] resized = new int[TotalLevelCount];
                if (bestMoves != null)
                {
                    Array.Copy(bestMoves, resized, Mathf.Min(bestMoves.Length, TotalLevelCount));
                }
                bestMoves = resized;
            }

            musicVolume = Mathf.Clamp01(musicVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
        }

        public int GetTotalStars()
        {
            EnsureValidShape();
            int total = 0;
            for (int i = 0; i < bestStars.Length; i++)
            {
                total += Mathf.Clamp(bestStars[i], 0, 3);
            }
            return total;
        }
    }

    /// <summary>
    /// Handles automatic local JSON persistence for progress, star ratings, and audio settings.
    /// </summary>
    public static class SaveSystem
    {
        private const string FileName = "stardrifter_save.json";

        public static string DefaultFilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static SaveData Load(string customPath = null)
        {
            string path = string.IsNullOrEmpty(customPath) ? DefaultFilePath : customPath;
            try
            {
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        SaveData loaded = JsonUtility.FromJson<SaveData>(json);
                        if (loaded != null)
                        {
                            loaded.EnsureValidShape();
                            return loaded;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Failed to load save data at '{path}': {ex.Message}");
            }

            SaveData fresh = new SaveData();
            fresh.EnsureValidShape();
            return fresh;
        }

        public static void Save(SaveData data, string customPath = null)
        {
            if (data == null)
            {
                return;
            }

            data.EnsureValidShape();
            string path = string.IsNullOrEmpty(customPath) ? DefaultFilePath : customPath;
            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(path, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Failed to write save data at '{path}': {ex.Message}");
            }
        }

        public static void RecordLevelCompletion(
            SaveData data,
            int levelNumber,
            int earnedStars,
            int movesUsed,
            int totalLevels = SaveData.TotalLevelCount,
            string customPath = null)
        {
            if (data == null)
            {
                return;
            }

            data.EnsureValidShape();
            int idx = levelNumber - 1;
            if (idx >= 0 && idx < data.bestStars.Length)
            {
                int clampedStars = Mathf.Clamp(earnedStars, 1, 3);
                if (clampedStars > data.bestStars[idx])
                {
                    data.bestStars[idx] = clampedStars;
                }

                if (movesUsed > 0 && (data.bestMoves[idx] == 0 || movesUsed < data.bestMoves[idx]))
                {
                    data.bestMoves[idx] = movesUsed;
                }
            }

            if (levelNumber >= totalLevels)
            {
                data.gameCompleted = true;
                data.highestUnlockedLevel = totalLevels;
            }
            else if (levelNumber + 1 > data.highestUnlockedLevel)
            {
                data.highestUnlockedLevel = Mathf.Min(totalLevels, levelNumber + 1);
            }

            Save(data, customPath);
        }
    }
}
