# Build Inspector 特长扩展

在 Build Inspector 原有配装网格旁，显示每名玩家实际装备的**主动/被动特长**图标与原生风格悬浮提示。

当前状态：**本地单人 UI 已验收；联机（主机读取未装扩展玩家）尚未实测**。本文严格区分这两类结论。

---

## 1. 目标与边界

| 目标 | 状态 |
| --- | --- |
| 本地玩家在 Space Rig / 任务中查看自己的特长图标 | 已实现并实测 |
| 主机查看**装了扩展**的客户端特长 | 未实测 |
| 主机查看**未装扩展（原版）**客户端特长 | 未实测，受原生复制字段限制，可能不可行 |
| 全队互相查看（同版本扩展） | 未实现，需自定义复制，见 §7 |

明确不做的事：

- 不读取游戏内存做外部注入；
- 不修改存档、不装备/卸下特长、不调用任何影响玩法的 RPC；
- 不替换或修改原始 `build-inspector.pak`；
- 不修改 MintCat 里的其他 Mod 配置。

---

## 2. 工作原理

```
Build Inspector (原 Mod, 必须已安装)
        │  LoadoutPlayers_C:Init 触发
        ▼
BI-Perk-Extension (UE4SSL JavaScript 模块)
        ├─ 定位原 Mod 的 GridPanel，读取每个 LoadoutPlayerHeader 所在列
        ├─ 在每名玩家自己那一列的最下方插入隐藏容器
        ├─ 读取玩家状态 / 本地存档，解析特长 GUID → UPerkAsset
        ├─ 图标控件分帧创建并保持折叠，全部就绪后一次性显示
        └─ 复用原版 ItemTooltip_C 做悬浮提示（原生 Slate tooltip，跟随光标）
```

关键实现取舍：

- **按列插入，而不是页面底部一长排**：原 Mod 用 `GridPanel` + `AddChildToGrid` 排布玩家与武器；扩展用同一网格，在每列 `maxRow+1` 行加容器，因此图标天然对齐到各自玩家卡片下方，随原 UI 缩放/滚动。
- **复用原版 `ItemTooltip_C`**：直接获得原 Mod 的字体、配色、边框与文本字段，避免自绘导致的白条/闪烁/错位。
- **控件预建 + 原子显示**：一次创建大量 UMG 控件会触发脚本预算中断（`Budget interrupt`），表现为图标逐个出现或缺失；改为一帧创建一个控件、全部就绪后再显示。
- **只读**：全部走属性读取与本地存档读取，不发起写操作。

---

## 3. 安装

前置条件：

1. Steam 版 Deep Rock Galactic；
2. 已安装 **Build Inspector**（本扩展依赖其 `LoadoutPlayers` 页面存在）；
3. 已安装 UE4SSL（`ue4ss/UE4SSL.dll` 与 `UE4SSL.JavaScript` 模块可用）。

安装步骤：

1. 关闭游戏；
2. 把 `js/main.js` 放到
   `…\Deep Rock Galactic\FSD\Binaries\Win64\ue4ss\mods\BI-Perk-Extension\js\main.js`
3. 启动游戏，进入 Space Rig，按 **H** 打开 Mod Hub → Build Inspector 页面。

卸载：删除 `ue4ss\mods\BI-Perk-Extension` 整个目录即可，不影响原 Mod。

---

## 4. 使用

- 打开 Build Inspector 页面后，每名玩家**自己那一列的最下方**出现该玩家的特长图标，跟随原网格对齐；
- 图标保持原始宽高比（`ScaleToFit`），不拉伸；超过 6 个自动换到第二行（上限 12）；
- 鼠标悬停图标 → 原生风格提示：名称、类型（Active/Passive）、等级、描述；
- 移出即消失，无需点击；
- **数据不可用时显示“？”占位**，悬浮说明原因，不会把未知伪装成空配置；
- 关闭页面、切换角色、换图时自动清理插入的容器，重复开关不累积延迟。

显示范围：

| 场景 | 自己 | 队友（原版客户端） |
| --- | --- | --- |
| Space Rig 大厅 | 显示 | “？”（原生不下发） |
| 任务内（自己是主机） | 显示 | **显示真实图标**（实测） |
| 任务内（自己是客机 / 野房） | 显示 | **“？”占位**（原生不复制，已实测） |

