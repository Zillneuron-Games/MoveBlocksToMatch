using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Zillneuron.Blockmates.Services.SignIn;

/// <summary>
/// Stand-in for Google Play Games / Sign in with Apple + Unity Authentication. Deterministic: the test decides which
/// account the next sign-in returns, whether it is new, and whether it fails. Never contacts any service.
/// </summary>
internal sealed class FakeAccountIdentity : IAccountIdentity
{
    private readonly HashSet<string> knownAccounts = new HashSet<string>();

    public string SignedInPlayer;
    /// <summary>Unity Authentication's cached session (survives an app restart).</summary>
    public string CachedSession;
    public string NextAccountId;
    public Exception NextSignInError;
    public Exception RestoreError;
    public int DelayFrames;
    public int SignInCalls;
    public int SignOutCalls;

    public bool IsAuthorized => SignedInPlayer != null;

    public string PlayerId => SignedInPlayer;

    public async Task RestoreSessionAsync(string expectedPlayerId)
    {
        await FakeDelay.Frames(DelayFrames);
        if (RestoreError != null)
        {
            throw RestoreError;
        }

        if (SignedInPlayer == null && CachedSession != null)
        {
            SignedInPlayer = CachedSession;
        }

        if (SignedInPlayer != null && !string.Equals(SignedInPlayer, expectedPlayerId, StringComparison.Ordinal))
        {
            SignOut();
        }
    }

    public async Task<bool> SignInAsync()
    {
        SignInCalls++;
        SignOut();
        await FakeDelay.Frames(DelayFrames);
        if (NextSignInError != null)
        {
            Exception error = NextSignInError;
            NextSignInError = null;
            throw error;
        }

        if (string.IsNullOrEmpty(NextAccountId))
        {
            throw new InvalidOperationException("Test did not choose the account to sign in.");
        }

        SignedInPlayer = NextAccountId;
        CachedSession = NextAccountId;
        return knownAccounts.Add(NextAccountId);   // true the first time: a new Blockmates account
    }

    public void SignOut()
    {
        SignOutCalls++;
        SignedInPlayer = null;
        CachedSession = null;
    }

    public void MarkExisting(string accountId)
    {
        knownAccounts.Add(accountId);
    }
}

/// <summary>
/// In-memory Cloud Save with the same contract the game relies on: per-player records, write locks (a write with a
/// stale lock is rejected with CloudWriteConflictException), unconditional create, records shared by all "devices"
/// of an account. Records are encoded and decoded with DataSyncService's own format functions. Faults (offline,
/// conflicts from another device, lost responses) and per-request delays are injected by the test.
/// </summary>
internal sealed class FakePlayerCloud : IPlayerCloudStore
{
    public const string LevelsKey = DataSyncService.CloudKey;
    public const string SettingsKey = DataSyncService.SettingsCloudKey;
    public const string InventoryKey = DataSyncService.InventoryCloudKey;

    private sealed class Record
    {
        public string Json;
        public int Version;
    }

    private readonly FakeAccountIdentity identity;
    private readonly Dictionary<string, Dictionary<string, Record>> players = new Dictionary<string, Dictionary<string, Record>>();

    public bool Offline;
    public int DelayFrames;
    public Random RandomDelays;          // if set, each request waits 0..DelayFrames frames
    public bool LoseNextWriteResponse;   // the write is stored, then the call fails (response lost)
    /// <summary>Called just before a write is applied, with (player, key): lets a test act as another device.</summary>
    public Action<string, string> BeforeWrite;

    public int Requests;   // every request attempted, including failed ones
    public int Downloads;
    public int Uploads;
    public int Conflicts;
    public int InFlight;
    public int MaxInFlight;
    public readonly List<string> WriteLog = new List<string>();

    public FakePlayerCloud(FakeAccountIdentity identity)
    {
        this.identity = identity;
    }

    // ---------- IPlayerCloudStore ----------

    public async Task<LevelsCloudSnapshot> DownloadAsync()
    {
        string player = await BeginRequest();
        Record record = Find(player, LevelsKey);
        if (record == null)
        {
            return new LevelsCloudSnapshot(Array.Empty<LevelDataDynamic>(), null, false);
        }

        LevelDataDynamic[] levels = DataSyncService.ParseLevels(record.Json, out bool readable);
        return new LevelsCloudSnapshot(levels, record.Version.ToString(), true, readable);
    }

    public Task<string> UploadAsync(LevelDataDynamic[] levels, LevelsCloudSnapshot baseline)
    {
        return Write(LevelsKey, DataSyncService.SerializeLevels(levels), baseline.WriteLock, baseline.Exists);
    }

    public async Task<SettingsCloudSnapshot> DownloadSettingsAsync()
    {
        string player = await BeginRequest();
        Record record = Find(player, SettingsKey);
        if (record == null)
        {
            return new SettingsCloudSnapshot(SettingsData.CreateInitial(), null, false);
        }

        SettingsData data = DataSyncService.ParseSettings(record.Json, out bool readable);
        return new SettingsCloudSnapshot(data, record.Version.ToString(), true, readable);
    }

