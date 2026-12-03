# BM-PRIVACY-01 — 17 Official Source Register

Retrieved via web search/fetch on **2026-12-02** (audit session). "Retrieved" means the page content shown below was returned to the auditor that day; pages may change. Items marked *search snippet* were seen in search-result extracts, not full-page reads. Nothing here is legal advice.

| # | Source | URL | Used for | How read |
|---|---|---|---|---|
| S-01 | Google Play Console Help — Understanding Google Play's app account deletion requirements | https://support.google.com/googleplay/android-developer/answer/13327111 | In-app path + web link requirement; applies if any account creation exists; in-app link to web resource allowed; delete associated data | search snippet |
| S-02 | Google Play Console Help — User Data policy | https://support.google.com/googleplay/android-developer/answer/10144311 | Privacy policy link in Play Console **and** within the app | search snippet |
| S-03 | Google Play Console Help — Data safety section | https://support.google.com/googleplay/android-developer/answer/10787469 | Third-party SDK data must be reflected; apps with no data still need the form and a policy | search snippet |
| S-04 | Google Play Console Help — Target audience and content | https://support.google.com/googleplay/android-developer/answer/9867159 | Families requirements when children are in the audience | search snippet |
| S-05 | Google Play Console Help — Families Self-Certified Ads SDK Program | https://support.google.com/googleplay/android-developer/answer/9900633 | Ads to children only via self-certified SDK versions; neutral age screen for mixed audiences | search snippet |
| S-06 | Android Developers — Play Games Services data disclosure | https://developer.android.com/games/pgs/data-collection | PGS SDK automatic collection (gamer profile, analytics, diagnostics) | search snippet |
| S-07 | Android Developers — PGS platform authentication / migrate to v2 | https://developer.android.com/games/pgs/signin ; https://developer.android.com/games/pgs/android/migrate-to-v2 | Automatic sign-in at launch; guidance that PGS should not be the primary in-game account system | search snippet |
| S-08 | Android Developers — Auto Backup | https://developer.android.com/identity/data/autobackup | allowBackup default true; shared preferences backed up to Google Drive | search snippet |
| S-09 | Android Developers — Fight fraud and abuse (Play Billing) | https://developer.android.com/google/play/billing/security | Acknowledge purchases after granting entitlement | search snippet (3-day auto-refund confirmed only in non-official forum snippets; treat as SDK-DOCUMENTED pending re-read of the Billing integration page) |
| S-10 | Unity Docs — Authentication: Delete accounts | https://docs.unity.com/authentication/account-deletion | `DeleteAccountAsync()` deletes only the Authentication account; developer must delete other UGS data | search snippet |
| S-11 | Unity Docs — Authentication privacy overview | https://docs.unity.com/en-us/authentication/privacy-and-consent/overview | Dashboard/Admin API deletion; Dashboard deletion does not remove Cloud Save data | search snippet |
| S-12 | Unity Docs — Player Authentication Admin API | https://docs.unity.com/en-us/oas-player-auth-admin/latest | Delete Player endpoint warning | search snippet |
| S-13 | Unity Docs — Cloud Save privacy overview | https://docs.unity.com/en-us/cloud-save/privacy-and-consent/overview | Deletion via REST API; retained until developer deletes; Unity as processor; child-data parental consent note | search snippet |
| S-14 | Unity Docs — IAP privacy overview (5.4+) | https://docs.unity.com/en-us/iap/privacy-and-consent/overview | Data collected by IAP 5.4+; no self-serve DSR; retention; consent affects only ad IDs | **full page read (WebFetch)** |
| S-15 | Unity Docs — IAP Google Play data safety (5.4+) | https://docs.unity.com/en-us/iap/privacy-and-consent/google-play-data-safety | IAP data safety rows | **full page read (WebFetch)** |
| S-16 | Unity Docs — LevelPlay regulation advanced settings (Unity) | https://docs.unity.com/en-us/grow/levelplay/sdk/unity/regulation-advanced-settings | GDPR consent API (9.5.0+), do_not_sell, is_child_directed before init; UMP auto-pass | search snippet |
| S-17 | Unity Docs — LevelPlay Google Data Safety Questionnaire | https://docs.unity.com/en-us/grow/levelplay/platform/legal-resources/google-data-safety-questionnaire | LevelPlay collected/shared data types | search snippet |
| S-18 | Unity Docs — LevelPlay / ironSource Apple privacy questionnaire | https://docs.unity.com/en-us/grow/is-ads/legal-resources/apple-privacy-questionnaire | Future iOS label | search snippet |
| S-19 | Unity Docs — app-ads.txt | https://docs.unity.com/en-us/monetization/dashboard/app-ads-txt/set-up-app-ads-txt ; https://docs.unity.com/en-us/grow/ads/optimization/app-ads-txt | Placement at developer-website root; banner demand note | search snippet |
| S-20 | Apple — Offering account deletion in your app | https://developer.apple.com/support/offering-account-deletion-in-your-app | In-app initiation; Sign in with Apple token revocation | search snippet |
| S-21 | Apple — App Review Guideline 5.1.1(v) reference | https://developer.apple.com/help/app-review/guideline-reference/5-1-1-account-deletion | No e-mail/support-only flows for non-regulated apps | search snippet |

**Not verified in this audit (cite only after reading):** Apple App Tracking Transparency rules; Google Play Billing integration page wording on the 3-day refund; whether LevelPlay 9.5.x appears on Google's Families self-certified SDK list; GitHub token revocation documentation.
