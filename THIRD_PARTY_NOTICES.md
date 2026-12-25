# 第三方说明 · Third-Party Notices

DimTide 的运行时源码不依赖第三方 NuGet 包，也不捆绑第三方动态库。

## Windows 组件

程序调用以下由操作系统提供的组件，它们不随本项目重新授权或分发：

- Windows Presentation Foundation (WPF)
- .NET Framework 4.x
- Windows Forms `NotifyIcon`
- `shutdown.exe`
- Segoe UI、Segoe UI Symbol、Microsoft YaHei UI 等系统字体

这些组件受各自的 Microsoft / Windows 许可约束。

## 构建与托管

GitHub Actions 工作流使用：

- `actions/checkout`
- `actions/upload-artifact`
- GitHub CLI

它们仅用于持续集成和发布，不会进入 DimTide 可执行文件。

## 文档链接

README 中的徽章由 Shields.io 生成；贡献指南链接至 Keep a Changelog 与 Contributor Covenant。相关名称和商标归各自所有者。
