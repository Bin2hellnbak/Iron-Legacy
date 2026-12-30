# Titanium Man

Titanium Man is a game in early planning. Two developers and their AI assistants share this repository. The game director sets the creative direction and approves major technical choices.

## Current state

The first decision is what the player should experience. The genre, mechanics, target platforms and engine are open. There is no game build to run yet.

## Start here

- **Directing the game?** Answer the opening question in [Game design](GAME_DESIGN.md). An assistant can record your decisions and break them into tasks.
- **Joining development?** Read the [shared rules](AGENTS.md), [handover](HANDOVER.md) and [task board](TASKS.md) before claiming work. [Claude instructions](CLAUDE.md) point to the same rules.
- **Reviewing progress?** See the [roadmap](ROADMAP.md), [changelog](CHANGELOG.md) and [open pull requests](https://github.com/Bin2hellnbak/Titanium-Man/pulls).

## Get a local copy

Install [Git](https://git-scm.com/downloads). A GitHub account with write access is needed to publish a branch to this repository. No engine or additional tools are required to read or edit the documents.

```sh
git clone https://github.com/Bin2hellnbak/Titanium-Man.git
cd Titanium-Man
git status --short --branch
```

For an existing checkout, check for local edits and fetch the latest work before starting a task.

```sh
git status --short --branch
git fetch origin
git log -5 --oneline origin/main
git branch --remotes
```

Read the shared files at the latest `origin/main` and check open work on GitHub. A fetch updates your view of GitHub without changing the files in front of you. For example, `git show origin/main:TASKS.md` shows the shared board.

Once the task is clear and the working tree is clean, follow the [branch and claim process](AGENTS.md#claim-a-task). The assistant handles the branch, tests and pull request.

## Check a documentation change

Preview the changed Markdown, verify its links, and confirm that task ownership and decisions match the handover. Run `git diff --cached --check` after staging the intended files. Include the checks and any gaps in the pull request.

When a toolchain is approved, add its versions, installation steps, run command and tests here with the first runnable project.
