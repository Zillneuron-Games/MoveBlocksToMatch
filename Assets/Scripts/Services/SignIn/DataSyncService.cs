using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.Authentication;
using UnityEngine;
using Zillneuron.Utilities;
using UnityEngine.Scripting.APIUpdating;

namespace Zillneuron.Blockmates.Services.SignIn
{
    /// <summary>
    /// Reads and writes the selected player’s records in Unity Cloud Save.
    /// Cloud key holds exactly one JSON envelope with GameDataDynamic[] Levels.
    /// A record this version cannot read (written by a newer version, or damaged) is returned with Readable = false
    /// and whatever could be salvaged; AccountService never overwrites such a record.
    /// </summary>
    [MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp")]
    public class DataSyncService : MonoSingleton<DataSyncService>, IPlayerCloudStore
    {
        public const string CloudKey = "level_data";
        public const string SettingsCloudKey = "settings_data";
        public const string InventoryCloudKey = "inventory_data";

        public async Task<LevelsCloudSnapshot> DownloadAsync()
        {
            RequireAuthenticated();
            var values = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { CloudKey });

            if (!values.TryGetValue(CloudKey, out var item))
            {
                return new LevelsCloudSnapshot(Array.Empty<LevelDataDynamic>(), null, false);
            }

            LevelDataDynamic[] levels = ParseLevels(ReadString(item), out bool readable);
            return new LevelsCloudSnapshot(levels, item.WriteLock, true, readable);
        }

        public Task<string> UploadAsync(LevelDataDynamic[] levels, LevelsCloudSnapshot baseline)
        {
            RequireAuthenticated();

            if (baseline == null)
            {
                throw new ArgumentNullException(nameof(baseline));
            }

            return UploadStringAsync(CloudKey, SerializeLevels(levels), baseline.WriteLock, baseline.Exists);
        }

        public async Task<SettingsCloudSnapshot> DownloadSettingsAsync()
        {
            RequireAuthenticated();

            var values = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { SettingsCloudKey });
            if (values.TryGetValue(SettingsCloudKey, out var item))
            {
                SettingsData data = ParseSettings(ReadString(item), out bool readable);
                return new SettingsCloudSnapshot(data, item.WriteLock, true, readable);
            }

            return new SettingsCloudSnapshot(SettingsData.CreateInitial(), null, false);
        }

        public Task<string> UploadSettingsAsync(SettingsData data, SettingsCloudSnapshot baseline)
        {
            RequireAuthenticated();

            if (baseline == null)
            {
                throw new ArgumentNullException(nameof(baseline));
            }

            return UploadStringAsync(SettingsCloudKey, SerializeSettings(data), baseline.WriteLock, baseline.Exists);
        }

        public async Task<InventoryCloudSnapshot> DownloadInventoryAsync()
        {
            RequireAuthenticated();

            var values = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { InventoryCloudKey });
            
