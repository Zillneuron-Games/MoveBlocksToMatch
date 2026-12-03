using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Zillneuron.Blockmates.Services.SignIn;
using static AccountTestRig;

/// <summary>
/// Account management end to end on the real AccountService/DataStoreService/ProgressRules, with a fake identity
/// provider and a fake Cloud Save: first launch, guest, registration, returning sign-in, cancel/failure, sign-out,
/// offline progress, restart, purchases. Expected values are written out by hand from the documented rules
/// (PLATFORM-SIGN-IN.md and the AccountService comments).
/// </summary>
[TestFixture]
public class AccountFlowTests
{
    private AccountTestRig rig;

    [SetUp]
    public void SetUp()
    {
        rig = new AccountTestRig();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return rig.Drain();
        rig.Dispose();
    }

    private IEnumerator StartAsGuest()
    {
        Task init = rig.Account.InitializeAsync();
        yield return Await(init);
        Check(init);
        Assert.IsTrue(rig.Account.NeedsWelcome, "first launch shows the Welcome choice");
        Task guest = rig.Account.PlayAsGuestAsync();
        yield return Await(guest);
        Check(guest);
    }

    private IEnumerator LogIn(string accountId)
    {
        rig.Identity.NextAccountId = accountId;
        Task login = rig.Account.LogInAsync();
        yield return Await(login);
        Check(login);
    }

    // ---------- first launch / guest ----------

    [UnityTest]
    public IEnumerator FirstLaunchAsGuestStartsLocallyWithStartingHintsAndNoNetwork()
    {
        yield return StartAsGuest();

        Assert.IsTrue(rig.Account.IsGuest);
        Assert.AreEqual(PlayerPrefsSandbox.GuestId, rig.Account.PlayerId);
        Assert.AreEqual(rig.StartingHints, rig.Account.Hints);
        Assert.AreEqual(1, rig.Account.LastUnlockedLevel);
        Assert.AreEqual(0, rig.Identity.SignInCalls, "guest play never signs in");
        Assert.AreEqual(0, rig.Cloud.Downloads + rig.Cloud.Uploads, "guest play never touches the cloud");
    }

    [UnityTest]
    public IEnumerator GuestProgressSurvivesARestart()
    {
        yield return StartAsGuest();
        rig.Account.RecordAttempt(1, 9);
        rig.Account.SetHints(5);

        rig.Restart();
        Task init = rig.Account.InitializeAsync();
        yield return Await(init);
        Check(init);

        Assert.IsFalse(rig.Account.NeedsWelcome);
        Assert.IsTrue(rig.Account.IsGuest);
        Assert.AreEqual(9, Best(rig.Account.LevelsDynamics, 1));
        Assert.AreEqual(5, rig.Account.Hints);
    }

    // ---------- sign in ----------

    [UnityTest]
    public IEnumerator RegisteringANewIdentityCarriesTheGuestSaveAndUploadsIt()
    {
        yield return StartAsGuest();
        rig.Account.RecordAttempt(1, 9);
        rig.Account.RecordAttempt(2, 12);
        rig.Account.SetHints(7);
        rig.Account.SetMusicEnabled(false);
        string a = rig.Prefs.NewAccountId();

        yield return LogIn(a);

        Assert.IsTrue(rig.Account.IsLinked);
        Assert.AreEqual(a, rig.Account.PlayerId);
        Assert.AreEqual(9, Best(rig.Account.LevelsDynamics, 1));
        Assert.AreEqual(12, Best(rig.Account.LevelsDynamics, 2));
        Assert.AreEqual(7, rig.Account.Hints, "registration carries the guest's hints");
        Assert.IsFalse(rig.Account.MusicEnabled, "registration carries the guest's settings");
        Assert.AreEqual(12, Best(rig.Cloud.GetLevels(a), 2), "merged save uploaded");
        Assert.AreEqual(7, rig.Cloud.GetInventory(a).HintsCount);
        Assert.IsFalse(rig.Account.HasPendingUpload, "upload verified");
        Assert.IsNull(LocalLevels(PlayerPrefsSandbox.GuestId), "guest slot removed after the transfer");
    }

