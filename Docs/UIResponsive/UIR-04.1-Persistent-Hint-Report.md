# Blockmates UIR-04.1 — Persistent animated hint

The board arrow now repeats as long as the issued hint is valid for the current puzzle. UIR-04 displayed two cycles, then expired, and cleared the hint when GameplayView paused. UIR-04.1 preserves the owner-approved `ArrowIcon`, board-relative movement and style. Final lifecycle and visual acceptance are pending owner review.

## Animation and Inspector

Select `GameplayCanvas/SafeArea/GameplayView/Elements/HintOverlay` in SampleScene.

| Parameter | Saved value |
| --- | --- |
| Loop Continuously | On |
| Minimum / maximum opacity | 0.25 / 0.85 |
| Arrow size / travel | 1.5 / 0.75 cell widths |
| Fade in / move / hold / fade out | 0.15 / 0.65 / 0.25 / 0.30 s |
| Cycle duration / delay | 1.35 s / 0 s |
| Cycles in optional finite mode | 2 |

The first fade-in starts at zero. After it reaches full visibility, the loop stays between 0.25 and 0.85 opacity. The forward glide uses the original SmoothStep easing. The position resets at minimum opacity in a single step, with no reverse glide. A faint position reset is visible around the cycle boundary. One unscaled timer retains the current phase and wraps each cycle, keeping long sessions bounded. The same left-facing Sprite, 408-unit arrow rectangle, 204-unit travel and original direction mapping are used. Logical Up maps to screen Right, Down to Left, Left to Up, and Right to Down.

## Lifecycle and inventory

- GameplayManager publishes the existing accepted transformation to GameplayView as soon as it commits. Any valid swipe or undo clears the hint before the slide ends. Rejected swipes and an undo with empty history leave it active. The step-count refresh continues at the normal time.
- Settings, Shop, Gameplay Menu and temporary pause suspend the Image and timer. The view also checks the existing shared dimmer so closing an inner modal leaves the hint suspended while an outer modal remains. The last closure restores the saved direction, position, opacity and animation phase.
- Temporarily hiding the Canvas or disabling the view preserves the pose and freezes its timer. Restart, a new board or level, completion, session end, reconstruction and view finish clear the old hint. Clearing while suspended leaves nothing to resume.
- GameplayManager still owns eligibility, solver and spending. The real issuance test started an isolated guest with 3 hints, observed one publication and a balance of 2, then repeated, suspended, resumed and tried to request another hint on the same board. The balance stayed at 2 and no second search started.

## Unity verification

| Viewport | Full and 120 px top / 72 px bottom |
| --- | --- |
| 1080 × 2340 (19.5:9) | Four directions in both conditions |
| 1080 × 2160 (18:9) | Four directions in both conditions |
| 1080 × 1920 (16:9) | Four directions in both conditions |
| 1080 × 2400 (20:9) | Four directions in both conditions |

The matrix also passed all four directions with 44 px left and 18 px right insets added to the compact 16:9 layout. Across **36 direction/lifecycle samples**, the overlay stayed inside the board and custom SafeArea, remained active after 30 seconds on the production animation clock, and received zero GraphicRaycaster hits. During compact resizing it kept its local position and opacity, with the board scale changing from 1.0× to 0.916345× and back.

Unity rendered the original scene in isolated Edit Mode previews. Settings and Gameplay Menu use their production input and dialog paths in the preview. Shop uses its production panel and an offline product fixture. The movement evidence uses the real GameplayManager input handler and puzzle movement. Those samples verify accepted board changes and the visible overlay independently of device touch dispatch.

The nested preview invoked the existing pause/resume and dimmer callbacks. The embedded package’s AlertDialog and ConfirmDialog stayed inactive after their OpenDialog calls in this preview, so both panels were explicitly activated inside the diagnostic fixture. With them active, the hint stayed suspended after both inner closures and resumed only after Settings closed. Native Alert and Confirmation opening and nested device interaction remain unverified.

| Executed Edit Mode suite | Passed |
| --- | ---: |
| DirectionalHintIndicatorTests | 10 |
| GameplayHintTests | 26 |
| GameplayBoardFitTests | 11 |
| MovementRulesTests | 18 |
| UndoAndCompletionTests | 23 |
| **Total** | **88** |

Unity compilation succeeded with no errors and one existing Apple sign-in sample package warning. Live verification confirmed the clean SampleScene with the saved dimmer reference and continuous loop. Android remains the active target. There was no connected Android device. Native swipes, standalone game startup, device dialog round trips and hardware rendering remain unverified.

## Changed files

| File | Change |
| --- | --- |
| `Assets/Scripts/UI/Utils/DirectionalHintIndicator.cs` | Persistent mode, opacity floor, phase preservation, independent suspension and clear. |
| `Assets/Scripts/UI/Views/GameplayView.cs` | Accepted-move event and dialog-aware suspension and resumption. |
| `Assets/Scripts/Manager/GameplayManager.cs` | Publishes accepted board change from the existing synchronous event. |
| `Assets/Scenes/SampleScene.unity` | Added the existing dimmer reference, loop setting and opacity floor. |
| `Assets/Tests/Editor/DirectionalHintIndicatorTests.cs` | Continuous visibility, phase, suspension, finite opt-out and Canvas coverage. |
| `Assets/Tests/Editor/GameplayHintTests.cs` | Direction matrix, blocked swipes, undo, completion, lifecycle and real guest issuance coverage. |

SHA-256 check covered 1,482 paths in Assets, Packages and ProjectSettings. Only the six files above changed. The scene diff is limited to three serialized properties. Artwork, importer settings, six atlases, atlas builder, responsive board fit, custom SafeArea, Canvas Scalers, dialog layout, logo and input code matched the entry snapshot. Tutorial work remains deferred.

## Evidence

- [Continuous hint and 30-second sample](UIR-04.1-Hint-Motion.gif)
- [Dialog, blocked-swipe and accepted-move sequences](UIR-04.1-Hint-Lifecycle.gif)
- [Lifecycle validation CSV](UIR-04.1-Lifecycle-Validation.csv)
- [Backups and rollback manifest](UIR-04.1-Rollback-Manifest.md)
