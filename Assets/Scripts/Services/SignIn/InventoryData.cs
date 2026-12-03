using System;

namespace Zillneuron.Blockmates.Services.SignIn
{
    /// <summary>
    /// Inventory is a separate data model and save record. A plain hint balance
    /// uses last-change-wins; it cannot exactly reconcile simultaneous offline spends.
    /// </summary>
    [Serializable]
    public sealed class InventoryData
    {
        public int HintsCount;
        public long HintsChangedAtUtcTicks;
        
        public static InventoryData CreateInitial()
        {
            GlobalSettings defaults = SettingsManager.Instance.Settings;
            return new InventoryData()
            {
                HintsCount = defaults.StartingHints
            };
        }
        public static InventoryData Normalize(InventoryData source)
        {
            if (source == null)
            {
                return InventoryData.CreateInitial();
            }

            if (source.HintsCount < 0 || source.HintsChangedAtUtcTicks < 0)
            {
                throw new FormatException("Invalid inventory data.");
            }
            
            return new InventoryData()
            {
                HintsCount = source.HintsCount,
                HintsChangedAtUtcTicks = source.HintsChangedAtUtcTicks
            };
        }

        public static bool Same(InventoryData left, InventoryData right)
        {
            InventoryData a = Normalize(left);
            InventoryData b = Normalize(right);
            return a.HintsCount == b.HintsCount && a.HintsChangedAtUtcTicks == b.HintsChangedAtUtcTicks;
        }

        public static bool IsDefault(InventoryData value)
        {
            return Same(value, InventoryData.CreateInitial());
        }

        public static InventoryData Merge(InventoryData left, InventoryData right)
        {
            InventoryData a = Normalize(left);
            InventoryData b = Normalize(right);
            return b.HintsChangedAtUtcTicks > a.HintsChangedAtUtcTicks || (b.HintsChangedAtUtcTicks == a.HintsChangedAtUtcTicks && b.HintsCount > a.HintsCount) ? b : a;
        }

        /// <summary>
        /// Best-effort reading of a record that failed <see cref="Normalize"/>. A negative balance cannot be trusted and
        /// becomes the starting balance with timestamp 0, so a valid balance from another record wins any merge.
        /// </summary>
        public static InventoryData Repair(InventoryData source)
        {
            if (source == null || source.HintsCount < 0)
            {
                return CreateInitial();
            }

            return new InventoryData()
            {
                HintsCount = source.HintsCount,
                HintsChangedAtUtcTicks = Math.Max(0, source.HintsChangedAtUtcTicks)
            };
        }

        public static long NextTimestamp(long previousTicks)
        {
            return Math.Max(DateTime.UtcNow.Ticks, checked(previousTicks + 1));
        }
    }
}
