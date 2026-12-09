# BI-Perk-Extension 远端 Agent 完整交接文档

> **交接对象**：远端开发机 `OYA丨DESU` 上的接手 Agent<br>
> **交接时间**：2026-12-09<br>
> **当前阶段**：v2 原生 `.pak` 已完成构建、字节码/EDL 审计与打包，**等待最新实机复测**（尚未 `git commit`，未发布）

---

## 1. 项目定位与当前状态

- **项目目标**：打造 **BI-Perk-Extension**（基于 AssemblyStorm MIT 开源的 Build Inspector v2.1），作为**单边纯原生 UE4.27 `.pak` Mod**（无 UE4SS / JS 运行时，直接替换原版 `build-inspector.pak`，队友无需安装）。
- **构建方式**：纯 CLI `.NET 8 + UAssetAPI 1.1.0` 生成器（`BiBuilder`）基于不可变原版 cooked 基线直接生成 5 对改造资产，再由 `Build-Pak.ps1` 白名单混合打包。
- **最新产物（已就位于本机 `OYA丨DESU`）**：
  - **`.pak`**：`D:\demo\deep rock mod\pak-project\build\BIPerkExtension.pak`
    - 大小：`292,409 B`（48 文件 / 24 对，`MountPoint = ../../../FSD/Content/`）
    - SHA-256：`C7CCA649DC5A6BEC00ED7E0AF685E0BA45434F648D76F1D767FDFE6DEFDCAF94`
  - **`.zip`**：`D:\demo\deep rock mod\pak-project\build\BIPerkExtension.zip`
    - 大小：`56,582 B`
    - SHA-256：`FADB05DCB930B19872D8F38EC7290A78DEE68F3833A1B22F63D1D88B7D729DB8`

> [!IMPORTANT]
> **红线约束**：
> 1. 严禁未经用户明确批准执行 `git commit` 或上传 GitHub / mod.io。
> 2. 所有清理/删除操作必须走回收站，禁止永久删除。
> 3. `baseline-cooked\` 为不可变原版基线，严禁直接修改。

---

## 2. 远端工作区目录结构与构建命令

### 关键路径一览

| 路径 | 说明 |
| --- | --- |
| `D:\demo\deep rock mod\pak-project\baseline-cooked\` | 42 个不可变原版 Build Inspector cooked 资产（勿改） |
| `D:\demo\deep rock mod\pak-project\builder\` | 最新 v2 生成器源码（`BiBuilder.csproj`、`KismetHelper.cs`、`Program.cs`） |
| `D:\demo\deep rock mod\pak-project\build\generated\FSD\Content\_AssemblyStorm\BuildInspector\` | 最新 v2 生成的 5 对（10 个）`.uasset/.uexp` |
| `D:\demo\deep rock mod\pak-project\Build-Pak.ps1` | 白名单混合打包 + 挂载点/文件配对自检脚本 |
| `D:\demo\deep rock mod\pak-project\build\BIPerkExtension.pak` / `.zip` | 最新成品包 |
| `D:\Steam\steamapps\common\Deep Rock Galactic\FSD\Binaries\Win64\ue4ss\Mods_Disabled_BI\` | 已停用的旧版 UE4SS JS 原型备份 |
| `D:\Steam\steamapps\common\Deep Rock Galactic\FSD\Saved\Crashes\` | DRG 游戏崩溃日志目录（查 `CrashContext.runtime-xml`） |

### 一键重新生成 + 打包命令（PowerShell）

```powershell
# 1. 生成 5 对改造资产并执行重载 + 字节码 + EDL + Extras(8) 全量审计
dotnet run --project "D:\demo\deep rock mod\pak-project\builder\BiBuilder.csproj" -- `
  build `
  "D:\demo\deep rock mod\pak-project\baseline-cooked\FSD\Content\_AssemblyStorm\BuildInspector" `
  "D:\demo\deep rock mod\pak-project\build\generated\FSD\Content\_AssemblyStorm\BuildInspector"

# 2. 白名单混合打包为 BIPerkExtension.pak 并做挂载点与配对校验
powershell -NoProfile -ExecutionPolicy Bypass -File "D:\demo\deep rock mod\pak-project\Build-Pak.ps1"
```

