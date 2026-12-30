# Titanium Man

Titanium Man is a game in early planning. Two developers and their AI assistants share this repository. The game director sets the creative direction and approves major technical choices.

## Current state

We are using **Unity 6 and C#** to build a standalone game for **Windows 10 and 11 x64**. A temporary checkpoint course tests the controls, best-time saving and Windows packaging. The final genre and gameplay are open.

## Play on Windows

**[Download Windows Playtest 1 (39.2 MiB)](https://github.com/Bin2hellnbak/Titanium-Man/releases/download/v0.1.0-playtest.1/TitaniumMan-Win64-local-2e8c2c4f4934.zip)**. Right-click the ZIP, choose **Extract All** and open **TitaniumMan.exe** in the extracted folder. Keep all the files together. No GitHub sign-in, Unity or Git installation is needed to play.

Both testers should see `local-2e8c2c4f4934` in `VERSION.txt`. See [Playtesting](PLAYTESTING.md) for controls, updates and bug reports.

## Start here

Tell your assistant what you want to change or what went wrong while playing. For example, “The timer kept running when I paused. Can you reproduce it and fix it?” The assistant handles the issue, branch, tests, pull request and [routine merge](AGENTS.md#routine-merges). For a playtest, ask for the latest verified ZIP and its build ID.

- **Directing the game?** Answer the opening question in [Game design](GAME_DESIGN.md). An assistant can record your decisions and break them into tasks.
- **Joining development?** Read the [shared rules](AGENTS.md), [handover](HANDOVER.md) and [task board](TASKS.md) before claiming work. [Claude instructions](CLAUDE.md) point to the same rules.
- **Reviewing progress?** See the [roadmap](ROADMAP.md), [changelog](CHANGELOG.md) and [open pull requests](https://github.com/Bin2hellnbak/Titanium-Man/pulls).

## Get a local source copy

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

Once the task is clear and the working tree is clean, follow the [branch and claim process](AGENTS.md#claim-a-task). The assistant handles the branch, tests and pull request. Use [GitHub Issues](https://github.com/Bin2hellnbak/Titanium-Man/issues) for assignments and bug reports.

## Open the project or build locally

For editor work, use Unity Hub to open `Game/` with Unity **6000.7.1f1** and Windows x64 Mono support. Open `Assets/Scenes/SampleScene.unity` and press Play. The temporary course starts at runtime. Use the [Windows build runbook](Tools/README.md) for the command line, package checks, Unity Personal setup and release promotion. A collaborator without Unity can work on source files and request a hosted test build once configured.

## Check a documentation change

Preview the changed Markdown, verify its links, and confirm that task ownership and decisions match the handover. Run `git diff --cached --check` after staging the intended files. Include the checks and any gaps in the pull request.
