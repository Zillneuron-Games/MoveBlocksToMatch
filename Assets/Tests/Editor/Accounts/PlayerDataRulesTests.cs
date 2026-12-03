using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Zillneuron.Blockmates.Services.SignIn;
using static AccountTestRig;

/// <summary>
/// Pure data rules: progress merge (the 15 sync scenarios that do not need a network), settings and inventory merge,
/// cloud record parsing (including records from other versions), and local corruption recovery.
/// </summary>
[TestFixture]
public class PlayerDataRulesTests
{
    private AccountTestRig rig;   // provides GlobalSettings to the data classes and a PlayerPrefs sandbox

    [SetUp]
    public void SetUp()
    {
        rig = new AccountTestRig();
    }

    [TearDown]
    public void TearDown()
    {
        rig.Dispose();
    }

    private static int[] Bests(LevelDataDynamic[] levels, int count)
    {
        var result = new int[count];
        for (int i = 0; i < count; i++)
        {
            result[i] = Best(levels, i + 1);
        }

        return result;
    }

    // ---------- progress merge ----------

    [Test]
    public void LocalAheadOfCloudKeepsTheExtraLevels()
    {
        CollectionAssert.AreEqual(new[] { 5, 6, 7 }, Bests(ProgressRules.Merge(Completed(5, 6, 7), Completed(5, 6)), 3));
    }

    [Test]
    public void CloudAheadOfLocalKeepsTheExtraLevels()
    {
        CollectionAssert.AreEqual(new[] { 5, 6, 7 }, Bests(ProgressRules.Merge(Completed(5), Completed(5, 6, 7)), 3));
    }

    [Test]
    public void IdenticalProgressIsUnchanged()
    {
        LevelDataDynamic[] merged = ProgressRules.Merge(Completed(5, 6), Completed(5, 6));
        Assert.IsTrue(ProgressRules.Same(merged, Completed(5, 6)));
    }

    [Test]
    public void EachLevelKeepsItsOwnBestFromEitherSide()
    {
        CollectionAssert.AreEqual(new[] { 5, 6 }, Bests(ProgressRules.Merge(Completed(5, 9), Completed(7, 6)), 2));
    }

    [Test]
    public void MissingLocalOrCloudDataTakesTheOtherSide()
    {
        CollectionAssert.AreEqual(new[] { 4, 8 }, Bests(ProgressRules.Merge(null, Completed(4, 8)), 2));
        CollectionAssert.AreEqual(new[] { 4, 8 }, Bests(ProgressRules.Merge(Completed(4, 8), Array.Empty<LevelDataDynamic>()), 2));
    }

    [Test]
    public void PlayCountsTakeTheHigherSide()
    {
        LevelDataDynamic[] merged = ProgressRules.Merge(new[] { new LevelDataDynamic(1, 9, 4) }, new[] { new LevelDataDynamic(1, 7, 2) });
        Assert.AreEqual(7, merged[0].BestAttempt);
        Assert.AreEqual(4, merged[0].NumberOfGamesPlayed);
    }

    [Test]
    public void TheLevelOneUnlockedMarkerNeverBeatsARealResult()
    {
        LevelDataDynamic[] fresh = ProgressRules.Normalize(null, 3);   // level 1 = int.MaxValue "unlocked, not completed"
        Assert.AreEqual(12, Best(ProgressRules.Merge(fresh, Completed(12)), 1));
        Assert.AreEqual(12, Best(ProgressRules.Merge(Completed(12), fresh), 1));
    }

    [Test]
    public void ProgressWithGapsCannotBeAcceptedOrUnlockLevels()
    {
        var gap = new[] { new LevelDataDynamic(1, 5, 1), new LevelDataDynamic(3, 5, 1) };
        var afterUnfinished = new[] { new LevelDataDynamic(1, 0, 0), new LevelDataDynamic(2, 5, 1) };

        Assert.Throws<FormatException>(() => ProgressRules.Merge(Completed(5), gap));
        Assert.Throws<FormatException>(() => ProgressRules.Merge(Completed(5), afterUnfinished));
    }

    [Test]
    public void MergeIsOrderIndependentAndRepeatable_RandomizedSeed42()
    {
        var random = new System.Random(42);
        for (int round = 0; round < 500; round++)
        {
            LevelDataDynamic[] x = RandomProgress(random);
            LevelDataDynamic[] y = RandomProgress(random);
            LevelDataDynamic[] xy = ProgressRules.Merge(x, y);

            Assert.IsTrue(ProgressRules.Same(xy, ProgressRules.Merge(y, x)), "round " + round + ": order matters");
            Assert.IsTrue(ProgressRules.Same(xy, ProgressRules.Merge(xy, y)), "round " + round + ": merging again changes the result");
            for (int level = 1; level <= Math.Max(x.Length, y.Length); level++)
            {
                int bx = Best(x, level), by = Best(y, level), bm = Best(xy, level);
                int expected = bx <= 0 ? by : by <= 0 ? bx : Math.Min(bx, by);
                Assert.AreEqual(expected, bm, "round " + round + " level " + level + ": a result was lost");
            }
        }
    }

