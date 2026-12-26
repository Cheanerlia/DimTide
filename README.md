<div align="center">
  <img src="assets/DimTide.png" width="112" alt="DimTide logo">

  # 息潮 · DimTide

  **把时间，交给夜晚。**

  一枚逐渐熄灭的潮汐环，一个轻量、安静的 Windows 倒计时休眠与关机工具。

  [![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)](../../releases/latest)
  [![Size](https://img.shields.io/badge/EXE-100%20KB-A6EFCF)](../../releases/latest)
  [![License](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
  [![Build](../../actions/workflows/build.yml/badge.svg)](../../actions/workflows/build.yml)

  **[下载最新版](../../releases/latest)** · [English](README.en.md) · [使用说明](#使用) · [参与贡献](CONTRIBUTING.md)

  <img src="assets/preview.png" width="450" alt="息潮：深色界面与潮汐倒计时环">
  <br><br>
  <img src="assets/mini-preview.png" width="366" alt="息潮迷你潮汐：桌面漂浮倒计时、备注与控制按钮">
</div>

[查看「到几点」日历展开效果](assets/calendar-preview.png)

## 为什么是息潮？

市面上的关机工具大多停留在表格、输入框和系统弹窗。息潮把倒计时做成一枚有生命感的**潮汐环**：时间越少，光越弱；最后一分钟转为暖色，提醒你做出最后的选择。

- **轻量原生**：约 100 KB 单文件 EXE；无浏览器内核、无广告、无网络请求、无第三方运行依赖。
- **开箱即用**：使用 Windows 自带 WPF / .NET Framework 4.x，下载后双击即可运行。
- **始终可控**：最后 60 秒提醒，按 `Esc` 立即取消；隐藏到托盘不会停止计时。
- **尊重工作**：关机不使用 `/f` 强制结束应用；电源命令只在到点时执行。
- **中断可恢复**：意外终止后重新打开，可恢复尚未到期的计时；过期任务不会补执行。

## 功能

| 功能 | 说明 |
| --- | --- |
| 双模式 | 倒计时休眠或关机，运行中也可切换 |
| 灵活定时 | 按时长或到点计时；日历选择具体日期，支持今天、明天快捷选择，最长 7 天 |
| 人性化时间设置 | 独立时／分输入、24 小时制提示；过去时间与无效输入会说明具体原因 |
| 漂浮迷你潮汐 | 244×76 桌面小窗，时间、念想和控制始终一眼可见 |
| 念想备注 | 给这次计时留一句话，主窗口、迷你窗口和托盘同步显示 |
| 命令行启动 | 一条命令设置模式、时间、备注并自动进入迷你窗口 |
| 潮汐环交互 | 滚轮 ±5 分钟，`Shift + 滚轮` ±1 分钟 |
| 运行中调整 | 主窗口或迷你窗口一键 +5 分钟，或直接滚动潮汐环 |
| 托盘驻留 | 最小化或隐藏窗口后继续计时，右键可取消或退出 |
| 醒目提醒 | 最后 60 秒变色、任务栏闪烁、系统提示音与托盘提醒 |
| 本地持久化 | 保存偏好、迷你位置及未到期任务，不收集任何信息 |
| 演示模式 | `--dry-run` 完整体验流程，绝不执行电源命令 |

## 下载与安装

### 普通用户

1. 打开 **[Releases](../../releases/latest)**。
2. 下载 `DimTide.exe`，或下载包含说明与 License 的 ZIP 包。
3. 双击运行，无需安装、无需管理员权限。

支持 32 位和 64 位 Windows 10 / 11。已在 **Windows 10 Enterprise LTSC 2021** 上构建并完成界面测试。

> 休眠依赖 Windows 的休眠功能。若系统未启用，程序会提示 `powercfg /hibernate on`，不会自动修改你的电源设置。

## 使用

1. 选择 **休眠** 或 **关机**。
2. 选择 **倒计时** 并输入时长，或选择 **到几点**，点击今天、明天或日历日期，再设置时、分。
3. 可选填写一句「念想」，例如“看完这集就睡”。
4. 点击 **开始计时**；点击右上角 `▱` 或双击潮汐环，可收缩成桌面迷你潮汐。
5. 到点前可随时调整或取消；迷你窗口也可直接 +5 分钟、展开或取消。

| 操作 | 快捷键 / 方式 |
| --- | --- |
| 开始或取消 | `Ctrl + Enter` |
| 取消当前计时 | `Esc` |
| 调整 5 分钟 | 在潮汐环上滚动滚轮 |
| 精细调整 1 分钟 | `Shift + 滚轮` |
| 置顶窗口 | 右上角 `◎` |
| 进入 / 展开迷你潮汐 | 右上角 `▱`、双击潮汐环 / 迷你窗口 `↗` |
| 迷你窗口调整与取消 | `＋5` / `×`，也可按 `Esc` 取消 |
| 真正退出 | 右键托盘图标 →「退出（取消计时）」 |

**请在关机前保存工作。** 息潮不会主动强制结束其他应用，但 Windows 和其他应用仍可能按系统默认行为处理关机。

### 演示模式

```powershell
.\DimTide.exe --dry-run
```

界面会显示「演示模式」。到点后仅显示完成状态，不启动任何电源命令。

### 命令行与迷你潮汐

```powershell
# 45 分钟后休眠，立即开始并显示迷你窗口
.\DimTide.exe --hibernate --in 45m --mini --start

# 今晚 23:30 关机；若时间已过，则自动理解为明天
.\DimTide.exe --shutdown --at 23:30 --start

# 10 秒安全演示，带一句念想
.\DimTide.exe --dry-run --in 10s --start --note "夜间备份"
```

- `--in` 支持 `90s`、`1.5h`、`45m`、`1d`；`--at` 支持 `HH:mm`、`明天 HH:mm`、`yyyy-MM-dd HH:mm`。
- `--mini` 进入迷你窗口，`--start` 自动开始；`--hibernate` / `--shutdown` 指定电源模式。
- `--dry-run` 是独立安全开关，自动化测试应始终携带它。运行 `--help` 查看完整用法。

## 从源码构建

不需要 Visual Studio、.NET SDK 或 NuGet；使用 Windows 自带的 PowerShell 与 .NET Framework 编译器：

```powershell
cd DimTide
powershell.exe -NoProfile -File .\build.ps1 -Test
```

输出位于 `bin/DimTide.exe`。构建脚本会编译源码并运行 24 项不触发电源操作的单元测试。

运行端到端 UI 演示测试：

```powershell
powershell.exe -NoProfile -File .\tools\Test-DryRunUi.ps1
```

该测试通过 Windows UI Automation 覆盖主窗口倒计时、日历展开、日期与时分输入、过去时间提示、命令行自动开始、迷你窗口 +5 分钟、展开、取消与完成状态；全程使用 `--dry-run`，结束后恢复原有设置。

## 隐私与安全

- 无网络请求、无统计、无广告、无自动更新器。
- 状态仅保存在 `%LOCALAPPDATA%\DimTide\state.json`。
- 程序以普通用户权限运行，不要求管理员权限。
- 只有 `PowerService` 可调用固定系统路径下的 `shutdown.exe`。
- 休眠参数为 `/h`；关机参数为 `/s /t 0`，不包含 `/f`。
- Release 附带 SHA-256 校验文件，便于验证下载完整性。

安全问题请查阅 [SECURITY.md](SECURITY.md)，不要通过公开 issue 披露未修复的漏洞。

## 技术设计

```text
WPF / .NET Framework 4.x
├── CountdownSession      绝对截止时间与边界处理，无 UI、无电源调用
├── CountdownRing         DrawingContext 自绘潮汐环
├── TimeParser            时长、跨午夜、完整日期与日历选择校验
├── StartupOptions        命令行参数与安全演示开关
├── MainWindow            共享控制器、托盘、提醒与状态恢复
├── MiniWindow            独立漂浮窗、位置约束与快捷控制
├── PowerService          唯一电源命令出口，支持 dry-run
└── StateStore            本地 JSON 状态持久化（兼容旧版本）
```

计时基于绝对截止时间，而不是“每秒减一”，因此界面卡顿或系统短暂睡眠后仍能自动校正。

## 参与贡献

欢迎提交 bug 报告、功能建议、翻译和代码。请先阅读 [贡献指南](CONTRIBUTING.md)，并从 [Issues](../../issues) 开始讨论较大的设计变化。

如果这个项目帮到了你，欢迎点一个 Star，或把它分享给需要在 Windows 上定时休眠的人。

## License

[MIT License](LICENSE) © 2026 DimTide contributors

图标与界面均为本项目原创；系统字体和 Windows 组件不属于本项目的再分发内容。