    [UnityTest]
    public IEnumerator ReturningAccountMergesLevelsPerLevelAndKeepsItsOwnHintsAndSettings()
    {
        string a = rig.Prefs.NewAccountId();
        rig.Identity.MarkExisting(a);
        rig.Cloud.SetLevels(a, Completed(10, 20, 15));
        rig.Cloud.SetInventory(a, new InventoryData { HintsCount = 25, HintsChangedAtUtcTicks = 1000 });
        rig.Cloud.SetSettings(a, new SettingsData { SoundEnabled = false, MusicEnabled = true, LanguageCode = 0, SoundChangedAtUtcTicks = 1000, MusicChangedAtUtcTicks = 1000 });

        yield return StartAsGuest();
        rig.Account.RecordAttempt(1, 8);     // better than the account's 10
        rig.Account.RecordAttempt(2, 25);    // worse than the account's 20
        rig.Account.SetHints(9);

        yield return LogIn(a);

        LevelDataDynamic[] levels = rig.Account.LevelsDynamics;
        Assert.AreEqual(8, Best(levels, 1), "best of guest and account");
        Assert.AreEqual(20, Best(levels, 2), "a worse guest result never replaces the account's best");
        Assert.AreEqual(15, Best(levels, 3), "account-only progress kept");
        Assert.AreEqual(4, rig.Account.LastUnlockedLevel);
        Assert.AreEqual(25, rig.Account.Hints, "a returning account keeps its own hints");
        Assert.IsFalse(rig.Account.SoundEnabled, "a returning account keeps its own settings");
        CollectionAssert.AreEqual(new[] { 8, 20, 15 }, new[] { Best(rig.Cloud.GetLevels(a), 1), Best(rig.Cloud.GetLevels(a), 2), Best(rig.Cloud.GetLevels(a), 3) });
        Assert.IsNull(LocalLevels(PlayerPrefsSandbox.GuestId));
    }

    /// <summary>
    /// KNOWN ISSUE AUTH-03 (needs a product decision): hints a guest paid for are dropped when the guest signs into an
    /// existing account, because returning accounts keep their own balance and the guest save is deleted.
    /// This test records the current behaviour so a fix is noticed; it is not the desired behaviour.
    /// </summary>
    [UnityTest, Category("KnownIssue")]
    public IEnumerator KnownIssue_GuestPurchasedHintsAreDroppedWhenSigningIntoAReturningAccount()
    {
        string a = rig.Prefs.NewAccountId();
        rig.Identity.MarkExisting(a);
        rig.Cloud.SetInventory(a, new InventoryData { HintsCount = 2, HintsChangedAtUtcTicks = 1000 });
        yield return StartAsGuest();
        rig.Account.GrantPurchasedHints(10, rig.Prefs.NewTransactionId());
        Assert.AreEqual(rig.StartingHints + 10, rig.Account.Hints);

        yield return LogIn(a);

        Assert.AreEqual(2, rig.Account.Hints, "current behaviour: the 10 purchased guest hints are gone");
    }

    [UnityTest]
    public IEnumerator CancelledSignInKeepsTheGuestExactlyAsItWas()
    {
        yield return StartAsGuest();
        rig.Account.RecordAttempt(1, 9);
        rig.Identity.NextSignInError = new OperationCanceledException("cancelled");

        Task login = rig.Account.LogInAsync();
        yield return Await(login);

        Assert.IsTrue(login.IsCanceled || login.Exception?.InnerException is OperationCanceledException, "the cancellation reaches the caller");
        Assert.IsTrue(rig.Account.IsGuest);
        Assert.IsTrue(rig.Account.IsReady, "account changes are possible again");
        Assert.AreEqual(9, Best(rig.Account.LevelsDynamics, 1));
        Assert.IsFalse(rig.Identity.IsAuthorized);
    }

