# TUT-04 Final Tutorial Validation

The refinements are integrated in `Assets/Scenes/SampleScene.unity`. The tutorial still runs until Skip or victory. The approved artwork, guidance, puzzle rules, touch ownership, profile logic, ordinary hint, responsive board and SafeArea are preserved.

## Visual changes

| Item | Previous | TUT-04 |
| --- | --- | --- |
| Level 1 same-row message | Heading and body | Body only in all three languages |
| Message layout | Centered text in a fixed-width rectangle | Same center, font and panel, with 96 authored units of horizontal padding on either side within the actual paper |
| Skip paper | `Assets/Art/UI/Dialogs/Button1.png`, sliced at 1× | Same approved sprite with the established 2× nine-slice multiplier |
| Skip outline and corners | Larger slice corners across a long rail | Same proportions as the neutral Restart action |
| Skip shadow | No separate shadow | `Assets/Art/UI/Dialogs/Shadow.png`, sliced at the reference 2.8× multiplier |
| Skip label | Kalam Regular | Same typeface, color and size range with the reference action's bold styling |
| Hand size | 1.2 cells | 1.4 cells |

The exact English message is “The blocks are on the same row. No sequence of moves can bring them to their matching targets.” The existing center-middle alignment, authored vertical position, text box height and Restart action are preserved. The new paper-relative horizontal inset applies only to the Level 1 same-row error. Other errors restore the exact authored rectangle and existing copy. French and Spanish keep their existing body and Restart labels. The obsolete heading key was removed after all references were checked.

The shadow fills the existing Skip region. The face is inset by 37 horizontal and 40.5 vertical authored units per side, matching the reference button's relationship to its shadow. Paper, shadow and label inherit the same existing press transform. The paper and shadow are non-raycastable. The original Skip root still receives clicks across the same rectangle, including the inset around the face.

### Serialized hand values

| Setting | Value |
| --- | ---: |
| Hand Size In Cells | 1.4 |
| Swipe Distance In Cells | 1.05 |
| Maximum Opacity | 0.87 |
| Contact Scale | 0.93 |
| Appearance Duration | 0.15 s |
| Contact Duration | 0.15 s |
| Swipe Duration | 0.65 s |
| Hold Duration | 0.20 s |
| Fade Duration | 0.30 s |
| Inter Cycle Delay | 0 s |
| Cycle Duration | 1.45 s |
| Rotation | 0° |

The four gesture directions keep the same upright contact pivot at (0.458984375, 0.943359375) and the same fingertip travel.

## Verification

- Unity compiled with zero errors and one existing Apple Sign-In demo deprecation warning.
- **497 Edit Mode tests completed and passed**. Failed, skipped, inconclusive and timed-out tests in the completed runs were all zero. This includes 427 level database cases, 20 tutorial cases, 3 localization cases, 11 board-fit cases, 26 gameplay-hint cases and 10 ordinary-arrow cases.
- The native level output took 273.83 seconds. That exceeds the TUT-03 155-second wait. The asynchronous run finished and captured all results, including the remaining 318 cases.
- The tutorial tests exercised alternate openings, invalid moves, interruption, continuous guidance, same-row Restart, return after departure, later levels, completion, four Skip stages, Skip after modal restoration, touch ownership, store recreation, profile isolation, guest-slot deletion and late completion. The unchanged TUT-03 movement and Undo results were reused.
- 20 native-size render cases verified label raycasts, shadow containment, centered failure text, restored controls and unchanged board and HUD geometry. Separate motion captures verified all four gestures.
- Isolated Unity Play Mode verified 20 checks across 139 frames. The saved gameplay view launched with a disposable local account, ran both teaching moves, pulsed both targets, followed guidance to the normal eight-step Result and reentered Level 1 with ordinary controls only. Actual press and release events animated the Skip rail, clicking it preserved the board, and a fresh DataStoreService read the saved preference.

The final layout matrix uses native-size Unity Editor rendering at 1080 × 1920, 1080 × 2160, 1080 × 2340 and 1080 × 2400 with controlled full, compact and asymmetric insets. The archive labels these captures separately from Play Mode. Touch ownership tests simulate pointer phases. Android hardware dispatch, process relaunch, rendering performance and owner visual sign-off remain open.

### Atlas and artwork preservation

The approved hand is a 256 × 256 RGBA PNG with transparent pixels. Its SHA-256 is `8f5f1229801e43f0f91aa8049607a9e2802159e981d45f7b064be455b49d22d3`. The baseline comparison confirms the texture assets, sprite importers, atlas assets, builder and settings match the previously verified TUT-03 configuration. That fresh Android Editor evidence applies to six one-page atlases, 89 bindings and 2,875,408 compressed bytes. GameplayAtlas has 27 sprites on one 1024 × 2048 page. No atlas reconstruction was needed.

ADB reported no connected Android device. A separate Android Development build was left unverified because the host had under 5 GB free and the existing Android build cache occupied approximately 7.4 GiB. Native touch dispatch, process relaunch and packaged-player behavior therefore remain device checks. The isolated runtime or Editor checks do not use live authentication, ads, purchases or cloud data.

## Exact modified project files

| File | Reason |
| --- | --- |
| `Assets/Scenes/SampleScene.unity` | Existing Skip hit area with a reference-matched paper and shadow pair, bold label, and 1.4-cell hand |
| `Assets/Scripts/UI/Dialogs/GameOverDialog.cs` | Level 1-specific inset and exact restoration for other errors |
| `Assets/Scripts/UI/Dialogs/GameOverDialogParameters.cs` | Carries the scoped layout flag through dialog setup |
| `Assets/Scripts/UI/Views/GameplayView.cs` | Selects the body-only message and inset for the Level 1 same-row error |
| `Assets/Scripts/UI/PhraseCollection.cs` | Removes the obsolete heading key |
| `Assets/StreamingAssets/Translations/EN.json` | Removes only the heading entry |
| `Assets/StreamingAssets/Translations/FR.json` | Removes only the heading entry |
| `Assets/StreamingAssets/Translations/ES.json` | Removes only the heading entry |
| `Assets/Tests/Editor/FirstLevelTutorialTests.cs` | Tests localized body, restored layout, interruption, departure and local preference isolation |

[Additional validation cases](TUT-04-Final-Validation.csv) · [Visual evidence](TUT-04-Visual-Refinement-Evidence.zip) · [Owner checklist](TUT-04-Owner-Acceptance-Checklist.md) · [Backup and rollback](TUT-04-Rollback-Manifest.md)
