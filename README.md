# TaskbarMonitor

[Русская версия](README.ru.md)

A compact CPU, RAM and GPU monitor that sits right on the Windows 11 taskbar, next to the system tray.
Hover anywhere on the panel to see CPU, memory and GPU readings in one card. Click the panel to pin the card, then click again to close it.

![Details on hover](docs/hover_en.png)

![On the taskbar](docs/panel.png)

## Features

- CPU, RAM and GPU load appears as a number inside each ring without a percent sign. Deselect Load to
  show just the arc. Turn off the rings to display the selected load as a percentage in the readout.
- Under each label — any values you pick in the settings: CPU load, clock, temperature, power; RAM load,
  used, free; GPU load, clock, temperature, power, VRAM, fans.
- Settings window (right-click → Settings…): show, hide and reorder CPU, RAM and GPU, choose their values,
  turn the rings on or off, put items and values in a row or in a column, snap to the taskbar or not,
  stay in place when the taskbar auto-hides, keep the card on top of other windows, hide it in full-screen
  apps. The live preview uses the same readings as the panel. Changes apply at once.
- CPU and GPU share the same first three columns in Resource Monitor — temperature, clock speed and power.
  The panel shows the selected readings in that order. The card also shows GPU memory, fan speed and power
  limit, and used, free and total RAM. Readings update while the card is open.
- Right-click the panel or the details card to open settings or Task Manager, toggle startup with Windows, or exit.
  If you moved the panel, the menu can return it to the tray. On the desktop, you can also pin it above other windows.
- Drag the panel with the mouse anywhere: along the taskbar, onto the taskbar of another display, or onto
  the screen as a separate card. Near a taskbar it snaps into it. By default the card stays on top of other
  windows and hides while a full-screen app is in front, like the taskbar. When an auto-hiding taskbar
  hides, the panel stays in place as a card.
- Light and dark taskbar, any resolution and display scale. English or Russian, following Windows.
- No administrator rights required.

## Layouts

Open `docs/prototype/index.html` from a local checkout in your browser. The prototype starts with the
readings next to the clock in view. Hover over the panel for details or switch to the full desktop to
see how much space it occupies on a 2560 × 1440 screen. [Interactive prototype](docs/prototype/index.html).

In the selected panel design, each ring shows the load from 0 to 100 without a percent sign.
In the gaming preset, the CPU shows temperature and clock speed, RAM shows used memory, and the GPU shows
temperature and power. The [gaming render](docs/prototype/renders/game-detail.png) shows
all eight readings up close and at native size next to the Windows clock.

In the [settings prototype](docs/prototype/settings.html), select CPU, RAM and GPU readings to see the panel update immediately.
The placement tab previews what happens when the taskbar auto-hides or an app enters full screen.
[Dark render](docs/prototype/renders/settings.png) · [Light render](docs/prototype/renders/settings-light.png).

Turn off “Кольца загрузки” (load rings) for a numbers-only view. You can change the readings,
switch themes and compare four simulated workloads.
[Interactive close-up](docs/prototype/focus.html) · [Close-up PNG](docs/prototype/renders/focus.png) · [All renders](docs/prototype/renders).

Two original 2560 × 1440 screenshots provided the 48 px taskbar height, 44 px spacing between app
icon centers and 19 px clock margin. [Centered taskbar](https://github.com/glzr-io/glazewm/issues/1394) ·
[Left-aligned taskbar](https://github.com/microsoft/PowerToys/issues/46414).

Several values under each label, in a row or in a column:

![Several values in a row](docs/values.png)

![Values in a column](docs/column.png)

On the desktop, the card can also stack its sensors vertically.

![Cards on the screen](docs/card.png)

The settings window includes a live preview and controls for each device.

<img src="docs/settings_en.png" alt="Settings window with live panel preview and per-device readings" width="840">

## Requirements

- Windows 11 with the taskbar at the bottom; at first the panel appears on the main display.
- NVIDIA graphics card for GPU data (read from the driver via NVML).
- MSI Afterburner running — only for CPU temperature and power. The CPU temperature and CPU power graphs
  must be enabled in its monitoring settings. Otherwise those fields show “—”.

## Download

Download `TaskbarMonitor.exe` from [Releases](https://github.com/MaybeKrat/TaskbarMonitor/releases/latest)
and run it. It is a single self-contained file: .NET does not need to be installed.

The exe is not signed, so on first launch Windows may show a SmartScreen warning “Windows protected
your PC”. Click “More info” → “Run anyway”.

Settings are stored in `%APPDATA%\TaskbarMonitor\settings.json`, errors are logged to `error.log`
next to the exe.

## Building

Requires the .NET 10 SDK. The release exe is built with:

```powershell
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o out
```

The exe is not compressed on purpose: a compressed one is half the size but takes about 40 MB more memory
while running, because .NET unpacks itself into RAM.

`publish.ps1` builds and restarts the local working copy. Add `-ShowSettings` to open the settings window on launch.

## How it works

Windows 11 has no API for taskbar widgets, so the panel is a transparent child window placed inside
the taskbar left of the tray. It is drawn with WPF and shown through a per-pixel-alpha layered window.
When the taskbar icons are aligned left, Windows puts the Widgets button (weather) next to the tray;
the panel then moves left of it. The button has no window of its own, so its position comes from UI Automation.
Dragged off the taskbar, the panel becomes a separate always-on-top window drawn on a card.

| File | What it does |
|---|---|
| `src/Program.cs` | Runs a single application instance, polls sensors once per second and smooths the readings |
| `src/Sensors.cs`, `src/Afterburner.cs` | Sensors: Windows performance counters, NVML, MSI Afterburner shared memory |
| `src/TaskbarPanel.cs` | The window inside the taskbar: ring animation, hover, click, menu |
| `src/Widgets.cs` | Where the Widgets button is, so the panel does not cover it |
| `src/PanelRenderer.cs` | How the panel looks |
| `src/DetailsFlyout.cs`, `src/DetailsRenderer.cs` | Hover card: the window and how it looks |
| `src/PanelMenu.cs`, `src/PanelMenu.xaml` | Commands and appearance of the right-click menu |
| `src/Theme.cs`, `src/Strings.cs` | Light and dark colors, temperature colors; English and Russian texts |
| `src/Settings.cs`, `src/Autostart.cs` | What the panel shows, how and where; start with Windows |
| `src/SettingsWindow.cs`, `src/PanelPreview.cs` | The settings window and live panel preview |
| `src/Paint.cs`, `src/LayeredCanvas.cs` | Drawing helpers and output to a transparent window |
| `src/Displays.cs` | Displays and their taskbars |
| `src/Native.cs`, `src/Log.cs` | Windows API calls; error log |

Sizes in the renderers are in pixels for a 125% display scale and are recalculated for the actual one.
