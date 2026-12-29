# FreeDisplay for Windows

Portable 0.2.0 preview 6 for Windows 10 and 11 x64 with .NET Framework 4.8 and an external DDC/CI monitor.

## Get started

1. Enable DDC/CI in the monitor’s own menu. Quit other brightness utilities while testing to avoid duplicate adjustments.
2. Extract the ZIP to a folder you want to keep. Open **FreeDisplay.exe**. This preview is unsigned, so Windows may show a publisher warning. Only run files from a source you trust.
3. Scroll over the FreeDisplay tray icon or point at a monitor and press a shortcut. Click the icon to reopen the panel. **×** hides it and **Quit** releases the keys.

| Dim | Brighten | What it does |
| --- | --- | --- |
| Scroll down | Scroll up | Adjusts brightness while hovering over the tray icon |
| F1 | F2 | Replaces Help and Rename while enabled |
| Ctrl+Alt+↓ | Ctrl+Alt+↑ | Leaves plain arrows available for navigation |
| MX Keys sun down | MX Keys sun up | Uses the sun keys without Fn on supported setups |
| Display brightness down | Display brightness up | Uses dedicated HID screen brightness commands |

Hold **Shift** while scrolling or pressing a shortcut for 1% steps. The default step is 6.25%, matching the Mac app’s 16 steps. The monitor may round to the nearest hardware level.

**Settings** shows the last shortcut FreeDisplay received. Choose the display under the pointer, primary, secondary or all displays. Secondary includes every non-primary display. Mirrored outputs share a desktop area, so a pointer shortcut adjusts every responsive monitor in that area. The sliders work individually.

## System tray

**Tray scrolling is on by default.** Right-click the icon to change **Control display** and **Step per press** for both the wheel and keyboard. With **Under pointer**, scrolling adjusts the monitor showing the tray. On high-resolution wheels, small movements add up to a full notch.

The wheel works when the pointer is over the icon and its menu is closed. **Settings → Scroll over tray icon** switches it off independently of the keyboard. Horizontal scrolling is ignored. **Last shortcut** shows the most recent wheel or key adjustment.

Look for the white monitor outline by the clock or under **Show hidden icons**. Open the flyout to scroll over the icon there. Scrolling over the arrow itself has no effect. Click the icon to open the panel. Right-click it for **Control display**, **Step per press**, **Refresh displays**, **Settings** and **Quit FreeDisplay**.

To keep FreeDisplay beside the clock, drag the icon from **Show hidden icons** into the visible tray. Install updates in the same folder so Windows can remember your choice.

In **Settings → Tray icon**, select the white monitor outline, sun, half-lit circle or color monitor. The tray and menu update immediately and remember your choice.

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.6/docs/images/windows-tray-choices.png" width="360" alt="Four tray icon previews">

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.6/docs/images/windows-panel.png" width="320" alt="FreeDisplay brightness controls with centered header and monitor icons"> <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.6/docs/images/windows-tray-display.png" width="417" alt="Tray menu with the display submenu open">

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.6/docs/images/windows-tray-step.png" width="340" alt="Tray menu and brightness steps">

## Automatic updates

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.6/docs/images/windows-updates.png" width="360" alt="Update schedule, Check now and the Release notes link below the version and example build ID">

**Automatic updates** is on by default. In **Settings**, choose **Daily** (the default), **Weekly** or **Monthly**. FreeDisplay counts one day, seven days or one calendar month from the last successful check. If the next month is shorter, the check falls on its last day. Restarting Windows keeps your schedule. If a check is due or this is the first launch, FreeDisplay checks GitHub 30 seconds after startup.

Preview builds follow newer Windows previews and stable releases. Stable builds follow stable releases only. Mac releases are ignored. A local `-dev` build can upgrade to the published copy of its own version.

Open **Settings → Check now** to check immediately. Turn off **Automatic updates** for manual checks only. When an update is available, select **Install now** to restart immediately. Automatic installation waits for the panel and tray menu to close and for pending brightness changes to finish.

After a successful update, Windows shows the new version and build ID. Click the notification to open that version’s release notes on GitHub. If you miss it or have notifications turned off, open **Settings → Release notes** below the build ID. Launching FreeDisplay normally, checking for updates and restoring a previous version all stay quiet.

FreeDisplay checks the Windows ZIP and checksum file against the SHA-256 digests from GitHub, verifies the ZIP against the checksum, then checks the executable's identity and version. These previews are unsigned and rely on the GitHub repository and HTTPS. If a check fails, the running copy stays in place. If the new copy fails to start, FreeDisplay attempts to restore the previous EXE.

