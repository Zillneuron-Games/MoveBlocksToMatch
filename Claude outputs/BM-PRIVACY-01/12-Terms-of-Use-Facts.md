# BM-PRIVACY-01 — 12 Terms of Use Facts (input for W07, not terms text)

Audit date: 2026-12-02. Facts from the code that the Blockmates Terms of Use should be consistent with. Legal wording, governing law, entity and dispute terms are **OWNER / counsel** items.

| Topic | Fact from the build | Status |
|---|---|---|
| Service | Single-player puzzle, 105 levels, guest or signed-in play | VERIFIED |
| Accounts | Optional; via Google Play Games (Android) / Apple (iOS future); one Unity account per platform identity; Android and iOS accounts are separate (PLATFORM-SIGN-IN.md) | VERIFIED |
| Virtual items | Hints: consumable, granted by purchase (50/250/1000 packs), 3 starting hints, optional ad reward (3) | VERIFIED (ad reward CONDITIONAL) |
| Hint persistence | Stored on device and, if signed in, in Cloud Save; simultaneous use on two devices can lose hints (last change wins) | VERIFIED |
| Guest → existing account | Signing in to an existing account keeps that account's hint balance; the guest's hints are **not** added and the guest slot is deleted | VERIFIED (`LogInAsync`) |
| Guest → new account | Guest hints, settings and progress move to the new account | VERIFIED |
| Restore | Consumables are not restorable; Apple restore only; Android none | VERIFIED |
| Remove Ads | Sold but has no effect today | VERIFIED — must not be sold until it works (PRIV-006) |
| Refunds | Processed by the store (Google Play policies) | Owner wording |
| Ads | Depends on OD-02 | CONDITIONAL |
| Availability / changes / termination | Not defined | OWNER |
| Account deletion consequences | Loss of cloud progress and hints; cannot be undone | PLANNED (07) |
| Age requirements | Depends on OD-05 | OWNER |
| Entity / contact / governing law | — | OWNER (no entity before 2027 registration; do not invent) |
