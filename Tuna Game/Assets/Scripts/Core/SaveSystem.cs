using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TunaGame.Core
{
    public enum GameLanguage
    {
        Indonesian = 0,
        English = 1
    }

    [Serializable]
    public class LevelProgressRecord
    {
        public int levelNumber;
        public bool completed;
        public float bestTimeSeconds = -1f;
        public int bestPitFalls = -1;
        public int bestDetections = -1;
        public int bestStars = 0;
    }

    [Serializable]
    public class GameSettingsData
    {
        public float masterVolume = 0.9f;
        public float musicVolume = 0.65f;
        public float sfxVolume = 0.85f;
        public float micSensitivity = 35f;
        public float micNoiseFloor = 0.04f;
        public string preferredMicDevice = "";
        public string preferredWebCamDevice = "";
        public int language = (int)GameLanguage.Indonesian;
        public int preferredControlMode = 2; // Hybrid default
        public bool fullscreen = true;
        public int resolutionWidth = 1920;
        public int resolutionHeight = 1080;
    }

    [Serializable]
    public class SaveFileData
    {
        public int highestUnlockedLevel = 1;
        public List<LevelProgressRecord> levels = new List<LevelProgressRecord>();
        public GameSettingsData settings = new GameSettingsData();
    }

    /// <summary>
    /// Persistent save & settings storage using JSON in persistentDataPath (with PlayerPrefs fallback).
    /// </summary>
    public static class SaveSystem
    {
        private const string PlayerPrefsBackupKey = "TunaGame_SaveData_v1";
        private static SaveFileData cachedData;

        private static string SaveFilePath => Path.Combine(Application.persistentDataPath, "tuna_game_save.json");

        public static SaveFileData Data
        {
            get
            {
                if (cachedData == null) Load();
                return cachedData;
            }
        }

        public static GameSettingsData Settings => Data.settings;

        public static void Load()
        {
            cachedData = null;
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                if (PlayerPrefs.HasKey(PlayerPrefsBackupKey))
                {
                    string json = PlayerPrefs.GetString(PlayerPrefsBackupKey, "");
                    if (!string.IsNullOrEmpty(json))
                    {
                        cachedData = JsonUtility.FromJson<SaveFileData>(json);
                    }
                }
#else
                if (File.Exists(SaveFilePath))
                {
                    string json = File.ReadAllText(SaveFilePath);
                    cachedData = JsonUtility.FromJson<SaveFileData>(json);
                }
                else if (PlayerPrefs.HasKey(PlayerPrefsBackupKey))
                {
                    string json = PlayerPrefs.GetString(PlayerPrefsBackupKey, "");
                    if (!string.IsNullOrEmpty(json))
                    {
                        cachedData = JsonUtility.FromJson<SaveFileData>(json);
                    }
                }
#endif
            }
            catch (Exception ex)
            {
                GameLog.Warn($"[SaveSystem] Failed to load save data: {ex.Message}");
            }

            if (cachedData == null)
            {
                cachedData = new SaveFileData();
            }
            if (cachedData.settings == null)
            {
                cachedData.settings = new GameSettingsData();
            }
            if (cachedData.levels == null)
            {
                cachedData.levels = new List<LevelProgressRecord>();
            }
            cachedData.highestUnlockedLevel = Mathf.Clamp(cachedData.highestUnlockedLevel, 1, 15);
        }

        public static void Save()
        {
            if (cachedData == null) return;
            try
            {
                string json = JsonUtility.ToJson(cachedData, true);
#if !UNITY_WEBGL || UNITY_EDITOR
                File.WriteAllText(SaveFilePath, json);
#endif
                PlayerPrefs.SetString(PlayerPrefsBackupKey, json);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                GameLog.Warn($"[SaveSystem] Failed to write save file: {ex.Message}");
            }
        }

        public static LevelProgressRecord GetLevelRecord(int levelNumber)
        {
            var data = Data;
            for (int i = 0; i < data.levels.Count; i++)
            {
                if (data.levels[i].levelNumber == levelNumber)
                {
                    return data.levels[i];
                }
            }
            return null;
        }

        public static bool IsLevelUnlocked(int levelNumber)
        {
            if (levelNumber <= 1) return true;
            return levelNumber <= Data.highestUnlockedLevel;
        }

        public static int CalculateStars(int levelFalls, int levelDetections, float levelTime)
        {
            if (levelFalls == 0 && levelDetections == 0 && levelTime <= 60f) return 3;
            if (levelFalls <= 1 && levelDetections <= 1) return 2;
            return 1;
        }

        public static void RecordLevelCompletion(int levelNumber, float timeSeconds, int falls, int detections)
        {
            var data = Data;
            int stars = CalculateStars(falls, detections, timeSeconds);

            LevelProgressRecord rec = GetLevelRecord(levelNumber);
            if (rec == null)
            {
                rec = new LevelProgressRecord { levelNumber = levelNumber };
                data.levels.Add(rec);
            }

            rec.completed = true;
            if (rec.bestTimeSeconds < 0f || timeSeconds < rec.bestTimeSeconds)
            {
                rec.bestTimeSeconds = timeSeconds;
            }
            if (rec.bestPitFalls < 0 || falls < rec.bestPitFalls)
            {
                rec.bestPitFalls = falls;
            }
            if (rec.bestDetections < 0 || detections < rec.bestDetections)
            {
                rec.bestDetections = detections;
            }
            if (stars > rec.bestStars)
            {
                rec.bestStars = stars;
            }

            int nextUnlock = Mathf.Min(15, levelNumber + 1);
            if (nextUnlock > data.highestUnlockedLevel)
            {
                data.highestUnlockedLevel = nextUnlock;
            }

            Save();
        }

        public static void UnlockAllLevels()
        {
            Data.highestUnlockedLevel = 15;
            Save();
        }

        public static void ResetProgress()
        {
            Data.highestUnlockedLevel = 1;
            Data.levels.Clear();
            Save();
        }

        public static void ApplyDisplaySettings()
        {
            var s = Settings;
#if UNITY_WEBGL && !UNITY_EDITOR
            Screen.fullScreen = s.fullscreen;
#else
            int w = Mathf.Max(800, s.resolutionWidth);
            int h = Mathf.Max(600, s.resolutionHeight);
            Screen.SetResolution(w, h, s.fullscreen);
#endif
        }
    }
}
