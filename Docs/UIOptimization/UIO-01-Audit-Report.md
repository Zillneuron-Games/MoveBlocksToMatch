# Blockmates UIO-01 — UI asset and Sprite Atlas audit

Audit date 2026-12-11. Active Editor data, the project’s serialized settings, and source PNG measurements describe the current workspace.

## Executive summary

All seven existing Android Editor preview pages exceed the 1024 × 1024 target on at least one side. Four are 4096 × 4096. The six V2 masters already follow the intended folder grouping. Three things explain the current oversize result. The effective caps are 2048 or 4096, 21 atlas-member sprites already exceed 1024 on a side, and whole-folder rectangular packing gives large nine-sliced or transparent rectangles the same packing footprint as fully used art. A cap of 1024 by itself cannot solve the oversized-sprite case. [Unity 6.6 Sprite Atlas Inspector reference](https://docs.unity.com/en-us/engine/6000.6/manual/unity2d/sprite/atlas/sprite-atlas-reference)

| Measure | Result |
| --- | --- |
| Source textures / live Sprite subassets | **96 / 95** |
| V2 master atlases / verified Android Editor pages | **6 / 7** |
| Preview pages exceeding 1024 × 1024 | **7 of 7** |
| Largest source by area | `Assets/Art/UI/Background.png`, **851 × 1849**, 1,573,499 px² |
| Longest source edge | **2172 px** in `Levels/Line2.png` and the Loading, MainMenu and Welcome `Label.png` files |
| Largest imported Sprite by area | `Assets/Art/UI/Dialogs/DialogPanelShadow.png`, **1448 × 1086**, 1,572,528 px² |
| Longest imported Sprite edge | **2048 px** in `Dialogs/Button1.png` and `Dialogs/BuyButton.png`, each **2048 × 490** |
| Largest verified atlas page | **4096 × 4096** in Dialogs, Gameplay, MainMenu and Welcome |
| Potentially oversized resources | **70** unique PNGs. The source or import exceeds 1024 on a side, or an atlas-member Sprite falls in the conservative padding band. |
| Current fit blockers | **21** atlas sprites exceed 1024 before padding. **8** more have a 1024-pixel edge and need a padding / boundary check. |
| Excessive transparent margins | **21** sources at the audit threshold of ≥20% possible rectangular area reduction |
| Exact duplicate sources | **9** byte-identical groups, **27** files involved, **18** copies beyond one per group |

## Project configuration

- Unity **6000.6.3f1** (revision `45d8eee7de74`), with **Android** as the active build target in the running Editor. The project uses uGUI in the enabled `Assets/Scenes/SampleScene.unity` scene. Sources are `ProjectSettings/ProjectVersion.txt`, `ProjectSettings/EditorBuildSettings.asset` and the running Editor title.
- Sprite Packer mode is **Sprite Atlas V2** (serialized `5`). Editor settings also serialize cache size `10`, legacy packer padding power `1` and no custom player packer policy. The six V2 importers each specify their own 4-pixel atlas padding. [Unity 6.6 SpritePackerMode](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/SpritePackerMode.html)
- Seven root canvases use Screen Space Overlay, display 0, pixel perfect off, Scale With Screen Size, **3135 × 1536** reference, **Match Width Or Height = 0.5**, and reference PPU **100**. Sorting orders are Background 0, Levels 1, Gameplay 2, MainMenu 3, Loading 4, Welcome 4 and Dialogs 5. `SafeAreaController.cs` updates the relevant anchors from `Screen.safeArea`. The project permits portrait and upside-down portrait and disables landscape autorotation. The level grid has **320 × 320** UI-unit cells and four portrait columns, with eight in the serialized landscape branch.
- The Android player serializes one texture format entry (`m_Formats: 03000000i`). The active Editor previews and the three live compressed standalone textures show ASTC. Android atlas overrides are Automatic with quality 100, Levels uses Low compression and the other five use Normal. iOS has explicit ASTC 6×6, except Levels at ASTC 8×8, and a minimum OS setting of 15.0. The atlas CSV records effective caps for both platforms. GPU support, texture decompression fallback and release-build output remain device/build validation items.
- Of 96 source importers, only root Background has enabled Android and iOS overrides. Its cap is **1024** on both, with Android Automatic/Normal and iOS ASTC 6×6. The other 95 inherit their default platform settings even where an inactive Android entry shows 2048. Default caps are 256 for 30, 512 for 30, 1024 for 9 (including Background), and 2048 for 27. The live Android import is RGBA32 for 93 and ASTC 6×6 for 3. All are bilinear and non-readable. Only `Gameplay/GreenTarget2.png` has mipmaps (11 live levels) and is the sole non-Sprite Texture2D. All 95 Sprites are Single with Tight importer meshes. Atlas Tight Packing is disabled.

## Atlas inventory

| Atlas and folder | Sprites | Configured cap Default / Android / iOS | Verified Android preview pages | Page payload MiB / total | Nominal rectangle density |
| --- | --- | --- | --- | --- | --- |
| [DialogsAtlas](../../Assets/Art/Atlases/DialogsAtlas.spriteatlasv2) / Dialogs | 35 | 4096 / 4096 / 4096 | 4096 × 4096 ASTC 6×6 | 7.12 / 7.12 | 80.12% |
| [GameplayAtlas](../../Assets/Art/Atlases/GameplayAtlas.spriteatlasv2) / Gameplay | 29 | 4096 / 4096 / 4096 | 4096 × 4096 ASTC 6×6 | 7.12 / 7.12 | 69.44% |
| [LevelsAtlas](../../Assets/Art/Atlases/LevelsAtlas.spriteatlasv2) / Levels | 11 | 2048 / 2048 / 2048 | 2048 × 2048 + 2048 × 2048 ASTC 8×8 | 1.00 + 1.00 / 2.00 | 54.35% |
| [LoadingAtlas](../../Assets/Art/Atlases/LoadingAtlas.spriteatlasv2) / Loading | 4 | 2048 / 2048 / 2048 | 1024 × 2048 ASTC 6×6 | 0.89 / 0.89 | 79.15% |
| [MainMenuAtlas](../../Assets/Art/Atlases/MainMenuAtlas.spriteatlasv2) / MainMenu | 9 | 4096 / 4096 / 4096 | 4096 × 4096 ASTC 6×6 | 7.12 / 7.12 | 36.26% |
| [WelcomeAtlas](../../Assets/Art/Atlases/WelcomeAtlas.spriteatlasv2) / Welcome | 5 | 4096 / 4096 / 4096 | 4096 × 4096 ASTC 6×6 | 7.12 / 7.12 | 33.52% |

Every atlas is Master V2, bound by default and included in build, with one recursive packable folder. All have rotation, tight packing, alpha dilation, mipmaps and Read/Write disabled. All have bilinear filtering, sRGB on, padding 4, block offset 1, no secondary texture settings and no custom packer. All effective atlas platform blocks specify no Crunch, no alpha splitting and inherited ETC2 fallback. The serialized general texture-settings cap is 2048 on all six. The Default/Android/iOS platform caps above are the relevant configured values. The verified sizes come from the Inspector preview for each atlas, including both Levels pages.

The seven base-level texture payloads total **31.36 MiB** using ASTC block-rounded byte counts. This estimate excludes engine and driver overhead. The inventory reports each page separately in its atlas row. Nominal packing density is the sum of imported Sprite rectangles divided by the total verified page area for the group. This shows scale, including sprite transparency, and excludes padding. Packed placement and the distribution of occupied pixels on each page would require a separate measurement.

## Membership and dependencies

- All **93** Sprite subassets in the six intended folders resolve to their one corresponding atlas. Folder membership counts are Dialogs 35, Gameplay 29, Levels 11, Loading 4, MainMenu 9 and Welcome 5. The Gameplay packable folder also contains the non-Sprite `GreenTarget2.png`, which contributes zero Sprite entries. No multi-atlas Sprite overlaps, missing intended Sprite members, incorrect packable-folder assignments or unrelated folder inclusions were found. Membership and counts are source-resolved from the exact packable GUID, folder enumeration and live subassets.
- Some usage crosses the folder boundaries. `Welcome/Button1.png` and `Welcome/Shadow.png` serve the Levels Back button as well as Welcome. `Dialogs/RestartIcon.png` is also the 256 × 256 UI-unit spinner in the loading dialog. `Assets/Art/Animations/UI/Loading.anim` animates one rotation over one second and has no Sprite object-reference curves. Loading logo art also moves through `LoadingView`, and the progress bar resizes at runtime. Configuration can be correct by asset folder while screens depend on another group's atlas.
- Exact duplicate groups are listed below. Decoded RGBA and comparisons ignoring RGB hidden under alpha zero found the same groups as SHA-256. Duplicate bytes can still have different imported sizes, borders, roles or lifetimes. Dialogs Shadow has border 460 on all sides, while several identical copies specify 320. Gameplay and Levels plain buttons import at 512 without borders, while the same image in MainMenu and Welcome imports at 1152 with 256-pixel sliced borders. The three logo icon sprites import at 1024, while the root launcher texture imports at 1254.
- Nine in-scope images had no direct GUID reference in scenes, prefabs, animations, controllers, materials or project/player data scanned for references. These are `Dialogs/Flag_USA.png`, `Dialogs/NotificationIcon.png`, `Gameplay/BlueTarget.png`, `Gameplay/GreenTarget.png`, `Gameplay/GreenTarget2.png`, `Gameplay/RedTarget.png`, `Gameplay/YellowTarget.png`, `Levels/Button1.png` and `Levels/Line2.png`. No UI Addressables dependency/configuration, bundle name, Resources placement or name-based UI sprite load was found. The production Resources call reads level JSON. Settings uses a serialized three-flag array and swaps sprites in code. LevelPanel swaps locked, next and normal assets, GameplayView swaps badge assets and the shop scene uses prefab Sprite overrides. The nine files are candidates for owner review before any removal or exclusion decision.

| Copies in Assets/Art/UI | Files |
| --- | --- |
| `Loading/Label.png`, `MainMenu/Label.png`, `Welcome/Label.png` | 3 |
| `Dialogs/MenuIcon.png`, `Gameplay/MenuIcon.png` | 2 |
| `Dialogs/PlayIcon.png`, `MainMenu/PlayIcon.png` | 2 |
| `Dialogs/Shadow.png`, `Gameplay/Shadow.png`, `Levels/Shadow.png`, `MainMenu/Shadow.png`, `Welcome/Shadow.png` | 5 |
| `Gameplay/ArrowIcon.png`, `Levels/BackIcon.png` | 2 |
| `Gameplay/SettingsIcon.png`, `MainMenu/SettingsIcon.png` | 2 |
| `Icon.png`, `Loading/Icon.png`, `MainMenu/Icon.png`, `Welcome/Icon.png` | 4 |
| `Dialogs/ButtonGreen.png`, `MainMenu/ButtonGreen.png`, `Welcome/ButtonGreen.png` | 3 |
| `Gameplay/Button1.png`, `Levels/Button1.png`, `MainMenu/Button1.png`, `Welcome/Button1.png` | 4 |

## Root cause analysis

### Confirmed in the current state

1. The six mobile platform overrides allow pages above 1024. `Assets/Art/Atlases/{Dialogs,Gameplay,MainMenu,Welcome}Atlas.spriteatlasv2.meta` each set Default, Android and iOS to 4096 and each has an observed 4096² page. `LevelsAtlas.spriteatlasv2.meta` and `LoadingAtlas.spriteatlasv2.meta` allow 2048 and their observed pages reach 2048 on at least one side.
2. Source-group membership includes 21 live imported Sprite rectangles with a side larger than 1024, spread across five masters. The widest are `Assets/Art/UI/Dialogs/{Button1,BuyButton}.png` at **2048 × 490**, followed by `Assets/Art/UI/Gameplay/HUDShadow.png` at **2003 × 785** and `Assets/Art/UI/Gameplay/Text1.png` at **1840 × 560**. Unity documents that an oversized input can cause the atlas packer to exceed the configured maximum. [Unity 6.6 Sprite Atlas Inspector reference](https://docs.unity.com/en-us/engine/6000.6/manual/unity2d/sprite/atlas/sprite-atlas-reference)
3. `Assets/Editor/UiSpriteAtlasBuilder.cs` enforces one whole folder per atlas, rectangle packing and four-pixel padding. The callback preserves platform caps on existing atlas importers. It initializes **new** masters to **2048**. A routine build using this code therefore has no enforcement for a 1024 output target.

### Probable contributors

- Rectangular area load and whole-folder membership increase page pressure. Dialogs contains **13.44 million** imported rectangle pixels before padding, Gameplay **11.65 million**, and Loading **1.66 million** across four sprites. Loading has no strict >1024 blocker. Its one 1024 × 2048 preview is consistent with the group having more imported rectangle area than a single 1024² page and two exact-width inputs. That evidence does not isolate Unity's individual edge-placement decisions.
- Large interior transparency, visual copies in different folders, and repeated 1254² shadows increase area where tight packing is off. Five Shadow PNGs have identical source bytes and occupy **7.86 million** nominal rectangle pixels combined across five atlases. Their internal transparent interiors leave little useful crop margin. The ordinary four-pixel spacing becomes relevant at the boundary, but the current evidence does not indicate that unusually large padding caused the 4096 pages.

### Potential causes requiring verification

- The earlier optimization run's exact inputs, platform selection, ordering and log are unavailable. Current source, cache and builder behavior explain the observed baseline, while a historical sequence or a specific previously generated page cannot be attributed to an unverified run.
- A sprite with a 1024-pixel edge fails a conservative two-sided 4-pixel reservation (usable side 1016). Unity may handle outer-page edges differently from internal spacing. Eight such sprites are flagged for a future measured fit check. The 21 sprites already longer than 1024 are independent of that padding assumption.
- Player packing can differ from the existing Editor preview. The audit observed Android cache pages. iOS page sizes, page assignment for each sprite, GPU fallback and actual runtime memory require a future approved build or inspection on the target platform.

## Root resources and visual risks

- `Assets/Art/UI/Background.png` is a full-bleed, aspect-unchecked Simple Image on BackgroundCanvas and also an Android adaptive-icon layer at a 432 × 432 slot. It is 851 × 1849 RGB on disk and **471 × 1024** ASTC in the live Android import, with no alpha margin. Keep it standalone during the next atlas experiment. A separate paper/background decision should respect full-device coverage, texture grain and the Android adaptive mask.
- `Assets/Art/UI/Icon.png` supplies the other Android adaptive launcher layer at that 432 × 432 slot. It is 1254 × 1254 on disk and remains 1254 × 1254 in the live import. No scene Sprite reference or iOS icon slot assignment was found for the root GUID. Keep the launcher import standalone. Its three byte-identical UI siblings supply the screen brand art and have their own geometry, import settings and startup requirements.
- Preserve slice borders and pivot intent for dialog panels, button corners and soft shadows. Preserve the paper grain and hand-drawn outlines on the Board Grid, logo lettering, buttons, blocks and checkers. A rectangle reduction based on an alpha bounding box requires revalidating the sprite position, visual scale, soft fringes, and rotation center even where border values are zero.

## Evidence and next step

The [texture inventory](UIO-01-Texture-Inventory.csv) records source PNG data and live Android texture and Sprite data. The [atlas inventory](UIO-01-Atlas-Inventory.csv) records existing preview pages. The [oversized resource assessment](UIO-01-Oversized-Assets.md) gives per-asset layout evidence and margin findings. The [optimization candidates](UIO-01-Optimization-Candidates.md) give owner-review options.

Display sizes are derived from serialized uGUI layouts and the installed CanvasScaler implementation. Exact drawn bounds on mobile devices, frame-dependent layout, prefab override geometry where unresolved, and the project's supported-device maximum were unavailable. Source import payload estimates describe standalone Android textures before atlas substitution. They cannot be summed with packed texture estimates to infer player memory. iOS dimensions and built-player page inventories were unavailable in the active Android session. The seven preview measurements, all live texture and Sprite reads, and the two CSVs can be reconciled without triggering an atlas repack.

After owner review, the highest-value experiment is an isolated, measured 1024 packing trial on Loading plus a small Settings toggle test for the first large artwork reduction. Select device targets and approve any fresh pack or temporary tooling before that trial. Record every Android and iOS page against the hard 1024 × 1024 requirement and compare visual baselines before deciding whether any source changes are warranted.
