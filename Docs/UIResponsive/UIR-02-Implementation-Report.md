# Blockmates UIR-02 — Responsive UI implementation

## Result

Seven paper dialogs now use centered, fixed reference heights. Gameplay preserves the authored board when it fits, moves it into available space when translation is enough, and uniformly fits its three existing layers when width or height runs out. The 19.5:9 full-safe-area comparison is pixel-identical for the corrected dialogs and the gameplay board.

## Saved scene and code changes

In [SampleScene.unity](../../Assets/Scenes/SampleScene.unity), the seven paper background RectTransforms at `DialogsCanvas/SafeArea/Dialogs/<Dialog>/Content/Background` now use vertical anchors 0.5 / 0.5. Unity reads the heights as **2096.05859 units** for Settings, Shop, Gameplay Menu and Result, and **1095.05859 units** for Confirmation, Alert and Game Over. Their center offsets remain +64 and 0 respectively. Horizontal anchors and size delta, pivots, child layout, shadow offsets, graphic settings, order, and the corner-relative close controls retain their authored values.

The saved GameplayView component at `GameplayCanvas/SafeArea/GameplayView` now binds Grid, Board, Elements, Steps/Level and the four bottom controls by local file reference. Existing scene hierarchy and geometry were retained. The localized implementation is in [GameplayView.cs](../../Assets/Scripts/UI/Views/GameplayView.cs). The only added files in Assets are [GameplayBoardFitTests.cs](../../Assets/Tests/Editor/GameplayBoardFitTests.cs) and its Unity metadata.

## Board fit and lifecycle

GameplayView caches the authored anchored positions, scales and rotations once during OnInitialize. OnLaunch requests a fit when gameplay appears. The view observes settled geometry at `Canvas.willRenderCanvases`, after the installed Canvas Scaler's `preWillRenderCanvases` callback. It compares the last fitted parent-local Rect and skips unchanged bounds. The view unsubscribes when disabled. It does not force a Canvas rebuild. Absent, invalid or non-finite layout bounds leave the current valid pose intact and can be retried on a later callback.

The fit uses the union of all three authored board-layer bounds. It calculates the limits in the GameplayView's local space from the viewport width and from the bottom controls and HUD, with 64 authored units between each boundary and the board. Resting control poses keep transient button tilts from changing the board fit. The limiting horizontal or vertical dimension determines one uniform factor, and the center is clamped to the region. Each layer retains its authored offset, rotation, pivot and scale relationship under the common transform. Child motion, target coordinates, logical hints, shadows, undo, and input code are untouched.

The frame samples used the authored 1440 × 2005 Grid and 1394 × 1936 Board and Elements. The four-unit offset remained part of the common transform. The five-column, seven-row display, 271.5-unit local cell span and 0.2-second sampled slide remained intact. Separated tile and block roots still register at the target in screen space.

## Measured mobile layouts

| Viewport | Full safe area | Synthetic insets, top 120 px and bottom 72 px | Inset board gap above / below |
| --- | --- | --- | ---: |
| 1080 × 2400 (20:9) | Authored pose | Authored pose | 102.9 / 144.0 px |
| 1080 × 2340 (19.5:9) | Pixel-identical | Authored pose | 85.5 / 126.1 px |
| 1080 × 2160 (18:9) | Authored pose | Translation at scale 1 | 44.5 / 63.0 px |
| 1080 × 1920 (16:9) | Authored pose | Uniform scale 0.916345 | 42.0 / 42.0 px |

All 56 English paper-dialog renders met control containment across the four sizes and both safe-area conditions. On 16:9, Result went from about 74 px of star/score box overlap to **26.3 px** clearance. At 16:9 with insets, the Settings and Shop footers went from about 70 px outside the paper to **126.0 px** inside. All three signed-in Settings fixtures fit. The compact right-facing hint retained the smallest visible clearance. The saved hint RectTransforms were kept. Their runtime adaptation is covered below.

