# 原生 PAK 版本工程状态

## 阶段

**v1.1.0（内部代号 v3.1）纯原生 `.pak` 全员互通版已通过全部单人、太空站大厅及任务内联机实机验收，准备发布至 GitHub 与 mod.io**。

## 产物（本机）

| 文件 | 大小 | SHA-256 |
| --- | --- | --- |
| `pak-project/build/BIPerkExtension.pak` | 303,834 B | `431235E9D7BFE79D1D262D2C4BBE305FFE58AE3FE279BB1C12DFB733246BC03E` |
| `pak-project/build/BIPerkExtension.zip` | 58,975 B | `A9AE6DB9BB2C59949E3734E694D16006A47CEEC4C698B7FBAD2C96FF1E490946` |

PAK 含 48 个文件 / 24 对，挂载点 `../../../FSD/Content/`。

## 构建方式

纯 CLI 生成器（`.NET 8 + UAssetAPI 1.1.0`）基于不可变原版 cooked 基线生成 **6 对**改造资产，再由 `Build-Pak.ps1` 白名单混合打包：

1. `PerkTooltip`（克隆自 `ItemTooltip`）：64×64 着色图标、标题、中英副标题、富文本清理正文；未知/未携带特长模式折叠图标并显示说明。
2. `PerkIcon`（克隆自 `LoadoutUpgrade`）：34×34 被动品红 / 主动青蓝风格块，`Destruct` 时清理 Tooltip，防止按 `H` 残留。
3. `PerkStrip`：被动在前、主动在后，`WrapBox` 自动换行；读取优先级为：本机直读本地存档（0 延迟防客机 RPC 往返闪旧值）→ 队友优先解码 `LevelGenerationState` 的 `BIP1|` / `BIP1|NONE` → 未命中再回退原生 `EquippedPerks` → 明确 `BIP1|NONE`/本地 0 特长显示 `"-"` “未携带特长”徽标，未知队友显示 `"?"`（房主任务内正文精简为“未能捕获特长信息”）。
4. `LoadoutPlayers`、`LoadoutPage`：把特长条插入每名玩家列下方并在关闭 Mod Hub 时清空子控件树防卡框。
5. `BuildInspector`（v3.1 修复任务内客机守卫）：零偏移挂接 `ReceiveBeginPlay`（注册 `K2_SetTimer("SyncLocalPerks", 3.0s, loop, delay=2.0s)`）与 `ModHubOpened`（按 `H` 立即触发差分校验）；在 `IsOnSpaceRig || HasGeneratedLevel || IsValid(LocalPS.PlayerCharacter)` 时通过原生 `Server_SetGenerationStatus` 上报 `BIP1|<ObjName>:<Rank>,...` 或 `BIP1|NONE`，带差分守卫（一致时 0 RPC），零自定义复制 Actor，MintCat 混房零踢人。

## 复现命令

```powershell
dotnet run --project "D:\demo\deep rock mod\pak-project\builder\BiBuilder.csproj" -- `
  build `
  "D:\demo\deep rock mod\pak-project\baseline-cooked\FSD\Content\_AssemblyStorm\BuildInspector" `
  "D:\demo\deep rock mod\pak-project\build\generated\FSD\Content\_AssemblyStorm\BuildInspector"

powershell -NoProfile -ExecutionPolicy Bypass -File "D:\demo\deep rock mod\pak-project\Build-Pak.ps1"
```

第二条命令会执行挂载点、白名单/黑名单、`.uasset/.uexp` 配对自检，失败即中止。

## 验收状态

1. ~~单人实机回归（太空站/任务启动稳定、无异常文字、卸光特长显示 `"-"` + “未携带特长”）与太空站大厅联机全员实时同步~~ — **已通过（2026-12-12）**；
2. ~~v1.1.0 任务内联机复测（大厅与任务内已装本 Mod 玩家均互相可见，未装本 Mod 客机按原版限制不可见、混房零断连零异常文字）~~ — **已通过（2026-12-12）**；
3. 发布 `v1.1.0` 至 GitHub Release 与 mod.io。

## 约束

- `pak-project/baseline-cooked/` 为不可变原版基线，禁止直接修改；
- 修改必须走 `BiBuilder` 生成逻辑并重新生成；
- 发布前重新构建并通过审计，成品先交用户检阅。

## 署名

基于 AssemblyStorm 的 Build Inspector（MIT）开发。源码托管于 `trumank/drg-mods` 的 `Content/_AssemblyStorm/`。