    [UnityTest]
    public IEnumerator SignInWithTheCloudUnreachableFailsWithoutTouchingTheGuest()
    {
        string a = rig.Prefs.NewAccountId();
        rig.Identity.MarkExisting(a);
        yield return StartAsGuest();
        rig.Account.RecordAttempt(1, 9);
        rig.Cloud.Offline = true;
        rig.Identity.NextAccountId = a;

        Task login = rig.Account.LogInAsync();
        yield return Await(login);

        Assert.IsNotNull(login.Exception, "sign-in reports the failure");
        Assert.IsTrue(rig.Account.IsGuest);
        Assert.AreEqual(PlayerPrefsSandbox.GuestId, rig.Account.PlayerId);
        Assert.AreEqual(9, Best(rig.Account.LevelsDynamics, 1));
        Assert.IsFalse(rig.Identity.IsAuthorized, "the half-finished session is signed out");
        Assert.IsNull(LocalLevels(a), "no account save was created");
    }

    [UnityTest]
    public IEnumerator RepeatedSignInWhileLinkedIsANoOp()
    {
        yield return StartAsGuest();
        string a = rig.Prefs.NewAccountId();
        yield return LogIn(a);
        int calls = rig.Identity.SignInCalls;

        yield return LogIn(rig.Prefs.NewAccountId());

        Assert.AreEqual(a, rig.Account.PlayerId);
        Assert.AreEqual(calls, rig.Identity.SignInCalls);
    }

    // ---------- sign out ----------

    [UnityTest]
    public IEnumerator SignOutKeepsTheAccountSaveAndStartsAFreshGuest()
    {
        yield return StartAsGuest();
        string a = rig.Prefs.NewAccountId();
        yield return LogIn(a);
        rig.Account.RecordAttempt(1, 11);
        rig.Account.RecordAttempt(2, 13);

        Task logout = rig.Account.LogOutAsync();
        yield return Await(logout);
        Check(logout);

        Assert.IsTrue(rig.Account.IsGuest);
        Assert.AreEqual(1, rig.Account.LastUnlockedLevel, "the new guest starts from the beginning");
        Assert.AreEqual(rig.StartingHints, rig.Account.Hints);
        Assert.IsFalse(rig.Identity.IsAuthorized);
        Assert.AreEqual(13, Best(LocalLevels(a), 2), "account save kept on the device");
        Assert.AreEqual(13, Best(rig.Cloud.GetLevels(a), 2), "pending changes uploaded before signing out");

        yield return LogIn(a);

        Assert.AreEqual(a, rig.Account.PlayerId);
        Assert.AreEqual(11, Best(rig.Account.LevelsDynamics, 1));
        Assert.AreEqual(13, Best(rig.Account.LevelsDynamics, 2));
    }

    [UnityTest]
    public IEnumerator SignOutOfflineKeepsPendingChangesForTheNextSignIn()
    {
        yield return StartAsGuest();
        string a = rig.Prefs.NewAccountId();
        yield return LogIn(a);
        rig.Cloud.Offline = true;
        rig.Account.RecordAttempt(1, 6);

        Task logout = rig.Account.LogOutAsync();
        yield return Await(logout);
        Check(logout);

        Assert.IsTrue(rig.Account.IsGuest, "signing out works offline");
        Assert.IsTrue(LocalPending(a), "the account's unsent change stays marked");
        Assert.AreEqual(0, Best(rig.Cloud.GetLevels(a), 1));

        rig.Cloud.Offline = false;
        yield return LogIn(a);

        Assert.AreEqual(6, Best(rig.Cloud.GetLevels(a), 1), "uploaded at the next sign-in");
        Assert.IsFalse(rig.Account.HasPendingUpload);
    }

    // ---------- offline / restart ----------

    [UnityTest]
    public IEnumerator OfflineProgressIsKeptAndUploadedWhenTheConnectionReturns()
    {
        yield return StartAsGuest();
        string a = rig.Prefs.NewAccountId();
        yield return LogIn(a);
        rig.Cloud.Offline = true;

        rig.Account.RecordAttempt(1, 5);
        Task<bool> failed = rig.Account.SyncAsync();
        yield return Await(failed);

        Assert.IsFalse(Result(failed));
        Assert.IsTrue(rig.Account.HasPendingUpload);
        Assert.AreEqual(5, Best(rig.Account.LevelsDynamics, 1), "a failed sync never changes local progress");

        rig.Cloud.Offline = false;
        Task<bool> synced = rig.Account.SyncAsync();
        yield return Await(synced);

        Assert.IsTrue(Result(synced));
        Assert.IsFalse(rig.Account.HasPendingUpload);
        Assert.AreEqual(5, Best(rig.Cloud.GetLevels(a), 1));
    }

