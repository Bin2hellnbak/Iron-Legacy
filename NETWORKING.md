# Two pilots on a trusted network · TM-041

The director chose automatic LAN discovery on Radmin VPN or the same local network. This is optional, direct desktop co-op for two trusted friends. There is no account, external server, Unity Cloud link, public lobby or host migration. Use a private network you trust. Anyone on that network with the same build can take the open slot. The host leaving ends shared play. Each pilot can continue solo.

## Connected sandbox · TM-048

Use identical build IDs. Both players start in the cave. The host is authoritative for one world site and its material bundles. Reliable requests cover placement, supplying a bundle, dropping it and picking it up. The host rechecks occupancy, range, footprint and availability, then replicates the resulting site and drop positions. A guest’s saved solo site and cargo are restored when leaving. Local slot order, suit unlocks and camera settings stay personal. The existing exclusive pad lock still applies.

Each pilot owns local suit wear. An absolute surface mark and repair revision travel in each pose update. Repeated marks are ignored and repairs clear the remote display. Late joiners receive existing marks over successive updates. Confirm both observers see the wake and the repaired suit.

Verify guest placement and rotation, guest drop, host recovery, one delivery from each side, simultaneous pad use and disconnect. Compare swimming, armoured seabed motion and flight with equal builds. A two-process loopback check does not cover real Wi-Fi, Radmin, microphones or remote latency.

## Decision and package check

- [ProjectVersion.txt](Game/ProjectSettings/ProjectVersion.txt) contains `m_EditorVersion: 6000.7.1f1`. [manifest.json](Game/Packages/manifest.json) adds `"com.unity.netcode.gameobjects": "2.14.0"`. [packages-lock.json](Game/Packages/packages-lock.json) resolves `"com.unity.transport": {` with `"version": "6.7.0"` (built in). No existing networking stack was present.
- HarborWalk.cs creates `Rig = new WalkerRig(transform, Testing);` in a single scene. Keep local character movement and presentation, then interpolate the other character. No competitive hits, shared physics, input prediction or rollback. Use Netcode for GameObjects with a listen server. The host grants the one gantry lease and supplies the day clock. A LAN with no service or login calls for direct startup. The browser alone uses UDP queries, never gameplay packets.
- Verified in the installed NGO package under Library/PackageCache/com.unity.netcode.gameobjects@297aac4ac093. Runtime/Core/NetworkManager.cs exposes `public bool StartHost()`, `public bool StartClient()` and `public void AddNetworkPrefab(GameObject prefab)`. Runtime/Transports/UTP/UnityTransport.cs exposes `public NetworkEndpoint GetEndpoint(ulong clientId)` and `public void SetConnectionData(string ipv4Address, ushort port, string listenAddress = null)`. Consult the installed Documentation~ guides on NetworkManager, NetworkObject, connection approval, RPC, NetworkVariable, NetworkTransform and topologies.
- v0.1.19 is the pre-change restore point. Neither Multiplayer Play Mode nor the Pipeline audit command is installed. Used an isolated Windows development build with an editor prefab audit and a temporary in-process read instead. Host probe from probe48-player.log returned `CHECK48 host=True spawned=True read=41 objects=1` after registering the Crew prefab and spawning its NetworkObject. Verified the build scene in EditorBuildSettings.asset. No test probe belongs in the shipped player.

## Ownership and targets

- CrewSession.Approve admits one guest beyond the host. Only the Crew prefab is network spawned. Each process keeps its own camera, controls, saves and local pilot. The other slot maps to one presentation rig. Host spawn is the original start, guest starts beside it.
- Target 20 ticks and up to 20 pose updates per second via CrewSession.TickRate. Normal PilotFrame payloads stay below 96 bytes (70 bytes measured, 1.4 KB/s per direction). While a landing controls the body, the payload can reach 183 bytes (3.66 KB/s). Figures exclude transport headers. World geometry and lighting are local. The reliable gantry messages only run on transitions.
- CrewState handles requests and release. The host assigns ownership by sender ID, never a name or address. A guest must wait for acceptance. Approaching the bay counts as use. Flight delivery stays independent. Rejoining gets a fresh slot and the current state.

## Join, control and exit

[CityFinder](Game/Assets/Harbor/CityFinder.cs) probes local IPv4 broadcast addresses once a second while browsing. A host answers queries on UDP 47638. There is no remote directory. The copied-IP fallback only accepts an address on an attached supported subnet. The short room identifier is a display label, not authentication. [CrewSession](Game/Assets/Harbor/CrewSession.cs) starts UnityTransport on UDP 47639 with scene sync off. Approve checks the source subnet, slot and build. Tick keeps the process running in the background for that session and restores the earlier setting at exit. The simulation still respects local pause. [CrewState](Game/Assets/Harbor/CrewState.cs) spawns once, uses a server-written Owner variable and reliable RPCs for grants and releases. Cancel, reset, completion, disconnect and a pause longer than 20 seconds free the bay.

