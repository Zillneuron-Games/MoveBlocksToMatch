# BM-PRIVACY-01 — 15 Owner Decision Register

Audit date: 2026-12-02. Nothing below has been decided; options and the audit's recommendation are listed so the owner (and ChatGPT review) can decide before W07 text is written. Recommendations are not legal advice.

| ID | Decision | Options | Audit recommendation | Blocks | Related findings |
|---|---|---|---|---|---|
| OD-01 | **Immediate:** revoke exposed GitHub tokens; how to remove them from files and history | Revoke only / revoke + clean files / revoke + clean + history rewrite | Revoke all three now; replace with credential-free package access; decide on history rewrite separately (owner action; nothing changed by this audit) | Everything | PRIV-001 |
| OD-02 | Ads in v1? | (a) No ads: remove LevelPlay, AD_ID, ads-identifier, hide Watch + Remove Ads; (b) Ads with full consent stack | (a) for first release unless revenue plan requires ads | Data safety, policy, Play Ads declaration | PRIV-004/005/006/016 |
| OD-03 | Consent approach if ads ship | Google UMP / other CMP + LevelPlay privacy APIs; US do-not-sell handling | Decide with OD-02 | Policy | PRIV-004 |
| OD-04 | Account deletion model | A in-app + web fallback · B web only (in-app link) · C remove accounts | **A** | Play submission; delete-account page | PRIV-002/014 |
| OD-05 | Target audience / children | Scenario A (13+ only) · B (mixed) · C (children) | A, especially with no ads | Play Target audience; policy children section | PRIV-009 |
| OD-06 | Remove Ads product | Remove from v1 · implement entitlement + restore | Remove from v1 if no ads | IAP listing | PRIV-006 |
| OD-07 | Purchase integrity | Fix runner only · add receipt validation · add Cloud Save purchase ledger | Fix runner + ledger keyed by transaction ID; validation later | Support process | PRIV-007/015 |
| OD-08 | Production identifiers | Package name, company name, version scheme, GPGS app/web client IDs, Unity Auth provider, product IDs, keystore / Play App Signing | Create before final Data safety and runtime capture | Release | PRIV-008 |
| OD-09 | Android Auto Backup | Keep (disclose) · disable · exclude PlayerPrefs | Decide; then reflect in deletion wording | Policy, deletion page | PRIV-010 |
| OD-10 | Identity strategy | Keep PGS as primary identity · move to another primary identity later | Review against Google's current PGS guidance before launch | Long-term | PRIV-011 |
| OD-11 | iOS timeline | Defer · plan with deletion + Apple token revocation | Defer; keep Option A compatible with iOS | iOS | PRIV-019 |
| OD-12 | Contacts and URLs | Support / privacy mailbox (W09); production domain; who answers | Do not publish addresses until verified (W05 rule) | W07 pages | PRIV-003 |
| OD-13 | Unity environments | Keep single env · create development environment | Create development env for test builds | Data hygiene | PRIV-013 |
| OD-14 | Retention periods | e.g. until deletion request / inactivity period / other | Owner/counsel; Unity retains until developer deletes | Policy | — |
| OD-15 | Commit baseline | Commit current working tree (tests, fixes) before W07 sign-off | Commit separately from any privacy fixes | Audit validity | PRIV-017 |
| OD-16 | Target countries | Worldwide / selected | Owner; affects legal review scope | Policy | — |
