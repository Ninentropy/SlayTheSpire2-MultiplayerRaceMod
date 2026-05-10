# sts2_4v4_mod

Cross-room race mode for **Slay the Spire 2** multiplayer.

Two independent rooms (each up to 4 players) generate identical maps from the
same seed and stream their map progress to each other through a relay server.
Each room sees the other room's character icons, traveled path and HP bars in
real time — race to clear the spire first.

## Features

- Real-time opponent positions on the map (character icons next to nodes)
- Traveled-path overlay (orange node highlights + dotted lines)
- Right-side HP / floor panel for the opposing room (mimics the game's own
  multiplayer player state)
- Two-layer overlay: map markers scroll with the map, status panel stays
  pinned to the screen edge
- Host-only WebSocket connection: only the room host occupies a server slot,
  clients receive opponent state via the game's own networking
- Automatic slot release when a run ends (abandon / death / victory)

## Requirements

- Slay the Spire 2 (Steam)
- All players in both rooms must install the same version of this mod
- Both rooms must use the **same seed** when starting the run (otherwise the
  generated maps differ and opponent positions won't make sense)

## Installation (players)

1. Download the latest `sts2_4v4_mod.zip` from
   [Releases](https://github.com/Ninentropy/SlayTheSpire2-MultiplayerRaceMod/releases).
2. Extract into your game's `mods/` folder. The result should look like:
   ```
   <Steam>/steamapps/common/Slay the Spire 2/mods/sts2_4v4_mod/
       sts2_4v4_mod.json
       sts2_4v4_mod.dll
   ```
3. Launch the game, accept the modding warning, enable the mod in Settings,
   restart the game.
4. Start a multiplayer run with the same seed as the opposing room.

## Building from source (developers)

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- A local install of Slay the Spire 2 (the build references game DLLs)

### Configure the game path

The project references three game DLLs from your local install:
`sts2.dll`, `0Harmony.dll`, `GodotSharp.dll`. They live in the game's
`data_sts2_windows_x86_64` folder.

Set the `STS2_PATH` environment variable to that folder. Examples:

**Windows (PowerShell, persistent):**
```powershell
[Environment]::SetEnvironmentVariable(
  "STS2_PATH",
  "D:\Program Files\Steam\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64",
  "User")
```

**Or pass it on the command line:**
```bash
dotnet build -c Release -p:GamePath="C:\Path\To\data_sts2_windows_x86_64"
```

### Build

```bash
dotnet build -c Release
```

Output: `bin/Release/net9.0/sts2_4v4_mod.dll`.

### Deploy locally for testing

Copy `manifest.json` and the built `.dll` into:
```
<Steam>/steamapps/common/Slay the Spire 2/mods/sts2_4v4_mod/
```
The manifest must be renamed/kept as `sts2_4v4_mod.json` — the game scans
for any `.json` manifest in the mod's folder.

## Architecture

### Mod (this repo)

- **Networking** — WebSocket client + custom `INetMessage` to forward state
  from host to in-game clients
- **Hooks** — Harmony patches on `MoveToMapCoordAction`, `RunManager.CleanUp`,
  `NMapScreen.SetMap` / `Open`
- **Rendering** — Two-layer overlay (`OverlayNode`):
  - `MapLayer` mirrors `_mapContainer.Position` so character icons and path
    dots scroll with the map
  - `HudLayer` is pinned to the screen for the HP panel

### Server (NOT included in this repo)

The relay server is a separate Next.js custom server with WebSocket support.
Public endpoint:
```
wss://ninentropy.com/project/stslink/ws
```
The server is intentionally not open-sourced. If you want to host your own
relay, the wire protocol is small (JSON, two message types: `room_state_update`
and `run_ended`); see `src/Networking/RaceMessage.cs` and
`src/Networking/RaceWebSocketClient.cs`.

To point the mod at your own relay, edit `src/Config.cs` and rebuild.

## Compatibility

- Tested with the public Slay the Spire 2 build
- Works alongside other mods that don't conflict on
  `MoveToMapCoordAction` / `NMapScreen` patches
- Recommended companion: `RemoveMultiplayerPlayerLimit` (raises room cap to
  16, lets you go beyond the default 4-per-room)

## Troubleshooting

- **Mod doesn't appear in settings** — confirm the manifest file is named
  `sts2_4v4_mod.json` and ends with the correct `id` field
- **WebSocket never connects** — check `%APPDATA%/SlayTheSpire2/logs/godot.log`
  for `[sts2_4v4_mod]` lines; if you see `connected` but the relay shows
  nothing, your network may be IPv6/IPv4 mismatched with the relay
- **Opponent map looks wrong / nodes mismatched** — both rooms must use the
  **same seed**

## License

[MIT](LICENSE)