The isolated Confirmation exercise used the existing dimmer controller and checked the dimmer in Unity GraphicRaycaster results over the underlying menu. Finishing the dialog hid the dimmer and dialog again. Localized views include Settings/Sign Out, Shop fixed text, Gameplay Menu, Result, Confirmation, Alert and HUD. Fixture store metadata and fixture dialog messages are identified in the evidence. [Layout validation CSV](UIR-02-Layout-Validation.csv) · [Visual evidence](UIR-02-Visual-Evidence.zip)

## Adaptive Hint Indicator

The four existing HintUp, HintDown, HintLeft and HintRight Images are direct GameplayView children. Each has an authored 256 × 256 Canvas-unit rectangle, centered anchors and pivot, and fixed position (0, 1160). They share ArrowIcon with four authored rotations. ShowHint enables one Image by gameplay direction. The existing mapping accounts for the rotated logical board, so the displayed direction matches the corresponding swipe direction.

The fixed pose caused the arrow to crowd the HUD on shorter screens. With compact insets it also stayed high above the board while the board moved down. In the compact 16:9 baseline the visible right-facing arrow was 90.9 px above the board artwork's measured rectangle and reached the HUD box. After the correction it is about 13.9 px above that board rectangle and 14.1 px clear of the HUD. This brings the hint closer to the board while leaving room around the HUD.

GameplayView projects the existing custom SafeArea's settled corners into GameplayView local space and intersects the result with the view rectangle. The existing controller still owns the anchors, offsets and device insets. The hint follows the top of the adapted board. As overhead contracts, the arrow moves toward the center of the HUD gap and becomes uniformly smaller. Its scale is independent of the board scale. The four directions use the same layout rule, with their authored rotations and artwork preserved. The visible hint Images are excluded from gameplay raycasts.

| Condition | Hint factor | Result |
| --- | ---: | --- |
| 19.5:9 full | 1.000 | Four pixel-identical direction captures |
| 18:9 full | 0.937 | All four directions clear of the HUD and controls |
| 16:9 full | 0.848 | All four directions clear of the HUD and controls |
| 18:9 and 16:9 compact | 0.814 | The arrow follows the translated or scaled board |
| 20:9 full | 1.000 | Authored size with a small increase in board-relative spacing |

All 36 direction/case comparisons passed across the four mobile sizes and an additional asymmetric 16:9 case with 44 px left and 18 px right. The addendum changed GameplayView.cs and extended the existing GameplayBoardFitTests.cs fixture. SampleScene, saved hint transforms, Canvas settings, SafeAreaController, artwork, Sprite metadata, atlases, and gameplay/input scripts matched stage entry by SHA-256. The supplemental captures and measurements are in the adaptive-hint directory of the evidence archive. Actual phone cutouts, touch behavior and owner visual acceptance remain pending.

## Verification and limits

Unity compiled the final source cleanly. All **88 focused Edit Mode tests** passed, including 11 board-fit and hint cases and 77 existing movement, hint, undo/completion, progression/stars and Result-audio cases. The animation report describes motion, hints, loading and button evidence. The baseline comparison covers 1,476 protected original files. Scene differences consist of three vector components on each of seven paper RectTransforms and five serialized reference fields on GameplayView. The Canvas Scalers, SafeAreaController, logo code and scene coordinates, unaffected screens, gameplay code, packages, all 90 PNGs, Sprite metadata, six atlases and permanent builder remain byte-identical to stage entry. The accepted UIO-07.5 evidence measured 88 bindings and 2,875,408 bytes across six Android pages. No build or atlas repack was performed for this layout task.

The Editor was left with the corrected SampleScene active, Android selected and Play Mode stopped. Runtime startup, service-dependent navigation and store metadata, device touch and actual device safe-area delivery remain unverified. The measurements come from native Unity renders in disposable Edit Mode scenes with inspector-equivalent layout inputs. Owner visual acceptance is pending. [Animation regression report](UIR-02-Animation-Regression-Report.md) · [Rollback manifest](UIR-02-Rollback-Manifest.md)

