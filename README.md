# BI-Perk-Extension (Better Build Inspector)

基于 [Build Inspector](https://mod.io/g/drg/m/build-inspector) 开发的纯原生 **UE4.27 `.pak`** 配装与特长查看模组（mod.io：[Better Build Inspector](https://mod.io/g/drg/m/better-build-inspector)）。

不依赖 UE4SS / JavaScript 运行时，零自定义复制 Actor，MintCat 混房对未安装本模组的玩家零干扰、零断连。

> [!IMPORTANT]
> **安装前提**：
> 1. 需要前置 **[Mod Hub](https://mod.io/g/drg/m/mod-hub)**（按 `H` 打开配置页）；
> 2. 请**停用原版 Build Inspector**，避免相同资产路径冲突。

> 本项目**基于 AssemblyStorm 创作的 Build Inspector 开发**（MIT 许可），是其衍生附加组件。
> 源码托管：https://github.com/trumank/drg-mods （位于 `Content/_AssemblyStorm/`）

---

## v2.0.8 功能说明

- **默认经典视图 + 一键切换浮窗**：默认保持原版 Build Inspector 在 Mod Hub（`H` 菜单）与选人界面的简洁视觉（保留特长条），右上角提供切换按钮，可按需开启「浮窗模式」与个性化配置面板。
- **快捷键浮窗与自定义光标键**：浮窗模式下支持按住（Hold）或按键切换（Toggle）呼出配装与特长浮窗（默认 `CapsLock`），支持自定义光标切换键（默认鼠标中键 `MOUSE3`）以便悬停查看详情，关闭时强制收回光标并清理 Tooltip。
- **单人居中 + 多人房滚动适配**：单人浮窗卡片居中显示；2–4 人单行排布；5 人及以上多人房自动每排 4 人分排、第二行起按经典 BI 靠左对齐，并启用边界裁切与垂直滚动条，不遮挡底部游戏 HUD。
- **加点码与显示模式**：浮窗模式下在主/副武器超频下方显示超频名与数字加点码（如 `22311`），支持切换「简略 / 全部」显示模式。
- **跨玩家特长同步与第 7 赛季专精**：已装本模组的玩家在大厅和任务内均可互相查看被动、主动与第 7 赛季专精特长（与 `v1.1.0` 底层协议向下兼容）；房主任务内仍可查看未装模组队友的原版特长。
- **队友配装精准匹配与选人界面无闪烁自动刷新**：升级 `ItemUpgrades` 双阶段反向匹配逻辑，优先命中含已装备加点的有效条目，避免空/旧占位条目遮盖真实武器加点；中途加入选人界面新增低频签名比对自动刷新钩子，仅在队友复制配装实际变化且鼠标未悬停时刷新，零周期性闪烁。
- **H 菜单配置页（自动保存）**：跟随游戏语言自动切换中英文，支持修改浮窗/光标快捷键、选择静态渐变 / 呼吸流光 / 纯色毛玻璃、紧凑色块预设（支持添加/删除自定义颜色预设）与 RGB 调色、调整透明度（`10%–95%`）与缩放（`60%–140%`），以及按类别开关显示项。
- **第三方模组兼容**：优化配装条目匹配顺序与完整网格判定逻辑，兼容常见配装管理、多选加点及武器改装类模组；并调整选人界面坐标，兼顾左上角头像与 **More Loadout Slots and Icons (MLSI)** 按钮无遮挡。

---

## 特长显示范围

| 场景 | 自己 | 队友（已装本模组） | 队友（未装本模组 / 原版） |
| --- | --- | --- | --- |
| Space Rig 大厅 | 显示（实时） | **显示（实时同步）** | `"?"`（原版不下发） |
| 任务内，自己是主机 | 显示 | **显示** | **真实图标**（未捕获时显示 `"?"`） |
| 任务内，自己是客机 | 显示 | **显示** | `"?"`（原版不向客机复制） |

未装本模组的客机队友在客机视角下不可见，属于**游戏原版复制限制**，不是本模组缺陷。

---

## 安装

### 方式一：mod.io / MintCat（推荐）

1. 确保已安装并启用前置模组 **[Mod Hub](https://mod.io/g/drg/m/mod-hub)**；
2. 停用/取消订阅原版 **Build Inspector**；
3. 订阅或导入 [Better Build Inspector](https://mod.io/g/drg/m/better-build-inspector) 的 `BIPerkExtension.zip` / `BIPerkExtension.pak` 并启用，重启一次游戏生效。

### 方式二：手动安装

1. 关闭游戏；
2. 确保已安装 **Mod Hub**，并移除原版 `build-inspector.pak`；
3. 将 `BIPerkExtension.pak` 放入模组目录；
4. 启动游戏，按住 `CapsLock` 查看浮窗，按 `H` 打开 Mod Hub 进行个性化配置。

---

## 构建

需要 `.NET 8 SDK` 与 UE4.27（仅打包调用 `UnrealPak.exe` 用，游戏运行时不需要）：

```powershell
dotnet run --project "pak-project/builder/BiBuilder.csproj" -- `
  build `
  "pak-project/baseline-cooked/FSD/Content/_AssemblyStorm/BuildInspector" `
  "pak-project/build/generated/FSD/Content/_AssemblyStorm/BuildInspector"

powershell -NoProfile -ExecutionPolicy Bypass -File "pak-project/Build-Pak.ps1"
```

生成器基于不可变原版 cooked 基线生成 **24 对**改造与扩展资产（23 对自定义字节码资产全量 Reload + 跳转偏移 + 上下文 + EDL 审计，外加零字节码布局微调的 `CharacterSelectWidget` 重载校验）；打包脚本会校验挂载点（`../../../FSD/Content/`）、白名单/黑名单与 `.uasset/.uexp` 配对，失败即中止。

---

## 目录

| 路径 | 说明 |
| --- | --- |
| `pak-project/builder/` | `.NET 8 + UAssetAPI` 的原生资产生成器与字节码审计器 |
| `pak-project/baseline-cooked/` | 不可变原版基线（勿改） |
| `pak-project/Build-Pak.ps1` | 白名单混合打包与结构自检脚本 |
| `pak-project/STATUS.md` | 当前版本状态与产物 SHA-256 |
| `mod.io up photo/` | mod.io 发布用预览图、Banner 与 Logo |
| `experiments/genstate-probe/` | 路线验证期 UE4SS 通道探测脚本（仅研发验证用） |
| `tests/test_genstate_codec.js` | `BIP1|` 特长载荷编解码边界单元测试 |
| `docs/` | 设计、实测与交接文档 |
| `VERSIONING.md` | 入库范围、红线与工作流 |

---

## 状态

**`v2.0.8` 已发布至 mod.io 并完成实机验收**；详细构建记录与校验哈希见 [pak-project/STATUS.md](pak-project/STATUS.md)。

---

## 已知限制

- 未安装本模组的队友在客机视角下受原版复制机制限制无法显示完整特长；
- 队友使用自定义特长 Mod 时，本机缺少对应资源会导致个别图标缺失；
- 若崩溃提示 `Streamline/DLSSG present failed`，属 NVIDIA DLSS 帧生成问题，与本模组无关。

---

## 许可

MIT，详见 [LICENSE](LICENSE)。基于 AssemblyStorm 的 Build Inspector（MIT）开发。所有游戏图标与资源版权归原版权方所有。
