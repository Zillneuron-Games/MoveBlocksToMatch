using System.Collections;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;
using Zillneuron.Blockmates.Services.SignIn;
using static AccountTestRig;

/// <summary>
/// Cloud synchronization under concurrency and faults: another device writing, lost responses, edits during a sync,
/// overlapping requests, sign-out during a sync, and the signed-in identity changing under a running sync.
/// "Another device" is simulated by writing the shared fake cloud, exactly what a second install would do.
/// </summary>
[TestFixture]
public class SyncConcurrencyTests
{
    private AccountTestRig rig;
    private string a;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        rig = new AccountTestRig();
        Task init = rig.Account.InitializeAsync();
        yield return Await(init);
        Task guest = rig.Account.PlayAsGuestAsync();
        yield return Await(guest);
        a = rig.Prefs.NewAccountId();
        rig.Identity.NextAccountId = a;
        Task login = rig.Account.LogInAsync();
        yield return Await(login);
        Check(login);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return rig.Drain();
        rig.Dispose();
    }

    private IEnumerator Sync(bool expected)
    {
        Task<bool> sync = rig.Account.SyncAsync();
        yield return Await(sync);
        Assert.AreEqual(expected, Result(sync), "sync result");
    }

    [UnityTest]
    public IEnumerator ProgressMadeIndependentlyOnTwoDevicesIsMergedLevelByLevel()
    {
        rig.Account.RecordAttempt(1, 9);
        rig.Account.RecordAttempt(2, 25);
        rig.Cloud.SetLevels(a, Completed(12, 18, 30));   // the other device

        yield return Sync(true);

        LevelDataDynamic[] local = rig.Account.LevelsDynamics;
        LevelDataDynamic[] cloud = rig.Cloud.GetLevels(a);
        CollectionAssert.AreEqual(new[] { 9, 18, 30 }, new[] { Best(local, 1), Best(local, 2), Best(local, 3) });
        CollectionAssert.AreEqual(new[] { 9, 18, 30 }, new[] { Best(cloud, 1), Best(cloud, 2), Best(cloud, 3) });
        Assert.AreEqual(4, rig.Account.LastUnlockedLevel);
    }

    [UnityTest]
    public IEnumerator AnOutdatedDeviceNeverOverwritesNewerCloudProgress()
    {
        rig.Account.RecordAttempt(1, 20);
        rig.Cloud.SetLevels(a, Completed(9, 18, 12, 40));

        yield return Sync(true);

        LevelDataDynamic[] cloud = rig.Cloud.GetLevels(a);
        CollectionAssert.AreEqual(new[] { 9, 18, 12, 40 }, new[] { Best(cloud, 1), Best(cloud, 2), Best(cloud, 3), Best(cloud, 4) });
        Assert.AreEqual(5, rig.Account.LastUnlockedLevel);
    }

    [UnityTest]
    public IEnumerator AConcurrentWriterIsDetectedByTheWriteLockAndBothSidesAreKept()
    {
        rig.Cloud.SetLevels(a, Completed(60));   // the record exists, so writes carry its write lock
        rig.Account.RecordAttempt(1, 7);
        bool otherDeviceWrote = false;
        rig.Cloud.BeforeWrite = (player, key) =>
        {
            if (!otherDeviceWrote && key == FakePlayerCloud.LevelsKey)
            {
                otherDeviceWrote = true;
                rig.Cloud.SetLevels(player, ProgressRules.Merge(rig.Cloud.GetLevels(player), Completed(50, 50, 33)));
            }
        };

        yield return Sync(true);

        Assert.AreEqual(1, rig.Cloud.Conflicts, "the stale write was rejected once, then retried");
        LevelDataDynamic[] cloud = rig.Cloud.GetLevels(a);
        Assert.AreEqual(7, Best(cloud, 1), "this device's result kept");
        Assert.AreEqual(33, Best(cloud, 3), "the other device's result kept");
        Assert.AreEqual(33, Best(rig.Account.LevelsDynamics, 3));
        Assert.IsFalse(rig.Account.HasPendingUpload);
    }

    /// <summary>
    /// KNOWN LIMITATION AUTH-08: Cloud Save has no create-if-absent write, so when two devices create the very first
    /// progress record at the same moment, the later unconditional create replaces the earlier one and the verify step
    /// cannot notice (it reads back what it wrote). Only possible before an account's first progress upload, and not a
    /// permanent loss: the other device still has the result locally and merges it back at its next sync.
    /// </summary>
    [UnityTest, Category("KnownIssue")]
    public IEnumerator KnownLimitation_SimultaneousFirstCreateCanReplaceTheOtherDevicesRecord()
    {
        rig.Account.RecordAttempt(1, 7);
        bool otherDeviceWrote = false;
        rig.Cloud.BeforeWrite = (player, key) =>
        {
            if (!otherDeviceWrote && key == FakePlayerCloud.LevelsKey)
            {
                otherDeviceWrote = true;
                rig.Cloud.SetLevels(player, Completed(50, 50, 33));
            }
        };

        yield return Sync(true);

        Assert.AreEqual(0, Best(rig.Cloud.GetLevels(a), 3), "current behaviour: the other device's level 3 is gone from the cloud");
        Assert.AreEqual(0, rig.Cloud.Conflicts);
    }

    [UnityTest]
    public IEnumerator AWriteWhoseResponseIsLostIsNotRepeatedAndTheNextSyncConfirmsIt()
    {
        rig.Account.RecordAttempt(1, 7);
        rig.Cloud.LoseNextWriteResponse = true;

        yield return Sync(false);
        Assert.IsTrue(rig.Account.HasPendingUpload, "not confirmed, so still pending");
        Assert.AreEqual(7, Best(rig.Cloud.GetLevels(a), 1), "the write itself landed");
        int levelWrites = rig.Cloud.WriteLog.FindAll(w => w.EndsWith(FakePlayerCloud.LevelsKey)).Count;

        yield return Sync(true);

        Assert.AreEqual(levelWrites, rig.Cloud.WriteLog.FindAll(w => w.EndsWith(FakePlayerCloud.LevelsKey)).Count, "no duplicate write");
        Assert.IsFalse(rig.Account.HasPendingUpload);
    }

    [UnityTest]
    public IEnumerator ProgressMadeWhileASyncIsRunningIsNeverMarkedAsSynced()
    {
        rig.Account.RecordAttempt(1, 9);
        rig.Cloud.DelayFrames = 2;
        Task<bool> sync = rig.Account.SyncAsync();
        yield return null;
        yield return null;
        rig.Account.RecordAttempt(2, 8);   // the player wins a level meanwhile
        yield return Await(sync);

        bool cloudHasIt = Best(rig.Cloud.GetLevels(a), 2) == 8;
        Assert.IsTrue(cloudHasIt || rig.Account.HasPendingUpload, "an unsent result must stay pending");

        yield return Sync(true);
        Assert.AreEqual(8, Best(rig.Cloud.GetLevels(a), 2));
        Assert.IsFalse(rig.Account.HasPendingUpload);
    }

    [UnityTest]
    public IEnumerator OverlappingSyncRequestsAreSerialized()
    {
        rig.Account.RecordAttempt(1, 9);
        rig.Cloud.DelayFrames = 2;
        rig.Cloud.MaxInFlight = 0;

        Task<bool> first = rig.Account.SyncAsync();
        Task<bool> second = rig.Account.SyncAsync();
        Task<bool> third = rig.Account.SyncAsync();
        yield return Await(Task.WhenAll(first, second, third));

        Assert.AreEqual(1, rig.Cloud.MaxInFlight, "only one cloud request at a time");
        Assert.IsTrue(Result(first) && Result(second) && Result(third));
        Assert.AreEqual(9, Best(rig.Cloud.GetLevels(a), 1));
    }

    [UnityTest]
    public IEnumerator SignOutWaitsForARunningSyncAndTheNextAccountNeverReceivesItsData()
    {
        rig.Account.RecordAttempt(1, 5);
        rig.Cloud.DelayFrames = 3;
        Task<bool> sync = rig.Account.SyncAsync();
        Task logout = rig.Account.LogOutAsync();
        yield return Await(Task.WhenAll(sync, logout));
        Check(logout);

        string b = rig.Prefs.NewAccountId();
        rig.Identity.NextAccountId = b;
        Task login = rig.Account.LogInAsync();
        yield return Await(login);
        Check(login);

        Assert.AreEqual(5, Best(rig.Cloud.GetLevels(a), 1), "account A's result reached A's cloud");
        // B is a new account: level 1 is unlocked but not completed (0 or the int.MaxValue marker), never A's 5.
        Assert.IsFalse(ProgressRules.IsCompletedScore(Best(rig.Account.LevelsDynamics, 1)), "account B does not get A's result");
        Assert.IsFalse(ProgressRules.IsCompletedScore(Best(rig.Cloud.GetLevels(b), 1)));
        Assert.IsFalse(ProgressRules.IsCompletedScore(Best(LocalLevels(b), 1)));
        Assert.AreEqual(5, Best(LocalLevels(a), 1), "A's save is still on the device");
    }

    /// <summary>
    /// The scenario from the brief: account A's request is in flight when the signed-in identity becomes B.
    /// The sync must stop without writing A's data to B (or B's to A).
    /// </summary>
    [UnityTest]
    public IEnumerator AnIdentityChangeDuringASyncAbortsItWithoutCrossAccountWrites()
    {
        rig.Account.RecordAttempt(1, 5);
        rig.Cloud.DelayFrames = 2;
        string b = rig.Prefs.NewAccountId();

        Task<bool> sync = rig.Account.SyncAsync();
        yield return null;
        rig.Identity.SignedInPlayer = b;    // the SDK now holds another player's session
        yield return Await(sync);

        Assert.IsFalse(Result(sync));
        Assert.IsFalse(rig.Cloud.HasAnyRecord(b), "nothing was written to B");
        Assert.IsTrue(LocalPending(a), "A's change is still pending");
        Assert.AreEqual(5, Best(LocalLevels(a), 1));
        Assert.IsNull(LocalLevels(b));
    }
}
