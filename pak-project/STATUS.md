# 原生 PAK 版本工程状态

## 阶段

**v2 已构建完成，等待最新实机复测**（未发布）。

## 产物（本机）

| 文件 | 大小 | SHA-256 |
| --- | --- | --- |
| `pak-project/build/BIPerkExtension.pak` | 292,409 B | `C7CCA649DC5A6BEC00ED7E0AF685E0BA45434F648D76F1D767FDFE6DEFDCAF94` |
| `pak-project/build/BIPerkExtension.zip` | 56,582 B | `FADB05DCB930B19872D8F38EC7290A78DEE68F3833A1B22F63D1D88B7D729DB8` |

PAK 含 48 个文件 / 24 对，挂载点 `../../../FSD/Content/`。

## 构建方式

纯 CLI 生成器（`.NET 8 + UAssetAPI 1.1.0`）基于不可变原版 cooked 基线生成 5 对改造资产，再由 `Build-Pak.ps1` 白名单混合打包：

1. `PerkTooltip`（克隆自 `ItemTooltip`）：64×64 着色图标、标题、中英副标题、富文本清理正文；未知模式折叠图标并显示原因。
2. `PerkIcon`（克隆自 `LoadoutUpgrade`）：34×34 被动品红 / 主动青蓝风格块，`Destruct` 时清理 Tooltip，防止按 `H` 残留。
3. `PerkStrip`：被动在前、主动在后，`WrapBox` 自动换行；34×34 深灰 `"?"` 未知块，按 `bIsServer` + `IsOnSpaceRig` 区分主机大厅 / 主机任务 / 客机野房。
4. `LoadoutPlayers`、`LoadoutPage`：把特长条插入每名玩家列下方并接好事件。

## 复现命令

```powershell
dotnet run --project "D:\demo\deep rock mod\pak-project\builder\BiBuilder.csproj" -- `
  build `
  "D:\demo\deep rock mod\pak-project\baseline-cooked\FSD\Content\_AssemblyStorm\BuildInspector" `
  "D:\demo\deep rock mod\pak-project\build\generated\FSD\Content\_AssemblyStorm\BuildInspector"

powershell -NoProfile -ExecutionPolicy Bypass -File "D:\demo\deep rock mod\pak-project\Build-Pak.ps1"
```

第二条命令会执行挂载点、黑名单、`.uasset/.uexp` 配对自检，失败即中止。

## 待办

1. 最新产物实机复测（主机 / 客机、大厅 / 任务、1~4 人）；
2. 视觉微调（如有）；
3. 经用户批准后提交与发布 GitHub / mod.io。

## 约束

- `pak-project/baseline-cooked/` 为不可变原版基线，禁止直接修改；
- 修改必须走 `BiBuilder` 生成逻辑并重新生成；
- 发布前重新构建并通过审计，成品先交用户检阅。

## 署名

基于 AssemblyStorm 的 Build Inspector（MIT）开发。源码托管于 `trumank/drg-mods` 的 `Content/_AssemblyStorm/`。
