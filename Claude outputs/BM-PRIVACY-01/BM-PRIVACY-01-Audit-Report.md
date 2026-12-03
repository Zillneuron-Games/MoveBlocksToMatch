# BM-PRIVACY-01 — Blockmates Data, Privacy and Third-Party Services Audit

| | |
|---|---|
| Project | Blockmates: Logic Puzzle — Unity project `MoveBlocksToMatch` (`C:\Users\haykh\Documents\Projects\Git\Unity\MoveBlocksToMatch`) |
| Audit date | 2026-12-02 (device clock 2026-12-01T21:34Z) |
| Type | **Strictly read-only** static audit of source, configuration, Git metadata and the existing RC APK. No Play Mode, build, test run, SDK initialisation, network call by the app, account action, Dashboard/Console access, credential change or commit was performed. |
| Purpose | Fact base for W07 (Legal, Support & Account Deletion). **W07 has not been started.** |
| Evidence statuses | VERIFIED · CONDITIONAL · SDK-DOCUMENTED · NOT FOUND · UNKNOWN · PLANNED · NOT APPLICABLE |
| Companion files | `01`–`18` in this folder (CSV and Markdown) |

---

## A. Executive summary and verdicts

**Bottom line:** Blockmates collects little data of its own (progress, settings and hint balance, synced to Unity Cloud Save only for players who sign in), and there is no analytics, crash reporting or personal contact data in the game. But it is **not ready for a Google Play release or for final legal text**: it creates accounts with no way to delete them, links to legal pages do nothing, advertising and *Remove Ads* are half-built with no consent handling, production sign-in and product configuration are missing, and **GitHub access tokens are committed to the repository (P0)**.

| Area | Verdict | Key reason |
|---|---|---|
| **Overall Google Play submission** | **NOT READY** | PRIV-001, -002, -003, -006, -007, -008 |
| Security & secrets | **NOT READY** | 3 GitHub PATs (2 committed and pushed) — revoke now |
| Account deletion | **NOT READY** | No in-app or web deletion; accounts are created in-app |
| Authentication & Cloud Save | **NOT READY** (design sound) | GPGS IDs empty; no deletion; single Unity environment |
| Advertising & consent | **NOT READY** | Ads config missing; no consent / US / child signals |
| Purchases | **NOT READY** | Placeholder IDs; Remove Ads without effect; unsolicited-purchase crash |
| Children's privacy | **INSUFFICIENT EVIDENCE** | Target audience not decided (OD-05) |
| Google Play Data safety | **INSUFFICIENT EVIDENCE** | Preliminary worksheet only; needs production build + runtime capture |
| Privacy Policy facts for W07 | **CONDITIONALLY READY** | Facts matrix complete for current design; entity, contacts, retention, ads, audience are owner items |
| Terms & Support KB facts | **CONDITIONALLY READY** | Same dependencies |
| Public website gameplay claims | **CONDITIONALLY READY** | All six features supported by the working tree; partly uncommitted, runtime unverified |
| Future iOS | **NOT READY** (out of scope) | No deletion, no Apple token revocation |

**Immediate owner action (P0):** revoke the three GitHub tokens listed in §Q (fingerprints only), then decide how to remove them from files and history. This audit changed nothing.

**Top decisions before W07 text:** OD-02 ads in v1 (recommend **no**), OD-04 deletion model (recommend **Option A**), OD-05 target audience (recommend **Scenario A**), OD-06 Remove Ads (recommend remove), OD-09 Auto Backup.

---

## B. Scope, method and limits

- **Read:** 50 of the game's C# scripts (all account, service, manager, purchase, settings code and the main views and dialogs; pure gameplay helpers such as enums, tiles and hint data types were not staged), embedded `com.zillneuron.ads`, cached `com.zillneuron.inapppurchase` and `utilities`, project settings, package manifest and lock, Android templates and GPGS manifest, Resources and Settings assets, the single scene (component identification), the context pack `Claude outputs\MoveBlocksToMatch-claude-context.zip`, `CLAUDE.md`, `AGENTS.md`, `PLATFORM-SIGN-IN.md`, the website `game.json` and `permanent-routes.json` (read-only), and the RC APK `Builds\Android\Blockmates-RC-audit.apk` (merged manifest, permissions, certificate, embedded config and string scan — parsed offline, not installed or run).
- **Official sources:** 21 pages, see `17`. Where only search snippets were read this is stated.
- **Not done (by design):** runtime behaviour, network capture, Unity Dashboard / Play Console / LevelPlay dashboard settings, real player data, legal review. These are covered by `16-Runtime-Verification-Plan.md`.
- **Baseline caveat:** the working tree differs substantially from HEAD (§C). Findings describe the working tree as of the audit.

