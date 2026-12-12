# 版本管理与发布边界

## 当前主线

- 原生 PAK 生成器：`pak-project/builder/`
- 白名单混合打包：`pak-project/Build-Pak.ps1`
- 不可变原版基线：`pak-project/baseline-cooked/`
- 工程状态：`pak-project/STATUS.md`
- 协议单测与通道验证：`tests/`、`experiments/genstate-probe/`
- 文档与实测：`docs/`、`analysis/`（后者为本地证据，不入库）

## 入库范围

入库：生成器源码、构建脚本、不可变基线、文档、测试、发布图片和可复现工具。

不入库：UE 模板与 Modkit、构建输出、`bin/obj`、旧发布 zip、崩溃转储、测试截图、外部工具二进制、本机路径配置及任何凭据。

## 项目红线

1. 未经用户明确批准，不执行 `git commit`，不上传 GitHub / mod.io。
2. `baseline-cooked/` 是不可变原版基线，严禁直接修改。
3. 清理或删除操作走回收站，禁止永久删除。
4. 发布前必须重新构建、通过生成器审计和 PAK 配对/挂载点检查，并将成品交用户检阅。
5. 不在版本库中保存 mod.io token、GitHub token、本机 LocalConfig 或其他敏感信息。

## 建议工作流

```powershell
git status --short
git diff --check
```

源码修改后，先审查 diff，再按 `pak-project/STATUS.md` 与交接文档运行生成器和 `Build-Pak.ps1`。待实机验收通过、用户明确批准后，才创建语义清晰的提交或发布。

## 二进制说明

`.uasset/.uexp` 等 cooked 资产由 `.gitattributes` 标为二进制，Git 只用于完整性追踪，不尝试文本合并。需要变更时应修改 `BiBuilder` 生成逻辑并重新生成，而不是直接编辑基线。
