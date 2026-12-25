# v1.0.0 · 息潮首次公开发布

**把时间，交给夜晚。** 息潮是一款约 65 KB 的 Windows 倒计时休眠/关机工具，以一枚逐渐熄灭的潮汐环展示剩余时间。

## 首个版本包含

- 倒计时休眠与关机，运行中可切换模式；
- 快捷预设、自定义时分秒、滚轮微调与一键 +5 分钟；
- 最后 60 秒暖色提醒、系统提示音、任务栏闪烁与托盘通知；
- `Esc` 快速取消、托盘驻留、窗口置顶与单实例运行；
- 本地状态恢复，过期任务不补执行；
- `--dry-run` 全流程安全演示模式；
- 10 项单元测试与 8 秒 UI Automation 端到端测试。

## 下载

- **DimTide.exe**：普通用户下载这个文件，双击即可使用；
- **DimTide-v1.0.0-windows.zip**：包含 EXE、中文说明和 MIT License；
- **SHA256SUMS.txt**：下载完整性校验。

支持 Windows 10 / 11，无需安装或管理员权限。休眠需要系统已启用休眠功能。

## 安全说明

程序不联网、无广告、无遥测。关机不使用 `/f` 强制结束应用。请在关机前保存工作。

## Verification

Build and 10 unit tests passed. The eight-second end-to-end UI test passed in `--dry-run` mode. Real shutdown and hibernation are intentionally not executed in CI.

---

**DimTide — Leave the night to time.** A tiny, offline Windows countdown app with a fading tidal ring, tray controls, and an effortless cancel action.
