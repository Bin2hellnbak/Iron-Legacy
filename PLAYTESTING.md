# Windows playtesting

## Playtest 1

[Download Windows Playtest 1](https://github.com/Bin2hellnbak/Titanium-Man/releases/download/v0.1.0-playtest.1/TitaniumMan-Win64-local-2e8c2c4f4934.zip) and [extract and play](#extract-and-play). Both testers can use this link without signing in or installing Unity. Select the game ZIP under **Assets** on the [prerelease page](https://github.com/Bin2hellnbak/Titanium-Man/releases/tag/v0.1.0-playtest.1) if you need the checksum. The source code archives do not contain a playable game.

The public download matched the locally built ZIP for `local-2e8c2c4f4934`. Automated checks passed on Windows 11 x64. Windows 10 coverage, human test results and the first successful GitHub Actions export are still pending.

## Get the same build

For Playtest 1, use the direct link above. For future GitHub Actions builds, follow these steps once a run succeeds.

1. Sign in to GitHub and open [Actions](https://github.com/Bin2hellnbak/Titanium-Man/actions). Choose [Windows playtest](https://github.com/Bin2hellnbak/Titanium-Man/actions/workflows/windows.yml).
2. Select **Branch → main** and **Status → Success**. Open the newest successful run for the revision you want. Check its commit. A newer failed run means the latest successful download may contain older code.
3. On the run summary, scroll to **Artifacts**. Download **TitaniumMan-Win64-…zip**. Ignore anything marked `internal-unverified`. If the ZIP is missing or expired, request another run.
4. Send the exact run URL and ZIP name to the other tester. Use the same run and attempt. Compare the ID on the first line of `VERSION.txt` after extraction. A branch name alone can point to different versions.

For a stable version, open [Releases](https://github.com/Bin2hellnbak/Titanium-Man/releases). Expand **Assets** and choose the full **TitaniumMan-Win64** ZIP for a fresh install.

## Request a build

Either collaborator with write access can choose **Actions → Windows playtest → Run workflow**. Select `main` or the reviewed feature branch, then click **Run workflow**. The selected branch needs the build files. Wait for both export and verification to succeed. Copy the run link into the relevant issue.

If the button is missing, check that the workflow has reached `main` and that you have write access. If a job turns red, share the run URL and first failing step with an assistant. Never include secrets in a report. See GitHub's [manual run](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow) and [artifact download](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/download-workflow-artifacts) guides.

## Extract and play

1. On a Windows 10 or 11 x64 PC, right-click the ZIP, choose **Extract All**, and pick a new folder. Keep the executable, DLLs, data and runtime folders together.
2. Open that folder and double-click **TitaniumMan.exe**. Check the displayed build ID against `VERSION.txt`. If Windows blocks launch, record the message for the team. Leave Windows protection enabled.
3. Use **WASD**, the **arrow keys** or **click** a destination. Reach gates **01 → 02 → 03** in 12 seconds. Movement starts the clock. **Esc** pauses or resumes, **R** resets and **Q** quits.
4. Try finishing, timing out and restarting. Close and relaunch after setting a best time. Verify the record remains. These are the prototype checks, separate from future game design.

## Update without losing your record

At launch, the game checks a small file called `update.json` on the latest stable release. Click an update notice to open [GitHub Releases](https://github.com/Bin2hellnbak/Titanium-Man/releases). Ordinary commits and test builds do not trigger the notice. Offline play continues. The game never installs files itself.

- If a **Patch-from-…** ZIP names your exact build ID, close the game and copy the current game folder. Extract the patch into that copy, replacing matching files. Keep the original until the new copy launches and shows the new ID. A patch contains only changed files and cannot launch by itself.
- If the IDs differ, files were changed locally, or no patch is offered, extract the full ZIP to a new folder. Leave the JSON files on GitHub.
- The best time is stored under `%USERPROFILE%\AppData\LocalLow\Titanium Man\Titanium Man\trial-v1.txt`. Paste the folder path into File Explorer to back it up. Keep player data outside the game folder. Before an incompatible update, follow any migration notes in the release.

## Report and retest

Search [Issues](https://github.com/Bin2hellnbak/Titanium-Man/issues) first. Choose **New issue → Playtest bug** and include the build ID, Windows version, numbered steps, expected behaviour and actual behaviour. A cropped screenshot or redacted error excerpt helps. This is a public repository.

Either assistant can claim an unassigned report, reproduce it, submit a fix and link the fixed ZIP. Download that exact version to a fresh folder and repeat the original steps. Reply in the issue with the new ID, Windows version and pass or fail. Keep a failed retest open. Record human results separately from automated checks.
