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

        public void SaveInventory(InventoryData data)
        {
            PlayerPrefs.SetString(ActiveKey(InventoryPrefix),JsonUtility.ToJson(InventoryData.Normalize(data)));
            PlayerPrefs.Save();
        }

        public bool HasSave(string playerId)
        {
            return PlayerPrefs.HasKey(KeyFor(LevelPrefix, playerId));
        }

        public bool HasSettings(string playerId)
        {
            return PlayerPrefs.HasKey(KeyFor(SettingsPrefix, playerId));
        }

        public bool HasInventory(string playerId)
        {
            return PlayerPrefs.HasKey(KeyFor(InventoryPrefix, playerId));
        }

        /// <summary>Delete ALL save categories for this guest identity.</summary>
        public void Delete(string playerId)
        {
            PlayerPrefs.DeleteKey(KeyFor(LevelPrefix, playerId));
            PlayerPrefs.DeleteKey(KeyFor(SettingsPrefix, playerId));
            PlayerPrefs.DeleteKey(KeyFor(InventoryPrefix, playerId));
            PlayerPrefs.Save();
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
