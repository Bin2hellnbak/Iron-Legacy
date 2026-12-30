# Developer handover

## Where things stand

**TM-001** established the collaboration workflow. Start with [AGENTS.md](AGENTS.md) and check the [task board](TASKS.md) against live branches, issues and open pull requests. This revision contains documentation and Git exclusions. There is no game code or build yet.

## Next session

1. Check whether **TM-002** already has an owner. If it is free, claim it before editing [GAME_DESIGN.md](GAME_DESIGN.md).
2. Ask the director what the player should do and feel in a typical minute. Summarize the answer for confirmation, keeping any guesses in a separate proposal.
3. Record confirmed direction and unresolved questions. Update the [roadmap](ROADMAP.md) and tasks to reflect what the director agreed to.

The engine, architecture, platforms, genre and gameplay remain open. No other developer has been assigned a feature in this setup. Anyone who needs to push should verify their own GitHub write access.

## Verification and remaining work

The setup checks cover cloning, branching from `origin/main`, local secret exclusions, Markdown links and Git whitespace. The first runnable project will need reproducible setup, build and test instructions in [README.md](README.md).

## Leaving a handover

Keep one short entry per active task. Preserve other developers' entries. Include the task ID, owner, branch or pull request, files changed, tests and results, blockers, and the next concrete action. Retire a finished entry once its lasting decisions and results are recorded in the relevant documents.
