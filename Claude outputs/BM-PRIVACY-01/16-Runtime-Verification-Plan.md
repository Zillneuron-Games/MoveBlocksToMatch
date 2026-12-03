# BM-PRIVACY-01 — 16 Runtime Verification Plan (not executed)

Nothing in this plan was run during the audit (read-only scope: no Play Mode, builds, devices or network traffic). Run it on a **production-configured** build after the owner decisions in 15, using test accounts, a Unity **development** environment where possible, and Play Console license testers. Do not use real player records.

## Setup
- Device: physical Android device (Android 14+ recommended) with a dedicated Google test account; Play Games profile created.
- Build: release-configured AAB/APK (not development build), production package name, Play App Signing or upload key; internal testing track.
- Network capture: an HTTPS-intercepting proxy on a test device you control (e.g. mitmproxy with a user CA) — note that apps targeting modern Android ignore user CAs unless a debug network-security config is added; alternatively record DNS/SNI only. Record per test: hostnames, timing (before/after which user action), payload categories (not content).
- Logs: `adb logcat` filtered for Unity, IAP, LevelPlay.

## Test matrix
| ID | Area | Steps | Expected / record |
|---|---|---|---|
| NET-01 | Cold start, guest, first run | Install, launch, wait 60 s on Welcome, no taps | List every host contacted before consent/any choice (Play Games auto sign-in, Unity IAP init, LevelPlay providers, Google datatransport) |
| NET-02 | IAP init | Launch as guest; open nothing | Unity IAP / Google Billing traffic; any Unity "insights" host |
| NET-03 | Linked startup | Sign in, kill app, relaunch | Unity Auth session restore + Cloud Save sync hosts |
| AUTH-01 | Registration | Fresh Google account → Sign In | New Unity player; guest progress, settings, hints moved; guest slot deleted |
| AUTH-02 | Returning sign-in | Second device/guest with hints → sign in to existing account | Confirm guest hints are not merged (documented behaviour) |
| AUTH-03 | Cancel / timeout | Cancel PGS prompt; airplane mode | Error dialog; guest preserved |
| AUTH-04 | Sign out | Sign out → inspect PlayerPrefs (adb backup/run-as on debuggable test build only) | Account keys remain; credentials cleared |
| AUTH-05 | PGS auto sign-in | Launch as guest with PGS profile | Observe welcome toast / platform sign-in without Blockmates sign-in |
| SYNC-01..03 | Cloud Save | Two devices; conflicting hint use; offline then online | Merge behaviour; last-writer-wins loss scenario documented |
| IAP-01 | Purchase | License tester buys 50 hints | Hints granted once; purchase acknowledged/consumed (Play Console order shows not refunded after 3 days) |
| IAP-02 | Interrupted purchase | Kill app during purchase; relaunch | Today expected to fail (PRIV-007); after fix: granted once |
| IAP-03 | Pending/slow card | Use slow test card | Behaviour and acknowledgment |
| IAP-04 | Remove Ads | Only if still in catalog | Must have an effect or be removed |
| IAP-05 | Duplicate grant | Re-deliver same transaction | No double grant |
| IAP-06 | Restore | Tap Restore on Android | Message shown (today: logged only) |
| ADS-01 | Ads off build (if OD-02a) | Inspect merged manifest and traffic | No AD_ID, no LevelPlay hosts |
| ADS-02 | Ads on build (if OD-02b) | Before consent | No ad requests before consent signals set; do_not_sell / child flags passed before init |
| ADS-03 | Watch item | Watch interstitial to close | Hints granted once |
| ADS-04 | Test suite | Release build | Test suite not reachable |
| DEL-01 | In-app deletion (after Option A) | Signed-in → Delete account | Cloud Save keys gone, Unity player deleted (verify in dev environment dashboard), local keys removed, app returns to guest/Welcome |
| DEL-02 | Offline deletion | Airplane mode | Clear error; nothing partially deleted or retry queued as designed |
| DEL-03 | Web request | Submit via website | Operator procedure works end-to-end |
| STO-01 | Local keys inventory | Debuggable test build: dump shared_prefs | Matches 04 §4 |
| STO-02 | Corrupt save | Inject bad JSON (test build) | Backup key created; UI recovers |
| STO-03 | Auto Backup | `adb shell bmgr` backup/restore on test device | Which keys return after reinstall (OD-09) |
| ENV-01 | Environment | Inspect UnityServicesProjectConfiguration.json in build | Dev builds use development environment |
| CFG-01..05 | Production config | Package, signing, GPGS IDs, product IDs, versionCode | Match Play Console |
| GP-01..06 | Website claims | Play levels showing each feature | Each of the six features observable (report §U) |
| iOS-01 | Future | Sign in with Apple deletion + token revocation | Per Apple guidance |

## Exit criteria
Every host seen in NET-* is attributed to an SDK in 01 and every data type to a row in 08; no traffic to ad hosts in an ads-off build; deletion removes all items in 07 §3 that are in ZillNeuron's control.
