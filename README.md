# Race the Spire

**Real-time race mode for Slay the Spire 2** — climb the spire in parallel with
other players (or other teams), with seed-based matchmaking and shared map
visualization.

Whether you're playing singleplayer or in a 4-player multiplayer room, as long
as everyone uses the **same seed**, you'll see each other's character icons,
traveled paths, HP bars and floor progress on the map in real time.

## Features

- **Works in any game mode** — singleplayer, multiplayer host, and multiplayer
  client all participate in the race
- **Seed-based matchmaking** — players sharing a seed are matched into a pool;
  different seeds form isolated pools, so multiple races can run in parallel
- **Multi-team support** — up to 16 teams in the same seed pool, each rendered
  with a distinct color
- **Game-native visuals** — uses the game's own `multiplayer_vote_icon` scene
  for opponent markers, matching the rest of the UI
- **Cross-act history** — see the opponent's full traveled path even after
  they advance to the next act
- **Two-layer overlay** — markers and path dots scroll with the map; the
  status panel stays pinned to the screen edge
- **Live spectator page** at https://ninentropy.com/project/stslink shows all
  active races and team progress
- **Auto cleanup** on abandon / death / victory

## Requirements

- Slay the Spire 2 (Steam)
- Same mod version installed on every participant
- Same seed entered when starting the run — different seeds → different maps →
  meaningless opponent positions

## Installation

1. Download the latest `RaceTheSpire-vX.Y.Z.zip` from
   [Releases](https://github.com/Ninentropy/SlayTheSpire2-MultiplayerRaceMod/releases).
2. Extract into your game's `mods/` folder. The result should look like:
   ```
   <Steam>/steamapps/common/Slay the Spire 2/mods/RaceTheSpire/
       RaceTheSpire.json
       RaceTheSpire.dll
   ```
3. Launch the game, accept the modding warning, enable **Race the Spire** in
   Settings → Mods, restart the game.
4. Start a run with the same seed as the players you want to race.

## Building from source

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- A local install of Slay the Spire 2 (the build references game DLLs)

### Configure the game path

Set the `STS2_PATH` environment variable to the game's
`data_sts2_windows_x86_64` folder (contains `sts2.dll`, `0Harmony.dll`,
`GodotSharp.dll`):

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

Output: `bin/Release/net9.0/RaceTheSpire.dll`.

### Package a release zip

```powershell
./scripts/package.ps1
```

Output: `dist/RaceTheSpire-vX.Y.Z.zip` (ready to upload to GitHub Releases).

## Architecture

### Mod (this repo)

- **Networking** — WebSocket client (host/singleplayer-only) + custom
  `INetMessage` for forwarding opponent state from host to multiplayer clients
- **Hooks** — Harmony patches on `MoveToMapCoordAction`, `RunManager.CleanUp`,
  `RunManager.InitializeShared`, `NMapScreen.SetMap` / `Open`
- **Rendering** — `OverlayNode` with two layers:
  - `MapLayer` mirrors `_mapContainer.Position` so markers/paths scroll
  - `HudLayer` is pinned to screen for the HP panel

### Server (not in this repo)

The relay server is a separate Next.js custom server with WebSocket support.
Public endpoint:
```
wss://ninentropy.com/project/stslink/ws?seed=<seed>
```
Pool isolation is keyed by the `seed` query parameter.

The server is intentionally not open-sourced. If you want to host your own
relay, the wire protocol is small (3 message types: `room_state_update`,
`run_ended`, `all_opponents_state`); see `src/Networking/RaceMessage.cs`
and `src/Networking/RaceWebSocketClient.cs`.

To point the mod at your own relay, edit `src/Config.cs` and rebuild.

## Compatibility

- Tested with the public Slay the Spire 2 build
- Works alongside other mods that don't conflict on
  `MoveToMapCoordAction` / `NMapScreen` patches
- Recommended companion: `RemoveMultiplayerPlayerLimit` (raises room cap to
  16, lets you go beyond the default 4-per-room)

## Troubleshooting

- **Mod doesn't appear in settings** — confirm the manifest file is named
  `RaceTheSpire.json` and contains the correct `id` field
- **WebSocket never connects** — check `%APPDATA%/SlayTheSpire2/logs/godot.log`
  for `[RaceTheSpire]` lines; if you see `connected` but the relay shows
  nothing, your network may be IPv6/IPv4 mismatched with the relay
- **Opponent map looks wrong / nodes mismatched** — both runs must use the
  **same seed**

## License

[MIT](LICENSE)
