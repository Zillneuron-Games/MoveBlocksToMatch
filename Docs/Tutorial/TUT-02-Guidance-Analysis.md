# Blockmates TUT-02 — Guidance analysis

**Recommendation.** Use a generated read-only Level 1 state-to-direction table. It has a safe cue for all 161 reachable non-goal boards and every recommendation shortens the solution by one move. The current level data and ordinary hint solver can remain unchanged.

## State coverage and actual movement

The authored portrait board is seven visible rows and five columns. Logical `x` is the visible row, and logical `y` is the visible column. The state is the ordered pair of red and blue cells. Red starts at (5,1), blue at (1,0), and their target rows are 1 and 0 respectively. There are no static pieces or grey blocks. [Level JSON](../../Assets/Resources/Data/1.json) · [TUT-01 engine and oracle evidence](TUT-01-Level-One-Analysis.md)

A Level 1-only independent search applied one-cell shared movement, front-to-back collision resolution, board limits, and the same-row terminal result. It expanded forward from the shipped start and stopped at win or loss. Reverse breadth-first distances from the goal selected moves that decrease distance by exactly one. The eight-swipe start distance matches the independent repository oracle.

| Check | Result |
| --- | ---: |
| Reachable safe states, including goal | 162 |
| Reachable non-goal states with a safe distance-reducing cue | 161 |
| Legal terminal same-row transitions from reachable states | 8 |
| Winning swipes from reachable boards | 4 |
| Longest shortest distance among the safe states | 9 swipes |
| Independent successor cases checked against real Unity movement | 1,204 |
| Differences in position, move result, win or same-row error | 0 |

The engine comparison ran 644 direction probes from the reachable non-goal boards and 560 from all 140 ordered same-row arrangements. It used the real `AGame` through the existing Edit Mode board harness, compared every outcome, and did not alter the authored level. The generated lookup also follows a decreasing-distance route to the goal from every non-goal entry. [Movement and outcomes](../../Assets/Scripts/Game/AGame.cs) · [Engine harness](../../Assets/Tests/Editor/GameplayTestHarness.cs) · [Raw state and engine results](TUT-02-Visual-Evidence.zip)

## Guide strategy

| Option | Finding |
| --- | --- |
| A · Direct stock solver | `new Hint(board, limit).GetHint()` works on a read-only snapshot. Calling only this class avoids inventory, ads, purchases, ordinary hint publication and gameplay writes. The paid path in `GameplayManager.HandleHintButtonClick` owns those checks, spend and publication. The solver has no explicit Level 1 row rule. TUT-01 sampled all 161 reachable non-goal boards, yielding legal advice in every case. Four selected moves did not decrease the known shortest distance, and repeated advice from the start took nine moves. On any implementation using this option, schedule once per settled board and discard stale results. |
| B · Generated Level 1 table | Offline breadth-first search verified against the engine yields one distance-reducing direction per reachable non-goal state. Constant-time read on a settled accepted board. No search every frame, worker tasks, inventory calls or gameplay mutation. Uses a fixed tie order with explicit optimal introductory preferences. |
| C · Runtime Level 1-only search | A tiny reverse BFS is feasible. It would still introduce runtime movement modeling, invalidation, and edge-case handling. Consider only if Level 1 begins changing regularly. |

Use the authored teaching choice at the start and at the known first-move boards. Encode subsequent choices by ordered cell indices, for example `(redX * 5 + redY) * 35 + blueX * 5 + blueY`. A 1,225-entry byte table is a small deterministic format. Reserve a no-cue entry for the goal and absent states. Keep the direction mapping explicit and protect the data with an authored-level fingerprint and replay tests. An absent or invalid state suppresses questionable guidance and logs development-only diagnostics once. It never completes the tutorial or falls back to paid hint issuance. Recompute the table if a future approved change alters Level 1. [Stock solver](../../Assets/Scripts/Hint/Hint.cs) · [Paid issuance and move events](../../Assets/Scripts/Manager/GameplayManager.cs)

## Why the row rule is correct

When both blocks share logical `x`, they occupy distinct visible columns. A horizontal swipe changes logical `y` and leaves both in the same row. A vertical swipe changes logical `x`: both blocks have the same row-boundary distance and are in distinct columns, so both move one row or both are blocked by the edge. There are no static or third movable blocks to make their vertical movement differ. Thus ordinary swipe movement cannot separate an aligned pair into two target rows.

All 140 same-row ordered arrangements still had at least one legal move. The 560 direction probes included 492 accepted moves and every endpoint remained on a shared row. The actual game raises `AvailableSteps` for Level 1 at landing. Five Up swipes from the opening give red (0,1) and blue (0,0), a concrete example with additional legal swipes and no route to the target row pair. The existing error state and Restart action remain appropriate. Undo is a history operation and is gated out in the existing error state.

Preserve `DoubleGame.CheckLevelSpecificErrors`. This conclusion depends on the two-block, obstacle-free Level 1 setup and the relative target rows. Other levels can have blockers, different targets and more pieces. Use the revised wording only for the Level 1 row failure. [Level 1 rule](../../Assets/Scripts/Game/DoubleGame.cs) · [Gameplay state and input gates](../../Assets/Scripts/Manager/GameplayManager.cs) · [Revised copy](TUT-02-Final-Tutorial-Design.md)
