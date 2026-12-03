using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;
using Zillneuron.Blockmates.Services.SignIn;
using static AccountTestRig;

/// <summary>
/// Seeded random sequences of account operations against the real AccountService with a faulty fake cloud:
/// wins, hint use, purchases (including re-delivered transactions), settings, syncs (offline, lost responses, another
/// device writing, random latency), overlapping requests, sign-in (new/returning/cancelled/offline), sign-out and app
/// restarts, alternating between two accounts and guests. Every result recorded carries a unique step count, so each
/// best score can be traced to where it was recorded. Checked after every operation:
/// - the active account is the expected one and the balance is never negative;
/// - account isolation: a best score in A's local save or A's cloud was recorded by A, by the guest session that signed
///   into A, or by "A's other device" - never by B or another guest session (and vice versa);
/// - no loss: every result recorded for an account is still its best-or-better locally, and in the cloud after a
///   successful sync (cloud equals local); results written by the other device are never lost from the cloud;
/// - a purchase is granted exactly once per transaction.
/// Failures report the seed and operation number.
/// </summary>
[TestFixture]
public class AccountSyncStressTests
{
    private const int Operations = 300;

    [UnityTest, Timeout(900000)]
    public IEnumerator RandomAccountOperations_Seed11() => Run(11);

    [UnityTest, Timeout(900000)]
    public IEnumerator RandomAccountOperations_Seed2024() => Run(2024);

    [UnityTest, Timeout(900000)]
    public IEnumerator RandomAccountOperations_Seed777() => Run(777);

    private sealed class Model
    {
        public string Current;                                    // null = guest
        public readonly Dictionary<string, HashSet<int>> Allowed = new Dictionary<string, HashSet<int>>();
        public readonly Dictionary<string, List<KeyValuePair<int, int>>> MustKeep = new Dictionary<string, List<KeyValuePair<int, int>>>();
        public readonly Dictionary<string, List<KeyValuePair<int, int>>> CloudMustKeep = new Dictionary<string, List<KeyValuePair<int, int>>>();
        public List<KeyValuePair<int, int>> GuestSession = new List<KeyValuePair<int, int>>();
        public readonly HashSet<string> Transactions = new HashSet<string>();
        public int NextSteps = 1;
        public int Wins, Syncs, SyncsSucceeded, LogIns, LogInsFailed, LogOuts, Restarts, Purchases, Duplicates, OtherDeviceWrites, Concurrent;
    }

    private static IEnumerator Run(int seed)
    {
        var random = new System.Random(seed);
        var model = new Model();
        using (var rig = new AccountTestRig())
        {
            string[] accounts = { rig.Prefs.NewAccountId(), rig.Prefs.NewAccountId() };
            foreach (string id in accounts)
            {
                model.Allowed[id] = new HashSet<int>();
                model.MustKeep[id] = new List<KeyValuePair<int, int>>();
                model.CloudMustKeep[id] = new List<KeyValuePair<int, int>>();
            }

            rig.Cloud.RandomDelays = new System.Random(seed + 1);
            rig.Cloud.DelayFrames = 1;
            Task init = rig.Account.InitializeAsync();
            yield return Await(init);
            Task guest = rig.Account.PlayAsGuestAsync();
            yield return Await(guest);
            Check(guest);

            for (int op = 0; op < Operations; op++)
            {
                string where = "seed " + seed + ", operation " + op;
                int roll = random.Next(100);

                if (roll < 30)
                {
                    RecordWin(rig, model, random);
                }
                else if (roll < 38)
                {
                    if (random.Next(2) == 0)
                    {
                        rig.Account.TrySpendHints();
                    }
                    else
                    {
                        rig.Account.AddHints(random.Next(1, 4));
                    }
                }
                else if (roll < 44)
                {
                    Purchase(rig, model, random, where);
                }
                else if (roll < 48)
                {
                    rig.Account.SetSoundEnabled(random.Next(2) == 0);
                }
                else if (roll < 66)
                {
                    yield return Sync(rig, model, random, where);
                }
                else if (roll < 74)
                {
                    yield return LogOut(rig, model, random);
                }
                else if (roll < 84)
                {
                    yield return LogIn(rig, model, random, accounts);
                }
                else if (roll < 88)
                {
                    yield return Restart(rig, model, random);
                }
                else
                {
                    yield return Concurrent(rig, model, random);
                }

                CheckInvariants(rig, model, accounts, where);
            }

            // Converge: online, one clean sync, everything recorded for the active account must be in its cloud.
            rig.Cloud.Offline = false;
            rig.Cloud.BeforeWrite = null;
            Task<bool> drain = rig.Account.SyncAsync();   // also waits for any purchase sync still queued
            yield return Await(drain);
            if (model.Current != null)
            {
                Task<bool> last = rig.Account.SyncAsync();
                yield return Await(last);
                Assert.IsTrue(Result(last), "seed " + seed + ": final sync");
                Assert.IsFalse(rig.Account.HasPendingUpload);
            }

            CheckInvariants(rig, model, accounts, "seed " + seed + ", end");
            NUnit.Framework.TestContext.WriteLine(
                $"seed {seed}: {Operations} operations - {model.Wins} wins, {model.Syncs} syncs ({model.SyncsSucceeded} confirmed), " +
                $"{model.LogIns} sign-ins ({model.LogInsFailed} failed/cancelled), {model.LogOuts} sign-outs, {model.Restarts} restarts, " +
                $"{model.Purchases} purchases ({model.Duplicates} re-delivered), {model.OtherDeviceWrites} other-device writes, {model.Concurrent} overlapping operations");
        }
    }

