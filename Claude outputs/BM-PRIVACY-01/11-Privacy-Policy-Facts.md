# BM-PRIVACY-01 — 11 Privacy Policy Facts Matrix (input for W07, not policy text)

Audit date: 2026-12-02. This matrix lists **facts** the Blockmates Privacy Policy must reflect, with their evidence status, and the gaps the owner must fill. It is not legal text and does not invent entity details, legal bases, retention periods, contacts or response times.

Status key: VERIFIED · CONDITIONAL · SDK-DOCUMENTED · NOT FOUND · UNKNOWN · PLANNED · NOT APPLICABLE · **OWNER** (decision/fact required).

## 1. Who

| Fact | Value | Status |
|---|---|---|
| Developer / brand | ZillNeuron (brand) | VERIFIED (website) |
| Legal entity name, registration number, address | — | **OWNER** — planned US company, registration not before January 2027; must not be presented as registered |
| Contact for privacy requests | — | **OWNER** (mailbox W09) |
| DPO / EU or UK representative | — | **OWNER / counsel** — do not invent |
| Game name | Blockmates: Logic Puzzle | VERIFIED (website content) |

## 2. What is collected (by category)

| # | Data | Source | Purpose | Shared with / processor | Status |
|---|---|---|---|---|---|
| 1 | Game progress, settings, hint balance on the device | Game | Play the game | Not transmitted for guests | VERIFIED |
| 2 | Same data in the cloud for signed-in players | Game → Unity Cloud Save | Save and sync across devices | Unity Technologies (processor per Unity docs) | VERIFIED / SDK-DOCUMENTED |
| 3 | Unity player ID and link to Google Play Games or Apple identity | Unity Authentication | Account identity | Unity; Google / Apple as sign-in providers | VERIFIED / SDK-DOCUMENTED |
| 4 | Google Play Games profile data, SDK analytics & diagnostics | Google Play Games SDK | Platform sign-in | Google | SDK-DOCUMENTED |
| 5 | Purchase records (transaction IDs locally), purchase/transaction data, device & installation IDs, device info, country | Game; Unity IAP 5.4+ | Deliver purchases; IAP service; revenue reporting | Unity; Google Play (payments) | VERIFIED / SDK-DOCUMENTED |
| 6 | Advertising ID, approximate location, ad interactions, diagnostics | LevelPlay + networks | Advertising | Unity/ironSource and ad networks | CONDITIONAL on OD-02 |
| 7 | Device backups of game data | Android Auto Backup | Device restore | Google (user's Drive) | VERIFIED (not disabled) / OD-09 |
| 8 | Name, e-mail, phone, contacts, photos, microphone, camera, precise location | — | — | — | NOT FOUND |
| 9 | Analytics/crash reporting by ZillNeuron | — | — | Unity Analytics/Crash Reporting disabled; no analytics package | NOT FOUND |

## 3. Choices and rights to describe
- Play as guest without any account (VERIFIED).
- Sign out (VERIFIED) — explain that data stays on device and in the cloud.
- Delete account — **PLANNED** (must exist before release, 07).
- Ads consent / opt-out — **PLANNED / CONDITIONAL** (05).
- Access/export requests — no tooling; manual via Unity tools (SDK-DOCUMENTED) — process **OWNER**.

## 4. Retention, transfers, security
- Retention periods: **OWNER** (Unity retains until the developer deletes — SDK-DOCUMENTED).
- International transfers / storage locations: **UNKNOWN** — do not state locations.
- Security: encryption in transit stated by SDK providers (SDK-DOCUMENTED); no claim beyond that.

## 5. Children
Depends on Scenario A/B/C (05 §C, OD-05). No age screen exists (VERIFIED).

## 6. Links the policy must sit behind
In-app Settings → Privacy Policy (handler empty today); Play Console privacy-policy field; website `/games/blockmates/privacy`.

## 7. Third-party policies to reference (URLs to be re-checked at drafting time)
Unity game player privacy policy (`https://unity.com/legal/game-player-and-app-user-privacy-policy` per Unity IAP docs); Google privacy policy; LevelPlay/ironSource privacy policy (if ads ship).
