# BM-PRIVACY-01 — 10 Apple Privacy Assessment (future iOS)

Audit date: 2026-12-02 · iOS is not in the current release scope. Status: **NOT READY / NOT APPLICABLE for the Android release.** No iOS build, Xcode project or App Store Connect data was examined (none in scope).

## What already exists for iOS
- `SignInService` iOS path: Sign in with Apple via `com.lupidan.apple-signin-unity` v1.4.4, `LoginOptions.None` (no name or e-mail requested) → `SignInWithAppleAsync`. VERIFIED.
- `AppleSignInBuild` post-process adds the Sign in with Apple capability (`Blockmates.entitlements`) for iOS builds. VERIFIED.
- Restore Purchases implemented for Apple (`RestoreTransactions`), result only logged. VERIFIED.
- LevelPlay iOS pod `IronSourceSDK 9.5.0.0` declared. VERIFIED.
- `iOSTargetOSVersionString: 15.0`; `appleDeveloperTeamID` empty; usage descriptions (camera, location, microphone) empty — consistent with no such access. VERIFIED.

## Gaps for a future iOS release
| Area | Requirement (source in 17) | Gap |
|---|---|---|
| Account deletion | App Store Review Guideline 5.1.1(v): in-app initiation; no e-mail/support-only flows for non-regulated apps | No deletion (PRIV-002) |
| Sign in with Apple deletion | Apple: revoke user tokens with the Sign in with Apple REST API | No server component (PRIV-019) |
| App Tracking Transparency | Apple's tracking permission rules (not re-checked against an official page in this audit) | No ATT prompt; decision tied to OD-02 |
| Privacy manifests / nutrition label | Third-party SDK privacy manifests (Unity lists an "Apple privacy manifest" page for IAP 5.4+) | Not examined (no iOS build) — UNKNOWN |
| App Privacy questionnaire | Must include SDK collection (LevelPlay publishes an Apple questionnaire; Unity IAP publishes a privacy manifest page) | To prepare with iOS milestone |
| Restore for non-consumables | Expected by App Review when non-consumables are sold | Restore only logs; Remove Ads has no entitlement |

## Preliminary App Privacy categories (if iOS mirrored Android, ads off)
Identifiers (User ID), Purchases (Purchase History), Usage Data / Gameplay content (progress via Cloud Save), Diagnostics (SDK-documented by Unity IAP) — all "linked to user", "not used for tracking". With ads on: add Device ID (third-party advertising, tracking) per LevelPlay's questionnaire. **PRELIMINARY — SUBJECT TO PRODUCTION CONFIGURATION AND FINAL VERIFICATION.**
