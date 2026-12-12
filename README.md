# BI-Perk-Extension (Better Build Inspector)

在 [Build Inspector](https://mod.io/g/drg/m/build-inspector) 中显示每名玩家实际装备的主动 / 被动特长，并支持**安装本模组的玩家在大厅与任务内互相查看彼此特长**。

纯原生 **UE4.27 `.pak`** 模组（mod.io：[Better Build Inspector](https://mod.io/g/drg/m/better-build-inspector)）：不依赖 UE4SS / JavaScript 运行时，零自定义复制 Actor，MintCat 混房对未安装本模组的玩家完全零干扰、零断连。

> 本项目**基于 AssemblyStorm 创作的 Build Inspector 开发**（MIT 许可），是其衍生附加组件。
> 源码托管：https://github.com/trumank/drg-mods （位于 `Content/_AssemblyStorm/`）

## 功能

- **跨玩家互通（v1.1.0 新增）**：安装本模组的玩家之间（房主 ↔ 客机、客机 ↔ 客机），在**太空站大厅**与**任务内**均可互相看到彼此的主动/被动特长，大厅换职业/换特长后数秒内自动同步；
- **零侵入混房安全**：仅复用游戏原生复制字段同步轻量载荷，未安装本模组的玩家不会断连，也看不到任何异常文字；
- **清晰的界面布局**：每名玩家特长图标出现在自己那一列下方，34×34 风格化色块（被动品红在前、主动青蓝在后），`WrapBox` 自动换行；
- **原生风格 Tooltip**：悬停显示名称、类型（主动/被动）、等级与富文本清理后的描述；关闭页面后立即清理 Tooltip，不残留；
- **明确区分“未携带”与“未知”**：
  - 确认当前职业未装备任何主动/被动特长时，显示 `"-"` 徽标及“未携带特长”提示；
  - 无法获取数据时显示 `"?"` 徽标与对应说明，不伪装成空配置；
- **兼容单边主机模式**：主机在任务内仍可直接读取**未安装本模组**的队友原版特长。

## 显示范围

| 场景 | 自己 | 队友（已装本模组） | 队友（未装本模组 / 原版） |
| --- | --- | --- | --- |
| Space Rig 大厅 | 显示（实时） | **显示（实时同步）** | `"?"`（原版不下发） |
| 任务内，自己是主机 | 显示 | **显示** | **真实图标**（未捕获时显示 `"?"`） |
| 任务内，自己是客机 | 显示 | **显示** | `"?"`（原版不向客机复制） |

未装本模组的客机队友在客机视角下不可见，属于**游戏原版复制限制**，不是本模组缺陷。

## 安装

### 方式一：mod.io / MintCat（推荐）

直接订阅或导入 [Better Build Inspector](https://mod.io/g/drg/m/better-build-inspector) 的 `BIPerkExtension.zip` / `BIPerkExtension.pak` 并启用。

### 方式二：手动安装

1. 关闭游戏；
2. 备份并替换原版 `build-inspector.pak` 为本项目的 `BIPerkExtension.pak`；
3. 启动游戏，按 `H` 打开 Better Build Inspector。

> 由于是完整派生版，请**停用**原版 Build Inspector，避免相同资产路径冲突。

## 构建

需要 `.NET 8 SDK` 与 UE4.27（仅打包调用 `UnrealPak.exe` 用，游戏运行时不需要）：

```powershell
dotnet run --project "pak-project/builder/BiBuilder.csproj" -- `
  build `
  "pak-project/baseline-cooked/FSD/Content/_AssemblyStorm/BuildInspector" `
  "pak-project/build/generated/FSD/Content/_AssemblyStorm/BuildInspector"

powershell -NoProfile -ExecutionPolicy Bypass -File "pak-project/Build-Pak.ps1"
```

生成器基于不可变原版 cooked 基线生成 **6 对**改造资产（`PerkTooltip`、`PerkIcon`、`PerkStrip`、`LoadoutPlayers`、`LoadoutPage`、`BuildInspector`），并对全部资产执行重载、跳转偏移、上下文与 EDL 审计；打包脚本会校验挂载点、白名单/黑名单与 `.uasset/.uexp` 配对，失败即中止。

## 目录

| 路径 | 说明 |
| --- | --- |
| `pak-project/builder/` | `.NET 8 + UAssetAPI` 的原生资产生成器与字节码审计器 |
| `pak-project/baseline-cooked/` | 不可变原版基线（勿改） |
| `pak-project/Build-Pak.ps1` | 白名单混合打包与结构自检脚本 |
| `pak-project/STATUS.md` | 当前版本状态与产物 SHA-256 |
| `experiments/genstate-probe/` | 路线验证期 UE4SS 通道探测脚本（仅研发验证用） |
| `tests/test_genstate_codec.js` | `BIP1|` 特长载荷编解码边界单元测试 |
| `docs/` | 设计、实测与交接文档 |
| `VERSIONING.md` | 入库范围、红线与工作流 |

## 状态

**`v1.1.0` 已完成单人、太空站大厅及任务内联机全量实机验收**；详细构建记录与校验哈希见 [pak-project/STATUS.md](pak-project/STATUS.md)。

## 已知限制

- 未安装本模组的队友在客机视角下受原版复制机制限制无法显示完整特长；
- 队友使用自定义特长 Mod 时，本机缺少对应资源会导致个别图标缺失；
- 若崩溃提示 `Streamline/DLSSG present failed`，属 NVIDIA DLSS 帧生成问题，与本模组无关。

## 许可

MIT，详见 [LICENSE](LICENSE)。基于 AssemblyStorm 的 Build Inspector（MIT）开发。所有游戏图标与资源版权归原版权方所有。
