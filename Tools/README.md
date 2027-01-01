# Windows build runbook

The Unity project is in `Game/`. Use Unity **6000.7.1f1**, C#, the Universal Render Pipeline and the Windows x64 Mono player. Keep the editor version in `ProjectSettings/ProjectVersion.txt` aligned with the image in `windows.yml`. Retain Unity metadata and the package lock file.

## Copilot

Package on Windows with the .NET Framework 4.x x64 compiler and System.Speech. The packaging script builds IronVoice.exe next to the game. Run `IronVoice.exe --test` on a PC with Windows English speech installed to emulate the nearest-player command without opening a microphone. English speech and desktop microphone permission are needed only for voice input. Use Settings with the mouse.

Settings downloads [Qwen 2.5 1.5B Instruct Q4_K_M](https://huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF) and [llama.cpp CPU x64](https://github.com/ggml-org/llama.cpp/releases/tag/b13893) into the local profile's Assistant folder. SHA-256 checks precede use. Questions travel over a local pipe to a one-shot offline process. The model can be wrong. No question, recording, key or model belongs in a build or test log.

Fish Audio is optional. Use a private per-user `FISH_API_KEY` on each PC. Only enable spoken replies if sending reply text to Fish Audio is acceptable. The game uses the selected reference and falls back to text. Never put a key in PlayerPrefs, repository files or the release workflow.

## Local build

Start at the repository root on Windows with a licensed editor, Unity CLI and PowerShell 7. Close the project in the editor. Use a clean checkout with an empty `Game/Builds/Windows` directory. Move any previous player outside the source tree first.

```powershell
$commit = git rev-parse HEAD
if ($LASTEXITCODE -or (git status --porcelain)) { throw "Commit the reviewed changes first" }
unity build (Resolve-Path -LiteralPath Game).Path --target StandaloneWindows64 --execute-method IronLegacy.WindowsBuild.Build --timeout 1250
if ($LASTEXITCODE) { throw "Unity export failed" }
$id = "local-" + $commit.Substring(0,12) + "-" + (Get-Date -Format yyyyMMddHHmmss)
./Tools/Package-Windows.ps1 -BuildId $id -Commit $commit
```

Use the absolute project path if multiple checkouts contain a folder named Game. The script rejects missing or empty runtime files and non-x64 executables. It packages without debugging backups, extracts to an isolated directory and runs `IronLegacy.exe -batchmode -nographics -tmSmoke` once for the 3D map and once with `-tmTrial` for the original game. It requires a clean exit and a success marker for both before copying the ZIP to `artifacts/`. A failed check reports its log location. A graphics and input playtest on each supported Windows version is still needed.

## Hosted setup for maintainers

The Windows playtest workflow uses a GitHub-hosted Linux machine with the Unity Windows export module and a separate Windows machine for verification. No self-hosted machine is required. Workflow dispatch becomes available when the workflow is on the default branch.

A maintainer must configure [GameCI for Unity Personal](https://game.ci/docs/github/activation/) in [Actions secrets](https://github.com/Bin2hellnbak/Iron-Legacy/settings/secrets/actions) before the first hosted export. Use **New repository secret** separately for `UNITY_LICENSE` (the activated Unity license file contents), `UNITY_EMAIL` and `UNITY_PASSWORD` (the corresponding account). Follow the provider's current activation instructions. Use a suitable account you control. Never paste credentials into chat, source files, Issues or logs.

Only people trusted with build credentials should have write access. Review all branch code, packages, editor scripts and workflow changes before running a manual build. The export step runs project code with access to those secrets. Keep credentials out of fork and unreviewed pull request builds.

## Build and promote

- Pushes to `main` start a build. For a trusted feature branch use **Actions → Windows playtest → Run workflow** and select its branch. A new manual request on the same branch replaces the older manual request.
- In a failed run, open the red job and its first failed step. Check license configuration, the first compiler error, export paths and the player log. Rerun all jobs after correcting the problem. Ignore the short-lived internal transfer file. Only the final ZIP is for players.
- Verify the downloadable ZIP and record the run URL, ID and actual playtest results. Keep failed or missing downloads open in Issue #5.
- For a tested game update, follow the director’s standing approval in [AGENTS.md](../AGENTS.md#windows-and-unity). Check that the intended main commit is still current and no one has already released it. Use **Actions → Publish verified Windows release → Run workflow** on `main`. Enter the numeric run ID from the tested main run URL and a new tag such as `v0.1.0`. The job checks origin, workflow, success, version and SHA256 before attaching the same ZIP to a GitHub Release. No rebuild occurs. Use the release link for players outside the team.

## Optional direct Windows start

Use this for a fixed path where opening a previous copy flashes its old menu before launching the selected update. This developer tool stages a fresh folder and leaves existing installs intact. Use PowerShell 7 on Windows and the .NET SDK root from the Unity editor's `Editor/Data/DotNetSdk` directory or another installed SDK with Roslyn. Supply a trusted build ZIP and its expected SHA-256 from the artifact or release.

```powershell
./Tools/New-WindowsStarter.ps1 -Zip $zip -Sha256 $digest -Destination $newFolder -SdkRoot $sdk
./Tools/Test-WindowsStarter.ps1 -Starter (Join-Path $newFolder 'IronLegacy.exe')
```

The outer executable runs on the Windows .NET Framework. It starts either the original ZIP contents in `Player` or a newer locally selected game after checking the inventory and all files with the game's verifier. It passes `-tmStay` to the child to prevent a second redirect. The game still checks for optional stable updates. Test two launches from the outer executable, including one offline. Leave the previous installation available for recovery. Package and patch the original standalone player as usual. Keep the starter out of update inventories.

## Small updates

The release job reads the previous release's file hashes from `iron-legacy-inventory.json`. For the first release it uses [the local test build inventory](initial-inventory.json). This avoids downloading the previous game to compute changes. The full ZIP remains available for clean installs. `Tools/New-Update.ps1` stages changed files only, checks their combined hashes against the new inventory and omits the patch if files disappeared or it saves less than 20 percent.

The first promotion after the rename reads the old `inventory.json` and also creates a compatibility ZIP from the tested player. Older clients require the previous executable and data folder names. Their `update.json` stays pinned to that tag and is copied into future releases. Keep the transition tag and assets available. The transition copy uses a distinct build ID so it will receive the next full game before resuming small updates. Do not rename published assets.

The player checks `iron-legacy.json` on startup and retries once after a network failure. Each request has a 30-second timeout. Players can retry manually from Settings. It pins downloads to the named tag on the official repository and checks SHA-256 values for the archive, inventory and every staged file. The release publisher and GitHub account are trusted. Checksums do not independently authenticate a publisher. Keep all release assets together. New inventories use an array of path and hash entries. The packager can also read the original file map.

Run `./Tools/Test-Update.ps1 -FullZip <zip> -ReleaseDir <release-files> -PreviousZip <previous-zip>` with PowerShell 7 on Windows. It uses the player installer to check the full package, the smaller patch when available, a damaged baseline, a bad digest and an invalid path. The installed game, local saves and production release stay untouched. Test a real update from the previous supported player when a new release is authorized.