---

## C. Environment and Git baseline

| Item | Before audit | After audit |
|---|---|---|
| Unity | 6000.6.3f1, URP 17.6, single scene `Assets/Scenes/SampleScene.unity` | unchanged |
| Branch / HEAD | `main` → `cf232c9cd5b0cb2f0489aaa350aa3f305aa1ceee` ("Some optimizations have been implemented.") | unchanged (`refs/heads/main` same SHA, mtime unchanged) |
| origin/main | `cf232c9…` (in sync; refs mtime 2026-11-27T23:31Z) | unchanged |
| `.git/index` | v2, 1 478 entries, 186 540 bytes, mtime 2026-11-29T18:54:45Z | unchanged (same size and mtime) |
| Remote | `https://<REDACTED>@github.com/Zillneuron-Games/MoveBlocksToMatch.git` (token in local config) | unchanged |
| Codex checkpoints | `refs/codex/turn-diffs/checkpoints/*` exist | unchanged |
| Shell on device | Not available (device bridge lists/reads/writes files only), so Git status was derived by hashing staged files against the index (CRLF-normalised) | — |

**Working-tree state (VERIFIED by blob hashing of the files read):**
- **Modified vs index (content):** 28 tracked files, including `AccountService.cs`, `SignInService.cs`, `DataStoreService.cs`, `DataSyncService.cs`, `ProgressRules.cs`, `SettingsData.cs`, `InventoryData.cs`, the three `*CloudSnapshot.cs`, `PurchaseManager.cs`, `GameplayManager.cs`, `InputManager.cs`, `LocalizationManager.cs`, `SettingsManager.cs`, `AGame.cs`, `LevelStartData.cs`, `ABlock.cs`, `BlockMotionGroup.cs`, `LevelPanel.cs`, `LoadingView.cs`, `GameplayView.cs`, `MainMenuView.cs`, `LevelsView.cs`, `SettingsDialog.cs`, `ResultDialog.cs`, `GlobalSettings.cs`, `SampleScene.unity`.
- **Untracked (seen):** `Assets/Tests/**` (editor test suites incl. account and monetization tests), `Assets/Scripts/AssemblyInfo.cs`, `IAccountIdentity.cs`, `IPlayerCloudStore.cs`, `CloudWriteConflictException.cs`, `build/outputs/logs/unity---stop-build.log`.
- **Unchanged (hash-equal):** 54 files incl. `Packages/manifest.json`, `packages-lock.json`, `ProjectSettings/*` read, `PlatformSignIn` docs, ads package sources (line endings only).
- `SampleScene.unity` was modified at **2026-12-01T20:37Z** (≈1 h before this audit) — likely an open Unity Editor. Not touched by the audit.
- Untracked/ignored build outputs present: `Builds/Android/Blockmates-RC-audit.apk` (2026-11-30T06:29Z) and `MoveBlocksToMatch-verified.apk`.

### C.2 After-audit check
See the closing section *Git status after delivery* (appended after files were written).

---

## D. DEV/PROD separation matrix

| Dimension | DEV | PROD | Status |
|---|---|---|---|
| Application ID | `com.DefaultCompany.MoveBlocksToMatch` | Not defined | VERIFIED (placeholder) |
| Company / product name | DefaultCompany / MoveBlocksToMatch | Not defined | VERIFIED |
| Version | 0.1 / code 1 | — | VERIFIED |
| Signing | RC APK signed with *Android Debug* certificate (v2 scheme) | Release key / Play App Signing not configured in project | VERIFIED |
| Unity Services environment | APK says `production`; project setting empty/zero ID | Same single environment | VERIFIED — no separation (PRIV-013) |
| Unity project / org IDs | present (redacted: `c80d…`, `hayk…`) | same | VERIFIED |
| GPGS App ID / Web client ID | empty | empty | VERIFIED (not configured) |
| Unity Auth provider secret | in Unity Dashboard per `PLATFORM-SIGN-IN.md` | — | CONDITIONAL (not checked) |
| IAP product IDs | `com.unity.*` placeholders | — | VERIFIED |
| Ads app key / ad units | Editor mock keys; device asset missing | — | VERIFIED |
| IAP store | Fake store forced in Editor; Google Play on device | Google Play | VERIFIED |
| Development build flag | RC APK `boot.config` has no player-connection/debug flags; manifest not debuggable | — | VERIFIED |
| Scripting backend | IL2CPP (`libil2cpp.so`), arm64-v8a, minSdk 26, targetSdk 36 | — | VERIFIED (APK) |

