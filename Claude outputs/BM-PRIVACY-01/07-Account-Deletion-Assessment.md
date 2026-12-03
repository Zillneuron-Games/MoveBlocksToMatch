# BM-PRIVACY-01 — 07 Account Deletion Assessment (critical)

Audit date: 2026-12-02 · Read-only. No player account was created or deleted.

## 1. Is account deletion required?

**Yes, for the current design.** Blockmates creates Unity Authentication player accounts from inside the app (first Google Play Games sign-in calls `SignInWithGooglePlayGamesAsync` with `CreateAccount = true`; iOS equivalent with Apple). Google Play's account-deletion requirement applies when an app allows account creation, even if features are usable without an account: an in-app path **and** a web resource, entered in the Data safety form. For a future iOS release, App Store Review Guideline 5.1.1(v) requires in-app initiation, and Apple asks apps using Sign in with Apple to revoke tokens. (Sources in 17.)

## 2. Current state — VERIFIED gaps

| Required element | Today |
|---|---|
| In-app deletion | NOT FOUND. Settings has Sign In / Sign Out only |
| Web resource | `/games/blockmates/delete-account` exists on the website as a **placeholder** (not functional) |
| Delete Unity Authentication player | NOT FOUND (`DeleteAccountAsync` never called; no Admin API tooling) |
| Delete Cloud Save records (`level_data`, `settings_data`, `inventory_data`) | NOT FOUND |
| Delete local account data | Partial: guest slots only; account slots, flags, purchase markers and corrupt backups are never deleted |
| Identify a player who writes in from the web | No identifier is shown to the player (Unity Player ID not displayed; game does not store the Google Play Games player ID) |
| Deletion confirmation / processing record | None (no mailbox yet — W09) |

## 3. What a complete deletion must cover

| Data | Location | Method (SDK-DOCUMENTED unless noted) | Who |
|---|---|---|---|
| Cloud Save player records (3 keys) | Unity Cloud Save | Client: Cloud Save player data delete (SDK call to be confirmed against package 3.4.0 API) while signed in; Operator: Cloud Save REST/Admin API | App or operator |
| Unity Authentication player (incl. linked Google/Apple identity) | Unity Authentication | Client `AuthenticationService.Instance.DeleteAccountAsync()`; Operator: Dashboard Player Management or Admin API *Delete Player* | App or operator |
| Local account slot + flags + next-level pointer + corrupt backups (+ decide purchase markers) | Device PlayerPrefs | Code (exists partially: `DataStoreService.Delete`, `DeleteGuestSlot`) | App |
| Device backup copy | User's Google Drive (Auto Backup) | Not controllable by the app; disclose, or disable/limit backup (OD-09) | Player / owner decision |
| Unity IAP service data | Unity | No self-serve; request via Unity IAP support form (Unity docs) | Operator, if in scope |
| Google Play order history, Play Games profile | Google | Google account tools; explain in policy, not deleted by ZillNeuron | Player |
| Ad SDK data (if ads ship) | LevelPlay / networks | Provider mechanisms (LevelPlay states it offers deletion) | Owner to document |

Order matters: **delete Cloud Save data first, then the Authentication player** (Unity warns the Authentication deletion does not remove other services' data, and after it the player can no longer authenticate to delete its own records).

## 4. Options

| | **Option A — In-app self-service + web fallback (recommended)** | **Option B — Web request only, with in-app link** | **Option C — Remove accounts (guest-only)** |
|---|---|---|---|
| Player experience | Settings → *Delete account* (signed-in), double confirmation, immediate | Settings → link opens web page; request processed manually | No accounts; nothing to delete except local data |
| Google Play | Meets in-app + web requirement | Google allows an in-app link to the web resource as the in-app path | Account-deletion requirement no longer applies (only Data safety deletion questions) |
| Apple (future) | Meets 5.1.1(v) | Not acceptable without in-app initiation (non-regulated apps should not need e-mail/support flows) | Not applicable |
| Engineering | Moderate: Unity code + confirmation UI + local cleanup + error handling/offline retry | Low in app; high operationally (identify player, verify ownership, Admin API) | Remove sign-in, Cloud Save, PGS dependency |
| Operations | Web fallback still needs a manual process for players without the app | Fully manual; needs identity verification design | None |
| Data minimisation | Good | Same data as today | Best; loses cross-device sync |
| Main open question | How web-only requesters prove ownership | Same, for everyone | Product decision |

**Recommendation (for owner decision OD-04): Option A.** For the web fallback, the simplest verifiable path is to tell players to delete from inside the app (reinstall + sign in + delete) and, for those who cannot, to accept a request that includes a support code the app can display (e.g. a shortened Unity Player ID shown in Settings) — design to be decided in W07/W09, not implemented here.

## 5. Facts for the W07 delete-account page (only what is VERIFIED today)

- App and developer name: Blockmates: Logic Puzzle · ZillNeuron (legal entity name NOT available — planned US company, registration not before January 2027; do not present as registered).
- Account type: sign-in with Google Play Games (Android); Sign in with Apple (iOS, future).
- Data tied to an account: level progress, settings, hint balance (Cloud Save) and the Unity player record.
- Not tied to an account: guest data on the device.
- Retention periods, response times, contact address: **NOT DECIDED** — leave as owner placeholders (OD-14, OD-12).

## 6. Verdict

**NOT READY.** This is the main blocker for a Google Play release in the current design.