[PilotFrame](Game/Assets/Harbor/PilotFrame.cs) sends absolute poses with sequence numbers. [OtherPilot](Game/Assets/Harbor/OtherPilot.cs) discards older samples and reconstructs flight, the visor, armour colours, air fitting and bay panels without input or camera control. CrewSession.Receive follows the host clock. OtherPilot.Accept activates the guest presentation and Hide retires it. For TM-042 these are the integration points for registering and clearing a remote target. Do not attach another HarborWalk to the second pilot.

## Original Windows verification (TM-041)

Two temporary Windows players on the same PC used a non-loopback LAN address, separate OS processes and simulated input. The test harness checked packet size, the send budget, background execution, slot count, one spawned object, connection state and matching ownership. The final pairc logs include these reads from the two instances.

```text
Host pose bytes=59
Host connected=True local=0 remote=1 rtt=17 UnityTransport LAN=True count=1 partner=(2.00, 0.01, -19.00)
Guest connected=True local=1 remote=0 rtt=51 UnityTransport LAN=True count=1 partner=(0.00, 0.01, -19.00)
Host owner=0 localActive=True objects=1
Guest owner=0 localActive=False objects=1
Host bay owner=1 local=False remoteTime=4.038719 localTime=-1
Guest bay owner=1 local=True remoteTime=-1 localTime=4.005359
Host reuse after guest exit
Guest connected=True local=2 remote=0 rtt=17 UnityTransport LAN=True count=1 partner=(-6.75, 0.01, -14.55)
Guest flight=1 visor=True colour=3
Host concurrent host bay and guest air, owner=0 localGantry=True localAir=False
Guest concurrent host bay and guest air, owner=0 localGantry=False localAir=True
Host both equipped, bay free
Guest both equipped, bay free
Host PASS
Guest PASS
```

The first compile caught a cut-off expression in the shared air pose. Fixed before the dual-player tests. The first pair connected but the movement check stalled when scripted movement competed with idle input. Shutdown also touched a destroyed rig. Switched the test to virtual keyboard input, added early cleanup and guarded the root. Pair b passed with guest ownership and pair c passed with host ownership, including automatic discovery, cancel, mid-fitting departure, fresh client ID, flight, both fitting paths, skip and return to solo. The client observed seated plates before skip. No test script or CLI switch ships with the game.

Still to test on two PCs: Radmin broadcast forwarding, firewall behaviour, manually copied IP, adverse latency and packet loss, and human visual and audio quality. These tests used the Windows runtime rather than the Editor simulator. Each player owns health, damage, camera, HUD, settings and saves. Contacts between players, first-person effects and sharing private voice files are outside this free-roam session. The legacy timing course stays solo.

## Remote motion, recovery and sound (TM-043)

Both peers need the same build. [WalkerRig](Game/Assets/Harbor/WalkerRig.cs) keeps horizontal motion separate from gravity. A grounded vertical speed of −3.3 m/s previously appeared as a constant walk. PilotFrame carries stride phase, contact counters, visor position and pause state. Drive steps from contacts instead of a second timer. Each observer runs independent spatial effects. Body impacts can use a built-in breath without sending private recordings. [BayTools](Game/Assets/Harbor/BayTools.cs) plays the installed fitting music at the machine for an observer, following the fitting clock even on late join. No audio stream crosses the network.

Only the falling player's solver decides the landing. [LandingFrame](Game/Assets/Harbor/LandingFrame.cs) adds the pelvis offset, 21 joint rotations and contact details during the landing. The observer blends from the incoming fall into the transmitted pose, then follows recovery or death. The installed NGO package above supplies Runtime/Components/QuaternionCompressor.cs with `public static uint CompressQuaternion(ref Quaternion quaternion)` and `public static void DecompressQuaternion(ref Quaternion quaternion, uint compressed)`. [LandingCheck](Game/Assets/Harbor/LandingCheck.cs) tests serialization and grounded motion in the Windows smoke test.

Two scripted Windows processes on one PC used separate discovery and game ports from the live session. An initial discovery attempt saw an incompatible game and correctly refused it. With the isolated pair the old build took three steps at rest, kept the observer's head around 1.02 m when the fallen player's was 0.17 m and had no observer score. The repaired pair logs (49b) include these observations.

