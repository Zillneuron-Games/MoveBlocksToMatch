# BM-PRIVACY-01 — 13 Player Support Knowledge Base (fact base for W07 FAQs)

Audit date: 2026-12-02. Each answer is grounded in the current working tree. Items marked *conditional* depend on owner decisions or unfinished features; do not publish them as-is. No contact address or response time is given because none is verified.

## Gameplay
- **How do moves work?** One swipe (or arrow/WASD key) moves every movable block in that direction until it is blocked; each coloured block must reach the target of its colour. *(VERIFIED: AGame/DoubleGame/TripleGame)*
- **Undo:** the undo button (or Back/Escape during play) steps back; the number of undos is capped by `MaximumSteps` (998). *(VERIFIED)*
- **Stars:** 0–3 stars from your best number of steps compared with the level's minimum. *(VERIFIED: ProgressRules.GetStars, 25 % threshold)*
- **Too many moves / no moves:** a level ends with an error after more than 998 steps; level 1 shows a tutorial error in one specific position. *(VERIFIED)*
- **Hints:** each hint costs 1 from your hint balance and shows an arrow for the next move; you start with 3. *(VERIFIED; hint solver fix is uncommitted — conditional until release build is verified)*
- **Languages:** English, French, Spanish (Settings → language flag). *(VERIFIED)*

## Accounts and progress
- **Do I need an account?** No. Guest play keeps everything on this device only. *(VERIFIED)*
- **Sign in:** Android uses Google Play Games. iOS (future) uses Sign in with Apple. Android and iOS progress are separate. *(VERIFIED code; production sign-in not yet configured)*
- **Moving to a new device:** sign in with the same Google Play Games account; progress, settings and hints sync from the cloud. *(VERIFIED design; runtime unverified)*
- **Signing in after playing as a guest:** first-ever sign-in → your guest progress, settings and hints move to the new account. Signing in to an account you already have → your guest *levels* are merged, but your guest *hints* and settings are replaced by the account's. *(VERIFIED)*
- **Signing out:** you continue as a new guest; your account's data stays on this device and in the cloud and returns when you sign in again. *(VERIFIED)*
- **Progress missing after sign-in:** sync runs at start, after sign-in, before sign-out, after purchases and when the app goes to the background; check connection and reopen the game. *(VERIFIED triggers)*
- **Delete my account:** *conditional — feature not built (07).*

## Purchases
- **What can I buy?** Hint packs (50, 250, 1000). *(VERIFIED; product IDs are placeholders)*
- **Purchase not received:** reopen the game while online; if signed in, hints sync to other devices. *(Partially: purchases interrupted mid-flow are currently not completed — PRIV-007; support process OWNER)*
- **Restore purchases:** hint packs are consumable and cannot be restored; the Restore button only works on Apple devices. *(VERIFIED)*
- **Refunds:** handled by Google Play. *(OWNER wording)*
- **Remove Ads:** *do not document until the product works (PRIV-006).*
- **Watch for hints:** *conditional on ads decision (OD-02).*

## Privacy
- Links: privacy policy, terms, delete-account pages at the permanent URLs (placeholders today).
- What we store: see 11.

## Triage categories for the support inbox (W09)
Gameplay · Account & sync · Purchases · Privacy & deletion · Technical (device, crash). Collect: device model, Android version, game version, sign-in state, and (for account issues) the support code if Option A adds one.