            if (values.TryGetValue(InventoryCloudKey, out var item))
            {
                InventoryData data = ParseInventory(ReadString(item), out bool readable);
                return new InventoryCloudSnapshot(data, item.WriteLock, true, readable);
            }
            return new InventoryCloudSnapshot(InventoryData.CreateInitial(), null, false);
        }

        public Task<string> UploadInventoryAsync(InventoryData data, InventoryCloudSnapshot baseline)
        {
            RequireAuthenticated();
            if (baseline == null)
            {
                throw new ArgumentNullException(nameof(baseline));
            }

            return UploadStringAsync(InventoryCloudKey, SerializeInventory(data), baseline.WriteLock, baseline.Exists);
        }

        // ---- Record format (shared by every cloud read and write) ----

        public static string SerializeLevels(LevelDataDynamic[] levels)
        {
            return JsonUtility.ToJson(new LevelsData { Levels = ProgressRules.Normalize(levels) });
        }

        public static string SerializeSettings(SettingsData data)
        {
            return JsonUtility.ToJson(SettingsData.Normalize(data));
        }

        public static string SerializeInventory(InventoryData data)
        {
            return JsonUtility.ToJson(InventoryData.Normalize(data));
        }

        /// <summary>Strict read; if the record is not valid for this version, the longest valid progress prefix with readable = false.</summary>
        public static LevelDataDynamic[] ParseLevels(string json, out bool readable)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(json))
                {
                    throw new FormatException("Cloud progress JSON is empty.");
                }

                LevelsData envelope = JsonUtility.FromJson<LevelsData>(json);
                if (envelope == null || envelope.Levels == null)
                {
                    throw new FormatException("Cloud progress JSON has no Levels array.");
                }

                LevelDataDynamic[] levels = ProgressRules.Normalize(envelope.Levels);
                readable = true;
                return levels;
            }
            catch (Exception error) when (IsUnreadable(error))
            {
                Debug.LogWarning("Cloud progress could not be read by this version and will not be overwritten: " + error.Message);
                readable = false;
                return ProgressRules.Salvage(DataStoreService.TryParse<LevelsData>(json)?.Levels, 0);
            }
        }

        public static SettingsData ParseSettings(string json, out bool readable)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(json))
                {
                    throw new FormatException("Cloud settings JSON is empty.");
                }

                SettingsData data = JsonUtility.FromJson<SettingsData>(json);
                if (data == null)
                {
                    throw new FormatException("Cloud settings JSON is invalid.");
                }

                SettingsData settings = SettingsData.Normalize(data);
                readable = true;
                return settings;
            }
            catch (Exception error) when (IsUnreadable(error))
            {
                Debug.LogWarning("Cloud settings could not be read by this version and will not be overwritten: " + error.Message);
                readable = false;
                return SettingsData.Repair(DataStoreService.TryParse<SettingsData>(json));
            }
        }

        public static InventoryData ParseInventory(string json, out bool readable)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(json))
                {
                    throw new FormatException("Cloud inventory JSON is empty.");
                }

                InventoryData data = JsonUtility.FromJson<InventoryData>(json);
                if (data == null)
                {
                    throw new FormatException("Cloud inventory JSON is invalid.");
                }

                InventoryData inventory = InventoryData.Normalize(data);
                readable = true;
                return inventory;
            }
            catch (Exception error) when (IsUnreadable(error))
            {
                Debug.LogWarning("Cloud inventory could not be read by this version and will not be overwritten: " + error.Message);
                readable = false;
                return InventoryData.Repair(DataStoreService.TryParse<InventoryData>(json));
            }
        }

        // FormatException: our own validation. ArgumentException: JsonUtility could not parse the text.
        private static bool IsUnreadable(Exception error)
        {
            return error is FormatException || error is ArgumentException;
        }

        private static string ReadString(Item item)
        {
            try
            {
                return item.Value.GetAs<string>();
            }
            catch (Exception error)
            {
                // Not a string value (e.g. a structured value written by another client): treat as unreadable.
                Debug.LogWarning("Cloud record '" + item.Key + "' is not in the expected format: " + error.Message);
                return null;
            }
        }

        private static async Task<string> UploadStringAsync(string key, string json, string writeLock, bool exists)
        {
            Dictionary<string, string> updatedLocks;
            try
            {
                if (exists)
                {
                    if (string.IsNullOrEmpty(writeLock))
                    {
                        throw new InvalidOperationException("Existing cloud record has no write lock: " + key);
                    }

                    var items = new Dictionary<string, SaveItem>
                        {
                            { key, new SaveItem(json, writeLock) }
                        };
                    updatedLocks = await CloudSaveService.Instance.Data.Player.SaveAsync(items);
                }
                else
                {
                    // Cloud Save does not provide an atomic create-if-absent write
                    // through the standard client API. AccountService re-verifies.
                    var items = new Dictionary<string, object> { { key, json } };
                    updatedLocks = await CloudSaveService.Instance.Data.Player.SaveAsync(items);
                }
            }
            catch (CloudSaveException error) when (error.Reason == CloudSaveExceptionReason.Conflict)
            {
                throw new CloudWriteConflictException(key, error);
            }

            return updatedLocks.TryGetValue(key, out string value) ? value : null;
        }

        private static void RequireAuthenticated()
        {
            if (!AuthenticationService.Instance.IsAuthorized)
            {
                throw new InvalidOperationException("Unity Authentication is not authorized.");
            }
        }
    }
}
