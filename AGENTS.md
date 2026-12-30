# Shared rules for Titanium Man

These rules apply to both developers' AI assistants across the repository. Use the same task IDs, ownership records and review process regardless of which assistant is working.

## Before every task

1. Check `git status --short --branch` and run `git fetch origin`. Review recent commits, remote branches, [open issues](https://github.com/Bin2hellnbak/Titanium-Man/issues) and [open pull requests](https://github.com/Bin2hellnbak/Titanium-Man/pulls), including drafts. If using GitHub directly, read the current branch heads and compare them with the revision you plan to edit.
2. Read the latest shared documents on `origin/main` before editing. Start with [README](README.md), this file and [CLAUDE](CLAUDE.md). Check [design](GAME_DESIGN.md), [priorities](ROADMAP.md), [tasks](TASKS.md), [changes](CHANGELOG.md) and [handover](HANDOVER.md). On an existing branch, also read its updates and any instructions for the files in scope.
3. Check for overlap by task ID, feature and affected files. Respect existing assignments, including work visible only in a branch or draft. If you find unexpected local edits, preserve them. Use a separate clean checkout or worktree if necessary.

## Claim a task

1. Pick an available task or one assigned to your developer. For new work, give it an unused `TM-###` ID, a clear outcome and a way to verify it. Never claim another developer's task without their agreement.
2. Start a separate branch from the fetched `origin/main`. For example, after checking availability, run `git switch --no-track -c docs/tm-002-director-brief origin/main`. Never commit or push directly to `main`.
3. Record the developer's GitHub handle, assistant, status and branch in [TASKS.md](TASKS.md). Publish the claim before implementation so the other developer can see it. Use an existing issue or push a small claim commit and open a draft pull request with the task ID, owner and intended files.
4. Recheck GitHub for competing claims. If ownership is unclear, pause the overlapping work and coordinate in the issue or pull request. Work on an independent task while waiting. Keep the board and public claim consistent when work changes hands.

## Make the change

- Handle routine implementation, organization, testing and debugging independently. Keep changes focused, keep modules small and avoid unrelated cleanup.
- Ask the game director before choosing an engine, adopting a major architecture, changing the game design or expanding scope. Explain the options, trade-offs and recommendation in plain language. Record the decision and its reason after approval.
- Never overwrite or revert a teammate's work without permission. If a conflict involves their intent, preserve both versions and agree on the outcome first. Never force-push, rewrite shared history or run destructive Git operations without explicit permission.
- Never commit passwords, API keys, tokens or private credentials. Keep secrets outside tracked files. Check the staged diff, including examples and logs, before committing. The repository is public.

## Test and hand over

1. Define what must work. Run the relevant automated checks and a focused manual check. For a bug, reproduce it first and verify the fix. For documents, follow the [README checks](README.md#check-a-documentation-change). Fix failures and retest. Record any check you could not run and keep unverified work open.
2. Update the [task board](TASKS.md) and [handover](HANDOVER.md). Update setup instructions, design decisions, priorities and the changelog when those change. Keep other owners' entries intact.
3. Review the staged files with `git diff --cached` and `git diff --cached --check`. Make descriptive commits, for example `Record the approved player experience (TM-002)`.
4. Fetch again before review. Compare against the latest base and check for new overlap. Integrate compatible changes on your branch and rerun affected checks. If the remote branch has advanced, inspect the new work before publishing.
5. Push only the task branch. Open a pull request into `main` or mark the existing draft ready. Include the task ID, what changed, exact test results, untested areas and decisions needed. Leave the merge to the reviewers unless explicitly asked to merge.
