# Blockmates UIO-07.5 — Final UI optimization closure

## Saved Settings flag

The saved Unity Image at `DialogsCanvas/SafeArea/Dialogs/SettingsDialog/Content/Background/LanguagePanel/Button/Flag`, local component ID **430268974**, now resolves to [Flag_EN.png](../../Assets/Art/UI/Dialogs/Flag_EN.png). Unity set the serialized `m_Sprite` property and saved [SampleScene.unity](../../Assets/Scenes/SampleScene.unity). Reopening the saved scene in an isolated preview confirmed the new Sprite and the three existing language entries in order, English, French and Spanish. The existing Settings setup and selection code still reads that array.

The final 1080 × 1920 authored Edit Mode preview shows the flag in the Language row where the white square appeared. The preview read the saved scene and did not execute authentication, Cloud Save, or other external services. [Final Settings preview](UIO-07.5-Final-Settings-Preview.png) · [Unity serialized reference evidence](<C:/Users/haykh/.codex/backups/Blockmates/UIO-07.5-1797056892082/reference-correction.json>)

## Focused missing-reference check

The scan checked serialized `Sprite` pointers in scenes, prefabs, UI configurations, animation files and other serialized assets, and searched project source for retired asset names used in resource loads. The current game UI has **no unresolved Sprite references in the scanned scope**. There were no matches for the retired UI GUIDs or loading names. Six explicit null Sprite fields had zero file IDs and were distinguished from missing nonzero pointers.

The broader scan exposed **14 pre-existing missing nonzero Sprite pointers** in the optional TextMesh Pro `DropCap Numbers` example. The affected component is the TMP Sprite Asset at local file ID 11400000, `m_GlyphTable.Array.data[0..13].sprite`. Its [example asset](../../Assets/TextMesh%20Pro/Examples%20%26%20Extras/Resources/Sprite%20Assets/DropCap%20Numbers.asset) contains stale local Sprite IDs for the example PSD. Unity confirmed the fields resolve to null and found zero Sprite subassets in that PSD. The enabled SampleScene dependency graph did not include this example, and the production source scan found no matching load path. The example was left untouched. [Serialized pointer scan](<C:/Users/haykh/.codex/backups/Blockmates/UIO-07.5-1797056892082/resolved-sprite-references.json>) · [Example dependency and field check](<C:/Users/haykh/.codex/backups/Blockmates/UIO-07.5-1797056892082/tmp-example-check.json>)

## Fresh Android Editor validation

At stage entry, the current UI matched all 90 UIO-07.4 texture and Sprite geometry records and all 88 managed bindings. The only protected file that had changed since the prior snapshot was the scene. All saved owner changes in that scene were preserved. After the flag edit, the permanent builder’s direct Android validation passed using fresh target-specific packing. Cached inspection remained unverified. The actual generated pages, packed rectangles, Sprite identities, bindings, formats, mip counts and decoded atlas preview PNGs matched the fresh pre-edit baseline. The two existing 2048 cap permissions remain in place.

| Atlas | Android and iOS configured max | Actual Android dimensions | Primary pages | Sprites | Rect occupancy | Format | Payload |
| --- | ---: | --- | ---: | ---: | ---: | --- | ---: |
| LoadingAtlas | 1024 | 512 × 1024 | 1 | 4 | 91.70% | ASTC 6×6 | 235,296 B |
| LevelsAtlas | 512 | 512 × 512 | 1 | 10 | 71.28% | ASTC 8×8 | 65,536 B |
| MainMenuAtlas | 1024 | 1024 × 1024 | 1 | 9 | 68.53% | ASTC 6×6 | 467,856 B |
| WelcomeAtlas | 1024 | 512 × 1024 | 1 | 5 | 80.56% | ASTC 6×6 | 235,296 B |
| DialogsAtlas | 2048 | 1024 × 2048 | 1 | 34 | 71.68% | ASTC 6×6 | 935,712 B |
| GameplayAtlas | 2048 | 1024 × 2048 | 1 | 26 | 76.25% | ASTC 6×6 | 935,712 B |
| **Total** | | | **6** | **88** | **74.93%** | | **2,875,408 B** |

Each page has one mip level. Weighted occupancy uses actual packed rectangle area divided by total generated texture area. The 44 focused builder tests were previously recorded in UIO-07.4. This stage reran the unchanged permanent gate against the new scene. [Final atlas inventory](UIO-07.5-Final-Atlas-Inventory.csv) · [Current gate evidence](<C:/Users/haykh/.codex/backups/Blockmates/UIO-07.5-1797056892082/android-gate.json>)

## Android package and device verification

Unity's normal Android pipeline completed an isolated Development APK. The permanent atlas pre-build callback passed. Inspection of the APK's serialized Unity assets verified **six managed atlases, one primary texture page each and 88 valid Sprite-to-page bindings**. The packaged dimensions, ASTC formats and mip counts match the Android Editor table. Binding verification resolved the stored Path IDs from Unity’s serialized object table and cross-checked the object classes and byte offsets against Unity’s binary2text output. Android’s aapt2 confirmed that the APK is debuggable. The serialized compressed atlas payload is **2,875,408 bytes**. The entire APK occupies 75,326,872 bytes. [Development APK](<C:/Users/haykh/.codex/backups/Blockmates/UIO-07.5-1797056892082/Build/Blockmates-UIO-07.5-Android-Development.apk>) · [Serialized atlas and binding measurements](<C:/Users/haykh/.codex/backups/Blockmates/UIO-07.5-1797056892082/packaged-atlas-results.json>) · [Unity build report](<C:/Users/haykh/.codex/backups/Blockmates/UIO-07.5-1797056892082/build-final.json>)

APK SHA-256 `b771ad1edc9e62665f77576e3d0c7604ced56f65e2bafae7358bc42245562caa`.

Android device visual acceptance and performance remain unverified. The installed Editor lacks iOS support, so actual iOS packing and device rendering likewise remain unverified. No further physical resizing or atlas changes are technically justified by this closure check.

## Preservation and recovery

A SHA-256 comparison covered **1,476 protected files** under Assets, Packages and ProjectSettings. The sole difference was the one GUID substitution in the target scene component. All **90 PNGs** (9,268,031 bytes), Sprite identity/geometry, import metadata, atlas assets and policy, other scenes, prefabs, production scripts, packages and ProjectSettings matched stage entry. The original artwork backups were retained.

- [Stage-entry scene backup](<C:/Users/haykh/.codex/backups/Blockmates/UIO-07.5-1797056892082/before/Assets/Scenes/SampleScene.unity>) · [Protected-file comparison](<C:/Users/haykh/.codex/backups/Blockmates/UIO-07.5-1797056892082/protected-integrity.json>)
- Stage-entry scene SHA-256 `678f3995f346dca903c332505afbc675a7df5d20b4de73b98d6e44a8b8ec907f`
- Final scene SHA-256 `13e57786876a8b0d1e1b829c177acc4d49c7b3316badde2b1208cc22da6ce04a`
