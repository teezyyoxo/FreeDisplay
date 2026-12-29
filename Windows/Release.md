**Use the Logitech MX Keys sun buttons without holding Fn.** FreeDisplay also reconnects automatically when your monitor wakes or you switch its input back to Windows.

[**Download the portable Windows ZIP**](https://github.com/teezyyoxo/FreeDisplay/releases/download/windows-v0.2.0-preview.2/FreeDisplay-Windows-0.2.0-preview.2-x64.zip) · [SHA-256](https://github.com/teezyyoxo/FreeDisplay/releases/download/windows-v0.2.0-preview.2/FreeDisplay-Windows-0.2.0-preview.2-x64.zip.sha256)

Requires Windows 10 or 11 x64, .NET Framework 4.8 and a DDC/CI external monitor. This portable preview is unsigned.

### What’s new

- **Logitech MX Keys** · Keep your Fn Lock and Logi Options+ settings. With **Logitech & Apple sun keys** enabled by default, press the sun buttons and check **Settings → Last shortcut** for “Logitech sun down” or “Logitech sun up”. Tested with MX Keys and a Gigabyte G32QC A.
- **Automatic reconnect** · FreeDisplay retries in the background, even when an input switch leaves the Windows desktop unchanged. It waits up to 10 seconds between retries and restores the shortcuts when a monitor responds.
- **Shared monitors** · If you change brightness on another computer, FreeDisplay reads the monitor’s new level when you return. It discards missed adjustments.

Apple Magic Keyboard support is experimental. Keyboard support depends on the signals Windows receives. If a driver handles your sun buttons itself, you can turn off **Logitech & Apple sun keys** separately.

<table>
  <tr>
    <td align="center" valign="top" width="50%">
      <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.2/docs/images/windows-panel.png" width="325" alt="Brightness panel with Logitech and Apple sun keys enabled"><br>
      <sub><b>MX Keys</b> · Use the sun keys without holding Fn.</sub><br><br>
      <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.2/docs/images/windows-reconnect.png" width="325" alt="G32QC A monitor unavailable with Reconnecting status in place of the slider"><br>
      <sub><b>Automatic reconnect</b> · The slider returns when the monitor responds.</sub>
    </td>
    <td align="center" valign="top" width="50%">
      <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.2/docs/images/windows-settings.png" width="325" alt="Last shortcut shows Logitech sun down in FreeDisplay settings"><br>
      <sub><b>Last shortcut</b> · See which brightness signal reached FreeDisplay.</sub><br><br>
      <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.2/docs/images/windows-hud.png" width="284" alt="G32QC A on-screen brightness indicator at 48 percent"><br>
      <sub><b>On-screen indicator</b> · See the level without opening the panel.</sub>
    </td>
  </tr>
</table>

### Install or update

1. Quit any running copy of FreeDisplay. Extract the ZIP to a permanent folder and open **FreeDisplay.exe**. Your brightness preferences carry over. If you move the app, enable **Start at sign-in** from the new location.
2. Point at a monitor. Try the sun buttons, **F1/F2** or **Ctrl+Alt+↓/↑**. You can also scroll over the tray icon. Hold **Shift** for 1% steps.
3. Leave FreeDisplay running when you switch inputs or turn off your monitor. The brightness slider returns automatically once the monitor responds.

### System tray

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.2/docs/images/windows-tray-icon.png" width="20" alt="FreeDisplay system tray icon"> Look for this monitor icon near the clock. If Windows hides it, open **Show hidden icons** first. Scroll directly over the monitor icon, click for sliders or right-click to change the target and step size.

<table>
  <tr>
    <td align="center" valign="top" width="50%">
      <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.2/docs/images/windows-tray-display.png" width="417" alt="Tray menu with the Control display submenu open"><br>
      <b>Control display</b>
    </td>
    <td align="center" valign="top" width="50%">
      <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.2/docs/images/windows-tray-step.png" width="340" alt="Tray menu with the Step per press submenu open"><br>
      <b>Step per press</b>
    </td>
  </tr>
</table>

[Windows guide and MX Keys setup](https://github.com/teezyyoxo/FreeDisplay/blob/windows-v0.2.0-preview.2/Windows/README.md) · [Report an issue](https://github.com/teezyyoxo/FreeDisplay/issues)
