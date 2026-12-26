# 可选的任务栏外观

首页实机图中的玻璃底栏沿用 Windows 原生任务栏。它把应用和托盘放在同一块背景上，并调整任务栏尺寸和弹窗位置。发布的 ZIP 只运行桌面面板，不会加载 Windhawk。

## 适用范围

这是一条供开发者本地复现的实验性构建路径。它依赖指定版本的 Windhawk 便携目录和已编译的模块。不同的 Windows 版本、显示缩放和多屏布局可能影响位置。第三方模块会在 Windows 外壳进程中运行，存在外壳重启或样式失效的风险。请先阅读上游源码及许可，使用自己信任的文件。

| 依赖 | 已验证版本 | 用途 |
| --- | --- | --- |
| [Windhawk](https://github.com/ramensoftware/windhawk/tree/v1.7.3) | 1.7.3 便携版 | 运行模块 |
| [Taskbar height and icon size](https://windhawk.net/mods/taskbar-icon-size) | 1.3.11 | 高度与图标 |
| [Windows 11 Taskbar Styler](https://windhawk.net/mods/windows-11-taskbar-styler) | 1.11.2 | 玻璃外观与排列 |
| [Shell Flyout Positions](https://windhawk.net/mods/shell-flyout-positions) | 1.4 | 快捷设置、日历等位置 |
| [Windows 11 Notification Center Styler](https://windhawk.net/mods/windows-11-notification-center-styler) | 1.8 | 通知区域高度 |
| [Luma Tray Anchor](luma-tray-anchor.wh.cpp) | 1.1，可选 | 隐藏图标与输入法弹窗定位 |

## 在本机构建

1. 将本仓库源码放到最终使用的目录，使用全新的源码副本。另行准备上表中的 Windhawk 便携目录及四个社区模块。安装版目录结构不适用。
2. 将下方示例路径替换为自己的便携目录，在源码根目录执行构建。脚本会在 `dist\Dock` 中创建本地副本，并从 [DockProfile.json](DockProfile.json) 生成样式配置。
3. 退出独立 Windhawk 和旧版微光桌面，再以普通用户身份运行 `dist\LumaDesk-Dock.exe`。该版本由微光桌面管理引擎，不能与独立 Windhawk 同时使用。

```powershell
.\PrepareDock.ps1 -WindhawkFolder 'D:\Tools\Windhawk'
.\build.ps1 -LocalDock
```

构建会记录本地 Dock 目录的绝对路径。移动目录后需重新构建。请勿提交 `dist`、本机配置或第三方二进制。上游代码见 [Windhawk](https://github.com/ramensoftware/windhawk) 与 [Windhawk Mods](https://github.com/ramensoftware/windhawk-mods)。

## 故障与回退

- 脚本检查引擎签名、特定文件和模块的 SHA-256。即使版本号相同，重新编译的二进制也可能不匹配。缺少或不匹配的可选本地模块会被跳过，这时隐藏图标或输入法面板可能偏离托盘。必需依赖不匹配时请使用基础版。
- 在托盘的 **任务栏外观** 菜单中可以停用外观。也可以在构建目录运行 `.\dist\LumaDesk-Dock.exe --dock-off`。如仍有样式残留，保存工作后注销并重新登录。
- 仅需桌面面板时，退出 Dock 版后运行普通 `LumaDesk.exe`。两个版本共用配置。
