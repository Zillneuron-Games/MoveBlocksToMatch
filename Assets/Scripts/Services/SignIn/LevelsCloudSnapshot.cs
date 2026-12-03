namespace Zillneuron.Blockmates.Services.SignIn
{
    /// <summary>Level progress and the write lock returned by Cloud Save.</summary>
    public class LevelsCloudSnapshot
    {
        public LevelDataDynamic[] Levels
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
        /// version, or is damaged). Levels then holds what could be salvaged; the record must not be overwritten.
        /// </summary>
        public bool Readable
        {
            get;
        }

        public LevelsCloudSnapshot(LevelDataDynamic[] levels, string writeLock, bool exists)
            : this(levels, writeLock, exists, true)
        {
        }

        public LevelsCloudSnapshot(LevelDataDynamic[] levels, string writeLock, bool exists, bool readable)
        {
            Levels = levels;
            WriteLock = writeLock;
            Exists = exists;
            Readable = readable;
        }
    }
}
