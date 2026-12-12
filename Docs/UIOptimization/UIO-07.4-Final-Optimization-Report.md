# Blockmates UIO-07.4 — Final asset optimization and atlas reconstruction

## Result

All six V2 Master atlases packed to **one primary Android Editor texture each**. The final inventory contains **90 PNGs, 90 Sprite subassets and 88 packed Sprites**. UIO-07.4 physically resized **28 PNGs** and corrected the Sprite metadata of **five owner-resized PNGs** without changing their image bytes. The optimized assets remain active in Unity.

Source PNG size fell from **9,869,248 to 9,268,031 bytes** during UIO-07.4. The compressed Android atlas payload fell from **4,240,288 to 2,875,408 bytes**, a **32.2%** reduction. One broken saved Settings Image reference remains open. It did not prevent the fresh pack.

## Owner changes and references

The owner removed **Dialogs/Flag_GB.png** and **Dialogs/Flag_USA.png**, added **Dialogs/Flag_EN.png**, and physically resized **CloseButton**, **Grid**, **MainMenu/Button1**, **Welcome/Button1** and **Welcome/ButtonGreen**. No other continuing PNG changed size or byte count from UIO-07.3. The retired assets and their metadata remain absent.

The [saved Settings Image](../../Assets/Scenes/SampleScene.unity) at line **9905**, component file ID **430268974**, is on **DialogsCanvas/SafeArea/Dialogs/SettingsDialog/Content/Background/LanguagePanel/Button/Flag**. Its `Image.m_Sprite` still refers to the deleted Flag_GB GUID. The raw authored preview shows a white square at this spot. This is a broken nonzero reference. Six separate zero-file-ID Sprite fields found in the scan were empty assignments.

The SettingsDialog `languageFlags[0]` entry at line **26584** resolves to the new **Flag_EN** Sprite. In the normal setup path, `SettingsDialog.SetUp` assigns the flag from this array to the same Image. The in-memory English setup preview shows the correct flag. The saved scene field remains unresolved. The owner can assign Flag_EN to that exact Image field when approving a scene edit. The reference scan found no stale Flag_USA binding, matching production load path, or applicable project Addressables settings. [Settings setup code](../../Assets/Scripts/UI/Dialogs/SettingsDialog.cs) · [Reference audit and preview images](UIO-07.4-Final-Atlas-Evidence.zip)

## Sprite geometry and physical reductions

The five owner PNGs had retained earlier PPU or borders. The correction scaled their effective import metadata from the last validated physical-to-logical relationship. It preserved GUIDs, file IDs, normalized pivots and the existing authored RectTransforms. The close button and grid are Simple Images. Their rendered authored bounds stayed fixed while the corrections restored native Sprite size. The MainMenu and Welcome buttons had distorted slice corners at stage entry. Their metadata corrections restored the logical corner proportions at the lower physical resolutions.

| Owner-resized texture | Owner PNG dimensions | Effective PPU before → final | Sprite border per side before → final |
| --- | --- | ---: | ---: |
| Dialogs/CloseButton | 128 × 128 | 6.25 → 3.125 | 0 → 0 |
| Gameplay/Grid | 371 × 512 | 74.2 → 37.1 | 0 → 0 |
| MainMenu/Button1 | 384 × 384 | 38.889 → 33.333 | 99.556 → 85.333 |
| Welcome/Button1 | 256 × 256 | 41.667 → 22.222 | 106.667 → 56.889 |
| Welcome/ButtonGreen | 256 × 256 | 41.667 → 22.222 | 106.667 → 56.889 |

The additional PNG resizes used premultiplied-alpha, linear-light Lanczos resampling from the backed-up owner-state files. The final dimensions were checked against both PNG headers and Unity imports. In addition to the examples below, the full inventory records 19 Dialogs, seven Levels and two Welcome physical reductions. [Final texture inventory](UIO-07.4-Final-Texture-Inventory.csv)

| Texture | Stage-entry PNG | Final PNG |
| --- | --- | --- |
| Dialogs/WindowBackground1 | 516 × 768 | 430 × 640 |
| Dialogs/AboutUsIcon | 256 × 256 | 192 × 192 |
| Dialogs/CapsuleShadow | 256 × 144 | 208 × 117 |
| Levels/ButtonLevel, gray and green | 256 × 256 | 176 × 176 |
| Levels/Shadow | 256 × 256 | 160 × 160 |
| Welcome/Icon | 480 × 480 | 448 × 448 |
| Welcome/Shadow | 248 × 248 | 224 × 224 |

The static authored comparisons cover **1080 × 1920, 1440 × 3200 and 2048 × 2732**. The shared slice fixtures retained their compact breakpoint counts after optimization. Relative to the geometry-corrected baseline, packed padding moved some measured mesh edges by up to **10.12 px** on the Welcome shadow and **4.02 px** on a Levels tile. At the tablet size, the Welcome and Levels shadow-darkening centroids each moved less than **0.31 px**. The Gameplay HUDShadow kept its PNG, padding and sampled mesh. Smaller tile and icon ink is slightly softer at tablet scale. The reviewed layouts retained readable edges, color and shadow alignment. A physical-device or animated comparison was outside the Editor tests.

## Final pack

| Atlas | Sprites | Configured maximum | Actual dimensions | Pages | Rectangle occupancy | Payload |
| --- | ---: | ---: | --- | ---: | ---: | ---: |
| LoadingAtlas | 4 | 1024 | 512 × 1024 | 1 | 91.70% | 235,296 B |
| LevelsAtlas | 10 | 512 | 512 × 512 | 1 | 71.28% | 65,536 B |
| MainMenuAtlas | 9 | 1024 | 1024 × 1024 | 1 | 68.53% | 467,856 B |
| WelcomeAtlas | 5 | 1024 | 512 × 1024 | 1 | 80.56% | 235,296 B |
| DialogsAtlas | 34 | 2048 | 1024 × 2048 | 1 | 71.68% | 935,712 B |
| GameplayAtlas | 26 | 2048 | 1024 × 2048 | 1 | 76.25% | 935,712 B |
| **Total** | **88** | **2048 highest** | | **6** | **74.93%** | **2,875,408 B** |

