# Iron Legacy

Iron Legacy is a standalone Windows x64 game in development. Two developers and their AI assistants share this repository. The game director sets the creative direction and approves major technical choices.

## Jarvis

Use **Settings → Voice & navigation → Test voice** with Fish Audio on to hear the selected voice without opening the microphone. In the city, hold B, wait for Listening, say “Jarvis, voice check” and release B. The blue meter shows input level. Text appears first while the voice loads.

Press **J** in The City, type a question or command and press Enter. In **Settings → Voice & navigation**, choose Off, hold **B** or **Wake word**. Say “Jarvis” and wait for Listening, then speak one command or question within six seconds. You can also say “Jarvis” and a supported command together. Standby uses the local mic during play to detect that word. It disables free dictation and hides the meter. Try “Jarvis, fly me to the nearest player”, “mark here”, “fly to my waypoint”, “land” or “stop”. Movement controls take over. Finish a suit call before flying.

English speech recognition runs on Windows. Commands work without the optional 1.15 GB local download. For spoken replies, set your own Windows user environment variable `FISH_API_KEY`, restart the game and enable Fish Audio. This sends reply text to Fish Audio and may use credits. Leave it off for text only. Keep keys private. See [setup](Tools/README.md#copilot).

## Voice in solo and multiplayer

In **Settings → Display & chat**, choose **Your mic → Hold Z / R3** or **Open mic**. The first time you play, the mic and **Hear myself** are off. Iron Legacy remembers all three chat choices on this PC, including **Hear friend**. Set them once after upgrading from v0.1.24. Open mic resumes when you enter gameplay, including multiplayer. The title screen and pause menu keep the mic closed. In third person with your face visible, your lips follow your voice even offline or while waiting for a friend. Turn on **Hear myself** with headphones to hear your voice as you play. Lower the visor to hear the helmet speaker. Turning this setting off leaves your lips and outgoing voice active.

In multiplayer, voice goes directly to the other player within 32 metres over the same trusted network. The game does not encrypt this link or save recordings. Anyone in the second slot could hear you. Use a headset. An open mic can pick up anything you say, including the wake word. Pause or switch windows to stop sending. **Hear friend** mutes incoming voice independently. Jarvis uses separate controls.

Walk onto the west warehouse platform and press **E** or **X / Square** at the prompt. The first pilot gets the bay. The original fitting shortcuts still work.

## Current state

We are using **Unity 6 and C#** to build a standalone game for **Windows 10 and 11 x64**. Explore **The City**. Start at North Quay and cross the bay to Meridian and Tideway. Three bridges connect the waterfront, and four rooftops have marked landing pads. Switch between first and third person while exploring on foot or in flight. The setting is temporary and the final genre and gameplay are open.

## Play on Windows

**Play together** on the same trusted Wi-Fi, LAN or Radmin VPN network. Use the same build. One person selects **Multiplayer → Host game**. The other selects **Multiplayer → Join** on the game that appears. **Play** still works offline. See [playtesting](PLAYTESTING.md) and [networking notes](NETWORKING.md).

**[Download the 3D Windows prototype](https://github.com/Bin2hellnbak/Iron-Legacy/releases/latest)**. Under Assets, download the ZIP starting with `IronLegacy-Win64-`. Right-click the ZIP, choose **Extract All** and open **IronLegacy.exe** in the extracted folder. Keep all the files together. You can play without a GitHub account, Unity or Git.

If the latest release predates the rename, use the ZIP and EXE listed in its release notes. [Playtesting](PLAYTESTING.md#update-without-losing-your-record) covers updating an existing copy and importing your settings.

Select **Play** with the mouse, Enter or A / Cross. The **Controls** page lists both input schemes. Walk with **WASD** or the **left stick**. Look with the mouse or right stick. Press **V** or **Y / Triangle** to change camera. While standing without armour, press **Q** or **LB / L1** to choose a gantry walk or call the plates to your position. Press **T** or **X / Square** on the quay to walk to the MK3 gantry inside the west warehouse. Press it again to cancel or remove the suit. Once on the pad, **Space** or **A / Cross** skips the fitting. Pause after fitting to choose colours. Use **H** or **RB / R1** to raise the faceplate. With the suit on, tap **F** or **B / Circle** to rise into a low hover. Hold **Space** or **A / Cross** to climb, or **left Ctrl** or **LT / L2** to descend and land. **F11** toggles fullscreen. Open **Settings** from the title or pause menu to change window mode, resolution or VSync. Choices save automatically. The same page lets you check for updates. Hold forward and **Shift** or **RT / R2** in flight to boost. Compare the build ID on the title screen with the first line of `VERSION.txt`. See [Playtesting](PLAYTESTING.md) for controls, smaller updates, the previous trial and bug reports.

On v0.1.5 or later, choose **Update & restart** on the main menu. On v0.1.2 through v0.1.4, pause and choose **Update & restart** when a newer release is available. Older builds need [one last manual update](PLAYTESTING.md#update-without-losing-your-record).

## Live devlog

**MK3 assembly** — The south shutter on the west warehouse is open. Follow the floor lights to the platform or call for the suit from the quay. The 40-second fitting starts on the pad to an original rock instrumental, *Cold Steel*. The platform clamps the boots, then the tools fit the legs, waist and chest. The pilot raises both arms for the gauntlets before the helmet closes. [Share gantry feedback](https://github.com/Bin2hellnbak/Iron-Legacy/issues/55)

**31 December 2026 · v0.1.10** — Bank left and right over North Quay. Hold forward and sprint to pull in the arms and legs, then drive the jets back. A pressure wave follows the suit as it picks up speed. [Share flight feedback](https://github.com/Bin2hellnbak/Iron-Legacy/issues/50)

**31 December 2026 · v0.1.9** — Watch the sun set over North Quay. The suit lights glow at night and the dock lamps light your landing. The gloves open as you lift off. The palms and soles face down together, then tilt back as you accelerate. Look for the blue glow on the armour and the changing shape of each flame as you bank. [Share flight feedback](https://github.com/Bin2hellnbak/Iron-Legacy/issues/45)

**31 December 2026 · v0.1.8** — Lift off, accelerate and steer through a turn. The suit leans forward as it picks up speed and the hand and boot jets bank with it. [Share flight feedback](https://github.com/Bin2hellnbak/Iron-Legacy/issues/31)

**31 December 2026 · v0.1.7** — The character looks around while standing still, looks into turns and blinks at irregular intervals. In third person, raise the faceplate and pause for a close look. [Read the devlog](CHANGELOG.md#live-devlog) · [Share feedback](https://github.com/Bin2hellnbak/Iron-Legacy/issues/32)

## Start here

Tell your assistant what you want to change or what went wrong while playing. For example, “The timer kept running when I paused. Can you reproduce it and fix it?” The assistant handles the issue, branch, tests, pull request and [routine merge](AGENTS.md#routine-merges). For a playtest, ask for the latest verified ZIP and its build ID.

- **Directing the game?** Answer the opening question in [Game design](GAME_DESIGN.md). An assistant can record your decisions and break them into tasks.
- **Joining development?** Read the [shared rules](AGENTS.md), [handover](HANDOVER.md) and [task board](TASKS.md) before claiming work. [Claude instructions](CLAUDE.md) point to the same rules.
- **Reviewing progress?** See the [roadmap](ROADMAP.md), [changelog](CHANGELOG.md) and [open pull requests](https://github.com/Bin2hellnbak/Iron-Legacy/pulls).

## Get a local source copy

Install [Git](https://git-scm.com/downloads). A GitHub account with write access is needed to publish a branch to this repository. No engine or additional tools are required to read or edit the documents.

```sh
git clone https://github.com/Bin2hellnbak/Iron-Legacy.git
cd Iron-Legacy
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

Once the task is clear and the working tree is clean, follow the [branch and claim process](AGENTS.md#claim-a-task). The assistant handles the branch, tests and pull request. Use [GitHub Issues](https://github.com/Bin2hellnbak/Iron-Legacy/issues) for assignments and bug reports.

## Open the project or build locally

For editor work, use Unity Hub to open `Game/` with Unity **6000.7.1f1** and Windows x64 Mono support. Open `Assets/Scenes/SampleScene.unity` and press Play. The [map and character](Game/Assets/Harbor/README.md) load at runtime. Use the [Windows build runbook](Tools/README.md) for command-line builds, package checks, Unity Personal setup and release promotion.

## Check a documentation change

Preview the changed Markdown, verify its links, and confirm that task ownership and decisions match the handover. Run `git diff --cached --check` after staging the intended files. Include the checks and any gaps in the pull request.
