# 玻璃 Dock · 使用与构建

[下载 Windows 11 便携版](https://github.com/SAKURAfan1023/LumaDesk/releases/download/v0.2.0/LumaDesk-0.2.0-windows.zip)，解压后打开 `LumaDesk.exe`，点击 **启用 Dock**。五个模块已经编译好，无需安装独立版 Windhawk。选 **暂不开启** 可只用桌面面板，之后从托盘的 **任务栏外观 → 启用磨砂任务栏** 开启。

## 怎么用

- 从主屏底部任务栏的上沿正中拖动，高度可在 52 至 96 间调整。向上放大，向下缩小，松手后写入设置。双击设为 68，拖动时右键取消。
- 托盘的 **任务栏外观** 提供 60、68、72、80、88 和 96 六档。初始采用实机图的 80，图标大小 38。应用、托盘共用一块玻璃背景，保留 Windows 原生交互。
- 选择 **恢复原任务栏（本次）** 暂停到下次启动，选择 **关闭任务栏美化** 则持续停用。切换时微光桌面会重新启动。
- 如已有独立 Windhawk 运行，请先退出再启用 Dock。程序不会替你结束其他应用。

## 首次启用和离线准备

首次启用时，程序从 [Windhawk v1.7.3 官方发布页](https://github.com/ramensoftware/windhawk/releases/tag/v1.7.3) 下载约 11 MB 的 `windhawk_setup.exe`，仅作为数据包读取。程序校验 SHA-256，再从中提取 [14 个指定文件](https://github.com/SAKURAfan1023/LumaDesk/blob/v0.2.0/RuntimeFiles.txt)，不会启动安装器。组件缓存在 `%LOCALAPPDATA%\LumaDesk\Dock-0.2.0`，再次启动直接复用。

如 GitHub 连接失败，可自行下载 [对应的官方原包](https://github.com/ramensoftware/windhawk/releases/download/v1.7.3/windhawk_setup.exe)，将其放到 `LumaDesk.exe` 旁并重试。请勿选用体积更大的 offline 安装包。引擎首次匹配系统版本时仍可能需要联网获取符号文件。

官方原包 SHA-256 为 `5116CC1703384AAC88B8D7A3B57F172AEA5DA32B6DF7355FB2F8247D23813C8F`。

## 兼容性与恢复

适用 Windows 11 x64 主屏底部居中的原生任务栏。尺寸、混合 DPI、多屏、系统更新及其他外壳美化工具可能影响布局。模块会在 Windows 外壳进程中运行，存在样式失效或资源管理器重启的风险。配置限定在 explorer、ShellExperienceHost、ShellHost 和 StartMenuExperienceHost。请用普通用户权限启动。

- 加载失败不会阻止桌面面板使用。若上次初始化异常中断，下次会先暂停 Dock。可从托盘重新启用。
- 托盘不可用时，可在程序目录运行 `.\LumaDesk.exe --dock-off` 暂停本次外观。运行 `.\LumaDesk.exe --restore` 可恢复桌面并取消自启。
- 若仍有旧样式残留，保存工作后注销并重新登录。要清理缓存，请退出微光后移走 `Dock-0.2.0` 目录，保留上一级的 `desktop.json`。

## 内置模块与源码

以下五个模块的二进制已随集成版提供，对应源文件保留原作者说明，随本版本按 GPLv3 提供。前四项出自 [Michael Maltsev（m417z）](https://github.com/m417z/my-windhawk-mods)，第五项为 LumaDesk 的本地模块。

| 模块及对应源码 | 版本 | 用途 |
| --- | --- | --- |
| [Taskbar height and icon size](https://github.com/SAKURAfan1023/LumaDesk/blob/v0.2.0/taskbar-icon-size.wh.cpp) | 1.3.11 | 高度与图标 |
| [Windows 11 Taskbar Styler](https://github.com/SAKURAfan1023/LumaDesk/blob/v0.2.0/windows-11-taskbar-styler.wh.cpp) | 1.11.2 | 玻璃外观与排列 |
| [Shell Flyout Positions](https://github.com/SAKURAfan1023/LumaDesk/blob/v0.2.0/shell-flyout-positions.wh.cpp) | 1.4 | 快捷设置和日历位置 |
| [Windows 11 Notification Center Styler](https://github.com/SAKURAfan1023/LumaDesk/blob/v0.2.0/windows-11-notification-center-styler.wh.cpp) | 1.8 | 通知区域高度 |
| [Luma Tray Anchor](https://github.com/SAKURAfan1023/LumaDesk/blob/v0.2.0/luma-tray-anchor.wh.cpp) | 1.1 | 隐藏图标与输入法定位 |

[Windhawk 1.7.3](https://github.com/ramensoftware/windhawk/tree/v1.7.3) 为单独取得的上游运行环境，其中的第三方文件沿用各自许可。解压使用 Igor Pavlov 的 [LZMA SDK](https://www.7-zip.org/sdk.html) 26.06 公有领域 C# 解码代码。完整发布源码在 [v0.2.0](https://github.com/SAKURAfan1023/LumaDesk/tree/v0.2.0)。

## 开发者构建

基础版执行 `.\build.ps1`。集成版可在全新源码目录中复用本机已经准备好的五个模块。脚本核对 DLL 摘要，从 `DockProfile.json` 生成干净配置，忽略用户的个性化设置。

```powershell
.\PrepareDock.ps1 -WindhawkFolder "$env:LOCALAPPDATA\LumaDesk\Dock-0.2.0"
.\build.ps1 -LocalDock
```

输出为 `dist\LumaDesk.exe`。开发者也可以传入带有相同模块的 Windhawk 便携目录。重新编译模块时使用对应的 `.wh.cpp`、文件头中的编译参数及 Windhawk 1.7.3 的 x86-64 工具链。重新构建的二进制可能与已发布版本不同，需要审查后同步更新 `DockEngine.cs` 的模块清单。引擎版本、安装包摘要、解压布局和运行文件校验值共同锁定，升级时需要一起复查。
