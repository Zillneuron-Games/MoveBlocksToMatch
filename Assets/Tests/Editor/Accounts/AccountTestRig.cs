using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Zillneuron.Blockmates.Services.SignIn;

/// <summary>
/// A real AccountService wired to a fake identity provider and a fake cloud, on hidden never-saved objects, with the
/// project's GlobalSettings (read only) and an isolated PlayerPrefs sandbox. <see cref="Restart"/> simulates an app
/// relaunch on the same device (new AccountService, same PlayerPrefs, same cached session and cloud).
/// </summary>
internal sealed class AccountTestRig : IDisposable
{
    public readonly PlayerPrefsSandbox Prefs = new PlayerPrefsSandbox();
    public readonly FakeAccountIdentity Identity = new FakeAccountIdentity();
    public readonly FakePlayerCloud Cloud;
    public readonly GlobalSettings Settings;

    public AccountService Account { get; private set; }

    private readonly GameObject root;
    private readonly IDisposable settingsOverride;
    private DataStoreService store;

    public AccountTestRig()
    {
        Cloud = new FakePlayerCloud(Identity);
        Settings = AssetDatabase.LoadAssetAtPath<GlobalSettings>(GameplayTestHarness.GlobalSettingsPath);
        Assert.IsNotNull(Settings);

        root = new GameObject("AccountTestRig") { hideFlags = HideFlags.HideAndDontSave };
        root.SetActive(false);   // no Awake/OnApplicationPause: only what the test calls runs

        SettingsManager settingsManager = root.AddComponent<SettingsManager>();
        typeof(SettingsManager).GetField("globalSettings", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(settingsManager, Settings);
        settingsOverride = new SingletonOverride<SettingsManager>(settingsManager);

        CreateAccountService();
    }

    public int StartingHints => Settings.StartingHints;

    public int LevelsCount => Settings.LevelsCount;

    /// <summary>App relaunch: drop the in-memory AccountService and build a new one over the same local and cloud data.</summary>
    public void Restart()
    {
        UnityEngine.Object.DestroyImmediate(Account);
        UnityEngine.Object.DestroyImmediate(store);
        Identity.SignedInPlayer = null;   // a new process starts signed out; the cached session remains
        CreateAccountService();
    }

    /// <summary>
    /// Lets every queued account operation finish before the rig is disposed, so nothing can touch PlayerPrefs after
    /// the sandbox has restored them (a sync queues behind all earlier operations).
    /// </summary>
    public IEnumerator Drain()
    {
        Task<bool> drain = Account.SyncAsync();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (!drain.IsCompleted && clock.Elapsed.TotalSeconds < 60)
        {
            yield return null;
        }
    }

    public void Dispose()
    {
        UnityEngine.Object.DestroyImmediate(root);
        settingsOverride.Dispose();
        Prefs.Dispose();
    }

    private void CreateAccountService()
    {
        store = root.AddComponent<DataStoreService>();
        Account = root.AddComponent<AccountService>();
        Account.UseServicesForTests(Identity, Cloud, store);
    }

    // ---------- helpers ----------

    /// <summary>Levels 1..n completed with the given best step counts (played once each).</summary>
    public static LevelDataDynamic[] Completed(params int[] bests)
    {
        var levels = new LevelDataDynamic[bests.Length];
        for (int i = 0; i < bests.Length; i++)
        {
            levels[i] = new LevelDataDynamic(i + 1, bests[i], 1);
        }

        return levels;
    }

    public static int Best(LevelDataDynamic[] levels, int levelId)
    {
        return levels != null && levelId <= levels.Length ? levels[levelId - 1].BestAttempt : 0;
    }

    /// <summary>The saved (PlayerPrefs) progress of any account on this device, whichever account is active.</summary>
    public static LevelDataDynamic[] LocalLevels(string playerId)
    {
        string json = PlayerPrefs.GetString(PlayerPrefsSandbox.LevelsKey(playerId), null);
        return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<LevelsData>(json).Levels;
    }

    public static bool LocalPending(string playerId)
    {
        return PlayerPrefs.GetInt(PlayerPrefsSandbox.PendingKey(playerId), 0) == 1;
    }

    /// <summary>
    /// Waits (bounded by wall-clock time) for an async account operation while the Editor keeps updating, so the
    /// continuations queued on Unity's main-thread context run. (They are not pumped on every test frame, so the
    /// bound is time, not frames.)
    /// </summary>
    public static IEnumerator Await(Task task, float timeoutSeconds = 60f)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (!task.IsCompleted && clock.Elapsed.TotalSeconds < timeoutSeconds)
        {
            yield return null;
        }

        Assert.IsTrue(task.IsCompleted, "operation did not finish within " + timeoutSeconds + " s");
    }

    /// <summary>Completes when the condition holds, or after the given time (the caller then asserts what it needs).</summary>
    public static async Task WaitUntil(Func<bool> condition, float timeoutSeconds = 20f)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (!condition() && clock.Elapsed.TotalSeconds < timeoutSeconds)
        {
            await Task.Yield();
        }
    }

    /// <summary>Rethrows the task's exception, if any.</summary>
    public static void Check(Task task)
    {
        task.GetAwaiter().GetResult();
    }

    public static T Result<T>(Task<T> task)
    {
        return task.GetAwaiter().GetResult();
    }
}