---

## 5. 已验证（实测）

以下为真实游戏内验证过的行为：

- Space Rig 本地玩家：正确显示 3 被动 + 2 主动，图标比例、提示内容与边框正常；
- 连续开关 Build Inspector 页面多次：无累积延迟、无残留白条；
- 无 Fatal Error；历史崩溃（`PerkAsset:GetRankDescription` 递归调用）已通过 `__umgDispatchSync` + 缓存修复。

### 5.1 实测记录：主机 + 原版朋友（Space Rig）

环境：本机开房（`bIsServer=true`），朋友以原版游戏加入，房间内 2 人。
快照时间 2026-12-07 19:38（本地），由 `BI-Host-Probe` 输出。

| 字段 | 主机（local） | 朋友（remote） |
| --- | --- | --- |
| `SaveGameStateComponent` 对象 | 存在 | 存在（`componentReplicated=true`） |
| `EquippedPerks` | **length = 0** | **length = 0** |
| `ItemUpgradeSelections`（源码确认 Replicated） | 8 | 8 |
| `Credits` / `PlayerProgress` / `CharacterStats`（均 Replicated） | 有数据 | 有数据 |
| `PlayerController` 关联 | 可解析 | 可解析（按 PlayerState 反查） |

结论：**Space Rig 阶段该字段对所有人（包括主机自己）都是空的**，只能证明对象与复制通道正常，不能判定特长是否复制。与 `cl_print_perks` 的“特长信息仅在任务内可用”提示一致。

### 5.2 实测记录：主机 + 原版朋友（任务内）— **主目标达成**

时间 2026-12-07 19:44（本地），同一对玩家进入任务后，扩展读到的数据：

```
Host  OYAdesu  : 补给大师4 吸血鬼4 甜食爱好者3 冲刺4 须张声势2
Client 程萧泽  : 补给大师4 虫浆汲能2 存矿老手5 大号矿袋3 荆棘装甲4
                 友情护盾1 有备无患3 势不可挡4 冲刺4 钢铁意志4
```

该客户端为**原版游戏、未安装任何本扩展组件**，主机仍读到了其 10 条特长（8 被动 + 2 主动）。

结论：

- **免客户端安装查看队友特长在任务内成立**，主机直接读 `SaveGameStateComponent.EquippedPerks` 即可；
- 大厅（Space Rig）不成立：原生不下发该字段，无法在大厅显示队友特长；
- 朋友第 3 个主动（自定义 Mod 特长）主机本地无对应资源，因而未显示——属于混合 Mod 的资源缺失，不是网络问题；
- `BI-Host-Probe` 的 `VERDICT ... NATIVE_REMOTE_PERKS_PRESENT/EMPTY` 可作为回归判定。

### 5.3 实测记录：按列布局

时间 2026-12-07 20:18–20:22（本地），2 人任务内反复开关页面：

```
Grid slots: LoadoutPlayerHeader_C@r0c0 | ... | LoadoutPlayerHeader_C@r0c3 | Filler_C@r0c2 | ...
Column layout: slots=19 headers=2 placed=2 row=5 columns=[0,3]
Perk strip ready for ... mode=grid
```

- 每名玩家一个 header，列号由原 Mod 网格决定（第 2 人在 c3，c2 为原 Mod 的 `Filler_C` 占位）；
- 图标出现在各自玩家列的最下方，与玩家卡片对齐，不再是一条横贯底部的长排；
- 用户确认“正常了”；
- 找不到网格时自动回退为底部条并记录 `Column layout unavailable`。

### 5.4 实测记录：野房客机“？”占位（通过）

时间 2026-12-07 23:31（本地）。本机作为客机加入野房任务，房间内 3 人，远端两人为 Kiyoshi 与 ekekek/。

```
Placeholder font inherited from original player header
Unknown placeholder Kiyoshi text=? visibility=0 ... font=inherited
Unknown placeholder ekekek/ text=? visibility=0 ... font=inherited
Perk strip ready for ... mode=grid
```