    public Task<string> UploadSettingsAsync(SettingsData data, SettingsCloudSnapshot baseline)
    {
        return Write(SettingsKey, DataSyncService.SerializeSettings(data), baseline.WriteLock, baseline.Exists);
    }

    public async Task<InventoryCloudSnapshot> DownloadInventoryAsync()
    {
        string player = await BeginRequest();
        Record record = Find(player, InventoryKey);
        if (record == null)
        {
            return new InventoryCloudSnapshot(InventoryData.CreateInitial(), null, false);
        }

        InventoryData data = DataSyncService.ParseInventory(record.Json, out bool readable);
        return new InventoryCloudSnapshot(data, record.Version.ToString(), true, readable);
    }

    public Task<string> UploadInventoryAsync(InventoryData data, InventoryCloudSnapshot baseline)
    {
        return Write(InventoryKey, DataSyncService.SerializeInventory(data), baseline.WriteLock, baseline.Exists);
    }

    // ---------- test helpers ----------

    public void SetRaw(string player, string key, string json)
    {
        if (!players.TryGetValue(player, out Dictionary<string, Record> records))
        {
            records = new Dictionary<string, Record>();
            players[player] = records;
        }

        if (records.TryGetValue(key, out Record record))
        {
            record.Json = json;
            record.Version++;
        }
        else
        {
            records[key] = new Record { Json = json, Version = 1 };
        }
    }

    public string GetRaw(string player, string key)
    {
        return Find(player, key)?.Json;
    }

    public bool HasAnyRecord(string player)
    {
        return players.TryGetValue(player, out Dictionary<string, Record> records) && records.Count > 0;
    }

    public void SetLevels(string player, LevelDataDynamic[] levels) => SetRaw(player, LevelsKey, DataSyncService.SerializeLevels(levels));

    public void SetSettings(string player, SettingsData data) => SetRaw(player, SettingsKey, DataSyncService.SerializeSettings(data));

    public void SetInventory(string player, InventoryData data) => SetRaw(player, InventoryKey, DataSyncService.SerializeInventory(data));

    public LevelDataDynamic[] GetLevels(string player)
    {
        string json = GetRaw(player, LevelsKey);
        return json == null ? null : DataSyncService.ParseLevels(json, out _);
    }

    public InventoryData GetInventory(string player)
    {
        string json = GetRaw(player, InventoryKey);
        return json == null ? null : DataSyncService.ParseInventory(json, out _);
    }

    public SettingsData GetSettings(string player)
    {
        string json = GetRaw(player, SettingsKey);
        return json == null ? null : DataSyncService.ParseSettings(json, out _);
    }

    // ---------- internals ----------

    private async Task<string> BeginRequest()
    {
        // The real SDK sends the access token of whoever is signed in when the request starts.
        string player = RequirePlayer();
        await Travel();
        if (Offline)
        {
            throw new InvalidOperationException("Fake cloud: no internet connection.");
        }

        Downloads++;
        return player;
    }

    private async Task<string> Write(string key, string json, string writeLock, bool exists)
    {
        string player = RequirePlayer();
        await Travel();
        if (Offline)
        {
            throw new InvalidOperationException("Fake cloud: no internet connection.");
        }

        BeforeWrite?.Invoke(player, key);
        Record record = Find(player, key);
        if (exists)
        {
            if (record == null || record.Version.ToString() != writeLock)
            {
                Conflicts++;
                throw new CloudWriteConflictException(key, null);
            }
        }

        // Without a lock the write is unconditional, as in Cloud Save.
        SetRaw(player, key, json);
        Uploads++;
        WriteLog.Add(player + ":" + key);
        if (LoseNextWriteResponse)
        {
            LoseNextWriteResponse = false;
            throw new InvalidOperationException("Fake cloud: the write succeeded but its response was lost.");
        }

        return Find(player, key).Version.ToString();
    }

    /// <summary>Network latency; also records how many requests overlap.</summary>
    private async Task Travel()
    {
        Requests++;
        InFlight++;
        MaxInFlight = Math.Max(MaxInFlight, InFlight);
        try
        {
            await FakeDelay.Frames(RandomDelays == null ? DelayFrames : RandomDelays.Next(DelayFrames + 1));
        }
        finally
        {
            InFlight--;
        }
    }

    private string RequirePlayer()
    {
        if (!identity.IsAuthorized)
        {
            throw new InvalidOperationException("Fake cloud: not authorized.");
        }

        return identity.PlayerId;
    }

    private Record Find(string player, string key)
    {
        return players.TryGetValue(player, out Dictionary<string, Record> records) && records.TryGetValue(key, out Record record) ? record : null;
    }
}

internal static class FakeDelay
{
    /// <summary>Waits the given number of Editor updates (continuations run on Unity's main-thread context).</summary>
    public static async Task Frames(int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            await Task.Yield();
        }
    }
}
