# North Quay

This is a temporary movement test. The director requested a realistic 3D map, a choice of first or third person, and gamepad support on Windows. The creative brief remains with [TM-002](https://github.com/Bin2hellnbak/Titanium-Man/issues/3).

## Expand the map

- The startup method in `TrialPlayer` launches `HarborWalk` by default. The original checkpoint trial remains available with `-tmTrial`.
- `HarborMap.Create` builds one section at a time in metres. The main lane runs along positive Z. Spawn is at (0, 0.06, -19). The deck ramp starts near (10, 0, -8).
- Add a method for a new section and call it before the final flush. Use `Yard.Section` so each section batches meshes by finish. Give structural boxes solid collision or use a matching `Block`. Keep decorative trim clear of the player. The controller and camera use layer 0 for the world.
- `HarborWalk` owns input, camera and collision. `WalkerRig` blends procedural gait, breathing, weight shift and landing with two-link leg IK. `FootPlant` holds each supporting foot, rotates the sole to the slope and reports the extra reach needed before the pelvis and knees are solved. `HarborWalk.Steer` brakes the component across the new heading separately from forward drive. Flight uses its own drag and thrust. The menu and audio are separate components.
- `MainMenu` isolates the skinned player on layer 2 for its portrait. Restore the camera and selected outfit on Play or Continue. `TitleArt` draws the original lettering and fade. `HarborMenu` remains responsible for pause and in-game hints.
- Run the [Windows packaging checks](../../../Tools/README.md) after changes. The 3D checks use simulated devices. Also test the camera beside walls, the incline in both directions, and controller reconnect on real hardware.

## Art sources

The director supplied the suited character and approved its inclusion in the repository and public build. The original static mesh was simplified to 70,000 triangles before separating the cuffs and adding fitted side panels. Rebuilds must preserve independent fingertip closures, wrists, shirt and suit cuffs. Never connect unrelated boundary loops to a common vertex. `Tailoring.jpg` is its embedded base color converted for Unity. The 21-joint body rig has four skin influences per vertex. Hands and feet move with their joints. This is a locomotion rig with no facial or individual finger animation.

The director provided and approved the Meshy model for public distribution. `Armour.bytes` contains the fitted helmet and the visible portion of the original head. Occluded hair and ears are omitted under the helmet. Keep the copied face positions, UVs, normals and weights unchanged. A trailing 32-bit index offset identifies the face submesh. Both meshes share 21 body joints and a single mask pivot at index 21. Only the faceplate and its back surface use that joint. U offset +2 marks the moving trim, +4 fixes the upper shell paint and negative U shades the cut edges. `Armour` swaps the visible mesh and material without resetting the bones. `TitaniumFinish.shader` uses three maps converted from the GLB as linear data. `Plate` separates the panels, trim, seams and bright lights, `Relief` gives tangent normals and `Alloy` stores occlusion, roughness and metal. Preserve the order of the palette for saved colours.

The fitted shell has a single continuous faceplate boundary. Its back and rim share the outer edge. The shell is centred at X = 2.7 mm over the original face. Check the lower edge, cheek returns and brow at the 47.5 degree stop. UV channel 1 holds the original positions in metres for procedural detail during animation. The negative U surfaces distinguish the lining from the bevel by V. The joints use additional subdivisions across long edges to distribute deformation. Run the player checks and inspect close-ups before replacing the mesh.

The armour uses the original 4K panel and relief maps. A single time-sliced reflection capture near spawn excludes the player. The sky is the fallback. The metal boot and helmet clips were generated with Sound and layered, timed and mixed as short mono effects. `Faceplate` drives a reversible seal and hinge sequence with an interlock. `JumpMotion` uses contact distance and velocity to time the return from flight.

Dress shoe effects were generated with Sound and edited into six mono clips per material. Use a `Surface` argument on a solid `Yard.Box` or `Yard.Block` for steel and timber. Untagged ground uses concrete. `WalkerRig.Contact` determines the striking foot, and `Footing.Contact` queries the ground below the heel. Four independent 3D sources remain at the points of impact. The last clip of each set is reserved for landing.

`Walker.bytes` stores two little-endian 32-bit counts (vertices and indices), eight floats per vertex (position, normal, UV), then four joint bytes and four normalized weight bytes per vertex, then 32-bit triangle indices. The bind pose lives in `WalkerRig`. Update both together if joint order changes.

Surface textures and sky come from Poly Haven under [CC0](https://polyhaven.com/license). See [Concrete Floor 02](https://polyhaven.com/a/concrete_floor_02), [Rusty Metal 02](https://polyhaven.com/a/rusty_metal_02), [Aerial Rocks 04](https://polyhaven.com/a/aerial_rocks_04) and [Kloofendal 48d Partly Cloudy](https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky).
