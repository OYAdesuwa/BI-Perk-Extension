# BI-Perk-Extension

在 [Build Inspector](https://mod.io/g/drg/m/build-inspector) 中显示每名玩家实际装备的主动 / 被动特长。

单边纯原生 **UE4.27 `.pak`** 模组：不依赖 UE4SS / JavaScript 运行时，直接替换原版 `build-inspector.pak`，队友无需安装任何东西。

> 本项目**基于 AssemblyStorm 创作的 Build Inspector 开发**（MIT 许可），是其衍生附加组件。
> 源码托管：https://github.com/trumank/drg-mods （位于 `Content/_AssemblyStorm/`）

## 功能

- 每名玩家图标出现在自己那一列下方，保持宽高比，`WrapBox` 自动换行；
- 被动（品红）在前、主动（青蓝）在后，34×34 风格化色块；
- 悬停显示原生风格 Tooltip：名称、类型、等级、描述；
- 数据不可用时显示 34×34 深灰 `"?"` 块，并说明原因，不伪装成空配置；
- 主机会话内可读取**未安装任何组件**的队友真实特长；
- 按 `H` 或关闭页面后清理 Tooltip，不残留。

## 显示范围

| 场景 | 自己 | 队友（原版客户端） |
| --- | --- | --- |
| Space Rig 大厅 | 显示 | `"?"`（原生不下发） |
| 任务内，自己是主机 | 显示 | **真实图标** |
| 任务内，自己是客机 / 野房 | 显示 | `"?"`（原生不复制） |

野房客机看不到队友完整特长是**游戏原生复制限制**，不是本模组缺陷。

## 安装

1. 关闭游戏；
2. 备份并替换：
   `...\Deep Rock Galactic\FSD\Content\build-inspector.pak`
   为本项目发布的 `BIPerkExtension.pak`（建议先备份原文件）；
3. 启动游戏，Space Rig 按 `H` 打开 Build Inspector。

> 由于是完整派生版，请**停用**原版 Build Inspector，避免相同资产路径冲突。

## 构建

需要 UE4.27.2（仅打包用，运行时不需要）：

```powershell
dotnet run --project "pak-project/builder/BiBuilder.csproj" -- `
  build `
  "pak-project/baseline-cooked/FSD/Content/_AssemblyStorm/BuildInspector" `
  "pak-project/build/generated/FSD/Content/_AssemblyStorm/BuildInspector"

powershell -NoProfile -ExecutionPolicy Bypass -File "pak-project/Build-Pak.ps1"
```

生成器基于不可变原版 cooked 基线生成 5 对改造资产，打包脚本会做挂载点、白名单与 `.uasset/.uexp` 配对自检，失败即中止。

## 目录

| 路径 | 说明 |
| --- | --- |
| `pak-project/builder/` | `.NET 8 + UAssetAPI` 的资产生成器 |
| `pak-project/baseline-cooked/` | 不可变原版基线（勿改） |
| `pak-project/Build-Pak.ps1` | 白名单混合打包与审计 |
| `pak-project/STATUS.md` | 当前阶段与产物哈希 |
| `docs/` | 设计、实测与交接文档 |
| `perk-extension/` | 历史 UE4SSL JavaScript 原型（已被原生 PAK 取代） |
| `VERSIONING.md` | 入库范围、红线与工作流 |

## 状态

v2 已构建完成并通过生成器审计，**等待最新实机复测**；详细进度见 [pak-project/STATUS.md](pak-project/STATUS.md)。

## 已知限制

- 队友使用自定义特长 Mod 时，本机缺少对应资源会导致个别图标缺失；
- 若崩溃提示 `Streamline/DLSSG present failed`，属 NVIDIA DLSS 帧生成问题，与本模组无关。

## 许可

MIT，详见 [LICENSE](LICENSE)。基于 AssemblyStorm 的 Build Inspector（MIT）开发，不包含其任何资源。
