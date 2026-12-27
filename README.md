# 桌面图标自动隐藏 · AutoHideDesktopIcons

一个 Windows 托盘小工具：**自动隐藏 Windows 原生桌面图标**（此电脑、回收站、控制面板、桌面上的文件和文件夹等），需要时从托盘一键取消隐藏。

> 只作用于 Windows 原生桌面图标，**不会动 DeskBox 等桌面整理软件的图标格子**，也不会动天气、音乐等小组件。

## 功能特点

- **自动隐藏**：程序启动后立刻隐藏 Windows 原生桌面图标。
- **全场景守护**：不管是右键桌面“查看 → 显示桌面图标”、资源管理器重启，还是其它程序把图标重新显示出来，约 0.1~0.2 秒内都会自动再次隐藏。
- **托盘开关**：右键托盘图标可在“显示桌面图标（取消隐藏）”和“隐藏桌面图标（恢复自动隐藏）”之间切换；双击托盘图标也可快速切换。取消隐藏期间守护暂停，不会和你抢。
- **桌面右键一键切换**：自动在桌面空白处右键菜单加入一级菜单项“显示/隐藏桌面图标（一键切换）”，点一下即可切换显隐（无二级菜单），不打开托盘也能切换。
- **开机自启（登录时）**：计划任务（登录时触发）+ 注册表 Run 启动项双保险，登录后立即启动，桌面一出现就隐藏。托盘菜单里可一键启用/停用。
- **单文件绿色程序**：约 20 KB，无安装、无第三方依赖（仅需 Windows 自带的 .NET Framework 4.x）。

## 下载使用

直接下载仓库中的 `AutoHideDesktopIcons.exe`，双击运行即可（也可到 [Releases](../../releases) 页面下载）。

运行后任务栏托盘中会出现一个“眼睛”图标：

- Windows 11 的新托盘图标默认可能收在 `^` 溢出菜单里，点开 `^` 即可看到，也可以把它拖到任务栏上固定显示。
- 右键托盘图标：

| 菜单项 | 作用 |
| --- | --- |
| 显示桌面图标（取消隐藏） | 显示 Windows 原生桌面图标，并暂停自动隐藏 |
| 隐藏桌面图标（恢复自动隐藏） | 重新隐藏原生桌面图标并恢复自动守护 |
| 开机自动启动（登录时） | 勾选 / 取消开机自启（同时控制计划任务和 Run 启动项） |
| 退出（恢复显示桌面图标） | 退出程序，并把原生桌面图标显示出来 |

首次运行时会弹出一条提示气泡（之后不再提示）。重复运行 exe 不会产生第二个实例，会把命令转发给已运行的实例。

## 桌面右键菜单（v2.0.0 一键切换）

程序启动时会自动写入当前用户的桌面右键菜单（`HKCU\Software\Classes\DesktopBackground\Shell\AutoHideDesktopIcons`，无需管理员权限），只有**一级菜单项、没有二级菜单**：

- 桌面空白处右键 → **显示/隐藏桌面图标（一键切换）**，点一次即切换：
  - 当前图标隐藏时（自动隐藏开启）→ 显示原生桌面图标并暂停自动隐藏；
  - 当前图标显示时 → 立即重新隐藏并恢复自动守护。

说明：

- 已启用 Windows 11 经典右键菜单（`HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32`）时，会直接出现在桌面右键一级菜单里；未启用经典菜单时，在“显示更多选项”中可见。
- 即使程序当前没有运行，点该菜单项也会自动启动程序并按当前图标实际状态完成切换（隐藏→显示，显示→隐藏）。
- 菜单项随 exe 所在位置自动更新；从旧版升级时会自动清理旧版二级菜单注册表项；把 exe 移到别处运行一次即可重新登记路径。

## 命令行

对已运行的实例生效，可用于快捷方式或脚本：

```powershell
AutoHideDesktopIcons.exe show     # 显示桌面图标（暂停自动隐藏）
AutoHideDesktopIcons.exe hide     # 隐藏桌面图标（恢复自动隐藏）
AutoHideDesktopIcons.exe toggle   # 切换
```

## 开机自启（登录时）

程序会在以下两处登记自启，登录后由计划任务率先启动、Run 启动项兜底：

1. 计划任务 `AutoHideDesktopIcons`（“登录时”触发，仅当前用户，交互式运行）；
2. 注册表启动项 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\AutoHideDesktopIcons`。

在托盘点“开机自动启动（登录时）”可同时启用/停用这两处。

## 卸载

1. 右键托盘图标，取消勾选“开机自动启动（登录时）”；
2. 右键托盘图标，点击“退出（恢复显示桌面图标）”；
3. 删除 exe 所在文件夹即可；
4. （可选）删除桌面右键菜单项：`reg delete "HKCU\Software\Classes\DesktopBackground\Shell\AutoHideDesktopIcons" /f`。

## 自己编译

无需 Visual Studio，使用 Windows 自带的 .NET Framework 编译器：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

等价的手动命令：

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /optimize+ /win32icon:eye.ico /out:AutoHideDesktopIcons.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll AutoHideDesktopIcons.cs
```

## 实现原理

1. 通过 `FindWindow("Progman")` → `SHELLDLL_DefView` → `SysListView32("FolderView")` 找到桌面图标列表窗口（部分系统/壁纸软件会把 `SHELLDLL_DefView` 放在 `WorkerW` 下，程序也会遍历查找）。
2. 用 `IsWindowVisible(SysListView32)` 判断图标当前是否可见；向 `SHELLDLL_DefView` 发送 `WM_COMMAND(0x111)` 的 `0x7402` 命令在显示/隐藏之间切换（`HKCU\...\Explorer\Advanced\HideIcons` 同步变化）。
3. 隐藏的 `Form` 保持消息循环：每 120 ms 检查一次原生图标，若被重新显示则立刻隐藏；监听 `TaskbarCreated` 广播，在资源管理器重启后重新添加托盘图标。
4. 托盘图标用 GDI+ 动态绘制（显示状态为蓝色睁眼，隐藏状态为灰色闭眼加红斜线）；程序图标为同款眼睛 `eye.ico`。
5. 单实例由命名 Mutex 保证；托盘“开机自动启动”同时写入 Run 项并启用/禁用登录时计划任务。
6. 桌面右键菜单通过 `HKCU\Software\Classes\DesktopBackground\Shell\AutoHideDesktopIcons` 注册一级菜单项，`command` 直接调用 `AutoHideDesktopIcons.exe toggle` 一键切换；程序启动时自动校正菜单路径并清理旧版二级菜单结构。

## 已知限制

- 仅支持 Windows 10 / 11，需要 .NET Framework 4.x（系统默认自带）。
- 只控制 Windows 原生桌面图标；DeskBox 等第三方桌面整理软件的图标由它自己管理，本工具不会去动。
- 退出程序会自动把原生桌面图标显示出来。

## License

[MIT](LICENSE)