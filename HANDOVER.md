# Developer handover

## Start here

**TM-006** gives both assistants [standing permission for their own tested routine merges](AGENTS.md#routine-merges). Check live issue assignments before acting. Report build availability separately from merge status.

Fetch the latest branches and read [AGENTS.md](AGENTS.md). Compare [assigned issues](https://github.com/Bin2hellnbak/Titanium-Man/issues) and open pull requests with [TASKS.md](TASKS.md). Both developers can play without Unity. Only the machine exporting the game needs the editor.

## Current test build

**[v0.1.1](https://github.com/Bin2hellnbak/Titanium-Man/releases/tag/v0.1.1)**. Bin2hellnbak (Codex) updated the mesh, foot contacts, map surfaces and audio on `feat/tm-008-shoe-foley`. The original mesh had hands joined to the coat. A player spotted remnants of the hands on the hips after separation. Both jacket sides now have new panels with pinstriped fabric. Retest both sides and [the surface changes](https://github.com/Bin2hellnbak/Titanium-Man/issues/16) along the [walking route](PLAYTESTING.md#extract-and-play).

## First 3D release

**[TM-007](https://github.com/Bin2hellnbak/Titanium-Man/issues/14) · North Quay**. Bin2hellnbak (Codex) built the [3D movement prototype](Game/Assets/Harbor/README.md) on `feat/tm-007-3d-movement`. The director approved sharing the supplied character and publishing the locally verified Windows ZIP as [v0.1.0](https://github.com/Bin2hellnbak/Titanium-Man/releases/tag/v0.1.0). Follow the [3D test route](PLAYTESTING.md#extract-and-play). Test the new jacket seam while sprinting, both views, wall clearance and a real controller. Keep the broader creative brief with the owner of #3.

## Previous checkpoint trial

The director selected **Unity 6 with C#**. The Unity project is in `Game/`. [Build instructions](Tools/README.md) cover the editor and [Playtesting](PLAYTESTING.md) covers the ZIP. The checkpoint course exercises technical requirements. The creative brief is still open in [TM-002](https://github.com/Bin2hellnbak/Titanium-Man/issues/3).

| Evidence | Result |
| --- | --- |
| [Windows Playtest 1](https://github.com/Bin2hellnbak/Titanium-Man/releases/tag/v0.1.0-playtest.1) | [Download the standalone ZIP](https://github.com/Bin2hellnbak/Titanium-Man/releases/download/v0.1.0-playtest.1/TitaniumMan-Win64-local-2e8c2c4f4934.zip). Built locally from [2e8c2c4](https://github.com/Bin2hellnbak/Titanium-Man/commit/2e8c2c4f493490197497cfb1df582a8c1daf07d9). The anonymous download matched the original SHA-256 and all 191 installed files matched the inventory. |
| Automated Windows 11 x64 | Extracted player passed startup, simulated D, Esc and R keys, course completion, timeout, record persistence and update comparisons. An incomplete package was rejected. |
| Assistant-controlled window | Observed the course and countdown, pointer steering, timeout, retry and quit during development. |
| Update test | Applied a 15,088-byte patch to the prior local build. All 191 files matched the 41,084,354-byte target ZIP's contents. The patched player passed its checks. Future sizes depend on changed files. |
| Outstanding | Human results, Windows 10 coverage, a verified Actions ZIP and a live stable update notice. The public prerelease does not trigger the notice. |

## Next actions

1. Give both testers the same current version. Record the ID, OS, input device and results in the related issue. Use the Playtest bug form for each reproducible defect.
2. [TM-004](https://github.com/Bin2hellnbak/Titanium-Man/issues/5) is assigned to Bin2hellnbak (Codex). The [Actions retry](https://github.com/Bin2hellnbak/Titanium-Man/actions/runs/52829245944/attempts/2) passed the configuration check but Unity rejected sign-in before export. Once the account holder checks Unity sign-in privately, verify the latest main and a trusted manual branch. Link the successful downloads here.
3. For [TM-005](https://github.com/Bin2hellnbak/Titanium-Man/issues/6), the public v0.1.0 ZIP and both JSON files matched the local release. Applying the 7,547,981-byte public patch to the original trial reproduced all 193 files. The updated executable passed the automated 3D test. Check the live notice on an older install before updating.

For the next handover, preserve other contributors' entries. Include the issue, owner, branch, files changed, test evidence and next action. Keep secrets and private logs out of this public repository.