    private static LevelDataDynamic[] RandomProgress(System.Random random)
    {
        int completed = random.Next(0, 12);
        var bests = new int[completed];
        for (int i = 0; i < completed; i++)
        {
            bests[i] = random.Next(1, 60);
        }

        return Completed(bests);
    }

    // ---------- settings ----------

    [Test]
    public void EachSettingTakesItsMostRecentChangeIndependently()
    {
        var phone = new SettingsData { SoundEnabled = false, SoundChangedAtUtcTicks = 200, MusicEnabled = true, MusicChangedAtUtcTicks = 100, LanguageCode = 1, LanguageChangedAtUtcTicks = 50 };
        var tablet = new SettingsData { SoundEnabled = true, SoundChangedAtUtcTicks = 150, MusicEnabled = false, MusicChangedAtUtcTicks = 300, LanguageCode = 2, LanguageChangedAtUtcTicks = 60 };

        SettingsData merged = SettingsData.Merge(phone, tablet);

        Assert.IsFalse(merged.SoundEnabled, "phone changed sound last");
        Assert.IsFalse(merged.MusicEnabled, "tablet changed music last");
        Assert.AreEqual(2, merged.LanguageCode, "tablet changed language last");
        Assert.IsTrue(SettingsData.Same(merged, SettingsData.Merge(tablet, phone)), "order independent when timestamps differ");
    }

    [Test]
    public void ChangeTimestampsAlwaysMoveForwardEvenIfTheClockGoesBack()
    {
        long future = new DateTime(2099, 1, 1).Ticks;
        Assert.AreEqual(future + 1, SettingsData.NextTimestamp(future));
        Assert.AreEqual(future + 1, InventoryData.NextTimestamp(future));
    }

    // ---------- inventory ----------

    [Test]
    public void InventoryTakesTheMostRecentBalance()
    {
        var older = new InventoryData { HintsCount = 9, HintsChangedAtUtcTicks = 100 };
        var newer = new InventoryData { HintsCount = 4, HintsChangedAtUtcTicks = 200 };

        Assert.AreEqual(4, InventoryData.Merge(older, newer).HintsCount);
        Assert.AreEqual(4, InventoryData.Merge(newer, older).HintsCount);
    }

    /// <summary>
    /// KNOWN ISSUE AUTH-05 (needs a product decision): the balance is last-change-wins, so independent changes on two
    /// devices cannot both survive. A purchase on one device is lost if the other device later spends from an older balance.
    /// </summary>
    [Test, Category("KnownIssue")]
    public void KnownIssue_APurchaseOnOneDeviceIsLostWhenAnotherDeviceSpendsFromAnOlderBalance()
    {
        var phoneAfterPurchase = new InventoryData { HintsCount = 13, HintsChangedAtUtcTicks = 100 };   // 3 + 10 bought
        var tabletAfterSpend = new InventoryData { HintsCount = 2, HintsChangedAtUtcTicks = 200 };      // 3 - 1, offline, later

        Assert.AreEqual(2, InventoryData.Merge(phoneAfterPurchase, tabletAfterSpend).HintsCount,
            "current behaviour: the 10 purchased hints are gone (correct result would be 12)");
    }

    // ---------- cloud records ----------

    [Test]
    public void ValidCloudRecordsAreReadable()
    {
        LevelDataDynamic[] levels = DataSyncService.ParseLevels(DataSyncService.SerializeLevels(Completed(4, 5)), out bool levelsReadable);
        SettingsData settings = DataSyncService.ParseSettings(DataSyncService.SerializeSettings(new SettingsData { LanguageCode = 2 }), out bool settingsReadable);
        InventoryData inventory = DataSyncService.ParseInventory(DataSyncService.SerializeInventory(new InventoryData { HintsCount = 6 }), out bool inventoryReadable);

        Assert.IsTrue(levelsReadable && settingsReadable && inventoryReadable);
        CollectionAssert.AreEqual(new[] { 4, 5 }, Bests(levels, 2));
        Assert.AreEqual(2, settings.LanguageCode);
        Assert.AreEqual(6, inventory.HintsCount);
    }

    [Test]
    public void CloudRecordsWithUnknownExtraFieldsAreStillReadable()
    {
        string json = "{\"Levels\":[{\"Id\":1,\"BestAttempt\":4,\"NumberOfGamesPlayed\":1,\"Stars\":3}],\"Version\":2}";

        LevelDataDynamic[] levels = DataSyncService.ParseLevels(json, out bool readable);

        Assert.IsTrue(readable);
        Assert.AreEqual(4, Best(levels, 1));
    }

