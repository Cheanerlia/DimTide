# 更新日志 · Changelog

本项目遵循 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/) 格式，并使用语义化版本号。

## [Unreleased]

## [1.0.0] - 2026-12-25

### Added

- 潮汐环倒计时界面，支持 Windows 倒计时休眠与关机。
- 四种快捷预设、自定义时/分/秒与最长 7 天计时。
- 滚轮与 Shift 滚轮调整、运行中 +5 分钟、模式切换。
- 最后 60 秒暖色提醒、系统提示音、任务栏闪烁和托盘通知。
- `Esc`、`Ctrl + Enter` 快捷键与窗口置顶。
- 托盘驻留、单实例激活和本地状态恢复。
- `--dry-run` 安全演示模式。
- 10 项单元测试及 8 秒 UI Automation 端到端测试。
- GitHub Actions 构建、测试和 Release 附件工作流。

### Security

- 电源调用集中在固定系统路径的 `shutdown.exe`。
- 关机不使用 `/f` 强制结束应用。
- 已过期的持久化任务不会在重新启动后补执行。
