namespace Zillneuron.Blockmates.Services.SignIn
{
    /// <summary>Player settings and the write lock returned by Cloud Save.</summary>
    public class SettingsCloudSnapshot
    {
        public SettingsData Data
        {
            get;
        }

        public string WriteLock
        {
            get;
        }

        public bool Exists
        {
            get;
        }

        /// <summary>
        /// False when the stored record exists but this app version cannot read it (for example it was written by a newer
        /// version, or is damaged). Data then holds what could be salvaged; the record must not be overwritten.
        /// </summary>
        public bool Readable
        {
            get;
        }

        public SettingsCloudSnapshot(SettingsData data, string writeLock, bool exists)
            : this(data, writeLock, exists, true)
        {
        }

        public SettingsCloudSnapshot(SettingsData data, string writeLock, bool exists, bool readable)
        {
            Data = SettingsData.Normalize(data);
            WriteLock = writeLock;
            Exists = exists;
            Readable = readable;
        }
    }
}