- 两名远端队友各自列下方出现“？”，悬浮提示为“原版游戏未向客机复制该玩家的特长列表；未知，不是空配置。”；
- 本机真实图标正常显示；
- 用户提供完整窗口截图确认显示正确。

同时段出现一次崩溃，报告为 `GPUCrash`，错误 `Streamline/DLSSG present failed ... DXGI_ERROR_INVALID_CALL`，调用栈无 UMG/UE4SSL 帧；23:05 另一次崩溃为同一错误。详见 `analysis/client-wildroom-retest.md`。

---

## 6. 未验证 / 风险

| 项 | 说明 |
| --- | --- |
| 主机读取原版客户端特长（**任务内**） | 已实测成立，见 §5.2 |
| 主机读取原版客户端特长（**大厅**） | 原生不下发该字段，显示“？” |
| 客机在野房读取队友完整特长 | **原生不复制，不可实现**；已实测并显示“？”占位，见 §5.4 |
| 中途加入 / 换职业 / 重连 | 时序未逐项验证；页面重建后会重新规划列 |
| 混合 Mod 版本 | 未做协议隔离；队友使用自定义特长 Mod 时，主机缺少该资源会导致对应图标缺失（已观察） |
| 突破槽位的 Mod | 队友 8 被动 + 3 主动（11 个），布局支持到 12 个（6+6 两行） |
| 崩溃 | 2026-12-07 三次（23:05 / 23:31 / 23:45）均为 NVIDIA DLSS 帧生成 `GPUCrash`：`Streamline/DLSSG present failed ... DXGI_ERROR_INVALID_CALL`，崩溃线程为 RHIThread，栈内含 `sl_interposer`，无 UMG/UE4SSL 帧；20:16 一次退出阶段 `ACCESS_VIOLATION` 未复现 |

判定工具：`BI-Host-Probe`（见 `tools`/`diagnostics` 说明），按 F8 输出主机侧快照，含复制对照字段，能把“字段可寻址”和“原生确实写入”区分开。

---

## 7. 路线结论

| 路线 | 结论 |
| --- | --- |
| 主机原生字段直读（当前实现） | **已实测成立（任务内）**，客户端零安装 |
| 客机野房原生直读 | **不可实现**：`EquippedPerks` 未复制，已用四人野房 F8 深挖排除替代数据源与假阳性；UI 显示“？” |
| 同版本扩展 + 自定义复制 Actor | 仅当“主机也装扩展”时才有意义；需要重建 PAK + 工具链，且混合版本会因类解析失败崩溃 |
| 外部中继 | 不采用：需额外进程与手动配置，破坏开箱体验 |

因此当前交付形态定为：**主机侧 UE4SSL 脚本扩展**，不重建 PAK，不要求队友安装任何东西；客机野房明确显示“未知”，不伪造数据。

---

## 8. 性能与稳定性注意事项

- 原版 DRG 的 UE4SSL 事件循环单帧预算较小，任何一次性创建大量控件的操作都会被打断；
- 本扩展已改为增量构建 + 原子显示，并把 `IsHovered` 轮询降到 200ms；
- 若后续加入更多控件（如特长等级徽标），应继续沿用“先排下一步、再干活”的构建方式，避免中断导致链路停摆。

---

## 9. 来源与许可

- 本扩展**基于 AssemblyStorm 创作的 Build Inspector 开发**，属于其衍生附加组件；
- 原 Mod：Build Inspector v2.1，作者 **AssemblyStorm**，MIT License；
  - 发布页：https://mod.io/g/drg/m/build-inspector
  - 源码托管：https://github.com/trumank/drg-mods （AssemblyStorm 的模组位于 `Content/_AssemblyStorm/`）
- 上游源码基线 commit：`a75f2241d9bea93c76beb7a0835e76c91807cd5d`；
- 原版 `build-inspector.pak` 保持未修改，SHA-256：
  `3386560511B36E2E660844C37FC324C26897122959B792584978253C12A40951`；
- 本扩展为独立的 UE4SSL 脚本模块，不包含、不分发任何 Build Inspector 资源或游戏本体资源；
- 本扩展自身同样以 MIT 许可发布，详见交付包 `LICENSE`。
