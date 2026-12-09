# Live Captions A+

[简体中文](README.md)

<img src="assets/LiveCaptionsAPlus.png" alt="Live Captions A+ icon" width="100">

Live Captions A+ displays the output of Windows Live Captions in a separate, always-on-top overlay. Widen the overlay to fit more text on each line while keeping the same font size.

- **Select and copy captions** directly from the A+ overlay. The built-in Live Captions window on the tested Windows 11 25H2 build (26200.8037) does not offer text selection.
- **Appearance controls** for the font, text size, color and opacity, plus the window background, width and height.
- **Background mode** starts Windows Live Captions and minimizes its window once it is ready. Choose **Show service window** to access the original window or change the recognition language.
- **English and Simplified Chinese UI**. The default is Simplified Chinese. Switch it under **Settings → Interface language**. Windows controls the recognition language separately.
- **Local processing**. The overlay reads existing captions through Windows UI Automation and does not upload audio or captions. It keeps up to about 32,000 recent characters in memory until you close the overlay.

## Download and run

Requires Windows 11 x64 version 22H2 or later with the built-in Windows Live Captions feature. On first use, Windows may ask you to complete setup and download language files. [Microsoft’s Live Captions guide](https://support.microsoft.com/en-us/accessibility/windows/use-live-captions-to-better-understand-audio)

1. Download `LiveCaptionsAPlus-v…-win-x64.zip` from [GitHub Releases](https://github.com/Mrlaolu/LiveCaptions-APlus/releases/latest) and extract it.
2. Run `LiveCaptionsAPlus.exe`. If Live Captions is off, select **Start service**.
3. Drag a window edge to resize. Open **Settings** to change the appearance, then select **Done** to save.
4. Drag to select captions, then press `Ctrl+C` or right-click and choose **Copy**. Press `Ctrl+A` to select all current caption text. The context menu opens to the right of the pointer when there is room. The display pauses during selection. Click in the caption area or press `Esc` to clear the selection and show the latest captions.
5. Use the mouse wheel or scrollbar to read earlier captions when the text is taller than the overlay. The overlay keeps captions it has already received when older text rolls out of the Windows window. Updates preserve your scroll position while you read. Scroll back to the bottom to follow new captions again.

## Build from source

Run the script from PowerShell in the project directory on Windows x64. It uses the .NET Framework C# compiler included with Windows and writes `dist/LiveCaptionsAPlus.exe`. [Included .NET Framework versions](https://learn.microsoft.com/dotnet/framework/install/on-windows-10)

```powershell
.\build.ps1
```

Add `-Package` to generate the portable ZIP and its SHA-256 checksum in `dist/`.

```powershell
.\build.ps1 -Package
```

`src/` contains the application code. `assets/` contains the PNG and ICO icons. Built packages are distributed through GitHub Releases.

## Troubleshooting startup

The overlay retries if Windows Live Captions does not open a window. If successive launches exit and the previous process can be confirmed to be turned off and windowless, the overlay resets that leftover process and tries again. `%LOCALAPPDATA%\LiveCaptionsOverlay\last-startup.log` contains the latest launch time, process IDs, and outcomes. Appearance and language preferences are stored in `settings.xml` in the same directory.

If Windows is waiting for first-run setup, choose **Show service window** to finish it. The startup prompt also links to **Windows caption settings** if it cannot launch the service.
