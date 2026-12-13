# TUT-03 First-Level Interactive Tutorial

The tutorial is integrated in `Assets/Scenes/SampleScene.unity`. It starts on a settled Level 1 board for a ready profile with neither a completed score nor a device-local Skip preference. The common gameplay entry handles entry from Play and Levels. The intended owner review target remains Android.

## Tutorial behavior

- The first gesture is Up. After the first accepted move, the actual settled board selects the next cue. Up, Down and Left openings recommend Up. A Right opening recommends Right.
- The second accepted forward move pulses the existing red and blue targets together for 0.8 seconds. The scale rises from 1.00 to 1.09 and returns to the original scale. Another accepted move interrupts the pulse and restores that scale immediately.
- Guidance continues from each settled, safe board until Skip or successful completion. The byte table has 1,225 slots and 161 recommendations. Each recommendation reduces the shortest remaining solution by one. The layout fingerprint and an empty result for unrecognized states suppress stale or invalid recommendations.
- Skip replaces the four ordinary controls within their resting bounds, clamped to the project's SafeArea. The authored boundaries continue to drive the existing board fitter. Skip restores the controls and their current interactability, leaving board positions, steps, Undo history, score and hint inventory intact.
- InputManager owns a touch that starts on Skip for its full lifetime, including a drag outside the button or after it is hidden. Only a new eligible touch can resume swipe detection. The existing swipe threshold still applies.
- Modal and application pauses suspend the cue. A legitimately displayed ordinary hint has visual priority. The tutorial never issues or spends an ordinary hint, and Skip leaves an independently active ordinary hint in place.
- Skip writes `tutorial_level_1_v1_skipped_<profile>` to local PlayerPrefs immediately through DataStoreService. Slot deletion removes that profile's preference. A switch to another profile retires the current tutorial attempt, and a new attempt checks the new profile. Late progress also reevaluates eligibility. Normal persisted completion determines whether the tutorial is needed after a win.
- A Level 1 same-row failure uses the existing GameOver dialog and Restart action. It explains that no sequence can take the blocks to their matching targets. English, French and Spanish include localized failure copy and Skip labels. Restart rebuilds the original board and resumes guidance when eligible.

## Hand asset and Inspector settings

`Assets/Art/UI/Gameplay/TutorialHand.png` is the approved 256 × 256 RGBA artwork. The imported Sprite and Image pivot use the visible fingertip at pixel (117.5, 241.5) from the bottom left, normalized (0.458984375, 0.943359375). The Image follows the Elements transform above the board graphics with raycast targeting disabled. Only the hand's importer metadata was edited.

| Setting | Value |
| --- | --- |
| Sprite | Single, Full Rect, 100 PPU, maximum size 256 |
| Import sampling | Bilinear, Clamp |
| Import flags | sRGB and Alpha Is Transparency enabled, mipmaps and Read/Write disabled |
| Hand size / swipe distance | 1.2 / 1.05 cells |
| Maximum opacity / fingertip contact scale | 0.87 / 0.93 |
| Appearance / contact / travel | 0.15 s / 0.15 s / 0.65 s |
| Hold / fade / delay | 0.20 s / 0.30 s / 0 s |
| Total cycle / rotation | 1.45 s unscaled / 0° in all directions |
| Skip presentation | Sliced Dialogs/Button1, existing button press effect and label font, no long-rail overshoot |

## Fresh Android atlas packing

The permanent builder packed Android before scene integration. GameplayAtlas held the approved hand with the existing 26 other sprites on one 1024 × 2048 ASTC 6 × 6 page. The existing atlas policy produced six pages across all six logical atlases. Compressed payload is the packed-texture payload reported by the builder.

