# 发布指南 · Release Guide

## 发布前检查

1. 确认 `src/AssemblyInfo.cs` 中的版本号与目标标签一致。
2. 更新 `CHANGELOG.md`，将 Unreleased 内容移入新版本。
3. 在干净目录执行：

   ```powershell
   powershell.exe -NoProfile -File .\build.ps1 -Test
   powershell.exe -NoProfile -File .\tools\Test-DryRunUi.ps1
   ```

4. 检查 `assets/preview.png`、`assets/calendar-preview.png`、`assets/running-preview.png` 与 `assets/mini-preview.png` 是否仍代表当前界面。
5. 在 GitHub 仓库 **Settings → General → Social preview** 上传 `assets/social-preview.png`，改善分享卡片效果。
6. 确认没有提交 `bin/`、`release/`、本机状态、日志或凭据。
7. 在实际用户环境中手动验证休眠；关机验证应由维护者自行选择可安全中断的测试环境，不得在自动化中执行。

## 创建 Release

标签格式为 `vMAJOR.MINOR.PATCH`，例如 `v1.0.0`。

Release 应包含：

- `DimTide.exe`：便携式单文件程序；
- `DimTide-vX.Y.Z-windows.zip`：EXE、README 和 License；
- `SHA256SUMS.txt`：上述文件的 SHA-256；
- 更新日志中的对应版本说明。

推送到 GitHub 后，`.github/workflows/release.yml` 会在 Release 发布时重新构建、运行测试并上传 EXE、ZIP 和校验文件。

## Release Notes 模板

```markdown
## 亮点
- 一句话说明本版本最重要的用户价值。

## 新增
- ...

## 修复
- ...

## 下载
普通用户下载 `DimTide.exe` 即可；ZIP 包含说明与 License。
请使用 `SHA256SUMS.txt` 验证下载完整性。

**测试：** 单元测试与 dry-run UI 测试通过。真实电源操作不在 CI 中执行。
```