    [UnityTest]
    public IEnumerator RestartRestoresTheAccountAndRetriesThePendingUpload()
    {
        yield return StartAsGuest();
        string a = rig.Prefs.NewAccountId();
        yield return LogIn(a);
        rig.Cloud.Offline = true;
        rig.Account.RecordAttempt(1, 4);
        rig.Cloud.Offline = false;

        rig.Restart();
        Task init = rig.Account.InitializeAsync();
        yield return Await(init);
        Check(init);
        yield return Await(WaitUntil(() => !rig.Account.HasPendingUpload));

        Assert.AreEqual(a, rig.Account.PlayerId);
        Assert.IsTrue(rig.Account.IsCloudAvailable, "session restored");
        Assert.AreEqual(4, Best(rig.Cloud.GetLevels(a), 1), "pending progress uploaded after the restart");
    }

    [UnityTest]
    public IEnumerator RestartWithASessionForAnotherPlayerPlaysLocallyAndNeverSyncsTheWrongAccount()
    {
        yield return StartAsGuest();
        string a = rig.Prefs.NewAccountId();
        string b = rig.Prefs.NewAccountId();
        yield return LogIn(a);
        rig.Account.RecordAttempt(1, 4);
        rig.Identity.CachedSession = b;   // e.g. the SDK cache holds a different player
        int uploads = rig.Cloud.Uploads;

        rig.Restart();
        Task init = rig.Account.InitializeAsync();
        yield return Await(init);
        Check(init);

        Assert.AreEqual(a, rig.Account.PlayerId, "the local account is still the one in use");
        Assert.IsFalse(rig.Account.IsCloudAvailable);
        Assert.IsFalse(rig.Identity.IsAuthorized, "the foreign session is signed out");
        Assert.AreEqual(uploads, rig.Cloud.Uploads);
        Assert.IsFalse(rig.Cloud.HasAnyRecord(b));
    }

