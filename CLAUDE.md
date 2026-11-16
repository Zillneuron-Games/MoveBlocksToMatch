# CLAUDE.md

Entry point for Claude in **MoveBlocksToMatch**. The game ships as **Blockmates** and is made by Zillneuron. It is a Unity 6 sliding-block puzzle for Android and iOS. This file is kept short on purpose: detailed knowledge lives in `.claude/context/`. General working rules (safety, verification, reporting) are in `AGENTS.md`.

## Quick facts (verify in source if anything looks off)

- Unity `6000.6.3f1`. `ProjectSettings/ProjectVersion.txt` is authoritative. Rendering is URP. Input uses the legacy `UnityEngine.Input` API.
- There is one build scene, `Assets/Scenes/SampleScene.unity`. All UI runs in it through view switching (`Zillneuron.UILayout`).
- Game code is in `Assets/Scripts` plus `Assets/Settings/GlobalSettings.cs`. It compiles into `Assembly-CSharp` (C# 9, netstandard2.1). Most game types are in the **global namespace**. Account services use `Zillneuron.Blockmates.Services.SignIn`.
- There is no CLI build or test workflow, and the game has no tests. Build and validate in the Unity Editor (use Computer Use when needed). The `.csproj`/`.slnx` files are Editor-generated, so don't edit them.
- The Zillneuron packages `com.zillneuron.uilayout` and `com.zillneuron.ads` are **embedded** in `Packages/`, so edit them in place. `utilities`, `inapppurchase` and `web` come from Git and are cached in `Library/PackageCache`, so they are **read-only** here.
- **Secrets:** `Packages/manifest.json` and `Packages/packages-lock.json` contain GitHub credentials in some package URLs. Never print, copy, log or commit these values.

## Context files: what to read when

| File | Read it when the task involves… |
|---|---|
| `.claude/context/PROJECT_OVERVIEW.md` | orientation, features, repository layout |
| `.claude/context/ARCHITECTURE.md` | layers, patterns, decisions that must be preserved |
| `.claude/context/MODULES.md` | the responsibilities and boundaries of a module |
| `.claude/context/CODEBASE_INDEX.md` | **always** before modifying code: finding classes, files, members and dependents |
| `.claude/context/DEPENDENCIES.md` | packages, plugins, SDKs, asmdefs, platform integrations |
| `.claude/context/DATA_FLOW.md` | startup, gameplay loop, accounts/sync, purchases, ads, persistence keys |
| `.claude/context/CODING_CONVENTIONS.md` | writing or reviewing any code |
| `.claude/context/DEVELOPMENT_STATUS.md` | known bugs, debt, incomplete features, priorities |

Load only what the task needs. Do not read the whole repository by default.

## Mandatory protocol

**Before every development task**
1. Read this file.
2. Read the context documents relevant to the task (see the table above).
3. Locate the affected source files with `CODEBASE_INDEX.md`.
4. Open and read the actual implementations and their callers and dependencies.
5. Identify the impact on other modules (`DATA_FLOW.md`, `DEPENDENCIES.md`), on persisted data, and on Android/iOS parity.
6. Only then start implementing. Follow the user's workflow preferences, such as presenting a plan first for substantial or architectural changes.

**After every meaningful code change**
1. Identify which context documents the change affects.
2. Update only those documents so they describe the code as it now is, not as it was intended to be.
3. Update `CODEBASE_INDEX.md` whenever classes, public members, or file locations change.
4. Record significant architectural decisions in `ARCHITECTURE.md`. Record fixed or new issues in `DEVELOPMENT_STATUS.md`.
5. Bump the `Last verified` line of each edited document. Keep entries concise, and don't duplicate facts across files; link instead.

Don't rewrite context files that the change doesn't affect.

## Ground rules

- **Source code is the source of truth.** Context docs can be stale. Never assume that documented code still matches the repository. If a doc is incomplete, ambiguous, or contradicts the code, read the source and then fix the doc.
- Reuse existing components and patterns (`MonoSingleton<T>`, `AService<T>`, `ACompleteView`/`ADialog` + `*Parameters`, `AccountService` APIs, `GlobalSettings` for tunables) instead of creating parallel implementations.
- Preserve the established architecture unless the user explicitly asks to change it (see the "Decisions to preserve" section in `ARCHITECTURE.md`).
- PlayerPrefs keys, Cloud Save keys and the JSON shapes (`LevelsData`, `SettingsData`, `InventoryData`) are live player data. Change them only together with a migration.
- Call `AccountService` async APIs on the main thread. Never use `ConfigureAwait(false)` or `Task.Run` in game code.
- Keep Android and iOS behavior in parity. Guard platform code with `#if UNITY_ANDROID && !UNITY_EDITOR` / `#if UNITY_IOS && !UNITY_EDITOR`.
- Never edit `Library/PackageCache/**`, generated project files, or the stale `ProgressSync.*.csproj` files.
- Never claim that a compile, build or test succeeded unless it was actually run or observed in the Editor.
