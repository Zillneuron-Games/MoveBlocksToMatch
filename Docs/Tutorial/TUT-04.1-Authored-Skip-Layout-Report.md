# TUT-04.1 Authored Skip Layout

The current Unity hierarchy controls the Skip button's resting size, position
and appearance. The production scene is preserved byte for byte. The live
Editor showed a clean SampleScene before the changes.

## Exact modified files

| File | Change |
| --- | --- |
| `Assets/Scripts/UI/Views/GameplayView.cs` | Removed `LayoutTutorialSkip` and its call from the board-fit refresh. |
| `Assets/Scripts/UI/Views/FirstLevelTutorial.cs` | Removed the layout call on tutorial activation and the now-redundant `SkipRect` accessor. Touch ownership still receives the real RectTransform. Added a transparent runtime raycast receiver when the Button root lacks a Graphic. |
| `Assets/Tests/Editor/FirstLevelTutorialTests.cs` | Added a regression test for an authored rail across tutorial entry, viewport and SafeArea changes, Skip, and entry on another disposable profile. |

The removed layout took the union of the four ordinary controls, intersected
it with the SafeArea, and wrote Skip's size and anchored position. The shared
SafeArea projection, board geometry calculations, and cached ordinary-control
and HUD boundaries stay in the board fitter. They still drive the board
when the ordinary controls are hidden.

## Owner configuration and input

The live button is under GameplayView in the existing SafeArea hierarchy. Its
anchors are (0.5, 0), its pivot is (0.5, 0.5), its anchored position is (0, 224),
and its Size Delta is 1470 × 388. SkipShadow, SkipPaper and SkipText retain
their authored order, offsets and visual settings. The live nine-slice
multipliers are 3.0 for the shadow and 2.4 for the paper. The localized label
continues to use the existing TMP presentation.

The owner-authored scene has a Button and CanvasRenderer on the root but no
raycastable Graphic in the Skip hierarchy. The tutorial supplies one
transparent uGUI Image on that root when needed so a tap can reach the
existing Button. This uses the root's authored rectangle and leaves the paper,
shadow and text properties untouched. The component is runtime only and
adds no scene asset or hierarchy object.

The tutorial still manages control visibility, click handling, touch
registration, local opt-out and teardown. InputManager continues to read the
actual authored rectangle and exclude a touch that began there throughout
its lifetime. The existing ButtonPressEffect owns the temporary press and
release scale.

## Verification

- Unity compiled with 0 errors. All 21 tutorial tests and all 11 gameplay board-fit tests passed. The tutorial suite includes touch latch, drag-out, cancellation, focus loss, modal restoration and Skip state preservation.
- The live before-and-after snapshots match for all authored fields. SampleScene stayed clean and its SHA-256 remains `4dc63190bcc561790187ebb0f6604b05735371874b950c80d8ba77c08894e1e7`. The existing staged index also matches the baseline.
- During the six Unity renders, the same preview changed resolution while Skip was visible. Activation and repeated entry preserved the authored fields. The root received the center and near-edge raycasts, and taps dispatched through the normal uGUI Button handler. The drag remained excluded after the Button was hidden. A new touch outside Skip became eligible.
- The existing effect produced a 0.94 press pose and returned to its exact resting transform. Skipping restored all four controls, kept the puzzle positions, and produced 0.00 px of board and HUD displacement in every case.

| Resolution | SafeArea | Resolved Skip size | Bottom SafeArea clearance | Board clearance |
| --- | --- | ---: | ---: | ---: |
| 1080 × 2340 | Full | 1064.9 × 281.1 px | 21.7 px | 212.3 px |
| 1080 × 2340 | Compact | 1064.9 × 281.1 px | 21.7 px | 116.3 px |
| 1080 × 2160 | Full | 1023.2 × 270.1 px | 20.9 px | 159.9 px |
| 1080 × 2160 | Compact | 1023.2 × 270.1 px | 20.9 px | 53.6 px |
| 1080 × 1920 | Full | 964.6 × 254.6 px | 19.7 px | 92.5 px |
| 1080 × 1920 | Compact | 964.6 × 254.6 px | 19.7 px | 31.5 px |

The baseline files, live snapshots, native measurements and rendered checks are stored at
`C:/Users/haykh/.codex/backups/Blockmates/TUT-04.1-1797153391910/`.

## Limits

The portrait checks use isolated Unity Editor rendering with simulated
insets and touch phases. TUT-04's live timing evidence applies to the unchanged
ButtonPressEffect. Physical-device touch dispatch and owner visual sign-off
remain open. The wider TUT-04 validation suite and atlas evidence were reused
for the unaffected systems.

[TUT-04 final validation](TUT-04-Final-Validation-Report.md)
