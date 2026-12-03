using System;
using System.Collections.Generic;

namespace Zillneuron.Blockmates.Services.SignIn
{
    /// <summary>
    /// Rules for GameDataDynamic[]: levels are 1-based, sequential and gap-free.
    /// Zero and int.MaxValue are both uncompleted scores.
    /// No extra last-unlocked-level field is stored: it is derived from the array.
    /// </summary>
    public static class ProgressRules
    {
        public static LevelDataDynamic[] Normalize(LevelDataDynamic[] source)
        {
            return Normalize(source, 0);
        }

        public static LevelDataDynamic[] Normalize(LevelDataDynamic[] source, int minimumLevelCount)
        {
            var byId = new SortedDictionary<int, LevelDataDynamic>();
            foreach (LevelDataDynamic entry in source ?? Array.Empty<LevelDataDynamic>())
            {
                if (entry == null || entry.Id < 1 || entry.BestAttempt < 0 || entry.NumberOfGamesPlayed < 0)
                {
                    throw new FormatException("Invalid level progress entry.");
                }

                if (!byId.TryGetValue(entry.Id, out LevelDataDynamic existing))
                {
                    byId.Add(entry.Id, new LevelDataDynamic(entry.Id, entry.BestAttempt, entry.NumberOfGamesPlayed));
                }
                else
                {
                    existing.BestAttempt = BestPositive(existing.BestAttempt, entry.BestAttempt);
                    existing.NumberOfGamesPlayed = Math.Max(existing.NumberOfGamesPlayed, entry.NumberOfGamesPlayed);
                }
            }

            var result = new List<LevelDataDynamic>(Math.Max(byId.Count, minimumLevelCount));
            int expectedId = 1;
            bool foundIncomplete = false;

            foreach (LevelDataDynamic value in byId.Values)
            {
                if (value.Id != expectedId++)
                {
                    throw new FormatException("Level data contains a gap in sequential progression.");
                }

                bool hasActivity = value.BestAttempt != 0 || value.NumberOfGamesPlayed != 0;
                if (foundIncomplete && hasActivity)
                {
                    throw new FormatException("No level may follow an uncompleted level.");
                }

                if (value.BestAttempt == int.MaxValue && value.Id != 1 ||
                    value.BestAttempt > 0 && value.NumberOfGamesPlayed == 0)
                {
                    throw new FormatException("Invalid best attempt for this level.");
                }

                if (value.Id == 1 && value.BestAttempt == 0 && minimumLevelCount > 0)
                {
                    value.BestAttempt = int.MaxValue;
                    value.NumberOfGamesPlayed = Math.Max(1, value.NumberOfGamesPlayed);
                }

                foundIncomplete = foundIncomplete || !IsCompleted(value);
                result.Add(value);
            }

            for (int i = result.Count; i < minimumLevelCount; i++)
            {
                result.Add(i == 0 ? new LevelDataDynamic(1, int.MaxValue, 1) : new LevelDataDynamic(i + 1, 0, 0));
            }

            return result.ToArray();
        }

        /// <summary>
        /// Recovery for a record that fails <see cref="Normalize(LevelDataDynamic[], int)"/>: drops invalid entries and keeps
        /// the longest valid sequential run from level 1, then pads to <paramref name="minimumLevelCount"/>. Never throws FormatException.
        /// </summary>
        public static LevelDataDynamic[] Salvage(LevelDataDynamic[] source, int minimumLevelCount)
        {
            var byId = new SortedDictionary<int, LevelDataDynamic>();
            foreach (LevelDataDynamic entry in source ?? Array.Empty<LevelDataDynamic>())
            {
                if (entry == null || entry.Id < 1 || entry.BestAttempt < 0 || entry.NumberOfGamesPlayed < 0)
                {
                    continue;
                }

                if (!byId.TryGetValue(entry.Id, out LevelDataDynamic existing))
                {
                    byId.Add(entry.Id, new LevelDataDynamic(entry.Id, entry.BestAttempt, entry.NumberOfGamesPlayed));
                }
                else
                {
                    existing.BestAttempt = BestPositive(existing.BestAttempt, entry.BestAttempt);
                    existing.NumberOfGamesPlayed = Math.Max(existing.NumberOfGamesPlayed, entry.NumberOfGamesPlayed);
                }
            }

            // Same acceptance rules as Normalize, but stop at the first violation instead of throwing.
            var kept = new List<LevelDataDynamic>(byId.Count);
            int expectedId = 1;
            bool foundIncomplete = false;
            foreach (LevelDataDynamic value in byId.Values)
            {
                bool hasActivity = value.BestAttempt != 0 || value.NumberOfGamesPlayed != 0;
                if (value.Id != expectedId ||
                    (foundIncomplete && hasActivity) ||
                    (value.BestAttempt == int.MaxValue && value.Id != 1) ||
                    (value.BestAttempt > 0 && value.NumberOfGamesPlayed == 0))
                {
                    break;
                }

                expectedId++;
                foundIncomplete = foundIncomplete || !IsCompleted(value);
                kept.Add(value);
            }

            return Normalize(kept.ToArray(), minimumLevelCount);
        }

        public static int LastUnlockedLevel(LevelDataDynamic[] data)
        {
            LevelDataDynamic[] clean = Normalize(data);
            return FindLastUnlockedLevel(clean);
        }