---

## E. SDK inventory (summary — full table in `01`)

Unity Services Core 1.18.0 · Unity Authentication 3.8.0 (Player Accounts bundled, unused) · Cloud Save 3.4.0 · Unity IAP 5.4.3 · LevelPlay 9.5.1 (Android 9.5.0) · Google Play Games v2 22.1.0 + Unity plugin 2.1.0 · play-services-ads-identifier 18.1.0 · play-services-nearby 18.5.0 (unused) · Google Play Billing 9.0.x · Google datatransport · Sign in with Apple 1.4.4 (iOS) · ZillNeuron packages (ads, inapppurchase, utilities, uilayout, web-unused). Unity Analytics, legacy Unity Ads, Crash and Performance Reporting are **disabled** in `UnityConnectSettings.asset`; no analytics package is installed.

---

## F. Startup and initialisation sequence (VERIFIED unless noted; diagram 1 in `03`)

1. Android content providers load at process start: Play Games (`PlayGamesInitProvider`), LevelPlay lifecycle providers, AndroidX startup. Google documents that PGS v2 signs in automatically at launch (SDK-DOCUMENTED); whether LevelPlay providers contact the network before `LevelPlay.Init` is UNKNOWN.
2. Scene `Awake`: `InAppPurchaseService` (scene object) → `UnityPurchasing.Initialize` **for every player**, before any shop interaction.
3. `LoadingView.InitializeServices` (now wrapped in try/catch) → `AccountService.InitializeAsync`: loads static levels and the last local profile.
4. Only if the last profile is a signed-in account: `UnityServices.InitializeAsync` + cached-session resume + `SyncAsync`, bounded by a startup wait. **Guests never initialise Unity Services.**
5. Welcome (first run) or Main Menu after localisation loads from `StreamingAssets` (local `jar:` read, not network).
6. Ads: never initialised at startup; only on the first *Watch* tap (fails on device today).

---

## G. Authentication (full detail in `04`)

| Path | Status |
|---|---|
| Guest | VERIFIED — local only |
| Google Play Games → Unity Authentication | VERIFIED code; **CONDITIONAL** — not configured (empty IDs), throws on device |
| Sign in with Apple → Unity Authentication | VERIFIED code; NOT APPLICABLE (Android release) |
| Unity anonymous sign-in | Used only to resume a cached session, never to create accounts — VERIFIED |
| Unity Player Accounts | NOT FOUND (usage); package initializer registered |
| Sign Out | Keeps account data on device and in cloud — VERIFIED |
| Deletion | NOT FOUND |

Google's current PGS guidance distinguishes platform authentication from the in-game account and says PGS should not be the primary in-game account system; Blockmates uses PGS as its only Android account path (PRIV-011, OD-10).

---

## H. Local storage and Cloud Save (full key list in `04 §4`)

- PlayerPrefs per-player JSON slots (`level_data_`, `settings_data_`, `inventory_data_` + `<playerId>`), global flags, global `hint_purchase_<transactionId>` markers, `_corrupt_backup` copies.
- Cloud Save player keys `level_data`, `settings_data`, `inventory_data` (signed-in only), write-locked, verified after upload.
- Android Auto Backup not disabled → PlayerPrefs may be copied to the user's Google Drive (PRIV-010).
- No file storage, no `persistentDataPath` writes, no databases found in game code.

---

## I. Advertising and consent (full detail in `05`)

Interstitial-based *Watch → 3 hints* item via LevelPlay; no rewarded format; banners unused. Production ads configuration missing; no CMP and no LevelPlay privacy API calls; `AD_ID` permission present. *Remove Ads* sold without entitlement. **NOT READY.**

---

## J. In-app purchases (full detail in `06`)