| Android atlas | Sprites | Configured maximum | Actual pixels | Pages | Payload |
| --- | ---: | ---: | --- | ---: | ---: |
| DialogsAtlas | 34 | 2048 | 1024 × 2048 | 1 | 935,712 B |
| GameplayAtlas | 27 | 2048 | 1024 × 2048 | 1 | 935,712 B |
| LevelsAtlas | 10 | 512 | 512 × 512 | 1 | 65,536 B |
| LoadingAtlas | 4 | 1024 | 512 × 1024 | 1 | 235,296 B |
| MainMenuAtlas | 9 | 1024 | 1024 × 1024 | 1 | 467,856 B |
| WelcomeAtlas | 5 | 1024 | 512 × 1024 | 1 | 235,296 B |
| Total | 89 | | | 6 | 2,875,408 B |

## Files changed

| Area | Project paths |
| --- | --- |
| Scene and texture import | `Assets/Scenes/SampleScene.unity`, `Assets/Art/UI/Gameplay/TutorialHand.png.meta` |
| Tutorial | `Assets/Scripts/UI/Views/FirstLevelTutorial.cs`, `Assets/Scripts/UI/Utils/TutorialHandIndicator.cs`, `Assets/Scripts/UI/Utils/LevelOneGuidance.cs`, with Unity metadata |
| Gameplay and input | `Assets/Scripts/UI/Views/GameplayView.cs`, `Assets/Scripts/Manager/GameplayManager.cs`, `Assets/Scripts/Manager/InputManager.cs` |
| Local preference | `Assets/Scripts/Services/SignIn/DataStoreService.cs` |
| Localization | `Assets/Scripts/UI/PhraseCollection.cs`, `Assets/StreamingAssets/Translations/EN.json`, `FR.json`, `ES.json` |
| Tests | `Assets/Tests/Editor/FirstLevelTutorialTests.cs` and metadata, `Assets/Tests/Editor/LevelDatabaseTests.cs` |

The existing single-arrow test now opens the saved scene to verify one correctly bound ArrowIcon and compares all four production swipe inputs with actual engine movement. The guidance test constructs the reachable graph with the real engine, computes reverse shortest distances, and checks every encoded slot. The evidence ZIP includes the verified TUT-02 input and the generator for reproducing the production C# table.

## Verification

- Unity compiled with 0 errors and 1 existing Apple Sign-In demo deprecation warning.
- FirstLevelTutorialTests passed 14/14.
- MovementRulesTests passed 18/18.
- GameplayHintTests passed 26/26.
- DirectionalHintIndicatorTests passed 10/10.
- UndoAndCompletionTests passed 23/23.
- LevelDatabaseTests timed out when run in full.
- LocalizationDataTests passed 3/3.
- GameplayBoardFitTests passed 11/11.
- Focused level database checks passed 109/109. They cover the saved single-arrow binding, level structure and Level 1 solution and hint replays.
- The Editor verified 12 native layout and locale cases across 1080 × 1920, 1080 × 2160, 1080 × 2340 and 1080 × 2400. The matrix includes full, compact and asymmetric insets plus English, French and Spanish dialog checks. The board and HUD stayed within 0.03 px of their baseline positions and the board returned to the same position after Skip.
- The motion evidence records all four upright gestures, target emphasis and continued guidance using the production animator.
- SHA-256 comparison covered the 1,493 pre-edit files under Assets, Packages, ProjectSettings and Docs/Tutorial. The approved artwork, level data, atlas assets, builder, existing layout assets and staged settings passed the comparison.

The visual evidence uses the actual saved scene, movement engine, UI callbacks, animation and localized dialogs under isolated Unity Editor rendering. Android packing ran in the editor. The touch ownership tests feed Began, Moved, Ended, Canceled and focus-loss cases into the production logic. No physical device appeared in ADB, so native touch dispatch, hardware SafeArea and physical-device rendering remain unverified. Owner visual acceptance is pending.

[Validation cases](TUT-03-Validation.csv) · [Visual evidence and reproduction files](TUT-03-Visual-Evidence.zip) · [Rollback manifest](TUT-03-Rollback-Manifest.md)
