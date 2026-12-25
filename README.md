<div align="center">

<img src="docs/clock.png" width="396" alt="QuickClock showing the date and a glowing dot-matrix clock">

# QuickClock

A click-through clock for Windows. Check the time without switching windows.

**[Download QuickClock.exe](https://github.com/shreyansh-fx/QuickClock/releases/latest/download/QuickClock.exe)** · [Release notes](https://github.com/shreyansh-fx/QuickClock/releases/latest)

Windows x64 · Single executable · .NET runtime included

</div>

## Your first minute

1. Run **QuickClock.exe**. It starts quietly in the system tray. Check the hidden icons menu if you don't see the clock icon.
2. Hold <kbd>Esc</kbd> and tap <kbd>&#96;</kbd> (backtick, usually below Esc). Repeat to hide the clock. You can also double-click the tray icon.
3. Right-click the tray icon and choose **Settings**. The real clock updates as you change it. Close Settings to save.

**Upgrading from v1?** Right-click the old tray icon, choose **Exit**, then replace the old executable and run the new one.

## Place it anywhere

<img align="right" src="docs/settings.png" width="286" alt="QuickClock preview with two monitors, nine positions, size slider, font samples and Replay">

**Choose a screen.** The display picker appears when Windows detects more than one screen. Choose one of nine positions or use **Move clock** to drag it across displays. Release the mouse to restore click-through. Press Esc to cancel a move.

**Make it readable.** Scale the clock from 50% to 200%, switch between 12-hour and 24-hour time, and try Dot Matrix, Segoe UI or Consolas.

**Try Replay.** Top center drops in from above. Bottom center rises from below. Everywhere else, the clock opens in place. Replay runs the exit and entrance together, even in preview mode.

**Start over.** Reset to defaults returns the clock to the top center of the primary display at 100% scale.

<br clear="right">

## Under the hood

QuickClock uses C#, WPF and .NET 10. The clock stays above other windows without taking keyboard focus. Its timer stops when hidden. The keyboard hook recognizes the shortcut locally and does not record keystrokes.

Preferences live in `%LOCALAPPDATA%\QuickClock\overlay.json`. A custom position is saved relative to the display so the clock can change size without sliding off-screen.

### Run from source

Use Windows and the .NET 10 SDK. From the repository root, open an isolated preview with no tray icon, global hotkey or saved changes.

```powershell
dotnet run -- --preview
```

For normal tray mode, exit any running copy first and use `dotnet run`.

<details>
<summary>Build a standalone Windows x64 executable</summary>

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o bin/portable
```

The output is `bin/portable/QuickClock.exe`.

</details>
