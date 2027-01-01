# Two pilots on a trusted network · TM-041

The director chose automatic LAN discovery on Radmin VPN or the same local network. This is optional, direct desktop co-op for two trusted friends. There is no account, external server, Unity Cloud link, public lobby or host migration. Use a private network you trust. Anyone on that network with the same build can take the open slot. The host leaving ends shared play. Each pilot can continue solo.

## Decision and package check

- [ProjectVersion.txt](Game/ProjectSettings/ProjectVersion.txt) contains `m_EditorVersion: 6000.7.1f1`. [manifest.json](Game/Packages/manifest.json) adds `"com.unity.netcode.gameobjects": "2.14.0"`. [packages-lock.json](Game/Packages/packages-lock.json) resolves `"com.unity.transport": {` with `"version": "6.7.0"` (built in). No existing networking stack was present.
- HarborWalk.cs creates `Rig = new WalkerRig(transform, Testing);` in a single scene. Keep local character movement and presentation, then interpolate the other character. No competitive hits, shared physics, input prediction or rollback. Use Netcode for GameObjects with a listen server. The host grants the one gantry lease and supplies the day clock. A LAN with no service or login calls for direct startup. The browser alone uses UDP queries, never gameplay packets.
- Verified in the installed NGO package under Library/PackageCache/com.unity.netcode.gameobjects@297aac4ac093. Runtime/Core/NetworkManager.cs exposes `public bool StartHost()`, `public bool StartClient()` and `public void AddNetworkPrefab(GameObject prefab)`. Runtime/Transports/UTP/UnityTransport.cs exposes `public NetworkEndpoint GetEndpoint(ulong clientId)` and `public void SetConnectionData(string ipv4Address, ushort port, string listenAddress = null)`. Consult the installed Documentation~ guides on NetworkManager, NetworkObject, connection approval, RPC, NetworkVariable, NetworkTransform and topologies.
- v0.1.19 is the pre-change restore point. Neither Multiplayer Play Mode nor the Pipeline audit command is installed. Used an isolated Windows development build with an editor prefab audit and a temporary in-process read instead. Host probe from probe48-player.log returned `CHECK48 host=True spawned=True read=41 objects=1` after registering the Crew prefab and spawning its NetworkObject. Verified the build scene in EditorBuildSettings.asset. No test probe belongs in the shipped player.

## Ownership and targets

- CrewSession.Approve admits one guest beyond the host. Only the Crew prefab is network spawned. Each process keeps its own camera, controls, saves and local pilot. The other slot maps to one presentation rig. Host spawn is the original start, guest starts beside it.
- Target 20 ticks and up to 20 pose updates per second via CrewSession.TickRate. Keep serialized PilotFrame payload below 96 bytes, under 2 KB/s per direction before transport headers. World geometry and lighting are local. The reliable gantry messages only run on transitions.
- CrewState handles requests and release. The host assigns ownership by sender ID, never a name or address. A guest must wait for acceptance. Approaching the bay counts as use. Flight delivery stays independent. Rejoining gets a fresh slot and the current state.

## Join, control and exit

[CityFinder](Game/Assets/Harbor/CityFinder.cs) probes local IPv4 broadcast addresses once a second while browsing. A host answers queries on UDP 47638. There is no remote directory. The copied-IP fallback only accepts an address on an attached supported subnet. The short room identifier is a display label, not authentication. [CrewSession](Game/Assets/Harbor/CrewSession.cs) starts UnityTransport on UDP 47639 with scene sync off. Approve checks the source subnet, slot and build. Tick keeps the process running in the background for that session and restores the earlier setting at exit. The simulation still respects local pause. [CrewState](Game/Assets/Harbor/CrewState.cs) spawns once, uses a server-written Owner variable and reliable RPCs for grants and releases. Cancel, reset, completion, disconnect and a pause longer than 20 seconds free the bay.

[PilotFrame](Game/Assets/Harbor/PilotFrame.cs) sends absolute poses with sequence numbers. [OtherPilot](Game/Assets/Harbor/OtherPilot.cs) discards older samples and reconstructs flight, the visor, armour colours, air fitting and bay panels without input or camera control. CrewSession.Receive follows the host clock. OtherPilot.Accept activates the guest presentation and Hide retires it. For TM-042 these are the integration points for registering and clearing a remote target. Do not attach another HarborWalk to the second pilot.

## Windows verification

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

Still to test on two PCs: Radmin broadcast forwarding, firewall behaviour, manually copied IP, adverse latency and packet loss, and human visual and audio quality. These tests used the Windows runtime rather than the Editor simulator. Each player owns health, damage, camera, HUD, settings and saves. Contacts between players, exact remote ragdoll physics, first-person effects and voice clips are outside this free-roam session. Remote falls use simplified poses. The legacy timing course stays solo.
