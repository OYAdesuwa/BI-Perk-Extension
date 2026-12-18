# 原生 PAK 版本工程状态

## 阶段

**`v2.0.0` 纯原生 `.pak` 正式版已完成全部 23 对资产字节码/EDL 审计、白名单打包与实机验收，待用户最终检阅后同步 GitHub 与 mod.io 发布**。

## 产物（本机）

| 文件 | 大小 | SHA-256 |
| --- | --- | --- |
| `pak-project/build/BIPerkExtension.pak` | 623,952 B | `2B976A5D27A1E1F6F64E9B483557E533E413BA0EF0560B612E78672625F78240` |
| `pak-project/build/BIPerkExtension.zip` | 150 KB 级 | 与 `.pak` 同次打包生成 |

PAK 含 **72 个文件 / 36 对**（含基线未改资产 + 23 对改造/新增资产），挂载点 `../../../FSD/Content/`，零 `AssetRegistry.bin`、零 `_ModHub/`。

## 构建方式

纯 CLI 生成器（`.NET 8 + UAssetAPI 1.1.0`）基于不可变原版 cooked 基线生成 **23 对**资产，再由 `Build-Pak.ps1` 白名单混合打包：

1. **配置存档与 H 菜单 UI2 配置页**：`BI_SettingsSave`、`LoadoutPage`、`SettingsHeaderRow`、`SettingsKeyRow`、`SettingsSwatchBtn`、`SettingsPresetRow`、`SettingsColorRow`、`SettingsSliderRow`、`SettingsModeRow`、`SettingsCheckRow`、`SettingsRowButton`
   - 单键绑定（`SetAllowModifierKeys(false)` + 零初始化局部 `FInputChord`）、静态渐变/呼吸流光切换、6 套极光预设、3 组独立 RGB 滑块 + `0~255` SpinBox + 8 色快捷取色器、透明度（`10%–95%`，默认 `35%`）、浮窗缩放（`60%–140%`，默认 `100%`）、加点显示模式与 6 项独立展示开关、一键恢复默认。
2. **极光清透浮窗与输入控制**：`OverlayWidget`、`BuildInspector`
   - 0.015s 轮询全局按住快捷键（默认 `CapsLock`）呼出浮窗、中键（`MOUSE3`）居中切换光标、松开强制恢复 `GameOnly` 并清理 Tooltip；
   - 基于 DRG 原生垂直渐变贴图 `/Game/Art/Textures/T_Gradient_LinearTransparent` 的无扫描线 GPU 双色渐变，支持「静态渐变」与「呼吸流光（0%→100% 全幅度 4s 平滑交替）」；毛玻璃强度与内容不透明度随滑块联动；单人卡片居中、5+ 人多人房每排 4 人分排并支持 `ScrollBox` 滑动查看。
3. **配装卡片、特长与第三方 Mod 兼容加固**：`LoadoutData`、`BuildCodeLabel`、`LoadoutPlayerHeader`、`LoadoutUpgrade`、`LoadoutUpgradeTier`、`LoadoutWeapon`、`LoadoutPlayers`、`PerkTooltip`、`PerkIcon`、`PerkStrip`
   - 玩家名 16pt、超频名+加点码 13pt、右下角柔和提示 10pt；支持第 7 赛季专精特长（琥珀金）与跨玩家 `BIP1|` 同步；
   - `LoadoutData.FindItemUpgradesFor` 反向匹配最新条目（`KismetGuidLibrary::EqualEqual_GuidGuid`），`BuildFromPlayerState` 取消单层 `break`，完整网格与紧凑模式/数字码统一 `Array_Contains` 真值匹配，兼容配装管理/多选加点/武器重做类 Mod。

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

1. ~~单人/大厅/任务内基础回归与 `v1.1.0` 发布~~ — **已通过（2026-12-12）**；
2. ~~`v2.0.0` 全局快捷键浮窗、中键光标、静态渐变/呼吸流光、10%–95% 清透联动、完整网格/紧凑模式、单人居中与多人房滑动适配、H 菜单自定义配置全量实机验收~~ — **已通过（2026-12-19）**；
3. 待用户最终检阅 mod.io 文案/预览图与 Git 提交清单后，同步发布 `v2.0.0` 至 GitHub Release 与 mod.io。

## 约束

- `pak-project/baseline-cooked/` 为不可变原版基线，禁止直接修改；
- 修改必须走 `BiBuilder` 生成逻辑并重新生成；
- 发布前重新构建并通过审计，成品先交用户检阅。

## 署名

基于 AssemblyStorm 的 Build Inspector（MIT）开发。源码托管于 `trumank/drg-mods` 的 `Content/_AssemblyStorm/`。
