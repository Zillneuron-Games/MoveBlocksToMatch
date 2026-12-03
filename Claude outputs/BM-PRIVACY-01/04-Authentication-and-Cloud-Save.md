# BM-PRIVACY-01 — 04 Authentication and Cloud Save

Audit date: 2026-12-02 · Static, read-only analysis of the working tree. No sign-in, Cloud Save read or write, or Unity Dashboard access was performed.

## 1. Identity modes

| Mode | How it starts | What is created | Data location | Evidence |
|---|---|---|---|---|
| **Guest** | Welcome → *Play as Guest*, or automatically after Sign Out | Local slot `offline_guest_local_only` | Device PlayerPrefs only; Unity Services are not initialised | VERIFIED — `AccountService.PlayAsGuestAsync` (summary comment "Open a local guest slot without contacting Unity Services"), `OpenGuestProfile` |
| **Google Play Games (Android)** | Welcome → *Log in*, or Settings → *Sign In* | Unity Authentication player linked to the Google Play Games identity (`SignInWithGooglePlayGamesAsync`, `CreateAccount=true` on first sign-in) | Device slot keyed by Unity Player ID + Unity Authentication + Cloud Save | VERIFIED — `SignInService.cs` L76–L120, L128–L156 |
| **Sign in with Apple (iOS)** | Same buttons on iOS | Unity player linked to Apple ID (`SignInWithAppleAsync`) | As above | VERIFIED code; NOT APPLICABLE to the Android release |
| **Unity Authentication anonymous** | Not used for account creation | — | `SignInAnonymouslyAsync(CreateAccount=false)` is used only to resume a cached session | VERIFIED — `SignInService.cs` L53–L74 |
| **Unity Player Accounts** | Not used | — | `UnityPlayerAccountSettings.asset` has an empty `clientId`; no `PlayerAccountService` call in `Assets/Scripts` | NOT FOUND (usage); package initializer is still registered in the APK |
| **Editor / other platforms** | — | — | `PlatformNotSupportedException` | VERIFIED |

**Configuration state (CONDITIONAL):** `Assets/GooglePlayGames/Resources/PlayGamesSettings.asset` has empty `mAppId` and `mWebClientId`, and the RC APK's `com.google.android.gms.games.APP_ID` meta-data is empty. `GetCredentialAsync` therefore throws *"Google Play Games sign-in is not configured."* on a device built from this tree. The account flows cannot be exercised on device until the owner configures Play Games Services and the Unity Authentication Google Play Games provider (OD-08). `PLATFORM-SIGN-IN.md` states that the Web OAuth secret is kept in Unity Authentication (Dashboard), not in the project — consistent with what was found (no secret in project files).

## 2. Account lifecycle (as implemented)

1. **Registration** (`LogInAsync`, `created == true` or interrupted registration marker `account_registering_<id>`): guest settings and inventory are carried into the new account; guest levels are merged; guest slot deleted; sync.
2. **Returning sign-in:** the three cloud records are downloaded and merged with local data and the guest's levels; the guest slot is deleted.
3. **Session restore at startup:** only if the last profile was an account (`account_wasGuest = 0`). Failures are logged and the local save stays playable.
4. **Sign Out** (`LogOutAsync`, L419): pending changes are synced if possible; the old guest slot is deleted and a fresh guest slot opened; Unity credentials cleared (`SignOut(clearCredentials: true)`). **The account's local slot remains on the device and all cloud data remains on Unity's servers.**
5. **Deletion:** NOT FOUND. No call to `DeleteAccountAsync`, no Cloud Save delete, no Unity Admin API integration. (PRIV-002)

## 3. Cloud Save

| Key (player-scoped) | Content (JSON string) | Written by | Merge rule |
|---|---|---|---|
| `level_data` | `{ Levels: [ { Id, BestAttempt, NumberOfGamesPlayed } … ] }` | `DataSyncService.UploadAsync` | Monotonic (best positive attempt, max games played, no gaps) |
| `settings_data` | `SoundEnabled, MusicEnabled, LanguageCode` + three `*ChangedAtUtcTicks` | `UploadSettingsAsync` | Per-field newest timestamp |
| `inventory_data` | `HintsCount`, `HintsChangedAtUtcTicks` | `UploadInventoryAsync` | Last-writer-wins (can lose hints across devices — PRIV-015) |

- Writes use Cloud Save write locks; a conflict restarts reconciliation (max `CloudReconciliationLimit = 4`). VERIFIED (`DataSyncService.cs` L238/L245, `GlobalSettings.asset`).
- Records contain no name, e-mail or free text. They are personal data because they are linked to the Unity Player ID.
- **Retention:** not configured by the game. Unity's Cloud Save privacy page says personal data is retained until the developer deletes it (SDK-DOCUMENTED). No retention period has been decided (OD-14).
- **Deletion tools available (SDK-DOCUMENTED):** Cloud Save REST API `deleteItem` / player-data deletion; Unity Authentication `DeleteAccountAsync()` (client) or Admin API *Delete Player* / Dashboard Player Management. Unity's own warning: deleting the Authentication account does **not** delete Cloud Save data — both must be deleted.

## 4. Local storage (PlayerPrefs) — complete key inventory

| Key | Scope | Content | Deleted when |
|---|---|---|---|
| `account_lastId` | global | last selected player id (Unity Player ID or `offline_guest_local_only`) | overwritten only |
| `account_wasGuest` | global | 1 = guest | overwritten only |
| `account_pending_<id>` | per player | local changes not yet verified in cloud | cleared after verified sync; on guest-slot deletion |
| `account_registering_<id>` | per player | interrupted registration marker | after successful registration |
| `account_nextGame_id_<id>` | per player | next level pointer (local only) | on guest-slot deletion |
| `hint_purchase_<transactionId>` | **global** | duplicate-grant marker | never |
| `level_data_<id>` / `settings_data_<id>` / `inventory_data_<id>` | per player | JSON as above | guest slot on login/logout; account slots never |
| `<key>_corrupt_backup` | per key | raw unreadable JSON kept for recovery | never |
| Unity Authentication SDK keys | SDK | session/refresh token, cached player | on `SignOut(clearCredentials:true)` (SDK-DOCUMENTED storage location) |

Android Auto Backup is not disabled in the merged manifest, so these keys can be copied to the user's Google Drive backup (PRIV-010).

## 5. DEV/PROD

The RC APK's `UnityServicesProjectConfiguration.json` names environment `production`; `ProjectSettings/Packages/com.unity.services.core/Settings.json` has an empty name and all-zero environment ID. There is no evidence of a separate development environment, so test builds use the production Cloud Save environment (PRIV-013). The Unity project/organization identifiers exist in `ProjectSettings.asset` (redacted in this audit).

## 6. Verdict

**NOT READY** for release: production sign-in configuration is missing, and there is no deletion path. The sync design itself is careful (write locks, verification, bounded retries) and stores minimal data.