Use a folder you can write to. Only **FreeDisplay.exe** is replaced, in the same location. Your preferences, selected icon, sign-in entry and Windows tray placement stay in place. New installations use a plain white monitor outline. To upgrade from preview 3 or older, quit FreeDisplay and extract the new version into its existing folder once.

## Logitech MX Keys and Apple Magic Keyboard

**Logitech & Apple sun keys** is on by default. On MX Keys, point at the monitor and tap a sun key without holding Fn. You can keep your usual Fn Lock setting and Logi Options+ assignments. Check **Settings → Last shortcut** to see what FreeDisplay received.

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.6/docs/images/windows-settings.png" width="320" alt="Settings showing the last wheel adjustment, tray icons and Release notes">

| Last shortcut | What reached FreeDisplay |
| --- | --- |
| Logitech sun down / up | Logitech HID++ screen brightness notification |
| Apple sun down / up | Apple display brightness control on a supported HID collection |
| Brightness down / up (media) | Standard screen brightness command |
| F1 / F2 | Standard function key |

The sun keys worked in testing with Logitech MX Keys and a Gigabyte G32QC A. **Apple Magic Keyboard support is experimental.** Behavior depends on the keyboard and driver exposing compatible signals to Windows. The keyboard backlight buttons are separate.

- [Logitech’s MX Keys guide](https://support.logi.com/hc/en-us/articles/360034762774-Getting-Started-MX-Keys) explains how **Fn+Esc** switches the top row between media and function keys.
- If **Last shortcut** stays unchanged, [assign just the two sun keys in Logi Options+](https://www.logitech.com/en-gb/discover/a/options-plus-guide) to **Ctrl+Alt+↓** and **Ctrl+Alt+↑**. Leave the rest of your top row as it is. You can turn off **Function keys** in FreeDisplay to keep Help and Rename.
- If a driver already handles brightness or a custom mapping runs twice, turn off **Logitech & Apple sun keys** independently of the standard media keys and shortcuts.

## Automatic reconnection

Leave FreeDisplay running when you turn off a monitor or switch it to another computer. It checks again after Windows wakes or the display layout changes. If the monitor takes longer to respond, FreeDisplay retries automatically, waiting up to 10 seconds between attempts.

Some input switches leave the Windows desktop unchanged. While the screen is awake, FreeDisplay checks connected monitors roughly every 15 seconds and also reads brightness on the next shortcut after idle. When a monitor returns, FreeDisplay uses the level it reports and drops missed adjustments. If no monitor responds, it releases the shortcuts and registers them again on reconnection.

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.6/docs/images/windows-reconnect.png" width="320" alt="Automatic reconnection in progress for the G32QC A">

## Troubleshooting

- When reporting an issue, include the **version** and **build ID** at the bottom of Settings. Each ID contains eight lowercase letters and digits. Check the [Windows releases](https://github.com/teezyyoxo/FreeDisplay/releases) for the published ID. Screenshots show an example.
- If a shortcut is unavailable, close the other app using it and click the refresh icon. If a monitor stays unavailable, check DDC/CI, the cable, dock, input and monitor mode. Some HDR modes lock brightness.
- Click **Refresh displays** to rescan immediately.
- This preview supports external monitors with readable DDC/CI brightness. It does not implement laptop panel controls, gamma dimming, HDR boost, HiDPI or macOS display presets.

## Privacy and removal

Brightness controls work offline. The updater contacts GitHub for release information, checksums and downloads. FreeDisplay registers enabled shortcuts and checks media and vendor HID reports for display brightness commands. It does not subscribe to raw typing or send commands to the keyboard. When enabled, mouse input is registered on tray-icon hover and released on leaving the icon or opening its menu. The last shortcut stays in memory.

Settings live in `%LOCALAPPDATA%\FreeDisplay\settings.xml`. The last successful check is stored beside it in `settings.xml.lastcheck`. **Start at sign-in** is off by default and uses the current user’s Run key. Turn it off before moving or removing the app. To uninstall, quit and delete the extracted folder. You can also remove the two settings files.

## Project

[FreeDisplay](https://github.com/teezyyoxo/FreeDisplay) is maintained by teezyyoxo, based on [huberdf’s original Mac app](https://github.com/huberdf/FreeDisplay). The Windows port reuses the original icon, brightness scale and interaction patterns. See LICENSE.txt for the MIT notice.