    private static void RecordWin(AccountTestRig rig, Model model, System.Random random)
    {
        int level = random.Next(1, rig.Account.LastUnlockedLevel + 1);
        int steps = model.NextSteps++;
        rig.Account.RecordAttempt(level, steps);
        model.Wins++;
        var result = new KeyValuePair<int, int>(level, steps);
        if (model.Current == null)
        {
            model.GuestSession.Add(result);
        }
        else
        {
            model.Allowed[model.Current].Add(steps);
            model.MustKeep[model.Current].Add(result);
        }
    }

    private static void Purchase(AccountTestRig rig, Model model, System.Random random, string where)
    {
        bool redeliver = model.Transactions.Count > 0 && random.Next(3) == 0;
        string tx = redeliver ? new List<string>(model.Transactions)[random.Next(model.Transactions.Count)] : rig.Prefs.NewTransactionId();
        int before = rig.Account.Hints;

        rig.Account.GrantPurchasedHints(5, tx);

        int expected = redeliver ? before : before + 5;
        Assert.AreEqual(expected, rig.Account.Hints, where + ": purchase " + (redeliver ? "re-delivered" : "new"));
        model.Transactions.Add(tx);
        model.Purchases++;
        model.Duplicates += redeliver ? 1 : 0;
    }

    private static IEnumerator Sync(AccountTestRig rig, Model model, System.Random random, string where)
    {
        rig.Cloud.Offline = random.Next(5) == 0;
        rig.Cloud.LoseNextWriteResponse = random.Next(10) == 0;
        string account = model.Current;
        if (account != null && random.Next(3) == 0 && rig.Cloud.GetLevels(account) != null)
        {
            // Another device of this account writes progress just before our write.
            bool done = false;
            rig.Cloud.BeforeWrite = (player, key) =>
            {
                if (done || player != account || key != FakePlayerCloud.LevelsKey)
                {
                    return;
                }

                done = true;
                LevelDataDynamic[] cloud = rig.Cloud.GetLevels(player);
                int level = random.Next(1, ProgressRules.LastUnlockedLevel(cloud) + 1);
                int steps = model.NextSteps++;
                LevelDataDynamic[] updated = ProgressRules.RecordAttempt(cloud, level, steps);
                rig.Cloud.SetLevels(player, updated);
                model.Allowed[player].Add(steps);
                model.CloudMustKeep[player].Add(new KeyValuePair<int, int>(level, steps));
                model.OtherDeviceWrites++;
            };
        }

        Task<bool> sync = rig.Account.SyncAsync();
        yield return Await(sync);
        bool ok = Result(sync);
        model.Syncs++;
        if (ok && account != null)
        {
            model.SyncsSucceeded++;
            Assert.IsTrue(ProgressRules.Same(rig.Account.LevelsDynamics, rig.Cloud.GetLevels(account) ?? Array.Empty<LevelDataDynamic>()) ||
                          !ProgressRules.HasProgress(rig.Account.LevelsDynamics),
                where + ": a confirmed sync leaves cloud and local progress equal");
        }

        rig.Cloud.Offline = false;
        rig.Cloud.LoseNextWriteResponse = false;
        rig.Cloud.BeforeWrite = null;
    }

    private static IEnumerator LogOut(AccountTestRig rig, Model model, System.Random random)
    {
        if (model.Current == null)
        {
            yield break;
        }

        rig.Cloud.Offline = random.Next(4) == 0;
        Task logout = rig.Account.LogOutAsync();
        yield return Await(logout);
        Check(logout);
        rig.Cloud.Offline = false;
        model.Current = null;
        model.GuestSession = new List<KeyValuePair<int, int>>();
        model.LogOuts++;
    }

