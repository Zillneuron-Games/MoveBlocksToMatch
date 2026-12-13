# Blockmates TUT-01 — Level 1 analysis

**Recommendation.** Keep the current Level 1. It has two blocks, an eight-swipe shortest solution and a clear opening swipe that moves both. The first-level restriction on sharing a visible row needs an explanation because the current failure message gives the player no reason for the restart.

## Actual board

Level 1 is stage 1, game 1, with an authored minimum of eight accepted moves. The level file has no grey movable pieces or static obstacles. The equal green start and target are the data sentinel for a two-color game. Unity constructs a `DoubleGame` on a 7 × 5 logical grid. The portrait scene displays five columns and seven rows. [Level data](../../Assets/Resources/Data/1.json) · [LevelData](../../Assets/Scripts/Game/Data/LevelData.cs) · [GameplayManager](../../Assets/Scripts/Manager/GameplayManager.cs)

| Piece | Logical `(x,y)` | Visible cell, 1-based from top left |
| --- | --- | --- |
| Red block | (5,1) | Column 2, row 6 |
| Blue block | (1,0) | Column 1, row 2 |
| Red target | (1,3) | Column 4, row 2 |
| Blue target | (0,3) | Column 4, row 1 |

| Screen swipe | Logical direction |
| --- | --- |
| Up | Left, x − 1 |
| Down | Right, x + 1 |
| Left | Down, y − 1 |
| Right | Up, y + 1 |

### Movement, failure, and scoring

- A swipe attempts to move every movable block one cell in the same direction. Grid edges and occupied cells can hold a block in place. A trailing block may follow into a vacated cell during the same swipe. The step count increases once if at least one block moves. A no-op swipe leaves the board, step count and undo history intact. A successful Undo restores the saved positions and step count. [Input handling](../../Assets/Scripts/Manager/InputManager.cs) · [Move and Undo rules](../../Assets/Scripts/Game/AGame.cs)
- Level 1 alone raises `AvailableSteps` when red and blue have the same **logical x** after landing. This means the same **visible row**. Aligning their visible columns is allowed and required at the goal. Five consecutive Up swipes reproduce the error. The existing English dialog says “There are no more moves available” and offers Restart. Its text does not explain the row restriction. The usual Undo action is gated out in the gameplay error state. [Level 1 restriction](../../Assets/Scripts/Game/DoubleGame.cs) · [Gameplay states](../../Assets/Scripts/Manager/GameplayManager.cs) · [English translation](../../Assets/StreamingAssets/Translations/EN.json)
- Both colors must occupy their own target at the same time. The game checks the match once the slide settles, runs the normal win and result path, saves the best attempt and unlocks Level 2. The general too-many-moves check runs after a nonwinning slide when the step count exceeds 998. Steps on a completed attempt matter for stars. Level 1 awards three stars at eight moves, two at nine or ten, and one above ten. The scoring minimum is not a move budget. [Game completion order](../../Assets/Scripts/Game/AGame.cs) · [Progress recording](../../Assets/Scripts/Game/Data/LevelStartData.cs) · [Stars](../../Assets/Scripts/Services/SignIn/ProgressRules.cs) · [Global settings](../../Assets/Settings/GlobalSettings.asset)

## Verified openings and solution

Each opening was replayed through the real `AGame` in Unity Edit Mode and accepted without an error.

| First screen swipe | Red after | Blue after | Blocks moved | Shortest finish including this opener |
| --- | --- | --- | ---: | ---: |
| Up | (4,1) | (0,0) | 2 | 8 |
| Down | (6,1) | (2,0) | 2 | 10 |
| Left | (5,0) | (1,0) | 1 | 8 |
| Right | (5,2) | (1,1) | 2 | 9 |

The existing independent test oracle gives logical `LLLLDUUU`, which maps to screen **Up, Up, Up, Up, Left, Right, Right, Right**. Unity replayed it through the real movement engine and completed the level in eight accepted moves with no errors. [Oracle fixture](../../Assets/Tests/Editor/OracleSolutions.cs) · [Engine replay test](../../Assets/Tests/Editor/LevelDatabaseTests.cs)

| Step | Screen swipe | Red | Blue |
| ---: | --- | --- | --- |
| 0 | Start | (5,1) | (1,0) |
| 1 | Up | (4,1) | (0,0) |
| 2 | Up | (3,1) | (0,0) |
| 3 | Up | (2,1) | (0,0) |
| 4 | Up | (1,1) | (0,0) |
| 5 | Left | (1,0) | (0,0) |
| 6 | Right | (1,1) | (0,1) |
| 7 | Right | (1,2) | (0,2) |
| 8 | Right | (1,3) | (0,3) |

An independent breadth-first search explored 162 reachable safe states including the goal. It found 70 eight-swipe routes, split equally between Up and Left openers. All reachable safe states retained a route to the goal. The state graph excludes post-error branches and stops at a win. Its metric counts accepted forward swipes.

The production `Hint` solver is callable on a `Board` snapshot without spending inventory. It models movement and targets without an explicit Level 1 row predicate. Evaluated on all 161 reachable non-goal states, its selected move stayed legal in each case. In 157 cases it reduced the independently computed remaining distance by one, and in four it kept it unchanged. Repeated stock advice from the starting board produced a nine-move route in this probe. This favors an authored two-cue lookup for onboarding. The paid hint remains its own feature. [Hint search](../../Assets/Scripts/Hint/Hint.cs) · [Paid hint path](../../Assets/Scripts/Manager/GameplayManager.cs)

## Teaching implication

Open with **Up**, which moves red and blue together. Recommend Up again from the usual board so the player sees blue stay at the edge while red advances. The two matching targets can then pulse once and the player can finish freely. If the player opens Left, Up is a safe second cue that demonstrates both moving and remains on an eight-move path. Keep the row restriction and explain it in the Level 1 loss dialog. A different layout offers no clear benefit if the existing rule is legible.

[Visual evidence and verification data](TUT-01-Visual-Evidence.zip) · [Tutorial UX proposal](TUT-01-Tutorial-UX-Design.md)
