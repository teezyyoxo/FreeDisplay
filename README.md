<p align="center">
  <img src="docs/images/banner.svg" alt="FreeDisplay for macOS and Windows" width="100%">
</p>

## Downloads

| Platform | Latest version | Requirements |
| --- | --- | --- |
| macOS | [**Download FreeDisplay 1.1.2 · ZIP**](https://github.com/teezyyoxo/FreeDisplay/releases/download/v1.1.2/FreeDisplay-1.1.2.zip) | macOS 14 or later |
| Windows | [**Download 0.2.0 preview 6 · ZIP**](https://github.com/teezyyoxo/FreeDisplay/releases/download/windows-v0.2.0-preview.6/FreeDisplay-Windows-0.2.0-preview.6-x64.zip) · [SHA-256](https://github.com/teezyyoxo/FreeDisplay/releases/download/windows-v0.2.0-preview.6/FreeDisplay-Windows-0.2.0-preview.6-x64.zip.sha256) | Windows 10 or 11 x64, .NET Framework 4.8, DDC/CI monitor |

[All releases](https://github.com/teezyyoxo/FreeDisplay/releases) · [Installation](#installation) · [Screenshots](#screenshots) · [Report an issue](https://github.com/teezyyoxo/FreeDisplay/issues)

<p align="center">
  <a href="https://github.com/teezyyoxo/FreeDisplay/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/teezyyoxo/FreeDisplay?style=flat-square&color=4f7cff"></a>
  <img alt="macOS 14+" src="https://img.shields.io/badge/macOS-14%2B-lightgrey?style=flat-square">
  <img alt="Windows 10 and 11 x64" src="https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078d4?style=flat-square">
  <img alt="Zero dependencies" src="https://img.shields.io/badge/dependencies-none-2ea44f?style=flat-square">
</p>

<p align="center">
  <b>Adjust brightness with your keyboard, use the Mac menu bar or scroll over the Windows tray icon.</b><br>
  Free and open source. Brightness controls work offline. No account or third-party runtime packages.
</p>

> **Credit:** FreeDisplay was created by [**huberdf**](https://github.com/huberdf). This repository is a fork maintained by [teezyyoxo](https://github.com/teezyyoxo). It adds a redesigned Liquid Glass interface, configurable brightness shortcuts, a Settings window, and a number of fixes. The original app, its architecture, and its DDC and HiDPI groundwork are huberdf's work. See the [original repository](https://github.com/huberdf/FreeDisplay).

---

## Why FreeDisplay?

Point at a monitor and use the brightness keys to change its actual backlight. Each display gets a slider, and an on-screen indicator shows which one changed. The macOS app also manages resolutions, HiDPI, color profiles and presets. The Windows preview focuses on external monitor brightness.

## Screenshots

### Windows preview

[**New in 0.2.0 preview 6**](https://github.com/teezyyoxo/FreeDisplay/releases/tag/windows-v0.2.0-preview.6) · The monitor icons in the FreeDisplay header and beside each display now use centered vector artwork. Both stay centered as you change Windows display scaling.

After FreeDisplay updates and restarts, a Windows notification shows the new version and build ID. Click it to see what changed in that release. If you missed it, open **Settings → Release notes**.

<img src="docs/images/windows-updates.png" width="360" alt="Windows update schedule, Check now, version, build ID and Release notes link">

**On preview 4 or later?** Leave FreeDisplay running or choose **Settings → Check now** and close the panel. Updates keep your preferences, tray icon and sign-in setting. On preview 3 or earlier, quit FreeDisplay and extract the new ZIP into the same folder once.

#### Tray controls

<img src="docs/images/windows-tray-choices.png" width="360" alt="Tray icon previews for a white monitor outline, sun, half-lit circle and color monitor">

<img src="docs/images/windows-tray-icon.png" width="20" alt="White monitor outline"> **Scroll up to brighten or down to dim.** Hold **Shift** for 1% steps. To keep FreeDisplay visible, drag its icon from **Show hidden icons** to the tray beside the clock. Click for sliders or right-click for quick settings.

<table>
  <tr>
    <td align="center" valign="top" width="50%">
      <img src="docs/images/windows-panel.png" width="350" alt="Centered monitor icons in the FreeDisplay header and on the G32QC A brightness card"><br>
      <sub><b>MX Keys</b> · Use the sun keys without holding Fn.</sub><br><br>
      <img src="docs/images/windows-reconnect.png" width="350" alt="G32QC A monitor unavailable with Reconnecting status in place of the slider"><br>
      <sub><b>Automatic reconnect</b> · The slider returns when the monitor responds.</sub>
    </td>
    <td align="center" valign="top" width="50%">
      <img src="docs/images/windows-settings.png" width="350" alt="Settings with tray icons, update frequency and Release notes below the build ID"><br>
      <sub><b>Settings</b> · Choose your icon, schedule updates and open release notes.</sub><br><br>
      <img src="docs/images/windows-hud.png" width="284" alt="G32QC A on-screen brightness indicator at 48 percent"><br>
      <sub><b>On-screen indicator</b> · See the level without opening the panel.</sub>
    </td>
  </tr>
  <tr>
    <td align="center" valign="top" width="50%">
      <img src="docs/images/windows-tray-display.png" alt="FreeDisplay tray menu with the Control display submenu open and Under pointer selected" width="417"><br>
      <sub><b>Control display</b> · Choose which monitors respond to keys and scrolling.</sub>
    </td>
    <td align="center" valign="top" width="50%">
      <img src="docs/images/windows-tray-step.png" alt="FreeDisplay tray menu with the Step per press submenu open and 6.25% selected" width="340"><br>
      <sub><b>Step per press</b> · Choose 1% to 20% per key press or wheel notch.</sub>
    </td>
  </tr>
</table>

### macOS

The two menu screenshots show the v1.0.1 interface. The brightness features below describe v1.1.2.

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/images/menu-panel.png" alt="Menu panel with a brightness slider for each display" width="360"><br>
      <sub><b>One panel for every display.</b> Per-display brightness, presets, and tools.</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/images/display-controls.png" alt="Expanded display card showing modes, color profiles, and image adjustments" width="360"><br>
      <sub><b>Everything per display.</b> HiDPI, resolutions tagged Native or HiDPI, color profiles, and image adjustments.</sub>
    </td>
  </tr>
</table>

### macOS settings

<table>
  <tr>
    <td align="center" width="33%">
      <img src="docs/images/settings-brightness-keys.png" alt="Brightness Keys settings with permission status"><br>
      <sub><b>Brightness Keys</b></sub>
    </td>
    <td align="center" width="33%">
      <img src="docs/images/settings-shortcuts.png" alt="Shortcut recorder for primary, secondary, and both displays"><br>
      <sub><b>Shortcuts</b></sub>
    </td>
    <td align="center" width="33%">
      <img src="docs/images/settings-appearance.png" alt="Appearance settings with System, Light, and Dark themes"><br>
      <sub><b>Appearance</b></sub>
    </td>
  </tr>
</table>

---

## Features

### Windows brightness

- **Logitech MX Keys** · Press the sun keys without holding Fn or changing Fn Lock. **Logitech & Apple sun keys** is on by default. Check **Settings → Last shortcut** to see what FreeDisplay received. [Magic Keyboard support is experimental.](Windows/README.md#logitech-mx-keys-and-apple-magic-keyboard)
- **Automatic reconnect** · Leave FreeDisplay running when you turn off the monitor or use it with another computer. When it responds again, FreeDisplay reads its current brightness and restores your shortcuts. [How reconnection works](Windows/README.md#automatic-reconnection)
- **Tray scrolling** · Scroll up to brighten or down to dim. Turn it off in **Settings → Scroll over tray icon**.
- **Tray appearance** · Choose the white monitor outline, sun, half-lit circle or color monitor. The right-click menu uses the same icon.
- **Automatic updates** · Choose daily, weekly or monthly checks, or turn off automatic updates and use **Check now**. FreeDisplay verifies the Windows download before restarting. If the new copy fails to start, it attempts to restore the previous version. [Update settings and verification](Windows/README.md#automatic-updates)
- **Keyboard shortcuts** · Press **F1** or **Ctrl+Alt+↓** to dim and **F2** or **Ctrl+Alt+↑** to brighten. Disable **Function keys** to keep Help and Rename. Plain arrows stay available for navigation.
- **Display and step size** · Right-click the tray icon to choose **Control display** and **Step per press**. Keys and scrolling share the same target and step (6.25% by default). Hold **Shift** for 1% steps. With **Under pointer**, scrolling adjusts the monitor showing the tray.
- **Individual controls** · Set each monitor’s hardware brightness with its slider. Settings also lets you toggle the on-screen indicator and start at sign-in.

### macOS brightness

- **Hardware brightness and contrast (DDC/CI)** for external displays, over IOKit I2C on Intel and IOAVService on Apple Silicon.
- **Software dimming** extends the external display's range below 20% and provides a fallback when FreeDisplay cannot reliably access hardware brightness.
- **HDR / XDR extra brightness** offers three steps at **110%, 120%, and 130%** when macOS reports sufficient headroom and the feature is enabled. Desktop boost currently has no sustained visible effect on the Gigabyte G32QC A tested on macOS 26.7.1. See [HDR brightness and known limitations](docs/hdr-brightness.md).
- **Brightness keys for external displays.** The keys adjust the display under the mouse pointer. FreeDisplay's HUD shows the display, percentage, and HDR step count. Media keys and keyboards that send F14 and F15 are supported. Hold **Shift** for 1% adjustments through 100%, subject to your configured shortcuts.
- **Custom shortcuts** for the primary display, the secondary display, both displays, and "match secondary to primary".
- **Auto brightness** that follows the built-in display's brightness.

### macOS resolution and HiDPI

- Browse and switch every display mode, each tagged **Native** or **HiDPI**.
- **HiDPI** through display override plists, plus virtual HiDPI displays.
- **Display arrangement.** Drag displays into position.
- **Virtual (dummy) displays** for headless setups.

### macOS color and image

- **ICC color profiles** per display, through ColorSync.
- **Image adjustments.** Contrast, gamma, gain, color temperature, quantization, and per-channel RGB.
- **Notch management.** Hide the MacBook notch with a black overlay.

### More on macOS

- **Presets.** Save and restore a full display setup with one click.
- **Liquid Glass interface** on macOS 26 and later, with a blur material fallback on macOS 14 and 15. Choose System, Light, or Dark.
- **Launch at login** and optional update checks.

### Not included

- Screen streaming and picture-in-picture
- EDID override, which requires SIP to be disabled

---

## Installation

### Windows

Extract the [portable ZIP](https://github.com/teezyyoxo/FreeDisplay/releases/download/windows-v0.2.0-preview.6/FreeDisplay-Windows-0.2.0-preview.6-x64.zip) to a permanent folder and open **FreeDisplay.exe**. The preview is unsigned. Quit the previous version before replacing it. See the [Windows guide](Windows/README.md) for keyboard setup and troubleshooting.

Build this branch for the latest changes, or check out the [Windows preview source](https://github.com/teezyyoxo/FreeDisplay/tree/windows-v0.2.0-preview.6). Each build gets a new eight-character ID made of lowercase letters and digits. The [changelog](CHANGELOG.md) records the published build. Run the following in PowerShell from the checkout root to test simulated monitors, installation and rollback, then run a read-only monitor probe.

```powershell
.\build.ps1 -Test -Probe
.\apps\Windows\FreeDisplay.exe
```

Find the portable ZIP and SHA-256 checksum under `build\windows`. Quit FreeDisplay before rebuilding. On a single compatible monitor, the separate `.\build\windows\Tests.exe --verify-hardware` test temporarily lowers brightness by one point twice, checks both shortcut pairs through Windows messages and attempts to restore the starting level.

### macOS download

1. Download **FreeDisplay-1.1.2.zip** from the [v1.1.2 release](https://github.com/teezyyoxo/FreeDisplay/releases/tag/v1.1.2). See [Releases](https://github.com/teezyyoxo/FreeDisplay/releases/latest) for newer versions.
2. Unzip it and move **FreeDisplay.app** to **Applications**.
3. Open FreeDisplay. The current release is development-signed and not notarized.

> **Gatekeeper:** If macOS blocks the app, open **System Settings → Privacy & Security**, select **Open Anyway**, and confirm. Only do this if you trust the download.

macOS may ask you to grant the permissions below again after an update.

### Build macOS from source

Generate `FreeDisplay.xcodeproj` from `project.yml` before opening the project in Xcode or running `xcodebuild` directly.

```bash
brew install xcodegen
git clone https://github.com/teezyyoxo/FreeDisplay.git
cd FreeDisplay
xcodegen generate
xcodebuild -scheme FreeDisplay -configuration Release build
```

Builds are ad-hoc signed by default. To sign with your own identity, create `Config/Local.xcconfig`. It is gitignored and overrides the defaults:

```
CODE_SIGN_IDENTITY = <your certificate name or SHA-1>
DEVELOPMENT_TEAM = <your team ID>
```

With XcodeGen installed, `./build.sh` generates the project and builds a DMG, exporting ad-hoc signed by default. A gitignored `ExportOptions.local.plist` overrides the export options.

---

## macOS permissions

| Permission | Why |
|------------|-----|
| **Accessibility** | Intercept brightness keys and shortcuts and see key presses system-wide |
| **Input Monitoring** | See key presses system-wide if configured separately |

**Settings → Brightness Keys** shows the permission status, keyboard monitor, and path of the running app. Grant Accessibility to that exact bundle. If macOS cannot grant access when you click **Request**, FreeDisplay opens the appropriate privacy pane. Xcode Debug builds appear as **FreeDisplay Debug** with separate permissions. Quit the installed app before running Debug from Xcode.

Brightness controls work offline. Update checks contact GitHub. On Windows, FreeDisplay can also download verified release packages. Turn off **Settings → Automatic updates** in FreeDisplay to limit network access to manual checks and downloads.

---

## How the macOS app works

- **External monitors:** DDC/CI over I2C (Intel) or IOAVService (Apple Silicon) controls hardware brightness, contrast, and more.
- **Built-in display:** FreeDisplay uses the system brightness controls, with an IOKit fallback.
- **Brightness keys:** a CGEventTap intercepts the keys and routes them to the display under your pointer.
- **Auto brightness:** the built-in display's brightness is read through the CoreDisplay private API, and external displays follow it proportionally.
- **HiDPI:** display override plists give persistent HiDPI modes. A replug is needed before macOS loads them.

## Tech stack

**Windows** uses C# and WPF, a Windows Forms notification icon, Windows hotkeys and HID Consumer Control input, and DXVA2 monitor APIs. The build uses the macOS app icon set.

**macOS** uses the following frameworks.

- **Swift 6** and **SwiftUI** (`MenuBarExtra`), with AppKit where needed
- **IOKit** for DDC/CI
- **CoreGraphics** for enumeration, resolution, and arrangement
- **ColorSync** for ICC profiles
- **CGVirtualDisplay** and **CoreDisplay** (private APIs, loaded at runtime)
- No third-party dependencies

## Project structure

The Windows app lives in `Windows/` alongside its own `build.ps1` at the root. The macOS app remains in the XcodeGen source tree below.

```
FreeDisplay/
├── App/        # AppDelegate and app entry point
├── Models/     # DisplayInfo, DisplayMode, DisplayPreset, ShortcutBinding
├── Services/   # DDC, brightness, gamma, resolution, HiDPI, shortcuts, and more
└── Views/      # Menu panel, Settings window, shared glass design system
```

## Contributing

Issues and pull requests are welcome.

For Windows changes, run `.\build.ps1 -Test`. For macOS changes, follow the steps below.

- Edit `project.yml` and run `xcodegen generate` to apply changes to the local Xcode project.
- Swift 6 with `SWIFT_STRICT_CONCURRENCY: minimal`.
- MVVM: View → ViewModel → Service.
- Keep personal signing details in `Config/Local.xcconfig`, never in tracked files.

Run `xcodebuild -scheme FreeDisplay -configuration Debug build` and `bash tests/run-ddc-routing.sh`. In a macOS desktop session, run `bash tests/run-brightness.sh` to exercise brightness controls and HDR rendering with stubbed hardware writes. For HDR changes, also compare 100% and 130% on a physical HDR panel. See [HDR verification](docs/hdr-brightness.md) and [DDC verification](docs/brightness-routing.md).

---

## License

The original project's README declares the MIT License, and this fork keeps it. The original repository does not currently include a `LICENSE` file, so see [huberdf/FreeDisplay](https://github.com/huberdf/FreeDisplay) for the author's terms. Original work © huberdf.

## Acknowledgments

- **[huberdf](https://github.com/huberdf)**, creator of [FreeDisplay](https://github.com/huberdf/FreeDisplay), the project this fork builds on
- Inspired by [BetterDisplay](https://github.com/waydabber/BetterDisplay), [MonitorControl](https://github.com/MonitorControl/MonitorControl), and [Lunar](https://lunar.fyi/)
- The CGVirtualDisplay bridging header is based on [Chromium's virtual_display_mac_util.mm](https://chromium.googlesource.com/chromium/src/+/main/ui/display/mac/test/virtual_display_mac_util.mm)
