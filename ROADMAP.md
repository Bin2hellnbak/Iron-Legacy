# Development roadmap

The director selected Unity 6 with C# and native Windows 10/11 x64 distribution. The current goal is a survival sandbox with optional two-player play.

## Sandbox backlog

- [First connected world](https://github.com/Bin2hellnbak/Iron-Legacy/issues/98) — review open ground, rugged silhouettes, bridge transitions, water and lighting in motion. Keep The Cave, The Desert, The Highlands and The City consistent at close and distant ranges. Add an improvised camouflaged supply checkpoint into the mountainside outside the cave later. Refine the pine branches, entrance rock face, upper-body deformation and natural swim strokes, including treading, breathing and kicks.
- [Future building and shared energy](https://github.com/Bin2hellnbak/Iron-Legacy/issues/99) — preserve the 9 m square gantry base. Size square foundations to clear the entire machine including moving arms, wall thickness, corners and a margin. Toggle snapping, center the base on the slab and snap walls to edges. Each connected base supplies its own machines without wires. The gantry will consume power to operate. Near a base, show energy remaining / capacity and current draw. Keep this separate from the suit battery.
- Weather — transition between clear skies, rain and storms. Respect overhead cover and share conditions between players. In first person, rain on the closed faceplate should splatter when looking up, streak with gravity as the gaze drops and stream to the edges in flight. Test visibility, lighting and performance across locations.
- Future interface — give Display, Audio, Key bindings and Jarvis their own pages. Put both music and sound effects sliders and all voice controls in Audio. Default I to inventory. Support saved rebinding, conflict detection and updated prompts. Preserve the existing in-suit HUD.
- Future progression — independent suit ownership, multiple build sites, resource acquisition and balancing need their own tasks.

## Development milestones

| Priority | Milestone | Exit condition |
| --- | --- | --- |
| 1 | Make test builds repeatable | Main and manually selected branches produce verified standalone ZIPs. Both collaborators can download the same ID and launch without Unity. Failed exports publish no playable ZIP. |
| 2 | Confirm the creative brief | The director describes the intended player experience, audience and core actions. Record the approved scope and one question to test in [Game design](GAME_DESIGN.md). This can proceed alongside build setup. |
| 3 | Test the first agreed mechanic | Both testers try the same version, record results and retest bug fixes. Verify settings and save compatibility across updates. |
| 4 | Plan production | Prioritize features from playtest findings. Give each a GitHub issue, owner and testable outcome. Confirm major architecture and design choices with the director. |
| 5 | Distribute a stable version | Validate both Windows versions on machines without development tools. Promote an approved tested main ZIP through GitHub Releases. Verify the update notice and smaller patch where eligible. |

See [tasks](TASKS.md) for owners, [playtesting](PLAYTESTING.md) for the test procedure and [handover](HANDOVER.md) for current evidence.
