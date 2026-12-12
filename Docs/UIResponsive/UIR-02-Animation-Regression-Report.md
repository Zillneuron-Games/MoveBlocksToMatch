# Blockmates UIR-02 — Animation regression report

## Loading logo

The existing `LoadingView.MoveLogoSmoothly` iterator ran against the saved scene in disposable Edit Mode previews with startup services bypassed. The unchanged 0.5-second SmoothStep trajectory matched UIR-01.

| Normalized progress | 0% | 25% | 50% | 75% | 100% |
| --- | ---: | ---: | ---: | ---: | ---: |
| Anchored X | 0 | 0 | 0 | 0 | 0 |
| Anchored Y | 0 | 125 | 400 | 675 | 800 |

Checks cover full-safe 19.5:9, 18:9, 16:9 and 20:9 and the same four sizes with synthetic top/bottom insets. Welcome and Main Menu receiving boxes match the Loading endpoint in the captured coordinate space. The same iterator retained its local 50% pose when a disposable preview changed resolution or insets mid-move. The previously observed replay behavior persists. Relaunching the same Loading instance starts at the position it already holds. The normal navigation sequence does not replay Loading.

## Gameplay movement and shadows

The actual BlockMotionGroup and production GameplayView fit ran on a scene-authored block and tiles. At 50% of a 0.2-second slide, a 120 px top and 72 px bottom inset was applied at 1080 × 1920. The board changed from factor 1 to 0.916345. The block's anchored position, its local shadow pose and its parent stayed the same at the boundary change. All layers remained aligned. The block reached its exact target in both anchored coordinates and the captured screen geometry, with a measured landing error of 0 px. The gameplay viewport returned to its authored pose after the hidden-to-visible restoration check.

All 88 focused Unity Edit Mode tests passed against the final source. This includes 11 board-fit and hint cases, 18 movement, 1 hint, 23 undo/completion, 34 progression/stars and 1 result-audio case. These tests and the isolated motion probe exercise game behavior and board registration. Full gameplay navigation and actual touch/swipe dispatch on a device remain pending.

## Other UI animation and overlays

- The actual LoadingBar fill method updated its horizontal normalized anchor at 0, 25, 50, 75 and 100%, retaining zero offsets.
- The existing one-second loading-dialog spinner clip was directly sampled at those five times for the three primary mobile aspect ratios. Its local Z rotation profile is unchanged.
- The Gameplay Menu button used its existing press/release effects. Synthetic left/right pointer positions produced +1.5° and −1.5° local tilt. The release reached 1.03× scale and returned to 1.00×. The probe invoked the existing motion code without clicking the button.
- The existing modal dimmer controller was activated and dismissed on the corrected Confirmation scene. The dimmer appeared in Unity's GraphicRaycaster results and was removed on finish. Dynamic Settings, Shop and other service-dependent navigation callbacks were not invoked.

Native screenshot frames and machine-readable positions are in the [UIR-02 Visual Evidence ZIP](UIR-02-Visual-Evidence.zip). Device frame scheduling, full startup and handoff, real cutout events, platform touch input, and physical-device visual acceptance remain unverified.




## Adaptive Hint Indicator

The four Images still use the existing show and clear events. They keep the selected Sprite, direction, initial visibility, and authored rotations. There is no existing motion or timing track for the arrows. The held screen-right hint was rendered through nine stages while the inset geometry increased and then reversed. It remained visible, held its direction and followed the board's upper edge. Each reverse sample matched its forward counterpart and restored the starting pose. A separate reactivation sample displayed the screen-left hint at the compact pose after clearing the old hint.

The Unity GraphicRaycaster reported zero hits on the arrow throughout the held-hint sequence. The archive contains native frames of both the held hint and the direction switch. Device touch dispatch and hardware safe-area event timing remain unverified.
