using System;
using NUnit.Framework;
using UnityEditor;
using Zillneuron.Blockmates.Services.SignIn;

/// <summary>
/// Star rating, best-attempt and unlock rules (pure ProgressRules functions; no AccountService or PlayerPrefs).
/// Expected star counts are worked out by hand from the documented rule:
/// 3 stars at or under the minimum; 2 stars within max(1, ceil(minimum * 25 / 100)) extra steps; otherwise 1; uncompleted 0.
/// </summary>
[TestFixture]
public class ProgressAndStarsTests
{
    private const float ProjectPercentage = 25f;

    [Test]
    public void ProjectUsesTheDocumentedTwoStarThreshold()
    {
        GlobalSettings settings = AssetDatabase.LoadAssetAtPath<GlobalSettings>(GameplayTestHarness.GlobalSettingsPath);
        Assert.AreEqual(25, settings.TwoStartThresholdInPercentage, "star expectations below assume 25%");
    }

    [TestCase(8, 1, 3)]
    [TestCase(8, 7, 3)]
    [TestCase(8, 8, 3)]
    [TestCase(8, 9, 2)]
    [TestCase(8, 10, 2)]   // ceil(8 * 0.25) = 2 extra
    [TestCase(8, 11, 1)]
    [TestCase(1, 1, 3)]
    [TestCase(1, 2, 2)]    // ceil(0.25) = 1 extra
    [TestCase(1, 3, 1)]
    [TestCase(4, 5, 2)]    // ceil(1.0) = 1 extra
    [TestCase(4, 6, 1)]
    [TestCase(5, 7, 2)]    // ceil(1.25) = 2 extra
    [TestCase(5, 8, 1)]
    [TestCase(20, 25, 2)]  // ceil(5.0) = 5 extra
    [TestCase(20, 26, 1)]
    [TestCase(41, 52, 2)]  // ceil(10.25) = 11 extra
    [TestCase(41, 53, 1)]
    [TestCase(36, 45, 2)]  // ceil(9.0) = 9 extra
    [TestCase(36, 46, 1)]
    [TestCase(8, 998, 1)]
    public void StarsForCompletedLevels(int minimum, int best, int expectedStars)
    {
        Assert.AreEqual(expectedStars, ProgressRules.GetStars(minimum, best, ProjectPercentage));
    }

    [TestCase(0)]
    [TestCase(int.MaxValue)]   // level 1 "unlocked, not completed" sentinel
    [TestCase(-3)]
    public void NoStarsForUncompletedScores(int best)
    {
        Assert.AreEqual(0, ProgressRules.GetStars(8, best, ProjectPercentage));
    }

    [Test]
    public void TwoStarWindowIsAtLeastOneStep()
    {
        Assert.AreEqual(2, ProgressRules.GetStars(8, 9, 0f));
        Assert.AreEqual(1, ProgressRules.GetStars(8, 10, 0f));
    }

    [Test]
    public void FreshProgressUnlocksOnlyLevelOne()
    {
        LevelDataDynamic[] fresh = ProgressRules.Normalize(null, 105);

        Assert.AreEqual(105, fresh.Length);
        Assert.AreEqual(1, fresh[0].Id);
        Assert.AreEqual(int.MaxValue, fresh[0].BestAttempt);
        Assert.AreEqual(1, fresh[0].NumberOfGamesPlayed);
        for (int i = 1; i < fresh.Length; i++)
        {
            Assert.AreEqual(i + 1, fresh[i].Id);
            Assert.AreEqual(0, fresh[i].BestAttempt);
            Assert.AreEqual(0, fresh[i].NumberOfGamesPlayed);
        }

        Assert.AreEqual(1, ProgressRules.LastUnlockedLevel(fresh));
        Assert.IsFalse(ProgressRules.HasProgress(fresh));
    }

    [Test]
    public void CompletingALevelUnlocksTheNextAndKeepsTheLowestBest()
    {
        LevelDataDynamic[] data = ProgressRules.Normalize(null, 105);

        data = ProgressRules.RecordAttempt(data, 1, 12);
        Assert.AreEqual(12, data[0].BestAttempt);
        Assert.AreEqual(2, data[0].NumberOfGamesPlayed);
        Assert.AreEqual(2, ProgressRules.LastUnlockedLevel(data));
        Assert.IsTrue(ProgressRules.HasProgress(data));

        data = ProgressRules.RecordAttempt(data, 1, 15);
        Assert.AreEqual(12, data[0].BestAttempt, "a worse result never replaces the best");
        Assert.AreEqual(3, data[0].NumberOfGamesPlayed);

        data = ProgressRules.RecordAttempt(data, 1, 9);
        Assert.AreEqual(9, data[0].BestAttempt);

        data = ProgressRules.RecordAttempt(data, 2, 20);
        Assert.AreEqual(20, data[1].BestAttempt);
        Assert.AreEqual(1, data[1].NumberOfGamesPlayed);
        Assert.AreEqual(3, ProgressRules.LastUnlockedLevel(data));
    }

