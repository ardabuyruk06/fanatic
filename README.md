<p align="center">
  <img src="assets/logo.svg" width="120" alt="Fanatic logo">
</p>

<h1 align="center">Fanatic</h1>

<p align="center">
  <b>Fan and update tool for ASUS laptops. No Armoury Crate needed.</b><br>
  One <code>.exe</code> (about 180 KB) · no installer · no background service · English and Turkish
</p>

<p align="center">
  <a href="../../releases/latest"><b>Download Fanatic.exe</b></a> · <a href="README.tr.md">Türkçe</a>
</p>

---

![Fanatic Fan tab](assets/screenshot.png)

## Why

With G-Helper and Armoury Crate, two things were missing:

1. **Updates were not visible.** In 2026 ASUS published a new SSD firmware and a Wi-Fi driver for the TUF F15 (FX506HC), but no tool listed them.
2. **Fan settings had no effect.** The reason: this model's BIOS **rejects** the custom fan curve command. Whatever program you draw a curve in, the BIOS does not apply it.

Fanatic answers both plainly.

## Features

**Fan**
- **Performance mode:** Silent / Balanced / Turbo. Does the same as Fn+F5; the mode you pick in Fanatic is highlighted.
- **Live gauges:** CPU and GPU temperature, and the speed (RPM) of both fans. Updated every second.
- **2-minute history graph and session peak:** during a game you see what speed the fan actually reached.
- **Fan curve editor:** drag and drop, 8 points. **It appears only on models whose BIOS allows it.** Fanatic tests this at startup. On models that do not allow it, it shows no confusing, ineffective editor and explains why instead.

**Updates**
- Reads the laptop's model and fetches the BIOS and driver list from ASUS's official support server.
- Compares the installed BIOS version with the newest one.
- Drivers are listed grouped by category and sorted by date. "Download" opens a confirmation dialog (see Safe downloads below).

![Fanatic Updates tab](assets/screenshot-updates.png)

**System**
- **Laptop info:** model, BIOS, processor, graphics card and memory.
- **Manual model entry:** if the model is detected wrongly, type the right one (for example `FX506HC`); updates are then searched for that model.
- **Screen refresh rate:** switch with one click between the rates the screen supports (for example 60 / 144 Hz).
- **Fan test:** measures the speed of both fans for 15 seconds and tells you whether they spin. It does not change fan settings.
- **MyASUS:** opens it if installed, otherwise opens its Microsoft Store page. Also links to the ASUS support center.
- **Battery charge limit:** 60% / 80% / 100%. If the laptop is mostly plugged in, 80% extends battery life.
- **Keyboard backlight:** off, low, medium, high.
- **Screen overdrive:** a panel setting that reduces ghosting in fast motion, on or off.
- **Start with Windows:** Fanatic starts quietly in the system tray at login and re-applies the saved charge limit.
- **Language:** the interface is in English by default. Turkish can be selected in System → Language; the app restarts.

