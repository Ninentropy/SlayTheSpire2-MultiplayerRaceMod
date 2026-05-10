# sts2_4v4_mod

### 自用！！

《杀戮尖塔2》多人模式的跨房间竞速模组。

两个独立的房间（每个房间最多 4 人）基于相同的种子生成完全相同的地图，并通过中继服务器互相流式传输地图进度。每个房间都能实时看到对方房间的角色图标、已走过的路径以及血条——率先通关高塔的一方获胜。

## 功能特性

- 在地图上实时显示对方位置（节点旁显示角色图标）
- 显示走过的路径（橙色节点高亮 + 虚线）
- 对方房间右侧的血条/层数面板（模仿游戏自身的多人玩家状态面板）
- 双层叠加层：地图标记随地图滚动，状态面板固定在屏幕边缘
- 仅房主建立 WebSocket 连接：只有房间的房主占用服务器名额，房内其他玩家通过游戏自身的网络机制接收对方状态
- 当一轮游戏结束时（放弃/死亡/胜利），自动释放服务器位置

## 系统需求

- 《杀戮尖塔2》（Steam 版本）
- 两个房间的所有玩家必须安装相同版本的此模组
- 两个房间在开始游戏时必须使用**相同的种子**（否则生成的地图会不同，对方位置将无法对应）

## 安装方法（玩家）

1. 从 [Releases](https://github.com/Ninentropy/SlayTheSpire2-MultiplayerRaceMod/releases) 下载最新的 `sts2_4v4_mod.zip`。
2. 解压到游戏根目录下的 `mods/` 文件夹。最终目录结构应如下：
   ```
   <Steam>/steamapps/common/Slay the Spire 2/mods/sts2_4v4_mod/
       sts2_4v4_mod.json
       sts2_4v4_mod.dll
   ```
3. 启动游戏，接受模组警告，在设置中启用此模组，然后重启游戏。
4. 使用与对方房间相同的种子开始多人模式游戏。

## 从源码构建（开发者）

### 前置要求

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- 本地安装的《杀戮尖塔2》（构建时需要引用游戏的 DLL 文件）

### 配置游戏路径

项目需要引用本地游戏安装目录中的三个 DLL：
`sts2.dll`、`0Harmony.dll`、`GodotSharp.dll`。它们位于游戏的 `data_sts2_windows_x86_64` 文件夹内。

请将环境变量 `STS2_PATH` 指向该文件夹。示例：

**Windows（PowerShell，永久保存）：**
```powershell
[Environment]::SetEnvironmentVariable(
  "STS2_PATH",
  "D:\Program Files\Steam\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64",
  "User")
```

**或者在命令行中临时指定：**
```bash
dotnet build -c Release -p:GamePath="C:\Path\To\data_sts2_windows_x86_64"
```

### 构建

```bash
dotnet build -c Release
```

输出文件：`bin/Release/net9.0/sts2_4v4_mod.dll`。

### 本地测试部署

将 `manifest.json` 和编译好的 `.dll` 复制到：
```
<Steam>/steamapps/common/Slay the Spire 2/mods/sts2_4v4_mod/
```
清单文件必须命名为 `sts2_4v4_mod.json`（游戏会扫描模组文件夹中的所有 `.json` 文件）。

## 架构说明

### 模组（本仓库）

- **网络层** — WebSocket 客户端 + 自定义 `INetMessage`，用于将房主的状态转发给房内其他玩家
- **钩子** — 使用 Harmony 补丁，作用于 `MoveToMapCoordAction`、`RunManager.CleanUp`、`NMapScreen.SetMap` / `Open`
- **渲染** — 双层叠加层（`OverlayNode`）：
  - `MapLayer` 跟随 `_mapContainer.Position` 移动，使角色图标和路径点随地图滚动
  - `HudLayer` 固定在屏幕边缘，显示对方血条面板

### 服务端（不包含在本仓库中）

中继服务器是一个独立的基于 Next.js 并支持 WebSocket 的自定义服务器。公共端点：
```
wss://ninentropy.com/project/stslink/ws
```
该服务端暂未开源。如果你想自建中继服务器，可以参照本模组的简单协议（使用 JSON，包含两种消息类型：`room_state_update` 和 `run_ended`）；协议定义参见 `src/Networking/RaceMessage.cs` 和 `src/Networking/RaceWebSocketClient.cs`。

若要将模组指向你自己的中继服务器，请修改 `src/Config.cs` 中的配置，然后重新构建。

## 问题排查

- **模组未出现在游戏设置中** — 请确认清单文件命名为 `sts2_4v4_mod.json`，并且文件中的 `id` 字段正确
- **WebSocket 始终无法连接** — 检查 `%APPDATA%/SlayTheSpire2/logs/godot.log` 中带有 `[sts2_4v4_mod]` 的日志行；如果看到 `connected` 但中继服务器没有反应，可能是你的网络与中继服务器之间存在 IPv6/IPv4 不匹配的问题
- **对方显示的地图错误/节点对不上** — 请确认两个房间使用了**相同的种子**

## 许可证

[MIT](LICENSE)