    private static IEnumerator LogIn(AccountTestRig rig, Model model, System.Random random, string[] accounts)
    {
        if (model.Current != null)
        {
            yield break;
        }

        string account = accounts[random.Next(accounts.Length)];
        int fault = random.Next(10);
        rig.Identity.NextAccountId = account;
        rig.Identity.NextSignInError = fault == 0 ? new OperationCanceledException("cancelled") : null;
        rig.Cloud.Offline = fault == 1;

        Task login = rig.Account.LogInAsync();
        yield return Await(login);
        rig.Cloud.Offline = false;
        rig.Identity.NextSignInError = null;
        model.LogIns++;

        if (login.IsFaulted || login.IsCanceled)
        {
            model.LogInsFailed++;
            yield break;
        }

        foreach (KeyValuePair<int, int> result in model.GuestSession)
        {
            model.Allowed[account].Add(result.Value);
            model.MustKeep[account].Add(result);
        }

        model.GuestSession = new List<KeyValuePair<int, int>>();
        model.Current = account;
    }

    private static IEnumerator Restart(AccountTestRig rig, Model model, System.Random random)
    {
        // A killed process runs nothing afterwards: let queued work of this instance finish first (it serializes behind this).
        Task<bool> drain = rig.Account.SyncAsync();
        yield return Await(drain);
        rig.Restart();
        rig.Cloud.Offline = random.Next(3) == 0;
        Task init = rig.Account.InitializeAsync();
        yield return Await(init);
        Check(init);
        Task<bool> settle = rig.Account.SyncAsync();   // queues behind the background startup sync, so both are done after this
        yield return Await(settle);
        rig.Cloud.Offline = false;
        model.Restarts++;
    }

    private static IEnumerator Concurrent(AccountTestRig rig, Model model, System.Random random)
    {
        model.Concurrent++;
        Task<bool> sync = rig.Account.SyncAsync();
        if (model.Current != null && random.Next(2) == 0)
        {
            Task logout = rig.Account.LogOutAsync();
            yield return Await(Task.WhenAll(sync, logout));
            Check(logout);
            model.Current = null;
            model.GuestSession = new List<KeyValuePair<int, int>>();
            model.LogOuts++;
        }
        else
        {
            RecordWin(rig, model, random);    // a win lands while the sync is in flight
            yield return Await(sync);
        }

        Result(sync);
    }

    private static void CheckInvariants(AccountTestRig rig, Model model, string[] accounts, string where)
    {
        string expectedId = model.Current ?? PlayerPrefsSandbox.GuestId;
        Assert.AreEqual(expectedId, rig.Account.PlayerId, where + ": active account");
        Assert.AreEqual(model.Current == null, rig.Account.IsGuest, where);
        Assert.GreaterOrEqual(rig.Account.Hints, 0, where + ": hint balance");

        foreach (string account in accounts)
        {
            CheckOwnership(LocalLevels(account), model.Allowed[account], where + ": local save of " + account);
            CheckOwnership(rig.Cloud.GetLevels(account), model.Allowed[account], where + ": cloud of " + account);

            LevelDataDynamic[] local = LocalLevels(account);
            foreach (KeyValuePair<int, int> result in model.MustKeep[account])
            {
                int best = Best(local, result.Key);
                Assert.IsTrue(best > 0 && best <= result.Value, $"{where}: {account} lost level {result.Key} result {result.Value} locally (best {best})");
            }

            LevelDataDynamic[] cloud = rig.Cloud.GetLevels(account);
            foreach (KeyValuePair<int, int> result in model.CloudMustKeep[account])
            {
                int best = Best(cloud, result.Key);
                Assert.IsTrue(best > 0 && best <= result.Value, $"{where}: {account}'s other-device result for level {result.Key} was lost from the cloud");
            }
        }

        if (model.Current == null)
        {
            var guestSteps = new HashSet<int>();
            foreach (KeyValuePair<int, int> result in model.GuestSession)
            {
                guestSteps.Add(result.Value);
            }

            CheckOwnership(rig.Account.LevelsDynamics, guestSteps, where + ": guest save");
        }
    }

    private static void CheckOwnership(LevelDataDynamic[] levels, HashSet<int> allowed, string where)
    {
        if (levels == null)
        {
            return;
        }

        foreach (LevelDataDynamic level in levels)
        {
            if (level.BestAttempt != 0 && level.BestAttempt != int.MaxValue)
            {
                Assert.IsTrue(allowed.Contains(level.BestAttempt), $"{where}: level {level.Id} best {level.BestAttempt} was not recorded by this account");
            }
        }
    }
}
