using System.Threading.Tasks;

namespace Zillneuron.Blockmates.Services.SignIn
{
    /// <summary>
    /// Cloud records of the signed-in player (implemented by DataSyncService).
    /// Exists so synchronization can be tested with a fake cloud; it adds no behavior.
    /// Uploads throw <see cref="CloudWriteConflictException"/> when the record changed since its snapshot.
    /// </summary>
    internal interface IPlayerCloudStore
    {
        Task<LevelsCloudSnapshot> DownloadAsync();

        Task<string> UploadAsync(LevelDataDynamic[] levels, LevelsCloudSnapshot baseline);

        Task<SettingsCloudSnapshot> DownloadSettingsAsync();

        Task<string> UploadSettingsAsync(SettingsData data, SettingsCloudSnapshot baseline);

        Task<InventoryCloudSnapshot> DownloadInventoryAsync();

        Task<string> UploadInventoryAsync(InventoryData data, InventoryCloudSnapshot baseline);
    }
}