```text
Host connected=True local=0 remote=1 rtt=16 UnityTransport LAN=True count=1
Guest connected=True local=1 remote=0 rtt=33 UnityTransport LAN=True count=1
Host IDLE sender=(0.00, 0.00, 0.00) remoteSpeed=0 cycle=0 to 0 extraSteps=0
Guest IDLE sender=(0.00, 0.00, 0.00) remoteSpeed=0 cycle=0 to 0 extraSteps=0
Host FALL remote hip=0.176 local=0.1760001 remote head=0.173863 local head=0.1737351
Guest FALL remote hip=0.1760001 local=0.176 remote head=0.1740198 local head=0.1737326
Guest fall bytes=183 impact=Body fall 0 voice=Impact breath
Guest boots=3 drives=10
Host MUSIC started=True spatial=0 playing=True time=2.005333
Guest MUSIC started=True spatial=1 playing=True time=1.941333
Host reverse music=1.813333 blend=1
Guest reverse music=2.026667 blend=0
Guest connected=True local=2 remote=0 rtt=16 UnityTransport LAN=True count=1
Guest late guest score=5.866667 expected=5.888
Host PASS
Guest PASS
```

This checks source playback and sampled poses. Listen for balance, watch movement between samples and repeat on two physical PCs over Radmin using [PLAYTESTING](PLAYTESTING.md). The temporary controls and alternate ports are absent from the release.

## Local speech (TM-045)

Local capture runs independently of a connection. After opt-in, 20 ms of input is converted to mono at 16 kHz. The strongest mouth opening in each rendered frame drives the local face. **Hear myself** uses a separate non-spatial source. It copies samples before applying the visor filter, so the network stream stays clean. A remote recipient exists only for a spawned session with a nearby peer. No new packets or sockets in solo. [TM-046](https://github.com/Bin2hellnbak/Iron-Legacy/issues/94) saves mic mode and both playback choices in `voice-chat.txt` under `Application.persistentDataPath` on the local PC. A missing or invalid record defaults to mic and self playback off, friend playback on. Loading preferences never starts a device. Capture and playback stop at the title. Pause, focus loss and private commands interrupt capture.

## Nearby chat and bay interaction (TM-044)

The west deck extends 2.7 m each way. Grounded unarmoured pilots within 3.35 m of the centre get a prompt. E and the existing gamepad command go through the same host-owned lease as the fitting shortcuts. Both roles can cancel. The other pilot can still use air delivery.

[CrewVoice](Game/Assets/Harbor/CrewVoice.cs) captures only after the local player opts in. Mic off, Hold Z / R3 and Open mic are separate from Jarvis. Focus loss, pause, leaving and private command input suspend sending. Leaving ends the current audio stream. The saved mode can resume in active play, including solo. The game sends nearby speech directly to the other pilot over the existing trusted LAN transport. There is no application-level encryption, cloud chat service, transcript, microphone file or stored voice history. Use headphones. An enabled open mic can transmit other sounds in the room, including the wake word. Use push-to-talk for selective sharing.

- [CrewState](Game/Assets/Harbor/CrewState.cs) sends independent 20 ms frames over unreliable RPCs. Each contains a 4-byte sequence and 320 companded samples at 16 kHz mono. The upper payload budget is 16,200 bytes/s per talker plus overhead, separate from pose traffic. The sender gates silence and range, and the receiver checks membership, sequence, range and mute.
- [PilotSpeech](Game/Assets/Harbor/PilotSpeech.cs) buffers about 60 ms of audio near the head. The speaker effect rolls off bass and adds a short reflection and saturation according to visor travel. [TalkingFace](Game/Assets/Harbor/TalkingFace.cs) uses the playback position to time jaw, rounding and spread on both versions of the supplied head. This is an acoustic approximation, with no word recognition for chat.
- The Jarvis speech helper enables a separate local wake grammar for “Jarvis” and supported prefixed commands. General dictation is off in standby. A single follow-up or six-second timeout returns to standby. Push-to-talk and typed commands still work independently.

### Verification

Two isolated Windows processes on one PC used synthetic samples, simulated keys and separate ports. The 50a pair granted the guest's request. The 50d pair granted the host's. The two observers agreed each time. Excerpts from 50d follow.

```text
Host connected=True local=0 remote=1 rtt=17 UnityTransport LAN=True count=1
Guest connected=True local=1 remote=0 rtt=33 UnityTransport LAN=True count=1
Host out=0.06528679 speech=80 blend=1 live=True peak=0.7883815 at=(0.002, 0.005, 0.103)
Guest out=0.1216946 speech=80 blend=1 live=True peak=0.7883815 at=(0.002, 0.005, 0.103)
Host Speaker wet=1
Guest Speaker wet=1
Host Open wet=0
Guest Open wet=0
Host E owner=0 mine=True busy=False
Guest E owner=0 mine=False busy=True
Host PASS
Guest PASS
```

The listener check now enforces zero volume before smoke tests. Do not change the Windows mixer or unmute automation. Test with the DSP clock, playback data and visual captures. The first close-ups exposed a non-finite lower arch and a gap through the mouth at an angle. Added bounded crown profiles, a continuous oral lining and tests for both arch bounds. Check the face and actual microphone response on two PCs using [PLAYTESTING](PLAYTESTING.md). No real microphone was opened in automated checks.
