# Race the Spire

**《杀戮尖塔 2》竞速观战模组** — 让你的攀塔之旅不再孤单。

无论是单人模式、多人房主还是多人客户端，只要使用**相同种子**开始游戏，你就能在地图上实时看到其他玩家（或队伍）的角色头像、走过的路径、血量和层数进度。

竞速、并肩攀塔。

---

> ⚠️ **目前为自用版本**，未经过广泛测试，可能存在未知问题。欢迎反馈与 PR。

---

## 功能特性

- **支持所有游戏模式** — 单人、多人房主、多人客户端都能参与竞速
- **基于种子的匹配池** — 使用相同种子的玩家自动匹配到同一池中；不同种子互不干扰
- **多队伍支持** — 同一池最多支持 16 个队伍，每个队伍用不同颜色区分
- **SL支持** — 支持SL，但是SL过后的队伍新路径会从SL的起点开始
- **原生风格的视觉** — 复用游戏自身的 `multiplayer_vote_icon` 场景渲染对方头像，与游戏 UI 浑然一体
- **双层叠加渲染**：
  - **MapLayer** — 头像和路径点随地图滚动
  - **HudLayer** — 右侧血量面板固定在屏幕边缘
- **实时观战网页** — 访问 https://ninentropy.com/project/stslink 查看所有正在进行的竞速

## 系统需求

- 《杀戮尖塔 2》（Steam 版）
- 所有参与玩家安装相同版本的模组
- 开始游戏时使用**相同种子**（不同种子会生成不同地图，对方位置将无法对应）

## 安装

1. 从 [Releases](https://github.com/Ninentropy/SlayTheSpire2-MultiplayerRaceMod/releases) 下载最新的 `RaceTheSpire-vX.Y.Z.zip`
2. 解压到游戏的 `mods/` 文件夹，最终目录结构应如下：
   ```
   <Steam>/steamapps/common/Slay the Spire 2/mods/RaceTheSpire/
       RaceTheSpire.json
       RaceTheSpire.dll
   ```
3. 启动游戏，接受模组警告，在 **设置 → Mods** 中启用 **Race the Spire**，重启游戏
4. 与你想竞速的玩家约定相同种子开始游戏

## 渲染说明

| 元素 | 来源 | 行为 |
|------|------|------|
| 对方头像 | `Character.IconTexture` + `IconOutlineTexture` | 显示在对方当前所在节点上方，多人同节点自动横向排列 |
| 节点高亮 | 自绘半透明圆 | 标记对方走过的节点，颜色按队伍区分 |
| 路径连线 | 简易点状线 | 邻接行节点之间连线 |
| 血量面板 | 自定义 HUD | 屏幕右侧固定，每行左侧有彩色竖条标识队伍归属 |

只渲染**当前 Act 的对方坐标**，跨 Act 时不会错位（不同 Act 节点坐标范围重叠是已知陷阱）。

## 架构

### 模组（本仓库）

| 模块 | 职责 |
|------|------|
| `Networking/` | WebSocket 客户端 + 自定义 `INetMessage` 用于房主向房内 client 转发对方状态 |
| `Hooks/` | Harmony 补丁：`MoveToMapCoordAction`、`RunManager.InitializeShared` / `CleanUp`、`NMapScreen.SetMap` / `Open` |
| `Rendering/` | `OverlayNode` 双层叠加（MapLayer 跟滚动 + HudLayer 固定）、按队伍颜色区分 |

### 连接策略

- **单人模式** / **多人房主**：连接 WebSocket，上报本房间所有玩家状态
- **多人客户端**：不连 WebSocket，通过游戏内自定义 `INetMessage` 接收房主转发的对方状态
- 这样 4 人多人房间只占 1 个服务器名额，最大化连接效率

### 服务端

中继服务器是一个独立的 Next.js 自定义服务器（含 WebSocket 支持）。公共端点：

```
wss://ninentropy.com/project/stslink/ws?seed=<seed>
```

匹配池按 `seed` 参数隔离。线协议很简单（3 种消息：`room_state_update`、`run_ended`、`all_opponents_state`），需要自建中继的话参考 `src/Networking/RaceMessage.cs` 和 `RaceWebSocketClient.cs`，然后修改 `src/Config.cs` 重新编译。

## 兼容性

- 在公开版本的《杀戮尖塔 2》上测试通过
- 与不冲突 `MoveToMapCoordAction` / `NMapScreen` 补丁的其他模组兼容
- 推荐搭配 `RemoveMultiplayerPlayerLimit`（将房间上限从 4 提到 16）

## 问题排查

- **模组未出现在游戏设置中**
  - 确认清单文件位于 `mods/RaceTheSpire/RaceTheSpire.json`，并包含正确的 `id` 字段
  - 检查是否在游戏内同意了模组警告

- **WebSocket 连不上**
  - 检查日志 `%APPDATA%/SlayTheSpire2/logs/godot.log`，搜索 `[RaceTheSpire]` 行
  - 如果日志显示 `connected` 但观战网页看不到，可能是 IPv6/IPv4 不匹配
  - 检查本机网络是否能访问 `wss://ninentropy.com`

- **对方位置渲染错误**
  - 必须双方使用**完全相同**的种子（包括大小写）
  - 不同 Act 期间对方位置不显示是正常的（避免错位）

- **看不到对方但能看到自己**
  - 确认对方也启用了模组
  - 确认两人种子一致（在观战网页能看到双方都在同一个 seed pool 下）

## 隐私

模组会通过 WebSocket 发送以下数据到中继服务器：
- 玩家在游戏中的 `NetId`（数字 ID，非真名）
- 当前角色名（如 `Ironclad`）
- 已访问的地图坐标、当前 HP / 最大 HP、楼层
- 当前使用的种子

不发送：账号信息、聊天内容、卡组、遗物等其他游戏数据。

## License

[MIT](LICENSE)
