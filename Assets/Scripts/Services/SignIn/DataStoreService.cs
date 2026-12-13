using System;
using UnityEngine;
using Zillneuron.Utilities;
using UnityEngine.Scripting.APIUpdating;

namespace Zillneuron.Blockmates.Services.SignIn
{
    /// <summary>
    /// PlayerPrefs JSON persistence ONLY. Each UGS Player ID has its own save slot.
    /// This class does not sign in, merge progress, or call Cloud Save.
    /// </summary>
    [MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp")]
    public class DataStoreService : MonoSingleton<DataStoreService>
    {
        private const string LevelDataPath = @"Data/";
        private const string LevelPrefix = "level_data_";
        private const string SettingsPrefix = "settings_data_";
        private const string InventoryPrefix = "inventory_data_";
        private const string LevelOneTutorialSkipPrefix = "tutorial_level_1_v1_skipped_";

        // An unreadable record is copied here before it is repaired, so nothing is lost for good.
        private const string CorruptBackupSuffix = "_corrupt_backup";

        public string CurrentPlayerId
        {
            get;
            private set;
        }

        public void SelectAccount(string playerId)
        {
            CurrentPlayerId = string.IsNullOrEmpty(playerId) ? null : playerId;
        }

        public LevelData[] LoadLevels()
        {
            int levelCount = SettingsManager.Instance.Settings.LevelsCount;
            LevelData[] levels = new LevelData[levelCount];

            for (int i = 0; i < levels.Length; i++)
            {
                int levelId = i + 1;
                string dataPathFull = string.Format("{0}{1}", LevelDataPath, levelId.ToString());

                TextAsset levelInfoJson = Resources.Load(dataPathFull, typeof(TextAsset)) as TextAsset;
                levels[i] = JsonUtility.FromJson<LevelData>(levelInfoJson.text);
            }

            return levels;
        }

        // Existing level API and storage key are preserved exactly.
        public LevelDataDynamic[] LoadLevelDynamics()
        {
            string key = ActiveKey(LevelPrefix);
            
            int levelCount = SettingsManager.Instance.Settings.LevelsCount;
            if (!PlayerPrefs.HasKey(key))
            {
                LevelDataDynamic[] initialLevels = ProgressRules.Normalize(null, levelCount);
                SaveLevelDynamics(initialLevels);
                return initialLevels;
            }

            string json = PlayerPrefs.GetString(key);
            try
            {
                if (string.IsNullOrWhiteSpace(json))
                {
                    throw new FormatException("Local level JSON is empty.");
                }

                LevelsData envelope = JsonUtility.FromJson<LevelsData>(json);
                if (envelope == null || envelope.Levels == null)
                {
                    throw new FormatException("Local level JSON has no Levels array.");
                }

                LevelDataDynamic[] levels = ProgressRules.Normalize(envelope.Levels, levelCount);
                if (levels.Length != envelope.Levels.Length ||
                    (levels.Length > 0 && envelope.Levels[0].BestAttempt != levels[0].BestAttempt))
                {
                    SaveLevelDynamics(levels);
                }

                return levels;
            }
            catch (Exception error) when (IsUnreadable(error))
            {
                // Keep the longest valid run of progress instead of leaving the game unable to start.
                // A linked account gets the rest back from Cloud Save, whose merge keeps the best of both.
                BackUpCorruptRecord(key, json, error);
                LevelDataDynamic[] salvaged = ProgressRules.Salvage(TryParse<LevelsData>(json)?.Levels, levelCount);
                SaveLevelDynamics(salvaged);
                return salvaged;
            }
        }

        public void SaveLevelDynamics(LevelDataDynamic[] levels)
        {
            string key = ActiveKey(LevelPrefix);

            int levelCount = SettingsManager.Instance.Settings.LevelsCount;
            PlayerPrefs.SetString(key, JsonUtility.ToJson(new LevelsData { Levels = ProgressRules.Normalize(levels, levelCount) }));
            PlayerPrefs.Save();
        }

        public SettingsData LoadSettings()
        {
            string key = ActiveKey(SettingsPrefix);
            if (!PlayerPrefs.HasKey(key))
            {
                return SettingsData.CreateInitial();
            }

            string json = PlayerPrefs.GetString(key);
            try
            {
                if (string.IsNullOrWhiteSpace(json))
                {
                    throw new FormatException("Local settings JSON is empty.");
                }

                SettingsData value = JsonUtility.FromJson<SettingsData>(json);
                if (value == null)
                {
                    throw new FormatException("Local settings JSON is invalid.");
                }

                return SettingsData.Normalize(value);
            }
            catch (Exception error) when (IsUnreadable(error))
            {
                // Repaired fields get a zero timestamp, so an existing cloud value wins the next merge.
                BackUpCorruptRecord(key, json, error);
                SettingsData repaired = SettingsData.Repair(TryParse<SettingsData>(json));
                SaveSettings(repaired);
                return repaired;
            }
        }

        public void SaveSettings(SettingsData data)
        {
            PlayerPrefs.SetString(ActiveKey(SettingsPrefix),JsonUtility.ToJson(SettingsData.Normalize(data)));
            PlayerPrefs.Save();
        }

        public InventoryData LoadInventory()
        {
            string key = ActiveKey(InventoryPrefix);
            if (!PlayerPrefs.HasKey(key))
            {
                return InventoryData.CreateInitial();
            }

            string json = PlayerPrefs.GetString(key);
            try
            {
                if (string.IsNullOrWhiteSpace(json))
                {
                    throw new FormatException("Local inventory JSON is empty.");
                }

                InventoryData value = JsonUtility.FromJson<InventoryData>(json);
                if (value == null)
                {
                    throw new FormatException("Local inventory JSON is invalid.");
                }

                return InventoryData.Normalize(value);
            }
            catch (Exception error) when (IsUnreadable(error))
            {
                // A zero change timestamp lets an existing cloud balance win the next merge.
                BackUpCorruptRecord(key, json, error);
                InventoryData repaired = InventoryData.Repair(TryParse<InventoryData>(json));
                SaveInventory(repaired);
                return repaired;
            }
        }

        public void SaveInventory(InventoryData data)
        {
            PlayerPrefs.SetString(ActiveKey(InventoryPrefix),JsonUtility.ToJson(InventoryData.Normalize(data)));
            PlayerPrefs.Save();
        }

        public bool HasSettings(string playerId)
        {
            return PlayerPrefs.HasKey(KeyFor(SettingsPrefix, playerId));
        }

        public bool HasInventory(string playerId)
        {
            return PlayerPrefs.HasKey(KeyFor(InventoryPrefix, playerId));
        }

        internal bool HasSkippedLevelOneTutorial(string playerId) =>
            PlayerPrefs.GetInt(KeyFor(LevelOneTutorialSkipPrefix, playerId), 0) == 1;

        internal bool TrySkipLevelOneTutorial(string playerId)
        {
            if (string.IsNullOrEmpty(playerId) || CurrentPlayerId != playerId)
            {
                return false;
            }

            PlayerPrefs.SetInt(KeyFor(LevelOneTutorialSkipPrefix, playerId), 1);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>Delete ALL save categories for this guest identity.</summary>
        public void Delete(string playerId)
        {
            PlayerPrefs.DeleteKey(KeyFor(LevelPrefix, playerId));
            PlayerPrefs.DeleteKey(KeyFor(SettingsPrefix, playerId));
            PlayerPrefs.DeleteKey(KeyFor(InventoryPrefix, playerId));
            PlayerPrefs.DeleteKey(KeyFor(LevelOneTutorialSkipPrefix, playerId));
            PlayerPrefs.Save();
        }

        // FormatException: our own validation. ArgumentException: JsonUtility could not parse the text.
        private static bool IsUnreadable(Exception error)
        {
            return error is FormatException || error is ArgumentException;
        }

        private static void BackUpCorruptRecord(string key, string json, Exception error)
        {
            Debug.LogError($"Save record '{key}' was unreadable and has been repaired; the original is kept in '{key}{CorruptBackupSuffix}'. {error.Message}");
            PlayerPrefs.SetString(key + CorruptBackupSuffix, json ?? string.Empty);
            PlayerPrefs.Save();
        }

        internal static T TryParse<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private string ActiveKey(string prefix)
        {
            if (string.IsNullOrEmpty(CurrentPlayerId))
            {
                throw new InvalidOperationException("No active account is selected.");
            }

            return KeyFor(prefix, CurrentPlayerId);
        }

        private static string KeyFor(string prefix, string playerId)
        {
            if (string.IsNullOrEmpty(playerId))
            {
                throw new ArgumentException("Player ID must not be empty.", nameof(playerId));
            }

            return prefix + playerId;
        }
    }
}
