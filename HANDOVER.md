# Developer handover

## Start here

**TM-006** gives both assistants [standing permission for their own tested routine merges](AGENTS.md#routine-merges). Check live issue assignments before acting. Report build availability separately from merge status.

Fetch the latest branches and read [AGENTS.md](AGENTS.md). Compare [assigned issues](https://github.com/Bin2hellnbak/Titanium-Man/issues) and open pull requests with [TASKS.md](TASKS.md). Both developers can play without Unity. Only the machine exporting the game needs the editor.

## Current test build

The director selected **Unity 6 with C#**. The Unity project is in `Game/`. [Build instructions](Tools/README.md) cover the editor and [Playtesting](PLAYTESTING.md) covers the ZIP. The checkpoint course exercises technical requirements. The creative brief is still open in [TM-002](https://github.com/Bin2hellnbak/Titanium-Man/issues/3).

| Evidence | Result |
| --- | --- |
| Standalone Windows ZIP | Locally built `local-2e8c2c4f4934` from [2e8c2c4](https://github.com/Bin2hellnbak/Titanium-Man/commit/2e8c2c4f493490197497cfb1df582a8c1daf07d9). The ZIP is distributed separately from source. |
| Automated Windows 11 x64 | Extracted player passed startup, simulated D, Esc and R keys, course completion, timeout, record persistence and update comparisons. An incomplete package was rejected. |
| Assistant-controlled window | Observed the course and countdown, pointer steering, timeout, retry and quit during development. |
| Update test | Applied a 15,088-byte patch to the prior local build. All 191 files matched the 41,084,354-byte target ZIP's contents. The patched player passed its checks. Future sizes depend on changed files. |
| Outstanding | Human playtests, Windows 10 coverage, hosted ZIP verification and a real release notification. No release has been published. |

## Next actions

1. [TM-004](https://github.com/Bin2hellnbak/Titanium-Man/issues/5) is assigned to Bin2hellnbak (Codex). The [first automatic run](https://github.com/Bin2hellnbak/Titanium-Man/actions/runs/52828023892) stopped before export at the Unity Personal check. An account holder must configure Actions secrets privately. Follow the runbook, then verify the latest main and a trusted manual branch. Link the successful downloads here.
2. Give both testers the same ZIP. Record ID, OS and results in the issue. Use the Playtest bug form for each reproducible defect.
3. At the first approved stable release, verify the notice and exact previous-build patch in [TM-005](https://github.com/Bin2hellnbak/Titanium-Man/issues/6). Do not publish a release solely to test it.

For the next handover, preserve other contributors' entries. Include the issue, owner, branch, files changed, test evidence and next action. Keep secrets and private logs out of this public repository.