**Power**
- **Two profiles:** one for plugged in, one for on battery. Each sets the ASUS performance mode, CPU boost (Off / On / Aggressive), a CPU limit (60 / 80 / 100 %) and the display refresh rate (don't change / 60 Hz / max).
- **CPU boost and CPU limit** are set through Windows `powercfg` on the active power plan. No administrator rights are needed.
- **Battery presets:** "Battery gaming" and "Saver".
- **Auto switch:** applies the right profile when the charger is plugged in or removed.
- **Game detection** (a toggle in the Power tab, off by default): when a fullscreen game is in the foreground (browsers and video players are excluded), Fanatic switches to Turbo, and to the Battery gaming profile when on battery. About 10 seconds after the game closes it restores the previous settings. A tray notification tells you when it switches.
- **GPU Eco:** turns off the discrete GPU (RTX 3050) to save battery. The manual button asks for confirmation first, because open games and apps that use the GPU may close. "GPU Eco on battery" in the battery profile turns it on while on battery and back off when you plug in. It is never switched automatically while a game is detected.
- **Why a gaming laptop stutters on battery:** the battery cannot supply charger-level power, so the CPU and GPU are held back. Use the Battery gaming preset. The NVIDIA app's "Battery Boost" also caps games at 30 FPS on battery; turn it off if you want more.

![Fanatic Power tab](assets/screenshot-power.png)

**Shortcut and alerts**
- **Ctrl+Alt+F** cycles Silent, Balanced, Turbo while Fanatic runs (also from the tray). A small on-screen display at the bottom of the screen shows the new mode.
- **Temperature alert** (on by default): if the CPU stays at 95 °C or above, or the GPU at 90 °C or above, for 30 seconds, a notification suggests Turbo and a hard, flat surface. After that it stays quiet for 10 minutes.

**System tray:** when you minimise the window, Fanatic moves to the tray and stops reading sensors. The right-click menu switches between Silent / Balanced / Turbo.

**Light**
- **Light Studio:** 28 modes: 20 (Spectrum cycle, Breathing, Static, Heartbeat, Wave, Sine, Vortex, Bloom, Reactive, Trail, Ripple, Laser, Cross, Marquee, Meteor, Twinkle, Stream, Gaming zone, Ambilight, Audio), plus 8 key-matrix modes (Per-key active, Row strike, Column beam, Diagonal wave, X-burst, Diagonal scanner, Shockwave ring, Typing heatmap). The on-screen keyboard twin lights these key by key; the single-zone keyboard gets one colour derived from the pressed key's position and the wave phase.
- Fanatic drives the keyboard itself over `ATKACPI` (no OpenRGB, Armoury Crate or G-Helper). The hardware loop runs at most 25 frames per second and only writes when the colour changes. The preview runs at 60 FPS.
- Live keyboard twin, a visualizer synced to the keyboard (audio plasma ring, flame, bouncing ball), an ADSR envelope editor for key reactions, and a blend slider that mixes a base effect with a key-reaction layer.
- **Ambilight** samples the centre of the screen (~20 FPS). **Audio** reads what the PC plays (WASAPI loopback): bass drives brightness, mid/treble drive hue. Both stop when you pick another mode.
- **Vibe cards:** Cyberpunk Rain, Night Coding, Lo-Fi Fireplace, Northern Lights, Ambilight Cinema.
- **Shortcuts:** Fn + → / ← switches mode (ASUS WMI event), optional Ctrl+Alt+→ / ←. **App profiles:** per-exe mode, colour, speed and brightness (`%AppData%\Fanatic\profiles.json`), with a default profile.
- **Mini Bar:** a small pill at the top of the screen with the live colour; hover to change mode or brightness. It never takes focus and hides during fullscreen games.
- Write mode: Persist (0xB4, default) or Fast (0xB3). Single-zone keyboards (TUF F15 FX506HC) show one colour for the whole keyboard. ROG / per-key USB Aura is untested. If Windows Dynamic Lighting controls the keyboard, Fanatic shows how to turn it off.

![Fanatic Light tab](assets/screenshot-light.png)

**Update alerts and safe downloads**
- The list is fetched from ASUS again at startup and every 6 hours while in the tray. When a new version appears you get a notification.
- A bell with a count badge in the left rail opens the alert panel. It slides in from the right and offers Download…, Hide and Mark all as seen.
- Every download goes through a confirmation dialog that shows the file name, size, source server and destination.
- Downloads come only from ASUS's download servers, over https, and the SHA-256 hash is verified (required for BIOS). The file lands in Downloads\Fanatic and is never run.

![Fanatic update alert panel](assets/screenshot-alert.png)

**Startup:** on first launch Fanatic is set to start with Windows, in the tray (you can turn this off in the System tab). Only one copy runs at a time.

Shortcuts: `Ctrl+1` Fan, `Ctrl+2` Updates, `Ctrl+3` Light, `Ctrl+4` System, `Ctrl+5` Power, `Ctrl+Alt+F` mode cycle. The scrollbars are dark. Active and selected states use a subtle signal-red accent, and an animated red rule appears under the page title when you switch tabs.

![Fanatic System tab](assets/screenshot-system.png)

## Usage

1. Download `Fanatic.exe` from the [Releases](../../releases/latest) page and run it. No installation needed.
2. **Close G-Helper and Armoury Crate.** While they are open, Fanatic shows a yellow warning. Two programs should not change the fan mode at the same time.
3. Pick **Turbo** for maximum cooling in games.

Settings are kept in `%AppData%\Fanatic\ayarlar.json`. No administrator rights are needed.

## Compared with G-Helper and Armoury Crate

|                                  | Armoury Crate | G-Helper            | Fanatic                  |
|----------------------------------|---------------|---------------------|--------------------------|
| Installer / background services  | Heavy         | None                | None                     |
| Update list for your model       | Yes           | Empty on some models | Yes                     |
| Tests fan curve support          | —             | No                  | Yes                      |
| Live RPM history and peak        | —             | Current value only  | 2-minute graph           |
| Keyboard RGB effects             | Yes           | Yes                 | 28-mode studio, live preview |
| Battery charge limit             | Yes           | Yes                 | Yes                      |
| Update alerts + verified download | Yes          | No                  | Yes (SHA-256)            |

Fanatic is not a G-Helper clone. It does less, but what it does it does correctly, and it does not hide the hardware's limits.

## Things to know

- **No program can go past the BIOS's limits.** The fan is controlled through two paths: performance mode and (on models that support it) the fan curve. Fanatic uses the same ASUS interface (`ATKACPI`) as G-Helper.
- **Fanatic does not install BIOS or drivers.** It opens the download dialog and you run the installer yourself. Files come directly from ASUS's server (`dlcdnets.asus.com`) and Fanatic never executes them.
- **Privacy:** only the model name is sent to ASUS. The serial number is not read. There is no telemetry.
- **Game detection:** when enabled, Fanatic reads only the foreground window's process name and the Windows fullscreen state, locally, every 5 seconds. Nothing is stored or sent. It is off by default.
- **Keyboard hook:** when a reactive mode or key-reaction layer is active, Fanatic installs a Windows low-level keyboard hook and sees key presses system-wide. It uses only the physical key position (scan code) and the time of the press, keeps them in memory for a few seconds to light the keys, and never records which characters were typed. Nothing is stored or sent. The hook is off for all other effects.
- **Tested model:** ASUS TUF Gaming F15 FX506HC (BIOS 316). It is expected to work on other ASUS models but has not been tested. You can share your results in an issue. The ROG Aura (USB) path is untested.
- **Windows SmartScreen or antivirus may warn.** `Fanatic.exe` is not code-signed, and it uses a keyboard hook (for reactive lighting) and autostart. Both are in the open source code.
- **Liability:** the software is provided "as is". Changing hardware settings is your responsibility.

## Build from source

The C# compiler that ships with Windows is enough. No .NET SDK, Visual Studio or NuGet is needed.

```powershell
./build.ps1 -Run          # bin/Fanatic.exe and bin/Tests.exe; runs the tests
./bin/Tests.exe -Live     # read-only check against real hardware and the ASUS server
./tools/make-icon.ps1     # generates assets/fanatic.ico and logo.png from src/UI/Logo.cs
./tools/capture.ps1       # refreshes the README screenshots (set FANATIC_LANG=en or tr)
```

| File                        | Role                                                         |
|-----------------------------|--------------------------------------------------------------|
| `src/AsusAcpi.cs`           | Performance mode, fan speed, fan curve over ATKACPI          |
| `src/AsusUpdates.cs`        | BIOS and driver list from the ASUS support API               |
| `src/Sensors.cs`            | CPU (Windows thermal zone) and GPU (nvidia-smi) temperature  |
| `src/FanCurve.cs`           | Fan curve validation                                         |
| `src/SafeDownload.cs`       | Confirmed, verified ASUS download                            |
| `src/UpdateTracker.cs`      | Tells new updates apart (for alerts)                         |
| `src/KeyboardRgb.cs`        | RGB effects, engine and TUF ACPI backend                     |
| `src/AuraHid.cs`            | ROG Aura USB backend (untested)                              |
| `src/Lang.cs`               | English and Turkish interface strings                        |
| `src/ReactiveLight.cs`      | Reactive lighting effects (key press flash, single key, row, typing heat) |
| `src/KeyHook.cs`            | Low-level keyboard hook, active only for reactive effects    |
| `src/UI/`                   | Interface (left rail, gauges, download dialog)               |
| `src/UI/UpdateAlertPanel.cs`| Slide-in update alert panel and bell badge                   |
| `src/UI/LightTab.cs`        | Light tab and keyboard preview                               |
| `src/UI/Instruments.cs`     | Gauges and other custom-drawn controls                       |
| `site/`                     | Project website                                              |

## License

[MIT](LICENSE). ASUS, TUF, ROG and Armoury Crate are trademarks of ASUSTeK Computer Inc. Fanatic is an independent project, is not affiliated with ASUS and is not endorsed by ASUS.