        private static int FindLastUnlockedLevel(LevelDataDynamic[] levels)
        {
            foreach (LevelDataDynamic level in levels)
            {
                if (!IsCompleted(level))
                {
                    return level.Id;
                }
            }

            return levels.Length + 1;
        }

        private static bool IsCompleted(LevelDataDynamic level)
        {
            return IsCompletedScore(level.BestAttempt);
        }

        /// <summary>True for a real completed step count; 0 and int.MaxValue (level 1 sentinel) mean "not completed".</summary>
        public static bool IsCompletedScore(int bestAttempt)
        {
            return bestAttempt > 0 && bestAttempt < int.MaxValue;
        }

        /// <summary>
        /// Stars for a step count: 3 at or under the minimum, 2 within max(1, ceil(minimum * percentage / 100)) extra steps,
        /// otherwise 1. An uncompleted score (0 or the int.MaxValue sentinel) has no stars.
        /// </summary>
        public static int GetStars(int minimumSteps, int bestAttempt, float twoStarsThresholdPercentage)
        {
            if (!IsCompletedScore(bestAttempt))
            {
                return 0;
            }

            int twoStarsAllowedExtraSteps = Math.Max(1, (int)Math.Ceiling(minimumSteps * twoStarsThresholdPercentage / 100f));

            if (bestAttempt <= minimumSteps)
            {
                return 3;
            }

            if (bestAttempt <= minimumSteps + twoStarsAllowedExtraSteps)
            {
                return 2;
            }

            return 1;
        }

        public static bool HasProgress(LevelDataDynamic[] levels)
        {
            foreach (LevelDataDynamic level in levels)
            {
                if (IsCompleted(level) || level.NumberOfGamesPlayed > (level.Id == 1 ? 1 : 0))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Record a completion and update the best step count for an unlocked level.
        /// </summary>
        public static LevelDataDynamic[] RecordAttempt(LevelDataDynamic[] data, int levelId, int steps = 0)
        {
            if (levelId < 1 || steps <= 0 || steps == int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(levelId), "Invalid level or completed step count.");
            }

            LevelDataDynamic[] clean = Normalize(data);
            if (levelId > FindLastUnlockedLevel(clean))
            {
                throw new InvalidOperationException("Cannot play a locked level.");
            }

            var list = new List<LevelDataDynamic>(clean);
            if (levelId == clean.Length + 1)
            {
                list.Add(new LevelDataDynamic(levelId, 0, 0));
            }

            var level = list[levelId - 1];

            level.NumberOfGamesPlayed = checked(level.NumberOfGamesPlayed + 1);
            level.BestAttempt = BestPositive(level.BestAttempt, steps);
            
            return list.ToArray();
        }

        /// <summary>
        /// Monotonic merge: retain completions and best scores from either side.
        /// Counts use MAX (not SUM): both devices can share earlier attempts.
        /// Offline increments on independent devices cannot be totaled exactly
        /// without per-device counters, which are outside GameDataDynamic.
        /// </summary>
        public static LevelDataDynamic[] Merge(LevelDataDynamic[] local, LevelDataDynamic[] cloud)
        {
            LevelDataDynamic[] a = Normalize(local);
            LevelDataDynamic[] b = Normalize(cloud);
            int size = Math.Max(a.Length, b.Length);
            var merged = new LevelDataDynamic[size];
            for (int i = 0; i < size; i++)
            {
                var l = i < a.Length ? a[i] : null;
                var c = i < b.Length ? b[i] : null;
                merged[i] = new LevelDataDynamic(i + 1, BestPositive(l == null ? 0 : l.BestAttempt, c == null ? 0 : c.BestAttempt), Math.Max(l == null ? 0 : l.NumberOfGamesPlayed, c == null ? 0 : c.NumberOfGamesPlayed));
            }
            return Normalize(merged);
        }

        public static LevelData[] Clone(LevelData[] data)
        {
            LevelData[] levelsData = new LevelData[data.Length];

            for (int i = 0; i < levelsData.Length; i++)
            {
                levelsData[i] = new LevelData()
                {
                    Id = data[i].Id,
                    GameId = data[i].GameId,
                    StageId = data[i].StageId,
                    MinimumStepsCount = data[i].MinimumStepsCount,

                    Red = data[i].Red,
                    Blue = data[i].Blue,
                    Green = data[i].Green,

                    RedTarget = data[i].RedTarget,
                    BlueTarget = data[i].BlueTarget,
                    GreenTarget = data[i].GreenTarget,

                    Mobiles = data[i].Mobiles,
                    Statics = data[i].Statics,
                };
            }

            return levelsData;
        }

        public static LevelDataDynamic[] Clone(LevelDataDynamic[] data)
        {
            return Normalize(data);
        }

        public static bool Same(LevelDataDynamic[] left, LevelDataDynamic[] right)
        {
            LevelDataDynamic[] a = Normalize(left);
            LevelDataDynamic[] b = Normalize(right);
            
            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i].Id != b[i].Id || a[i].BestAttempt != b[i].BestAttempt || a[i].NumberOfGamesPlayed != b[i].NumberOfGamesPlayed)
                {
                    return false;
                }
            }

            return true;
        }

        private static int BestPositive(int a, int b)
        {
            if (a <= 0)
            {
                return b;
            }

            if (b <= 0)
            {
                return a;
            }

            return Math.Min(a, b);
        }
    }
}
