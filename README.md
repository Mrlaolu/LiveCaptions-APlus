# Live Captions A+ 实时字幕浮窗

[English](README.en.md)

<img src="assets/LiveCaptionsAPlus.png" alt="Live Captions A+ 图标" width="100">

Live Captions A+ 把 Windows 实时字幕的识别结果显示在独立的置顶浮窗里。拉宽浮窗，字幕会按可用宽度重新换行，原有字号可以保留。

- **选中并复制字幕**。可在 A+ 浮窗直接拖选、全选和复制当前字幕。实测 Windows 11 25H2（内部版本 26200.8037）的原生实时字幕窗口不支持直接选中文字。
- **自定义外观**。调整字体、字号、文字颜色和不透明度，以及浮窗背景、宽度和高度。
- **后台模式**。一键打开 Windows 实时字幕，待其就绪后收起原窗。需要调整识别语言或查看原窗时，点「显示服务窗口」。
- **双语界面**。默认简体中文，可在「设置 → 界面语言」切换 English。界面语言与 Windows 的识别语言独立设置。
- **本地处理**。浮窗通过 Windows UI Automation 读取已有字幕，不上传音频或字幕。浮窗在内存中保留本次会话最近约 3.2 万字符，关闭后清除。

## 下载和使用

需要 Windows 11 x64 22H2 或更高版本，以及系统自带的 Windows 实时字幕。首次使用时，可能需要在 Windows 实时字幕窗口中完成设置并下载对应语言文件。 [微软实时字幕说明](https://support.microsoft.com/zh-cn/accessibility/windows/use-live-captions-to-better-understand-audio)

1. 从 [GitHub Releases](https://github.com/Mrlaolu/LiveCaptions-APlus/releases/latest) 下载 `LiveCaptionsAPlus-v…-win-x64.zip` 并解压。
2. 双击 `LiveCaptionsAPlus.exe`。如果实时字幕尚未运行，点「一键启动」。
3. 拖动浮窗边缘调整尺寸，点「设置」调整样式，再点「完成」保存。
4. 拖选字幕后按 `Ctrl+C`，或在右键菜单中选择「复制」。`Ctrl+A` 可全选当前字幕。右键菜单优先在光标右侧展开，右侧空间不足时会改到左侧。选中期间浮窗会暂缓刷新，单击字幕区或按 `Esc` 取消选中后，会显示最新字幕。
5. 字幕超出窗口高度时，可用滚轮或滚动条查看上文。Windows 更新显示范围时，浮窗会保留已经收到的上文。向上查看时新字幕会保留你的滚动位置，滚回底部后会继续跟随最新字幕。

## 从源码构建

在 Windows x64 的 PowerShell 中进入项目目录，然后运行下方命令。脚本使用 Windows 自带的 .NET Framework C# 编译器，生成 `dist/LiveCaptionsAPlus.exe`。 [Windows 自带的 .NET Framework 版本](https://learn.microsoft.com/dotnet/framework/install/on-windows-10)

```powershell
.\build.ps1
```

加 `-Package` 会在 `dist/` 里生成便携 ZIP 和对应的 SHA-256 校验文件。

```powershell
.\build.ps1 -Package
```

源码在 `src/`，程序的 PNG 和 ICO 图标在 `assets/`。构建产物通过 GitHub Release 分发。

## 启动排查

如果实时字幕没有打开窗口，浮窗会重试。若连续启动退出，且能确认原有进程已关闭、没有窗口，浮窗会重置该残留进程后重试。最近一次启动的技术日志保存在 `%LOCALAPPDATA%\LiveCaptionsOverlay\last-startup.log`，其中只有启动时间、进程 ID 和运行结果。外观与语言设置在同目录的 `settings.xml`。

如果 Windows 等待首次设置，请点「显示服务窗口」前往原窗。也可从失败提示里的「Windows 字幕设置」入口启用实时字幕。