Occupancy divides the measured non-overlapping packed rectangle area by the generated texture area. Transparent pixels inside a rectangle are included. The inventory records all Sprite names and rectangles, unused area, texture format, mip count and compressed block payload. [Final atlas inventory](UIO-07.4-Final-Atlas-Inventory.csv) · [Clean and labeled native Unity previews](Evidence/UIO-07.4)

- **Levels.** A first 512 trial left the separator on a second page. The targeted tile, button and shadow profile fit all ten without reducing its 256 × 16 separator further. A 256 square is below the final occupied area of about 186,855 px².
- **Welcome.** Modest logo and shadow reductions fit a 512 × 1024 page. A 512-cap trial softened branding and generated two pages.
- **MainMenu and Loading.** Both retain their 1024 caps. The 512 MainMenu trial softened brand and button edges and still generated two pages. The unchanged Loading group occupies about 480,783 px². Its earlier reduced 512 trial also generated two pages.
- **Dialogs.** The smallest 1024 variant packed one page but visibly softened the full-screen paper grain and outer marker strokes in Settings and Confirmation. Two better-detail 1024 variants generated two pages each. The 640-long-edge panel with selected smaller controls produced one 1024 × 2048 texture at the retained 2048 cap. The broad panel shadow and the new English flag kept their owner-state resolution.
- **Gameplay.** The owner’s smaller grid already changed the actual page from a 2048 square to 1024 × 2048. The reduced 1024 test still needed two pages after shrinking blocks, icons and HUD controls, with softer block detail. The final pack retains the owner’s 371 × 512 grid and the 256 × 128 HUD shadow. The visual trials did not establish a smaller acceptable single-page configuration for any group.

The root **851 × 1849 Background** and **1024 × 1024 Icon** remain standalone at their owner-state sizes. Branding, the large dialog panel and the broad panel shadow remain larger than ordinary controls due to their display roles.

## Historical comparison

| Metric | UIO-01 | UIO-06 Hybrid | UIO-07.3 | Owner entry | UIO-07.4 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Source PNGs | 96 | 96 | 91 | 90 | 90 |
| Source PNG bytes | 99,250,374 | 99,250,374 | 11,322,844 | 9,869,248 | 9,268,031 |
| Source pixel area | 123,630,586 | 123,630,586 | 10,187,747 | 9,120,227 | 8,309,523 |
| Managed Sprites | 93 | 93 | 89 | 88 | 88 |
| Logical atlases | 6 | 6 | 6 | 6 | 6 |
| Actual Android pages | 7 | 28 | 6 | 6 | 6 |
| Weighted rectangle occupancy | Unavailable | 87.24% | 54.23% | 55.37% | 74.93% |
| Compressed atlas payload | 32,888,160 B estimated | 11,756,944 B | 5,176,000 B | 4,240,288 B | 2,875,408 B |

| Atlas | UIO-01 | UIO-06 Hybrid | UIO-07.3 | Owner entry | UIO-07.4 |
| --- | --- | --- | --- | --- | --- |
| Loading | 1024 × 2048 | 2 × 1024² | 512 × 1024 | 512 × 1024 | 512 × 1024 |
| Levels | 2 × 2048² | 2 × 1024² | 1024² | 1024² | 512² |
| MainMenu | 4096² | 5 × 1024² | 1024² | 1024² | 1024² |
| Welcome | 4096² | 4 × 1024² + 1024 × 512 | 1024² | 1024² | 512 × 1024 |
| Dialogs | 4096² | 6 × 1024² + 512² | 2048² | 2048² | 1024 × 2048 |
| Gameplay | 4096² | 6 × 1024² + 512² | 2048² | 1024 × 2048 | 1024 × 2048 |

Owner changes saved **1,453,596 source bytes** and **935,712 atlas bytes** relative to UIO-07.3. This stage saved a further **601,217 source bytes** and **1,364,880 atlas bytes**. The UIO-01 inventory lacked packed Sprite rectangles. Its nominal imported-area ratios were excluded from the occupancy comparison. Atlas payload is measured from page block formats and dimensions. These figures do not measure runtime GPU memory or APK size. [UIO-01 inventory](UIO-01-Atlas-Inventory.csv) · [UIO-06 inventory](UIO-06-Final-Atlas-Inventory.csv) · [UIO-07.3 inventory](UIO-07.3-Final-Atlas-Inventory.csv)

## Validation and recovery

The permanent builder passed read-only inspection, repeated synchronization with zero changes, targeted packing and fresh full Android build validation. The gate measured six primary pages, 88 bindings and 2,875,408 compressed bytes. All **44 focused Unity Edit Mode tests passed**. Cached, missing, wrong-platform and multiple-page evidence remains fail-closed.

The protected file check covered **1,476 paths**. The only changes were 28 physical PNGs, 33 Sprite metadata files, the Levels atlas metadata and the builder configuration. The builder reconciles its required flag paths and configures Levels at 512 for Default, Android and iOS. Existing atlas GUIDs, folders, compression, quality, padding, rotation, tight packing, filtering and other packing settings were preserved. Actual iOS packing and device rendering remain unverified because iOS support is unavailable in this Editor. The saved Settings Image reference and owner visual acceptance remain open. [Verified 208-file backup and safe rollback](UIO-07.4-Rollback-Manifest.md)