    /// <summary>
    /// Regression AUTH-02: the "sync when going to the background" attempt was allowed once per account selection, so
    /// pending progress was not uploaded on any later trip to the background in the same session.
    /// </summary>
    [UnityTest]
    public IEnumerator EveryTripToTheBackgroundTriesToUploadPendingChanges()
    {
        yield return StartAsGuest();
        yield return LogIn(rig.Prefs.NewAccountId());
        MethodInfo onPause = typeof(AccountService).GetMethod("OnApplicationPause", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(onPause);
        rig.Cloud.Offline = true;   // each attempt fails, so the changes stay pending
        rig.Account.RecordAttempt(1, 5);

        int before = rig.Cloud.Requests;
        onPause.Invoke(rig.Account, new object[] { true });
        yield return Await(WaitUntil(() => rig.Cloud.Requests > before));
        int afterFirst = rig.Cloud.Requests;
        Assert.Greater(afterFirst, before, "first background: upload attempted");
        Assert.IsTrue(rig.Account.HasPendingUpload);

        onPause.Invoke(rig.Account, new object[] { false });   // back to the foreground
        onPause.Invoke(rig.Account, new object[] { true });    // and to the background again
        yield return Await(WaitUntil(() => rig.Cloud.Requests > afterFirst));

        Assert.Greater(rig.Cloud.Requests, afterFirst, "second background: upload attempted again");
    }

    // ---------- purchases and hints ----------

    [UnityTest]
    public IEnumerator PurchasedHintsAreGrantedOncePerStoreTransaction()
    {
        yield return StartAsGuest();
        string a = rig.Prefs.NewAccountId();
        yield return LogIn(a);
        int before = rig.Account.Hints;
        string tx = rig.Prefs.NewTransactionId();

        rig.Account.GrantPurchasedHints(10, tx);
        rig.Account.GrantPurchasedHints(10, tx);   // store re-delivers the same transaction
        yield return Await(WaitUntil(() => !rig.Account.HasPendingUpload));

        Assert.AreEqual(before + 10, rig.Account.Hints);
        Assert.AreEqual(before + 10, rig.Cloud.GetInventory(a).HintsCount, "the grant is uploaded right away");

        rig.Restart();
        Task init = rig.Account.InitializeAsync();
        yield return Await(init);
        rig.Account.GrantPurchasedHints(10, tx);   // and again after a relaunch

        Assert.AreEqual(before + 10, rig.Account.Hints);
    }

    [UnityTest]
    public IEnumerator HintsCanNeverGoNegative()
    {
        yield return StartAsGuest();
        rig.Account.SetHints(1);

        Assert.IsTrue(rig.Account.TrySpendHints());
        Assert.IsFalse(rig.Account.TrySpendHints(), "no hint left: nothing is spent");
        Assert.AreEqual(0, rig.Account.Hints);
        Assert.Throws<ArgumentOutOfRangeException>(() => rig.Account.SetHints(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => rig.Account.TrySpendHints(0));
    }

    // ---------- data written by another app version ----------

    /// <summary>
    /// Regression AUTH-01: a cloud record this version cannot read (here: a language added by a newer version) used to
    /// make every sync and every sign-in to that account fail. Now the sign-in works, the unreadable record is left
    /// exactly as it was, everything else syncs, and the account stays marked pending.
    /// </summary>
    [UnityTest]
    public IEnumerator CloudSettingsFromANewerVersionNoLongerBlockSignInOrSync()
    {
        string a = rig.Prefs.NewAccountId();
        rig.Identity.MarkExisting(a);
        rig.Cloud.SetLevels(a, Completed(10, 20));
        string newerSettings = "{\"SoundEnabled\":false,\"MusicEnabled\":false,\"LanguageCode\":7,\"SoundChangedAtUtcTicks\":5,\"MusicChangedAtUtcTicks\":5,\"LanguageChangedAtUtcTicks\":5}";
        rig.Cloud.SetRaw(a, FakePlayerCloud.SettingsKey, newerSettings);
        Assert.Throws<FormatException>(() => SettingsData.Normalize(JsonUtility.FromJson<SettingsData>(newerSettings)),
            "the strict check that used to reject the whole record");

        yield return StartAsGuest();
        rig.Account.RecordAttempt(1, 7);
        yield return LogIn(a);

        Assert.AreEqual(a, rig.Account.PlayerId, "sign-in succeeds");
        Assert.AreEqual(7, Best(rig.Cloud.GetLevels(a), 1), "levels still sync");
        Assert.AreEqual(newerSettings, rig.Cloud.GetRaw(a, FakePlayerCloud.SettingsKey), "the unreadable record is never overwritten");
        Assert.IsTrue(rig.Account.HasPendingUpload, "not reported as fully synced");

        Task<bool> sync = rig.Account.SyncAsync();
        yield return Await(sync);
        Assert.IsFalse(Result(sync));
        Assert.AreEqual(newerSettings, rig.Cloud.GetRaw(a, FakePlayerCloud.SettingsKey));
    }

    [UnityTest]
    public IEnumerator UnreadableCloudProgressIsSalvagedLocallyButNotOverwritten()
    {
        string a = rig.Prefs.NewAccountId();
        rig.Identity.MarkExisting(a);
        // Levels 1-2 completed, then level 4 without level 3: not valid for this version.
        string damaged = "{\"Levels\":[{\"Id\":1,\"BestAttempt\":10,\"NumberOfGamesPlayed\":1},{\"Id\":2,\"BestAttempt\":20,\"NumberOfGamesPlayed\":1},{\"Id\":4,\"BestAttempt\":40,\"NumberOfGamesPlayed\":1}]}";
        rig.Cloud.SetRaw(a, FakePlayerCloud.LevelsKey, damaged);

        yield return StartAsGuest();
        yield return LogIn(a);

        Assert.AreEqual(10, Best(rig.Account.LevelsDynamics, 1));
        Assert.AreEqual(20, Best(rig.Account.LevelsDynamics, 2), "the valid part is kept");
        Assert.AreEqual(0, Best(rig.Account.LevelsDynamics, 4), "nothing beyond the gap is invented");
        Assert.AreEqual(damaged, rig.Cloud.GetRaw(a, FakePlayerCloud.LevelsKey), "the original record stays in the cloud");
    }

}