> [!TIP]
> 交接时本机离线，未远程清理远端缓存。接手后如发现 `builder\bin\`、`builder\obj\` 或 `build\PackageInput\` 占用多余空间，可在需要时安全移入回收站（下次构建会自动重建）。

---

## 3. v2 完整功能与 5 对改造资产说明

本轮 v2 基于用户实机反馈完成了全部缺陷修复与视觉对齐：

1. **`PerkTooltip.uasset`（克隆自 `ItemTooltip`）**
   - **正常模式（`IsValid(Perk)`）**：64×64 按被动/主动着色图标 + 标题 + 自动中英文副标题（中文 `被动/主动 | N 级`，其他语言 `Passive/Active | Rank N`）+ 富文本清理后的正文。
   - **富文本清理**：将 `<br/>`/`<br>` 替换为换行符，再用上限 32 次的保护循环剥离全部 `<...>`（如 `<h>`、`</>`），输出干净纯文本，无外部样式表依赖。
   - **未知模式（`!IsValid(Perk)`）**：折叠左侧图标与间隔，复用同款深色毛玻璃框显示标题与 3 态说明。
2. **`PerkIcon.uasset`（克隆自 `LoadoutUpgrade`）**
   - **34×34 风格化色块**：1px 暗色外框 `Border_0` → 3px 内边距 `BorderBackground`（被动品红 Linear `(0.67, 0.068, 0.17)` / 主动青蓝 Linear `(0.10, 0.55, 0.57)`）→ `Image_126` 纯黑剪影 + 显式 `ImageSize=(26,26)`。
   - **防按 `H` 残留**：`SetToolTip` 挂在叶节点 `Image_126`，持久化 `TooltipRef`；新增 `Event Destruct`（`@577`），销毁时执行 `Image_126.SetToolTip(None)` + `TooltipRef.SetVisibility(Collapsed)` + `TooltipRef.RemoveFromParent()`。
3. **`PerkStrip.uasset`（克隆自 `ItemTooltip`，零 `OuterIndex` 变更）**
   - **排序与换行**：Branch 1 与 Branch 2 均为 **被动（`UsageType=0`）在前、主动（`UsageType=1`）在后**，`WrapBox` 无限自动换行。
   - **34×34 深灰 `"?"` 未知块**：移除原 `Border_3.Background` 防止 `TintColor` 叠乘发黑，底色 Linear `(0.045, 0.052, 0.062, 0.95)` + 居中亮色 `"?"`，按 `bIsServer` + `IsOnSpaceRig` 精确区分 **主机大厅 / 主机任务数据未就绪 / 客机野房** 3 种中英文说明。
   - **防按 `H` 残留**：同步新增 `Event Destruct`（`@5277`）清理 `UnknownTipRef`。
4. **`LoadoutPlayers.uasset`**
   - 在 `@1710` 埋入跳板至 `@2032`，在每名玩家配装列下方挂载 `PerkStrip`。
5. **`LoadoutPage.uasset`**
   - 零偏移补丁：将 `HubPageClosed` 入口常量从 `1734` 改为 `1866`，在 Ubergraph 末尾追加 `VerticalBox_2.ClearChildren() + EX_PopExecutionFlow`，按 `H` 关闭 Mod Hub 时立即销毁子控件树，彻底杜绝解释框跟随鼠标。

---

## 4. 已验证的 DRG 引擎与网络边界（勿重复排查）

已通过只读反编译核对 `SaveGameStateComponent`、`FSDPlayerState`、`PlayerCharacter`、`FSDPlayerController`、`FSDGameState`、`PerkUsageComponent` 全部 `DOREPLIFETIME` 逻辑，结论确凿：

| 场景 | 实际能力 | 引擎底层原因 |
| --- | --- | --- |
| **本地玩家自己**（大厅/任务） | 完整显示真实特长与等级 | 回退读取 `UPerkFunctionLibrary::GetCharacterEquippedPerks(Self, CharID)` + `UPerkAsset::GetCurrentRank(Self)` |
| **主机看无 Mod 客机（任务中）** | **已实机验证完整可读** | 任务加载后客机通过 `Server_SetEquippedPerks` 上报至 `SaveGameStateComponent.EquippedPerks` |
| **主机看客机（太空站大厅）** | 显示 `"?"` 未知块 | 大厅阶段 `EquippedPerks` 恒为空（`length=0`），DRG 仅在进入任务后才触发上报 |
| **客机进无 Mod 野房看队友** | 显示 `"?"` 未知块 | `EquippedPerks` 仅 `Transient` 未进 `GetLifetimeReplicatedProps`；`PerkUsageComponent` 仅存在于本地 PC 且只记使用次数；`GetCharacterEquippedPerks` 仅读本地存档 |

> [!NOTE]
> 此前测试中出现过的 `StreamlineD3D12RHI.cpp:288 (DXGI_ERROR_INVALID_CALL)` 崩溃是 RTX 4060 笔记本上 **DX12 + NVIDIA DLSS 帧生成与截图/覆盖层工具冲突**导致，与本 Mod 完全无关（关闭 DLSS 帧生成或改用无边框/F12 截图即可规避）。

---

## 5. UE4.27 Cooked 二进制踩坑铁律（修改生成器前必读）

`BiBuilder` 内置的 `BytecodeAuditor` 已固化以下检查，后续改动必须继续遵守：

1. **`FunctionExport.Extras` 必须为 8 字节全零**：UE4.27 cooked 函数末尾固定携带 8 字节 `EventGraphFunction` + `EventGraphCallOffset`（`00 00 00 00 00 00 00 00`）。新建 `Destruct` 等 `FunctionExport` 若留空数组，启动时必触发 `FAsyncLoadingThread` 越界读崩溃（v2 首包即踩此坑，现已修复并加入审计断言）。
2. **严禁改动克隆控件的 `OuterIndex`**：否则 EDL 依赖表错乱导致启动崩溃（`PerkStrip` 已改由 `ItemTooltip` 克隆且零 `OuterIndex` 变更）。
3. **枚举字节属性必须使用 `FByteProperty`**：写入 `EPerkUsageType` 等枚举变量时必须用 `FByteProperty`（带 `Enum` 索引），严禁用 `FGenericProperty("ByteProperty")`（缺 4 字节导致反序列化流错位）。
4. **新增蓝图事件（如 `Destruct`）的完整注册链**：须克隆 `Construct` 的 `ClassIndex/TemplateIndex/ObjectFlags/FunctionFlags/Extras(8)`，设置 `SuperStruct = /Script/UMG.UserWidget:Destruct`、`Field = new UField()`、完整 `CBC/CBS/SBS`，并同步写入 `ClassExport.Children`、`ClassExport.FuncMap` 与 `ClassExport.CreateBeforeSerializationDependencies`。
5. **`LoadoutPage::HubPageClosed` `@1734` 1 字节陷阱**：原 `@1734` 仅为 1 字节 `EX_PopExecutionFlow`，不能原地覆盖 5 字节 `EX_Jump`；只能修改入口 `EX_IntConst` 跳至末尾 `@1866` 并保持 FlowStack 平衡。
6. **打包严格白名单**：严禁打入 `AssetRegistry.bin` 或 `_ModHub/` 目录，仅允许 `_AssemblyStorm/BuildInspector/` 与 `_Interop/StateManager/`。

---

## 6. 接手后的下一步待办

### 第一步：实机复测最新 v2 包（`SHA256: C7CCA649...AF94`）
让用户在 Mintcat 中替换为最新 `BIPerkExtension.pak` 后逐项核对：
1. **启动稳定性**：正常进入大厅与任务，无 `FAsyncLoadingThread` 崩溃。
2. **防卡框（问题 1）**：悬停自己特长、队友特长、`"?"` 未知块，**不移开鼠标直接按 `H` 关闭 Mod Hub**，确认解释框瞬间消失不再跟随鼠标。
3. **去富文本错乱（问题 2）**：悬停补给大师、甜食爱好者等含高亮数值的特长，确认无 `<h>` / `</>` / `<br>` 残留且换行正常。
4. **视觉与排序**：每列下方为 **被动（品红底黑图标）在前、主动（青蓝底黑图标）在后**，`34×34` 尺寸协调；未知队友显示 `34×34` 深灰 `"?"` 块及深色毛玻璃框。
5. **中英文与 3 态提示**：核对中文 `被动/主动 | N 级`（英文 `Passive/Active | Rank N`）及主机大厅 / 主机任务 / 客机野房三种提示文案。

### 若启动仍发生崩溃：二分排障预案
1. 先读取 `FSD\Saved\Crashes\` 最新目录的 `CrashContext.runtime-xml`，核对 `CrashedThread` 与 `PCallStackHash`。
2. 对 5 对改造资产做最小化二分替换（依次只放 `LoadoutPage` / `PerkTooltip` / `PerkIcon` / `PerkStrip` / `LoadoutPlayers` 覆盖基线打包）：
   - 若定位在 **`PerkStrip`**：优先检查 `MakeByteEnumProp`（`HorizontalAlignment`/`VerticalAlignment`）的 `BytePropertyData` 序列化格式，改为直接克隆 `ItemTooltip` 现有 `BytePropertyData`；
   - 若定位在 **`PerkIcon` / `PerkStrip` 的 `Destruct`**：核查 `ClassExport` 的 `PreloadDependencies` 或改为移除 `Destruct` 单测；
   - 若定位在 **属性结构**：核查 `MakeLinearColorProp` / `MakeSlateColorProp` / `MakeMarginProp` 的内层 `StructPropertyData` 嵌套格式。

### 第二步：视觉微调与最终交付（验收通过后）
- 按用户截图反馈微调颜色/间距/字号（如有）。
- 更新 `pak-project\STATUS.md` 记录最终验证结果。
- 准备 GitHub / mod.io 发布文案与成品包供用户审阅；**等用户明确同意后再执行 git commit 或发布**。
