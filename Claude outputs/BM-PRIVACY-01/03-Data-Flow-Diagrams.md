# BM-PRIVACY-01 — 03 Data Flow Diagrams

Audit date: 2026-12-02 · Basis: working tree of `MoveBlocksToMatch` (uncommitted changes included, see report §C) and the RC APK `Builds/Android/Blockmates-RC-audit.apk` (built 2026-11-30). Static analysis only: no diagram below was observed at runtime.

Legend: solid arrow = verified in code; dashed arrow = documented by the SDK provider or not verified at runtime.

---

## 1. Startup and initialization

```mermaid
sequenceDiagram
    autonumber
    participant OS as Android
    participant Scene as SampleScene (Awake)
    participant IAP as InAppPurchaseService
    participant GPGS as Play Games SDK
    participant LV as LoadingView
    participant AS as AccountService
    participant PP as PlayerPrefs
    participant UGS as Unity Auth / Cloud Save
    OS-->>GPGS: PlayGamesInitProvider (automatic platform sign-in, per Google docs)
    OS-->>OS: LevelPlay lifecycle content providers load (network use UNKNOWN)
    Scene->>IAP: Awake → UnityPurchasing.Initialize (every player, catalog of 4 products)
    IAP-->>IAP: Google Play Billing connection, Unity IAP 5.4+ telemetry (SDK-DOCUMENTED)
    LV->>AS: InitializeAsync()
    AS->>PP: read account_lastId / account_wasGuest / slot JSON
    alt linked account (wasGuest = 0)
        AS->>UGS: UnityServices.InitializeAsync + resume cached session (CreateAccount = false)
        AS->>UGS: SyncAsync (bounded by StartupCloudWaitSeconds)
    else guest or first run
        Note over AS,UGS: Unity Services are not initialised
    end
    LV->>LV: Welcome (first run) or Main Menu
```

## 2. Guest play (local only)

```mermaid
flowchart LR
    W[WelcomeView: Play as Guest] --> AS[AccountService.PlayAsGuestAsync]
    AS --> S[Slot 'offline_guest_local_only']
    S --> PP[(PlayerPrefs: level_data_/settings_data_/inventory_data_ + flags)]
    PP -. Android Auto Backup (allowBackup default) .-> GD[(User's Google Drive backup)]
    AS -.-x UGS[Unity Services: not contacted]
```

## 3. Sign-in / registration (Android)

```mermaid
sequenceDiagram
    autonumber
    participant P as Player
    participant App as SignInService
    participant G as Play Games SDK / Google
    participant UA as Unity Authentication
    participant CS as Cloud Save
    P->>App: Sign In (Welcome or Settings)
    App->>App: PlayGamesSettings.WebClientId required (EMPTY in project → throws 'not configured')
    App->>G: ManuallyAuthenticate (if not already authenticated)
    App->>G: RequestServerSideAccess → one-time server auth code
    App->>UA: SignInWithGooglePlayGamesAsync(code, CreateAccount=false)
    alt account not found
        App->>G: new auth code
        App->>UA: SignInWithGooglePlayGamesAsync(code, CreateAccount=true) → NEW Unity player
        Note over App: guest settings + inventory + levels transferred to the new account slot
    else returning account
        App->>CS: download level_data, settings_data, inventory_data
        Note over App: merge cloud + local + guest levels
    end
    App->>CS: SyncAsync (upload with write locks, verify)
    App->>App: delete guest slot on device
```

## 4. Cloud synchronisation cycle

```mermaid
flowchart TD
    T[Triggers: startup (linked), after login, before logout, after hint purchase, OnApplicationPause] --> L{Cloud identity selected & pending?}
    L -- no --> E[Stop]
    L -- yes --> D1[Download level_data] --> M1[Merge monotonic] --> U1[Upload if different, write lock]
    U1 --> D2[Download settings_data] --> M2[Merge newest timestamp per field] --> U2[Upload]
    U2 --> D3[Download inventory_data] --> M3[Merge last-writer-wins] --> U3[Upload]
    U3 --> V[Re-download all three and verify] --> C{Local changed meanwhile?}
    C -- yes --> R[Retry up to CloudReconciliationLimit = 4]
    C -- no --> OK[Clear account_pending_{id}]
```

## 5. Sign-out

```mermaid
flowchart LR
    SO[Settings: Sign Out] --> S1[Sync pending changes if possible]
    S1 --> S2[Delete old guest slot, open fresh guest slot]
    S2 --> S3[SignInService.SignOut: clear Unity credentials]
    S3 --> K[(Account slot JSON, flags and next-level pointer REMAIN on device)]
    S3 --> C[(Cloud Save records and Unity player REMAIN on Unity servers)]
```

## 6. In-app purchase (hint pack)

```mermaid
sequenceDiagram
    autonumber
    participant P as Player
    participant Shop as ShopDialog / PurchaseManager
    participant IAP as Unity IAP → Google Play Billing
    participant U as Unity IAP service
    participant AS as AccountService
    P->>Shop: Buy (product in GlobalSettings catalog)
    Shop->>AS: TryBeginHintPurchase (blocks account switch)
    Shop->>IAP: InitiatePurchase
    IAP-->>U: purchase/transaction data, identifiers, country (SDK-DOCUMENTED)
    IAP->>Shop: ProcessPurchase → callback(Succeeded, transactionId)
    Shop->>AS: GrantPurchasedHints(amount, txId)
    AS->>AS: PlayerPrefs hint_purchase_{txId} = 1 (global marker) + inventory += amount
    AS-->>AS: SyncAsync (signed-in only)
    IAP->>IAP: return Complete (consume/acknowledge)
    Note over IAP: Purchase without in-session request → null dereference in runner → not completed (PRIV-007)
```

## 7. Ad reward ("Watch" item) — current state

```mermaid
flowchart LR
    W[Shop slot 0: Watch → 3 hints] --> PM[PurchaseManager.GetFromAds]
    PM --> AD[AdsService.Instance, lazy]
    AD --> AS0{Resources/AdsSettings exists?}
    AS0 -- no (current project) --> X[TypeInitializationException on device, Editor uses mock keys]
    AS0 -- yes (future) --> LP[LevelPlay.Init with appKey, no consent signals set] -.-> NET[(LevelPlay + mediated networks: device/ad ID, approx. location, interactions)]
    LP --> I[Interstitial Closed → AccountService.AddHints 3]
```

## 8. Account deletion — proposed Option A (NOT implemented)

```mermaid
sequenceDiagram
    autonumber
    participant P as Player
    participant App as Blockmates (Settings)
    participant CS as Cloud Save
    participant UA as Unity Authentication
    participant Web as zillneuron.com/games/blockmates/delete-account
    participant Ops as Operator (manual)
    P->>App: Delete account (signed in, confirm twice)
    App->>CS: delete level_data, settings_data, inventory_data
    App->>UA: DeleteAccountAsync
    App->>App: remove account slot, flags, next-level pointer, purchase markers?, corrupt backups
    App->>P: confirmation + note on Google Play / Google Drive data outside our control
    P->>Web: (no app available) deletion request
    Web->>Ops: request with identifier (method TBD: OD-04)
    Ops->>CS: Admin API / Dashboard delete player data
    Ops->>UA: Admin API / Dashboard delete player
```
