using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Protects the Editor's PlayerPrefs during account tests. AccountService always uses a few fixed keys (the last
/// account, the guest slot); their values are recorded here and put back on Dispose. Keys of the test accounts and
/// test purchase transactions are deleted on Dispose. Nothing else is touched. No device or cloud data is involved.
/// </summary>
internal sealed class PlayerPrefsSandbox : IDisposable
{
    public const string GuestId = "offline_guest_local_only";   // AccountService.OfflineGuestId

    private static readonly string[] SlotStringPrefixes = { "level_data_", "settings_data_", "inventory_data_" };
    private static readonly string[] SlotIntPrefixes = { "account_pending_", "account_nextGame_id_", "account_registering_" };
    private const string CorruptSuffix = "_corrupt_backup";

    private readonly Dictionary<string, string> savedStrings = new Dictionary<string, string>();
    private readonly Dictionary<string, int> savedInts = new Dictionary<string, int>();
    private readonly List<string> absentKeys = new List<string>();
    private readonly HashSet<string> testAccounts = new HashSet<string>();
    private readonly HashSet<string> testTransactions = new HashSet<string>();

    public PlayerPrefsSandbox()
    {
        SaveString("account_lastId");
        SaveInt("account_wasGuest");
        foreach (string prefix in SlotStringPrefixes)
        {
            SaveString(prefix + GuestId);
            SaveString(prefix + GuestId + CorruptSuffix);
        }

        foreach (string prefix in SlotIntPrefixes)
        {
            SaveInt(prefix + GuestId);
        }

        // Start every test from "first launch on this device".
        PlayerPrefs.DeleteKey("account_lastId");
        PlayerPrefs.DeleteKey("account_wasGuest");
        DeleteSlot(GuestId);
    }

    public string NewAccountId()
    {
        string id = "test_account_" + Guid.NewGuid().ToString("N").Substring(0, 12);
        testAccounts.Add(id);
        return id;
    }

    public string NewTransactionId()
    {
        string id = "test_tx_" + Guid.NewGuid().ToString("N").Substring(0, 12);
        testTransactions.Add(id);
        return id;
    }

    public static string LevelsKey(string playerId) => "level_data_" + playerId;

    public static string PendingKey(string playerId) => "account_pending_" + playerId;

    public void Dispose()
    {
        foreach (string id in testAccounts)
        {
            DeleteSlot(id);
        }

        foreach (string tx in testTransactions)
        {
            PlayerPrefs.DeleteKey("hint_purchase_" + tx);
        }

        DeleteSlot(GuestId);
        foreach (KeyValuePair<string, string> pair in savedStrings)
        {
            PlayerPrefs.SetString(pair.Key, pair.Value);
        }

        foreach (KeyValuePair<string, int> pair in savedInts)
        {
            PlayerPrefs.SetInt(pair.Key, pair.Value);
        }

        foreach (string key in absentKeys)
        {
            PlayerPrefs.DeleteKey(key);
        }

        PlayerPrefs.Save();
    }

    private static void DeleteSlot(string id)
    {
        foreach (string prefix in SlotStringPrefixes)
        {
            PlayerPrefs.DeleteKey(prefix + id);
            PlayerPrefs.DeleteKey(prefix + id + CorruptSuffix);
        }

        foreach (string prefix in SlotIntPrefixes)
        {
            PlayerPrefs.DeleteKey(prefix + id);
        }
    }

    private void SaveString(string key)
    {
        if (PlayerPrefs.HasKey(key))
        {
            savedStrings[key] = PlayerPrefs.GetString(key);
        }
        else
        {
            absentKeys.Add(key);
        }
    }

    private void SaveInt(string key)
    {
        if (PlayerPrefs.HasKey(key))
        {
            savedInts[key] = PlayerPrefs.GetInt(key);
        }
        else
        {
            absentKeys.Add(key);
        }
    }
}
