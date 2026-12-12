# BI-GenState-Probe（路线 1 原生通道实机探针）

用于验证 `AFSDPlayerController::Server_SetGenerationStatus` → `AFSDPlayerState::LevelGenerationState` 能否作为 **MintCat 混房零踢人** 的跨客户端特长同步通道。

## 安全边界
- 默认完全静默：启动游戏后不会自动发送任何 RPC；
- 绝不修改存档、特长装备或任何游戏玩法状态；
- 在确认原版视角无任何 UI 异常文字泄露前，**请勿在陌生人公开野房按 `F9` / `F10`**。

## 热键说明
| 热键 | 作用 |
| --- | --- |
| `F8` | 只读抓取房间所有玩家的 `LevelGenerationState` / `FractionLevelGenerated` / `HasGeneratedLevel`，并验证 `GetAvailablePerks()` 枚举与本地编解码 |
| `F9` | 调用一次 `Server_SetGenerationStatus("BIP1|TEST|<hhmmss>", 1.0)`，1 秒后自动再抓一次快照核对是否经服务端复制回本地 |
| `F10` | 采集本机真实装备特长，编码为 `BIP1|<ObjName>:<Rank>,...` 并通过 `Server_SetGenerationStatus` 上报，1 秒后自动核对 |
| `F11` | 调用 `Server_SetGenerationStatus("", 1.0)` 立即清空复原，1 秒后核对归零 |

## 安装路径
`D:\Steam\steamapps\common\Deep Rock Galactic\FSD\Binaries\Win64\ue4ss\mods\BI-GenState-Probe\js\main.js`

日志位置：`...\FSD\Binaries\Win64\ue4ss\UE4SS.log`（搜索 `[BI-GEN-PROBE]`）。