    /// <summary>
    /// KNOWN LIMITATION AUTH-09: the records have no schema version, and writing re-encodes only the fields this version
    /// knows. A field added by a newer version is dropped when an older version writes the record.
    /// </summary>
    [Test, Category("KnownIssue")]
    public void KnownLimitation_FieldsUnknownToThisVersionAreDroppedWhenItWrites()
    {
        string json = "{\"Levels\":[{\"Id\":1,\"BestAttempt\":4,\"NumberOfGamesPlayed\":1,\"Stars\":3}]}";
        string rewritten = DataSyncService.SerializeLevels(DataSyncService.ParseLevels(json, out _));

        StringAssert.DoesNotContain("Stars", rewritten);
    }

    [TestCase("{\"SoundEnabled\":false,\"MusicEnabled\":true,\"LanguageCode\":9,\"LanguageChangedAtUtcTicks\":5}")]
    [TestCase("{\"SoundEnabled\":false,\"MusicEnabled\":true,\"SoundChangedAtUtcTicks\":-4}")]
    public void UnreadableCloudSettingsKeepTheValidFieldsAndAreMarkedUnreadable(string json)
    {
        SettingsData settings = DataSyncService.ParseSettings(json, out bool readable);

        Assert.IsFalse(readable);
        Assert.IsFalse(settings.SoundEnabled);
        Assert.IsTrue(settings.MusicEnabled);
        Assert.Less(settings.LanguageCode, Enum.GetNames(typeof(ELanguageCode)).Length);
    }

    [Test]
    public void UnreadableCloudProgressKeepsOnlyTheValidPrefix()
    {
        string json = "{\"Levels\":[{\"Id\":1,\"BestAttempt\":10,\"NumberOfGamesPlayed\":1},{\"Id\":3,\"BestAttempt\":30,\"NumberOfGamesPlayed\":1}]}";

        LevelDataDynamic[] levels = DataSyncService.ParseLevels(json, out bool readable);

        Assert.IsFalse(readable);
        Assert.AreEqual(10, Best(levels, 1));
        Assert.AreEqual(0, Best(levels, 3));
    }

    [TestCase("")]
    [TestCase("not json")]
    [TestCase("{\"HintsCount\":-5,\"HintsChangedAtUtcTicks\":10}")]
    public void UnreadableCloudInventoryIsNeverTrusted(string json)
    {
        InventoryData inventory = DataSyncService.ParseInventory(json, out bool readable);

        Assert.IsFalse(readable);
        Assert.GreaterOrEqual(inventory.HintsCount, 0);
        Assert.AreEqual(0, inventory.HintsChangedAtUtcTicks, "loses any merge against a real balance");
    }

    // ---------- local storage recovery ----------

    private static DataStoreService CreateStore()
    {
        var holder = new GameObject("store") { hideFlags = HideFlags.HideAndDontSave };
        holder.SetActive(false);
        return holder.AddComponent<DataStoreService>();
    }

    [Test]
    public void ACorruptLocalProgressRecordIsBackedUpAndItsValidPartKept()
    {
        string id = rig.Prefs.NewAccountId();
        string corrupt = "{\"Levels\":[{\"Id\":1,\"BestAttempt\":10,\"NumberOfGamesPlayed\":1},{\"Id\":3,\"BestAttempt\":30,\"NumberOfGamesPlayed\":1}]}";
        PlayerPrefs.SetString(PlayerPrefsSandbox.LevelsKey(id), corrupt);
        DataStoreService store = CreateStore();
        try
        {
            store.SelectAccount(id);
            LogAssert.Expect(LogType.Error, new Regex("was unreadable and has been repaired"));

            LevelDataDynamic[] levels = store.LoadLevelDynamics();

            Assert.AreEqual(10, Best(levels, 1));
            Assert.AreEqual(0, Best(levels, 3));
            Assert.AreEqual(corrupt, PlayerPrefs.GetString(PlayerPrefsSandbox.LevelsKey(id) + "_corrupt_backup"), "the original is kept");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(store.gameObject);
        }
    }

    [Test]
    public void MissingLocalDataIsNotTreatedAsCorrupt()
    {
        string id = rig.Prefs.NewAccountId();
        DataStoreService store = CreateStore();
        try
        {
            store.SelectAccount(id);

            LevelDataDynamic[] levels = store.LoadLevelDynamics();
            InventoryData inventory = store.LoadInventory();

            Assert.AreEqual(rig.LevelsCount, levels.Length);
            Assert.AreEqual(rig.StartingHints, inventory.HintsCount);
            Assert.IsFalse(PlayerPrefs.HasKey(PlayerPrefsSandbox.LevelsKey(id) + "_corrupt_backup"));
            LogAssert.NoUnexpectedReceived();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(store.gameObject);
        }
    }
}
