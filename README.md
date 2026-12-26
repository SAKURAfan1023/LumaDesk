# 微光桌面 · LumaDesk

把应用、游戏和系统状态放在壁纸两侧，留出中央的画面。为 Windows 11 设计，单个应用进程常驻。

[下载 v0.1.0 便携版](https://github.com/SAKURAfan1023/LumaDesk/releases/download/v0.1.0/LumaDesk-0.1.0-windows.zip)　·　[版本说明](https://github.com/SAKURAfan1023/LumaDesk/releases)　·　[可选 Dock](DOCK.md)　·　[GPLv3](LICENSE)

![微光桌面实机效果，左侧是时钟、系统与电量、常用位置，右侧是应用和游戏库，底部为选配 Dock](desktop.png)

**上图是作者的日常桌面。** 便携版提供五块桌面面板，沿用你的壁纸、快捷方式和 Windows 任务栏。图中的底部 Dock 需要另行构建，壁纸与角色装饰未打包。

## 开始使用

1. 在 Windows 11 x64 上解压 ZIP 到固定文件夹，用普通权限运行 `LumaDesk.exe`。首次使用保留原桌面图标。
2. 右键系统托盘的微光图标，选择 **自定义桌面**。拖动卡片空白处调整位置，排好后可锁定。需要随登录启动时，勾选 **登录自启**。
3. 想只看卡片，选择托盘菜单的 **显示 / 隐藏原图标**。原文件留在桌面文件夹里。
4. 在其他窗口中按 **Ctrl + Alt + 空格** 呼出或放回应用面板。快捷键被占用时可双击托盘图标。

<details>
<summary>查看便携版布局示例和自定义面板</summary>

以下画面由程序使用示例数据渲染。实际图标和读数来自本机。

![便携版示例布局](overview.png)

<img src="settings.png" width="480" alt="自定义桌面设置窗口">

</details>

## 五块面板

| 面板 | 可以做什么 |
| --- | --- |
| 应用 | 浏览桌面快捷方式，搜索、分类、添加常用项目，在 3 至 5 列之间切换 |
| 游戏库 | 识别桌面上的 Steam 游戏快捷方式，从本机 Steam 缓存读取封面 |
| 系统与电量 | 查看 CPU、GPU、内存占用和可读取的外设电量 |
| 时钟 | 查看本地时间、星期和日期 |
| 常用位置 | 打开此电脑、下载、桌面或回收站 |

游戏库不枚举整个 Steam 账号。缺少游戏时可以先创建桌面快捷方式。GPU 读数依赖 NVIDIA 接口。蓝牙电量取决于设备是否上报，接收器适配仅覆盖部分 ROG 和罗技设备。无法读取时显示横线。

## 恢复桌面

选择托盘菜单的 **本次退出并显示原图标** 可暂时退出。要移除应用，选 **恢复 Windows 桌面并取消自启**，等程序退出后删除解压目录。如果托盘不可用，在解压目录运行 `.\LumaDesk.exe --restore`。

布局、快捷方式路径和运行日志保存在 `%LOCALAPPDATA%\LumaDesk`。提交问题时，请先检查日志与配置中的本地路径。程序退出后可以自行清理这份数据。

## 从源码构建

在 Windows 11 x64 上使用 64 位 PowerShell 和 .NET Framework 4.8 系列。脚本调用系统自带的 C# 编译器，生成 x86 WPF 应用。在仓库根目录执行以下命令。

```powershell
.\build.ps1
.\dist\LumaDesk.exe
```

生成文档示例图可执行 `.\build.ps1 -Preview`，再从仓库根目录运行 `.\dist\Preview.exe`。这会重写 `overview.png` 和 `settings.png`，不改动实机截图。

### 下载校验

v0.1.0 便携包未做代码签名。在下载目录运行以下命令核对 ZIP 的 SHA-256。

```powershell
(Get-FileHash .\LumaDesk-0.1.0-windows.zip -Algorithm SHA256).Hash
```

`E991B55B3F3440492768A77FBB7D8F8437B803589F0012EC5D7012F8FBADD598`

## 许可与致谢

LumaDesk 源码按 [GNU GPL 第 3 版](LICENSE) 发布。可选任务栏功能使用 [Windhawk](https://github.com/ramensoftware/windhawk) 和社区模块，详见 [构建说明与项目链接](DOCK.md)。实机图中的壁纸、角色、软件商标、图标和游戏封面仅用于展示，相关权利归各自权利人。