Three consumable hint packs + one non-consumable *Remove Ads*; Google Play Billing via Unity IAP 5.4.3 initialised at app start; local grant with transaction-ID de-duplication; no receipt validation; Android restore not supported; unsolicited purchases crash in the runner; guest hints are dropped when signing in to an existing account. **NOT READY.**

---

## K. Analytics and telemetry

| Source | Status |
|---|---|
| ZillNeuron analytics | NOT FOUND (no package, no custom events, no upload of logs) |
| Unity Analytics / Crash / Performance Reporting | Disabled in settings — VERIFIED |
| Unity IAP 5.4+ | Collects purchase data, identifiers, device info, country (SDK-DOCUMENTED); "insights" analytics host string present in binary |
| Google Play Games SDK | Analytics + diagnostics (SDK-DOCUMENTED) |
| Google datatransport (CCT) | Present in manifest; content UNKNOWN |
| LevelPlay | Only if initialised (CONDITIONAL) |
| Unity Services Core telemetry | UNKNOWN |

---

## L. Network destinations

Static evidence only (hostnames found as strings in the RC APK; **contact not verified**): Unity — `player-auth.services.api.unity.com`, `services.api.unity.com`, `social.services.api.unity.com`, `player-account.unity.com`, `player-login.unity.com`, `prd.insights.analytics.unity3d.com`, plus staging variants (`cloud-save-stg`, `iap-stg`, `webshop-stg`, `staging.services…`); LevelPlay/ironSource — `i-sdk`, `o-sdk`, `o-ext`, `o-crash` `.mediation.unity3d.com`, `www.supersonicads.com`; Google — `www.googleapis.com`, `pagead2.googlesyndication.com`. Production Cloud Save host is SDK-DOCUMENTED, not seen as a whole string. Google Play Billing uses IPC to the Play Store app. Runtime attribution is required (`16` NET-01…03). The game's own code makes **no** direct HTTP requests (`UnityWebRequest` is used only to read local StreamingAssets on Android).

---

## M. Android permissions (merged manifest of the RC APK — VERIFIED)

