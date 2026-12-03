# BM-PRIVACY-01 — 05 Advertising, Consent and Children's Privacy

Audit date: 2026-12-02 · No ad SDK was initialised and no consent configuration was changed during this audit.

## A. Advertising — what exists

| Item | State | Evidence status |
|---|---|---|
| Mediation SDK | Unity LevelPlay package 9.5.1 (Android `mediation-sdk` 9.5.0, iOS pod 9.5.0.0) | VERIFIED |
| Wrapper | Embedded `com.zillneuron.ads` → `AdsService` (banner + interstitial; **no rewarded format**) | VERIFIED |
| Formats used by the game | Interstitial only, through the shop slot-0 item *"Watch" → "{0} hints"* (`fromAdsProductsCount: 3`) | VERIFIED |
| Reward | `PurchaseManager.GetFromAdsHandler` grants hints when an interstitial reports `Opened` then `Closed` (working tree; HEAD documentation says nothing was granted) | VERIFIED (static) |
| Banners | Code present; `InitializeSettings` / `RequestAds` / `ShowBanner` never called by the game | VERIFIED |
| Initialisation | Lazy: first access to `AdsService.Instance` → `LevelPlay.Init(appKey)` | VERIFIED |
| Production configuration | `Resources/AdsSettings` asset **does not exist** → static constructor throws on device before `LevelPlay.Init`; Editor uses mock IDs `editor*` | VERIFIED (static) |
| Ad-network adapters | Only the base `mediation-sdk` is resolved; no extra adapter dependencies found. Networks actually enabled are a Unity LevelPlay dashboard setting | VERIFIED (project) / UNKNOWN (dashboard) |
| Android manifest effects (RC APK) | `com.google.android.gms.permission.AD_ID`, `ACCESS_ADSERVICES_ATTRIBUTION`, ironSource activities incl. `TestSuiteActivity`, two lifecycle content providers that load at app start | VERIFIED |
| Remove Ads | Product `com.unity.RemoveAds` (NonConsumable) sold with no entitlement; there are no forced ads to remove | VERIFIED (PRIV-006) |

**Conclusion:** advertising is *integrated but not operational*. The RC build does not represent what a production build with ads would collect.

## B. Consent and regulatory signalling

| Mechanism | Found? | Notes |
|---|---|---|
| CMP / Google UMP / IAB TCF | NOT FOUND | LevelPlay docs: consent from Google UMP or CMPs supporting Google Additional Consent is passed automatically (SDK-DOCUMENTED) |
| `LevelPlayPrivacySettings.setGDPRConsent` (9.5.0+) / legacy `setConsent` | NOT FOUND | API exists in the shipped SDK (strings in IL2CPP metadata) |
| `do_not_sell` (US state laws) | NOT FOUND | Must be set before init per LevelPlay docs |
| `is_child_directed`, `is_deviceid_optout` | NOT FOUND | Must be set before init |
| Unity Consent API (for Unity IAP advertising identifiers) | NOT FOUND | Unity IAP collects ad identifiers only when ads consent is granted (SDK-DOCUMENTED) |
| Prominent disclosure dialogs | NOT FOUND | Not required by any permission currently requested (no sensitive permissions) |
| Privacy Policy link in app | Buttons exist; handlers empty (PRIV-003) | |

**Verdict (ads + consent): NOT READY.** If v1 ships without ads, remove LevelPlay, the `AD_ID` permission and `play-services-ads-identifier`, hide the *Watch* item and *Remove Ads*, and the consent gap closes for ads (Unity IAP still needs disclosure).

## C. Children's privacy — scenarios for the owner (OD-05)

No age screen, audience setting or child-directed logic exists. The puzzle's look and colour could appeal to children, so the decision should be explicit.

| | **Scenario A — Not designed for children** | **Scenario B — Mixed audience (children + older)** | **Scenario C — Primarily children** |
|---|---|---|---|
| Play *Target audience* | Only age groups ≥ 13 (exact bands: owner) | Includes under-13 groups | Under-13 groups only |
| Families policy | Not in scope, but Play may still flag unintentional appeal | Applies: neutral age screen; children must only receive ads from Families self-certified SDK versions | Applies fully: only Families self-certified ads SDKs, no personalised ads |
| Ads | Possible with GDPR/US consent signals | Child users: `is_child_directed=true`, no Advertising ID, self-certified SDKs only — LevelPlay certification status for 9.5.x UNKNOWN (must check Google's list) | Simplest: no ads |
| Accounts / Cloud Save / IAP | As designed | Unity's Cloud Save and IAP privacy pages require verified parental consent where the law requires it before child data is submitted (SDK-DOCUMENTED) | Same as B, stricter; consider guest-only, no cloud, parental gate for purchases |
| Engineering cost | Lowest | Highest (age screen, branching SDK config) | Medium (remove ads/cloud) |
| Policy text impact | Standard | Child section + parental rights | Child-focused policy |

Audit note (not legal advice): Scenario A **without ads in v1** has the smallest compliance surface. Final choice and wording require the owner and, where needed, counsel.

## D. app-ads.txt

`C:\…\ZillNeuron\public\` contains only `brand\` and `games\`; no `app-ads.txt`. Needed only if ads ship: it must be at the root of the developer website listed on Google Play, with the lines supplied by the Unity/LevelPlay dashboard (PRIV-016). Do not create it with guessed content.
