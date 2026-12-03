# BM-PRIVACY-01 — 09 Google Play App Content Declarations (preliminary)

**PRELIMINARY — SUBJECT TO PRODUCTION CONFIGURATION AND FINAL VERIFICATION.** Nothing was entered in Play Console. Answers below are what the current working tree supports; each depends on owner decisions in 15.

| Declaration (Play Console → App content) | Current evidence | Preliminary answer | Depends on |
|---|---|---|---|
| **Privacy policy URL** | Permanent route `/games/blockmates/privacy` registered; page is a placeholder | Use `https://<production domain>/games/blockmates/privacy` once approved; must also be linked in-app (handler empty, PRIV-003) | W07 text, OD-12 |
| **App access** | Sign-in is optional; all gameplay works as guest | "All functionality is available without special access" — but reviewers need sign-in only to test account deletion; provide instructions if Option A | OD-04 |
| **Ads** | LevelPlay integrated; ads not operational; *Watch* item visible | If ads ship: **Yes**. If removed: **No** (and remove SDK + AD_ID) | OD-02 |
| **Content rating (IARC)** | Puzzle, no violence/chat/UGC found; in-app purchases present; no user-to-user interaction; no location sharing | Questionnaire to be completed by owner; answers should state digital purchases | — |
| **Target audience and content** | No age screen; appeal to children possible | Scenario A/B/C (05 §C) | OD-05 |
| **News app** | Not applicable | No | — |
| **Data safety** | See `08-Google-Play-Data-Safety.csv` | Not "no data collected" (Unity IAP, Cloud Save, Auth) | OD-02, runtime |
| **Account deletion (in Data safety)** | Not implemented | Must be "Yes" with functional web link before submission | OD-04 |
| **Advertising ID** | `com.google.android.gms.permission.AD_ID` present in RC APK | If ads ship: declare use for advertising/analytics; if not: remove permission and declare not used | OD-02 |
| **Government apps / Financial features / Health** | Not applicable | No | — |
| **Families / Designed for Families** | Not applicable unless Scenario B/C | — | OD-05 |
| **Permissions declarations** | Permissions: INTERNET, ACCESS_NETWORK_STATE, BILLING, AD_ID, ACCESS_ADSERVICES_ATTRIBUTION, app-private DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION | No sensitive/restricted permissions requiring a declaration form found | Production build |
| **Store listing contact details** | No verified e-mail (W09); no legal entity yet | Required by Play; owner action | OD-12 |
| **Developer website** | zillneuron.com (planned) | Needed for app-ads.txt if ads ship | OD-02 |

## app-ads.txt
Only if ads ship: host at the root of the developer website listed on Google Play, with lines from the Unity/LevelPlay dashboard (Unity documents the steps). Not present today (`public\` has only `brand\` and `games\`).

## Pre-submission checklist (Play-specific)
1. Production package name, release signing (RC APK is signed with the Android Debug certificate).
2. Privacy policy live and linked in app.
3. Account deletion in-app + web link functional.
4. Data safety reconciled with a runtime network capture of the production build (16).
5. Ads decision applied consistently (SDK, permission, Ads declaration, Data safety, app-ads.txt).
6. Target audience decided before policy text.
