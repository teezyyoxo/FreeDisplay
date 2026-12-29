# FreeDisplay for Windows

Portable 0.2.0 preview 1 for Windows 10 and 11 x64 with .NET Framework 4.8 and an external DDC/CI monitor.

## Get started

1. Enable DDC/CI in the monitor’s own menu. Quit other brightness utilities while testing to avoid duplicate adjustments.
2. Extract the ZIP to a folder you want to keep. Open **FreeDisplay.exe**. This preview is unsigned, so Windows may show a publisher warning. Only run files from a source you trust.
3. Scroll over the FreeDisplay tray icon or point at a monitor and press a shortcut. Click the icon to reopen the panel. **×** hides it and **Quit** releases the keys.

| Dim | Brighten | What it does |
| --- | --- | --- |
| Scroll down | Scroll up | Adjusts brightness while hovering over the tray icon |
| F1 | F2 | Replaces Help and Rename while enabled |
| Ctrl+Alt+↓ | Ctrl+Alt+↑ | Leaves plain arrows available for navigation |
| Display brightness down | Display brightness up | Uses dedicated HID screen brightness commands |

Hold **Shift** while scrolling or pressing a shortcut for 1% steps. The default step is 6.25%, matching the Mac app’s 16 steps. The monitor may round to the nearest hardware level.

**Settings** shows the last shortcut FreeDisplay received. Choose the display under the pointer, primary, secondary or all displays. Secondary includes every non-primary display. Mirrored outputs share a desktop area, so a pointer shortcut adjusts every responsive monitor in that area. The sliders work individually.

## System tray

**Tray scrolling is on by default.** Right-click the icon to change **Control display** and **Step per press** for both the wheel and keyboard. With **Under pointer**, scrolling adjusts the monitor showing the tray. On high-resolution wheels, small movements add up to a full notch.

The wheel works when the pointer is over the icon and its menu is closed. **Settings → Scroll over tray icon** switches it off independently of the keyboard. Horizontal scrolling is ignored. **Last shortcut** shows the most recent wheel or key adjustment.

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.1/docs/images/windows-tray-icon.png" alt="FreeDisplay tray icon" width="20"> Look for this monitor icon by the clock or under **Show hidden icons**. Click it to open the panel. Right-click it for **Control display**, **Step per press**, **Refresh displays**, **Settings** and **Quit FreeDisplay**.

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.1/docs/images/windows-panel.png" width="320" alt="FreeDisplay brightness controls"> <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.1/docs/images/windows-tray-display.png" width="417" alt="Tray menu with the display submenu open">

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.1/docs/images/windows-tray-step.png" width="340" alt="Tray menu and brightness steps">

## Logitech MX Keys

Try the sun keys and check **Settings → Last shortcut**. A dedicated brightness command appears as “Brightness up (media)” or “Brightness down (media)”. A standard function key appears as “F1” or “F2”. The keyboard backlight keys are separate.

- [Logitech’s MX Keys guide](https://support.logi.com/hc/en-us/articles/360034762774-Getting-Started-MX-Keys) explains how **Fn+Esc** switches the top row between media and function keys.
- If Logi Options+ handles the sun keys before Windows sees them, assign those two keys to **Ctrl+Alt+↓** and **Ctrl+Alt+↑** in Options+. This also lets you turn off **Function keys** in FreeDisplay and keep Help and Rename.
- If one press changes brightness twice, use just one mapping. FreeDisplay listens for dedicated brightness commands without suppressing the keyboard driver or other apps.

## Troubleshooting

- If a shortcut is unavailable, close the other app using it and click the refresh icon. If no monitor responds, FreeDisplay releases the shortcuts. Check DDC/CI, the cable, dock, input and monitor mode. Some HDR modes lock brightness.
- After changing a setting on the monitor, click refresh to read the hardware immediately. FreeDisplay also reads again after idle on the next shortcut or panel opening. It rescans after display changes and resume.
- This preview supports external monitors with readable DDC/CI brightness. It does not implement laptop panel controls, gamma dimming, HDR boost, HiDPI or macOS display presets.

## Privacy and removal

The app works offline. It registers only enabled shortcuts and listens for display brightness commands on HID Consumer Control devices. When enabled, mouse input is registered on tray-icon hover and released on leaving the icon or opening its menu. The last shortcut stays in memory. Settings live in `%LOCALAPPDATA%\FreeDisplay\settings.xml`. **Start at sign-in** is off by default and uses the current user’s Run key. Turn it off before moving or removing the app. To uninstall, quit and delete the extracted folder and optional settings file.

## Project

[FreeDisplay](https://github.com/teezyyoxo/FreeDisplay) is maintained by teezyyoxo, based on [huberdf’s original Mac app](https://github.com/huberdf/FreeDisplay). The Windows port reuses the original icon, brightness scale and interaction patterns. See LICENSE.txt for the MIT notice.