    [Test]
    public void LockedLevelsAndInvalidStepCountsAreRejected()
    {
        LevelDataDynamic[] data = ProgressRules.Normalize(null, 105);

        Assert.Throws<InvalidOperationException>(() => ProgressRules.RecordAttempt(data, 3, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProgressRules.RecordAttempt(data, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProgressRules.RecordAttempt(data, 1, int.MaxValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProgressRules.RecordAttempt(data, 0, 5));
    }

    [Test]
    public void CompletingTheLastLevelDoesNotUnlockBeyondTheLevelCount()
    {
        LevelDataDynamic[] data = ProgressRules.Normalize(null, 3);
        data = ProgressRules.RecordAttempt(data, 1, 5);
        data = ProgressRules.RecordAttempt(data, 2, 5);
        data = ProgressRules.RecordAttempt(data, 3, 5);

        Assert.AreEqual(3, data.Length);
        Assert.AreEqual(4, ProgressRules.LastUnlockedLevel(data), "all levels completed: the first uncompleted id is past the end");
    }

    [Test]
    public void MergeKeepsTheBestOfBothSidesAndTheHigherPlayCount()
    {
        LevelDataDynamic[] local = { new LevelDataDynamic(1, 10, 4), new LevelDataDynamic(2, 7, 1), new LevelDataDynamic(3, 0, 0) };
        LevelDataDynamic[] cloud = { new LevelDataDynamic(1, 8, 2), new LevelDataDynamic(2, 0, 0), new LevelDataDynamic(3, 0, 0) };

        LevelDataDynamic[] merged = ProgressRules.Merge(local, cloud);

        Assert.AreEqual(8, merged[0].BestAttempt);
        Assert.AreEqual(4, merged[0].NumberOfGamesPlayed);
        Assert.AreEqual(7, merged[1].BestAttempt);
        Assert.AreEqual(1, merged[1].NumberOfGamesPlayed);
        Assert.AreEqual(0, merged[2].BestAttempt);
    }

    [Test]
    public void SalvageKeepsTheValidPrefixOfACorruptRecord()
    {
        LevelDataDynamic[] corrupt =
        {
            new LevelDataDynamic(1, 6, 2),
            new LevelDataDynamic(2, 9, 1),
            new LevelDataDynamic(4, 3, 1),   // gap: level 3 missing
        };

        Assert.Throws<FormatException>(() => ProgressRules.Normalize(corrupt, 5));
        LevelDataDynamic[] salvaged = ProgressRules.Salvage(corrupt, 5);

        Assert.AreEqual(5, salvaged.Length);
        Assert.AreEqual(6, salvaged[0].BestAttempt);
        Assert.AreEqual(9, salvaged[1].BestAttempt);
        Assert.AreEqual(0, salvaged[2].BestAttempt);
        Assert.AreEqual(0, salvaged[3].BestAttempt, "progress after the gap is dropped, not invented");
        Assert.AreEqual(3, ProgressRules.LastUnlockedLevel(salvaged));
    }

    [Test]
    public void LevelDataDynamicBestOnlyImprovesWithPositiveCounts()
    {
        var level = new LevelDataDynamic(4, 0, 1);
        level.UpdateBestStep(0);
        Assert.AreEqual(0, level.BestAttempt);
        level.UpdateBestStep(-2);
        Assert.AreEqual(0, level.BestAttempt);
        level.UpdateBestStep(14);
        Assert.AreEqual(14, level.BestAttempt);
        level.UpdateBestStep(15);
        Assert.AreEqual(14, level.BestAttempt);
        level.UpdateBestStep(13);
        Assert.AreEqual(13, level.BestAttempt);
    }

    // ---------- Level sequencing (LevelStartData, no AccountService calls) ----------

    [Test]
    public void NextLevelIsAvailableOnlyBeforeTheLastLevel()
    {
        Assert.IsTrue(new LevelStartData(105, 1, new LevelData[105], new LevelDataDynamic[105]).HasNextLevel);
        Assert.IsTrue(new LevelStartData(105, 104, new LevelData[105], new LevelDataDynamic[105]).HasNextLevel);
        Assert.IsFalse(new LevelStartData(105, 105, new LevelData[105], new LevelDataDynamic[105]).HasNextLevel,
            "regression: the result dialog offered Next on the last level and Next replayed it");
    }

    [Test]
    public void NextToLoadGameIgnoresOutOfRangeLevels()
    {
        var start = new LevelStartData(105, 105, new LevelData[105], new LevelDataDynamic[105]);

        start.NextToLoadGame = 106;
        Assert.AreEqual(105, start.NextToLoadGame);
        start.NextToLoadGame = 0;
        Assert.AreEqual(105, start.NextToLoadGame);
        start.NextToLoadGame = 7;
        Assert.AreEqual(7, start.NextToLoadGame);
    }
}
