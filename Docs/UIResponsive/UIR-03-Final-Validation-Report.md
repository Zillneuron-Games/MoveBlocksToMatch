# Blockmates UIR-03 — Final responsive UI and animation validation

## Assessment

The UIR-02 responsive implementation passed the focused Unity Editor checks. All 17 fresh full-safe-area 19.5:9 reference frames matched UIR-02 pixel for pixel, covering 13 views and four hint states. At 18:9 and 16:9 the required screens remain visually balanced in the tested layouts. The seven paper dialogs retain their content, and Gameplay preserves its authored composition when there is enough room. One pre-existing Loading dialog overlap remains in a compact preview. No regression in the UIR-02 responsive or animation changes was confirmed.

## Mobile layouts and custom SafeArea

| Viewport | Full safe area | Synthetic top 120 px and bottom 72 px |
| --- | --- | --- |
| 1080 × 2340, 19.5:9 | Reference matched | Compact geometry and all four hint directions passed |
| 1080 × 2160, 18:9 | Balanced | Board shifts at authored scale |
| 1080 × 1920, 16:9 | Balanced | Board fits at 0.916345×, with 42 px above and below |
| 1080 × 2400, 20:9 | Balanced | Board retains its authored pose and all four hints remain clear |

The asymmetric 16:9 case adds 44 px left and 18 px right to the same top and bottom insets. The board and hints remained inside the custom SafeArea. The saved seven root Canvases, scalers, centers and safe-area owners were inspected in Unity. GameplayView projects the settled SafeArea corners into GameplayView local space and intersects them with the view rectangle. No additional system-inset calculation is applied. The existing SafeArea controller, authored offsets and full-bleed background behavior were preserved.

## Screens and dialogs

Fresh previews cover 104 screen cases across both safe-area conditions, with the same English content fixtures. Loading, Welcome and Main Menu retain their proportions. Welcome copy is closer to the guest button at compact 16:9 but remains visually clear in the capture. Levels maintains its four-column layout, square 320-unit tiles and 42-unit spacing. The actual ScrollRect reached its first and last positions for all four ratios and retained the masked vertical viewport. Native navigation and touch scrolling remain device checks.

All **56 paper-dialog cases** passed control containment and sample text checks. Close icons remained inside the safe region. Panel shadows, text and footers retained their expected positions. Result stars stayed clear of the score, with about **26.3 px** clearance at 16:9. The existing dimmer appeared in the Confirmation GraphicRaycaster check and was removed after dismissal in the isolated preview. English was checked in the new matrix. UIR-02 French, Spanish and signed-in Settings fixtures remain applicable because all protected inputs match UIR-02. Actual store products and prices remain unverified.

### Pre-existing Loading dialog overlap

At **1080 × 1920 with top 120 px and bottom 72 px insets**, the bottom-anchored Loading label and spinner visibly touch the dimmed Main Menu navigation buttons when the Loading dialog is shown over Main Menu. The full-safe 16:9 preview has visible separation. The spinner and Settings-button rectangles intersect vertically by about 54.7 px in that specific compact composition. The fresh compact image is pixel-identical to the UIR-02 image. This is a layout defect in the isolated composition, with no current call site found that opens the overlay during normal game flow.

If the overlay is used over Main Menu in an affected flow, the smallest proposed correction is a shared local Y shift of the label and spinner to keep them below the dimmed navigation row while preserving a safe-bottom margin. Apply it only when their visible bounds would touch. Preserve the spinner animation and the approved reference. This correction requires separate owner approval and was not applied.

## Gameplay and adaptive hint

The board still displays five columns by seven rows with 272 × 272 authored cell rects. Fresh checks retained square geometry, common Grid/Board/Elements scale, the four-unit authored layer offset, and exact restoration of the scene's tile and hint poses. Repeating the lifecycle three times produced one render callback per activation and zero after each disable. The same geometry restored on every cycle, with no cumulative displacement.

The actual BlockMotionGroup ran the scene block and target in an isolated preview, including a safe-area change at mid-slide. Its local block and shadow poses continued unchanged, and the final screen-space tile landing error was **0 px**. The original UIR-02 suite of **88 passing Edit Mode tests** was reused against the unchanged source. The suite includes movement, hints, undo/completion, progression and result audio. Startup, live swipes and the full completion-to-Result navigation were not exercised outside the isolated coverage.

All **36 direction/case pairs** were visually reviewed. Each direction reads clearly and remains associated with the board while it is translated, scaled or restored. The compact arrow is smaller than the full reference but retains a clear silhouette and consistent design. The narrowest geometry clearance to the HUD is about **9.43 px** in the compact 20:9 case. Native crops show a visible gap there. The earlier **−0.07 to −0.40 px** arrow-to-board rectangle values do not produce visible contact with the grid ink. The native crops and a separate ink-distance probe confirmed visible separation for those cases. The hint remained visible through the held-hint resizing check and restored its original position. Unity's GraphicRaycaster reported no hits on the arrow.

## Loading logo and runtime limits

The original LoadingView iterator ran in isolation at the four mobile sizes under both full and compact safe areas. The saved duration remains **0.5 seconds**, using SmoothStep from the captured initial (0, 0) to (0, 800). At 0%, 25%, 50%, 75% and 100%, Y was **0, 125, 400, 675 and 800**. The endpoints matched Welcome and Main Menu for all **16** recipient/condition comparisons within 0.02 px. Loading logo code, timing, geometry and startup/navigation ownership stayed unchanged.

The Android SDK reported no connected device. No new build, device installation or live startup was performed. Device safe-area delivery, touch and swipe dispatch, real startup/handoff timing, store metadata and owner visual acceptance remain pending. Actual images in this packet are Unity **Edit Mode previews**. Motion/iterator samples use production methods inside those previews.

The SHA-256 comparison of **1,478 protected files** matched UIR-02 at entry and matched again at completion. Production assets, scene, scripts, graphical resources, metadata and atlas configuration were not changed. No additional correction to the seven paper dialogs, board fit, hint or logo is justified by the tested evidence. The Loading dialog finding is documented separately for owner review.

[Final layout comparison](UIR-03-Final-Layout-Comparison.jpg) · [Hint comparison](UIR-03-Hint-Comparison.jpg) · [Native visual evidence](UIR-03-Final-Visual-Evidence.zip) · [Owner acceptance checklist](UIR-03-Owner-Acceptance-Checklist.md)