| Permission | Origin (likely) | Needed? |
|---|---|---|
| `android.permission.INTERNET`, `ACCESS_NETWORK_STATE` | Unity / SDKs | Yes |
| `com.android.vending.BILLING` | Google Play Billing | Yes (IAP) |
| `com.google.android.gms.permission.AD_ID` | play-services-ads-identifier / LevelPlay | Only if ads ship |
| `android.permission.ACCESS_ADSERVICES_ATTRIBUTION` | Ad SDK dependency | Only if ads ship |
| `<package>.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | AndroidX (app-private) | Internal |

No location, camera, microphone, contacts, storage, notifications or phone permissions. `allowBackup`, `dataExtractionRules`, `usesCleartextTraffic`, `networkSecurityConfig` not set. Notable components: `TestSuiteActivity` (LevelPlay), `WakeUpService` (Nearby exposure notification), `InlineStoreActivity`, PGS resolution activities.

---

## N. Future iOS

See `10`. Code paths exist (Sign in with Apple, Apple restore, LevelPlay pod). Missing: in-app deletion, Apple token revocation, ATT decision, privacy manifests review. **Out of scope / NOT READY.**

---

## O. Personal data, account deletion and privacy requests

- **Inventory:** 18 rows in `02` (17 data elements + one NOT FOUND row). The game itself handles only a pseudonymous Unity Player ID, gameplay progress, settings, hint balance and local transaction IDs; everything else is collected by SDK providers.
- **Account deletion:** required (accounts are created in-app); **not implemented**; options A/B/C in `07` — recommend **A**.
- **Privacy requests (access/export/correction):** no tooling. Unity Authentication supports access via SDK/Admin API, Cloud Save via REST API (SDK-DOCUMENTED); Unity IAP requests go through Unity's support form. A manual operator procedure and identification method must be defined (OD-04, OD-12).

---

## P. Children's privacy

Scenarios A (not for children) / B (mixed) / C (children) with consequences in `05 §C`. No age screen or child-directed logic exists. Unity's Cloud Save and IAP privacy pages require verified parental consent where the law requires it before child data is submitted. **INSUFFICIENT EVIDENCE** until OD-05.

---

## Q. Security and secrets (values never reproduced)

| # | Location | Type | Fingerprint (SHA-256 of token, first 10 hex) | Committed? |
|---|---|---|---|---|
| 1 | `Packages/manifest.json` line 19 (`com.zillneuron.uilayout` URL userinfo) | GitHub classic PAT (`ghp_`, 40 chars) | `973b416342` | **Yes** — tracked, identical to HEAD = origin/main |
| 2 | `Packages/manifest.json` line 20 (`com.zillneuron.utilities`) and `Packages/packages-lock.json` line 329 | GitHub classic PAT | `4aebe7f3bc` | **Yes** |
| 3 | `.git/config` lines 9 and 11 (remote `url`, `pushurl`) | GitHub classic PAT | `55c25aad9b` | No (local config) |

**Recommended owner actions (not performed):** revoke all three on GitHub now; check the GitHub security log for unexpected use; switch UPM Git dependencies and the remote to credential-free authentication (SSH key or a credential manager); then remove the tokens from `manifest.json`/`packages-lock.json` in a normal commit and decide separately whether to rewrite history (OD-01). Repository visibility was not checked.

Other checks: no API keys, keystore passwords or Unity secrets found in the files read; `AndroidKeystoreName` empty; Unity project/org IDs are identifiers, not secrets (redacted anyway); no `PlayerId` or tokens written to logs in game code (grep).

---

## R. Unity-to-website URL mapping

| In-game element (`SettingsDialog`) | Handler today | Target permanent route (registered in `content/settings/permanent-routes.json`) | Website state |
|---|---|---|---|
| Privacy Policy | empty | `/games/blockmates/privacy` | placeholder |
| Terms (`TermsAndConditions`) | empty | `/games/blockmates/terms` | placeholder |
| Help | empty | `/games/blockmates/support` | placeholder |
| Contact Us | empty | `/games/blockmates/support` (no verified e-mail; `/contact` shows "being set up") | placeholder / not operational |
| About Us | empty | `/games/blockmates` or `/about` (owner choice) | live (unapproved copy) |
| *(new)* Delete account | does not exist | in-app flow (Option A) + `/games/blockmates/delete-account` | placeholder |
| Notification | empty | none (feature not built) | — |

Production domain is not confirmed in the project; links must use the final domain (OD-12).

---

## S. Store declarations

- **Google Play Data safety:** `08-Google-Play-Data-Safety.csv` — **PRELIMINARY — SUBJECT TO PRODUCTION CONFIGURATION AND FINAL VERIFICATION**, two scenarios (no ads / with LevelPlay).
- **Other Play declarations (incl. app-ads.txt):** `09`.
- **Apple privacy:** `10`.

---

## T. Reassessment of previous release findings

| Previous item (source) | Now | Status |
|---|---|---|
| Hints crash on mobile/triple levels (DEVELOPMENT_STATUS #1) | `GetBoardState` sizes pawns as colored + mobiles and indexes from the coloured count | VERIFIED fixed in working tree (uncommitted) |
| Missing `Resources/AdsSettings` (#2) | Still missing | VERIFIED open → PRIV-005 |
| Unsolicited purchase NRE in IAP runner (#3) | Still present (cached package) | VERIFIED open → PRIV-007 |
| Shop crash when IAP not initialised (#4) | `PurchaseManager.GetProducts` returns empty list if not initialised | VERIFIED fixed (uncommitted) |
| `LoadingView` without try/catch (#5) | Wrapped, shows startup error | VERIFIED fixed (uncommitted) |
| "From ads" grants nothing | Now grants on Closed after Opened | VERIFIED changed (uncommitted) |
| No receipt validation / global markers (#11) | Unchanged | VERIFIED open |
| Inventory last-writer-wins (#12) | Unchanged | VERIFIED open |
| Credentials in package URLs (#14) | Unchanged; also in `.git/config` | VERIFIED open → P0 |
| W06 "Operations: legal, support, account deletion, mailbox" not verified | Confirmed outstanding | VERIFIED |
| W01 questions "which sign-in methods, Cloud Save content, ad networks, analytics" | Answered in this audit (§E–K) | VERIFIED / CONDITIONAL |

---

## U. Verification of public gameplay claims (website `content/games/blockmates/game.json`)

| Claim | Code evidence | Status |
|---|---|---|
| Hero / tagline "One move. Every block." and gameplay paragraph (all blocks move together; each to its own colour target; obstacles and board shape) | `AGame.MoveX` slide-until-blocked over all movable blocks; inscription/target colour pairs; mobile and static obstacles; 7×5 board | VERIFIED (static) |
| 1. Move every block together | as above | VERIFIED |
| 2. Match every color | win check: every inscription on its matching target | VERIFIED |
| 3. Plan around obstacles | `MobileBlock` (pushable) and `StaticBlock` obstacles in level data | VERIFIED |
| 4. Improve your solutions — "Replay a level and look for a shorter route than your best" | Level select replays any unlocked level; Result dialog *Restart*; `BestAttempt` keeps the lowest step count | VERIFIED |
| 5. Earn stars — "fewer steps, more stars" | `ProgressRules.GetStars` (3 stars at or below minimum; 2 within 25 %) | VERIFIED |
| 6. Get a hint — "points you toward the next move" | A* `Hint.GetAStarHint` → arrow; costs 1 hint | **CONDITIONAL** — crash fix uncommitted; runtime unverified |
| Shop/monetisation not claimed on the website | — | consistent |

**Verdict: CONDITIONALLY READY** — re-verify on the committed release build (`16` GP-01…06).

---

## V. Findings, roadmap, decisions, runtime plan, sources, handoff

### V.1 Findings register — `14-Findings-and-Remediation.csv` (21 findings)
P0: PRIV-001 · P1: PRIV-002 … PRIV-009 · P2: PRIV-010 … PRIV-017 · P3: PRIV-018 … PRIV-021.

### V.2 Remediation roadmap (categories)
| Cat. | Meaning | Items (in order) |
|---|---|---|
| **A** | Immediate security | Revoke 3 PATs; credential-free package access (PRIV-001) |
| **B** | Unity code changes (after approval, not W07 web work) | Account deletion Option A; wire legal links; remove or finish ads + Remove Ads; IAP runner fix and purchase ledger; local data cleanup; backup rule (PRIV-002/003/005/006/007/010/014/015) |
| **C** | Configuration / consoles | Production IDs, signing, GPGS + Unity Auth provider, product IDs, development environment, ads removal or LevelPlay + CMP config (PRIV-004/008/011/013) |
| **D** | Website & legal content (W07) | Privacy, Terms, Support/FAQ, Delete-account page from `11`–`13`, `07 §5`; app-ads.txt only if ads (PRIV-003/016) |
| **E** | Operations | Deletion request procedure, identification, support triage, mailbox (W09), commit baseline, doc updates (PRIV-017/020) |
| **F** | Verification | Runtime plan `16`; final Data safety; claim re-check (PRIV-018/021) |

### V.3 Owner decisions — `15` (OD-01 … OD-16)
### V.4 Runtime verification — `16`
### V.5 Official sources — `17`
### V.6 W07 handoff — `18`

---

## Git status after delivery

Checked on the device after the 19 files were written (no shell available; derived from Git metadata, file listings and hashes):

| Check | Result |
|---|---|
| `HEAD` / `refs/heads/main` / `refs/remotes/origin/main` | All `cf232c9cd5b0cb2f0489aaa350aa3f305aa1ceee`; mtimes unchanged from the baseline — **no commit, reset or push** |
| `.git/index` | 186 540 bytes, mtime 2026-11-29T18:54:45Z — **unchanged** (nothing staged by the audit) |
| `.git/config`, `HEAD`, `packed-refs`, `COMMIT_EDITMSG` | mtimes unchanged |
| `.git/FETCH_HEAD` | mtime changed to **2026-12-01T21:40:37Z** during the audit window, content still `cf232c9…`. The audit has no shell and ran no Git command; a `sourcetreeconfig.json` exists in `.git`, so this is most likely a background fetch by a Git client on the PC (not verified). No ref moved. |
| Tracked files read by the audit | Not modified by the audit (`manifest.json`, `packages-lock.json`, `SampleScene.unity` mtimes identical to baseline) |
| New files | `Claude outputs/BM-PRIVACY-01/` (19 files, sizes and SHA-256 verified against the delivered copies). `Claude outputs/` is **not** git-ignored (the context zip in it is tracked), so these will appear as **untracked** in `git status`. Pre-existing modified/untracked files listed in §C are unchanged by the audit. |

Expected `git status` (owner may confirm in Command Prompt with `git status --short`): the same modified/untracked set as in §C, plus `?? "Claude outputs/BM-PRIVACY-01/"`. Nothing was committed or pushed. Do not commit these reports to a public location; the files contain no secret values, only fingerprints.
