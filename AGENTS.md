# Shared rules for Iron Legacy

These rules apply to both developers' AI assistants across the repository. Use the same task IDs, ownership records and review process regardless of which assistant is working.

The director has authorized each assistant to finish its own routine, tested changes through a pull request. Handle GitHub, tests and coordination for the developers. They can describe a change or report a bug in chat. Tell them what changed, what to try and any decision only they can make.

## Before every task

1. Check `git status --short --branch` and run `git fetch origin`. Review recent commits, remote branches, [open issues](https://github.com/Bin2hellnbak/Iron-Legacy/issues) and [open pull requests](https://github.com/Bin2hellnbak/Iron-Legacy/pulls), including drafts. If using GitHub directly, read the current branch heads and compare them with the revision you plan to edit.
2. Read the latest shared documents on `origin/main` before editing. Start with [README](README.md), this file and [CLAUDE](CLAUDE.md). Check [design](GAME_DESIGN.md), [priorities](ROADMAP.md), [tasks](TASKS.md), [changes](CHANGELOG.md) and [handover](HANDOVER.md). On an existing branch, also read its updates and any instructions for the files in scope.
3. Read [Playtesting](PLAYTESTING.md), [build instructions](Tools/README.md) and the issues assigned to your developer. Check for overlap by issue number, task ID, feature and affected files. Respect existing assignments, including work visible only in a branch or draft. Preserve unexpected local edits. Use a separate clean checkout or worktree if necessary.

## Claim a task

1. Pick an available task or one assigned to your developer. For new work, give it an unused `TM-###` ID, a clear outcome and a way to verify it. Never claim another developer's task without their agreement.
2. Start a separate branch from the fetched `origin/main`. For example, after checking availability, run `git switch --no-track -c docs/tm-002-director-brief origin/main`. Never commit or push directly to `main`.
3. Use GitHub Issues as the live assignment record for work and bugs. Search first, then create or claim one issue, assign your developer and record the branch, scope and files or modules being edited. Update the claim before widening scope. Check the assignee again before editing. Keep [TASKS.md](TASKS.md) as a concise overview. If Issues is unavailable, publish a draft pull request with the owner, task ID and intended files.
4. Recheck GitHub for competing claims. If ownership is unclear, pause the overlapping work and coordinate in the issue or pull request. Work on an independent task while waiting. Keep the board and public claim consistent when work changes hands.

### Keep the queue usable by both assistants

- When either developer reports a bug or asks to queue an idea, search Issues first. Record the outcome, reproduction or acceptance test, and dependencies in the matching issue while the context is fresh. Preserve the latest correction. Split independently claimable work into separate issues. Leave future requests unassigned until someone claims them.
- At each handoff update your own issue with what changed, what is still untested, the branch or PR, and one concrete next step. Mark a change as released only after verifying its download. Record reports from actual players separately from automated tests.
- Keep [the board](TASKS.md) and [handover](HANDOVER.md) current in the same PR. Use Issues for immediate changes between merges. If ownership changes, record the agreed handoff first. Neither assistant can see the other's chat.

## Make the change

### One visual standard across the game

The director sets **GTA V or better** as the minimum visual target for realistic environments, characters, animation and materials. Use original or approved assets. Treat this as a target to verify, never a claim that any build already meets it. Both assistants apply the same standard to new and existing areas. North Quay and the current pilot are in-project references for continuity. Raise weak areas instead of lowering detail elsewhere.

- Compare like-for-like Windows captures at the same resolution, field of view and lighting. Check a close view, a normal player view and a wide moving view through transitions. Match scale, texel density, material response, lighting, shadows, atmospheric depth, prop density and silhouette quality. Keep the established Arc menus and suit HUD visually coherent with play.
- Inspect in motion on foot and at flight speed, in both camera modes where relevant. Look for z-fighting, flicker, seams, clipping, floating props, obvious tiling, pop-in and missing collision. Fix regressions before merging. Record any pre-existing gaps and unverified views in the handover.
- Compare frame time and workload against the previous build on the same machine and settings. Keep distant detail inexpensive, batch repeated geometry, avoid frame-by-frame allocations and prefer one surface per layer over coplanar overlays. Investigate regressions. Record measured results, test conditions and gaps on the pull request.

- Build new panels and buttons with the Arc interface. Keep the world visible behind blueprint and inventory grids. Use finished geometry for site projections and anchor material progress to the site. Keep the visor HUD independent. Check the shared [sandbox backlog](ROADMAP.md#sandbox-backlog) before adding controls or machines.
- For multiplayer changes run two simultaneous players through the changed interaction, including conflict and disconnect paths. Record whether they were local processes or independent PCs.

### Implementation

- Handle routine implementation, organization, testing and debugging independently. Keep changes focused, keep modules small and avoid unrelated cleanup.
- Ask the game director before choosing an engine, adopting a major architecture, changing the game design or expanding scope. Explain the options, trade-offs and recommendation in plain language. Record the decision and its reason after approval.
- Never overwrite or revert a teammate's work without permission. If a conflict involves their intent, preserve both versions and agree on the outcome first. Never force-push, rewrite shared history or run destructive Git operations without explicit permission.
- Never commit passwords, API keys, tokens or private credentials. Keep secrets outside tracked files. Check the staged diff, including examples and logs, before committing. The repository is public.

## Windows and Unity

- Run all automated players, builds, captures and update checks hidden and silent. Use batch mode or the smoke flag before launch, and verify the game listener is muted before testing audio sources. Keep the normal player, Windows volume, input focus and user sessions untouched. Test audio through samples, source state or offline files.

- Keep `Game/Assets` and its `.meta` files together. Track package and project settings. Exclude player output, editor caches, licenses and local settings. Coordinate scene edits before touching the same scene or prefab.
- Keep the native Windows x64 player self-contained. Store user data under `Application.persistentDataPath`. Keep both Unity company and product set to `Iron Legacy`. Preserve the one-time import from the former profile and the update path for older installations. Keep historical task IDs and release assets intact.
- Keep builds and releases separate. The director has given both assistants standing approval to publish tested game updates to this repository’s public stable channel. Publish each ready update without another prompt. Use the successful main Windows artifact, verify the full download and update path, then check the public files. Coordinate through the issue and check the latest tag before starting a release to avoid duplicate publication. Keep credentials and private or unapproved assets out of releases. Review code before letting a trusted branch use Unity credentials. Never run secret-bearing workflows on untrusted contributions.
- Require a successful run, the actual downloadable ZIP and a checked extraction before reporting a hosted build as working. Record the ID, link and test environment. Distinguish automated checks, assistant-driven tests and human playtests. Never infer Windows 10 coverage from a Windows 11 run.

## Test and hand over

1. Define what must work. Run the relevant automated checks and a focused manual check. For a bug, reproduce it first and verify the fix. For documents, follow the [README checks](README.md#check-a-documentation-change). Fix failures and retest. Record any check you could not run and keep unverified work open.
2. Update the [task board](TASKS.md) and [handover](HANDOVER.md). Update setup instructions, design decisions, priorities and the changelog when those change. Keep other owners' entries intact.
3. Review the staged files with `git diff --cached` and `git diff --cached --check`. Make descriptive commits, for example `Record the approved player experience (TM-002)`.
4. Fetch again before review. Compare against the latest base and check for new overlap. Integrate compatible changes on your branch and rerun affected checks. If the remote branch has advanced, inspect the new work before publishing.
5. Push only the task branch. Open a pull request into `main` or mark the existing draft ready. Link its issue. Include the task ID, what changed, exact test results, untested areas and decisions needed. For a reported bug, link the fixed build for retesting and keep the issue open until the original steps pass.

## Routine merges

Each assistant may merge its own routine pull request without asking a developer to click Merge. Examples include documentation, small fixes and implementation within an approved design. This permission applies to the assistant's own work in the current task, even when both assistants can write to the repository.

1. Confirm ownership, read the entire diff and check the latest comments, reviews and branch state. Respect required reviews, unresolved objections and repository protections. Leave drafts and other contributors' pull requests alone.
2. Require passing checks appropriate to the change. For documentation, verify the instructions, links and diff. For gameplay, test the affected behaviour on the proposed revision. If Unity is unavailable, record the branch and commit in the issue and arrange a build or test with the other assistant. Keep the pull request open while necessary evidence is missing.
3. Immediately before merging, confirm that the tested commit is still the pull request head, the base is current, and there are no conflicts or failed or pending required checks. If the diff changed, review and test again. Use GitHub's expected head SHA when available. Never bypass a protection.
4. Merge the eligible pull request through GitHub and verify the result on `main`. Check the post-merge build separately. Investigate a failure and report the exact blocker. A merged pull request alone does not establish that a playable ZIP exists.

Pause for a human decision on major design or architecture changes, risky edits to someone else's work, credentials or permission changes, destructive operations and any new distribution of private assets. If a tool lacks permission, explain the single missing action. Never tell a developer to approve an unfamiliar prompt.
