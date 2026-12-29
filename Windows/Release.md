**FreeDisplay can now update itself from GitHub.** Choose when to check for Windows releases and keep your brightness preferences, tray icon and sign-in settings between versions.

[**Download the portable Windows ZIP**](https://github.com/teezyyoxo/FreeDisplay/releases/download/windows-v0.2.0-preview.4/FreeDisplay-Windows-0.2.0-preview.4-x64.zip) · [SHA-256](https://github.com/teezyyoxo/FreeDisplay/releases/download/windows-v0.2.0-preview.4/FreeDisplay-Windows-0.2.0-preview.4-x64.zip.sha256)

Requires Windows 10 or 11 x64, .NET Framework 4.8 and a DDC/CI external monitor. This portable preview is unsigned.

### What’s new

- **Choose your schedule.** Automatic updates are on by default. Select **Daily**, **Weekly** or **Monthly** in Settings. FreeDisplay remembers the next check across restarts.
- **Check on demand.** Select **Check now** whenever you like. With automatic updates off, you can review the available version before choosing **Install now**.
- **Keep your setup.** FreeDisplay verifies the ZIP and checksum against GitHub’s SHA-256 digests. It waits for the panel and menu to close and brightness adjustments to finish before replacing the EXE in place. If the update fails to start, it attempts to restore the previous copy.
- **Identify your build.** Settings shows the version and a fresh eight-character ID made of lowercase letters and digits. Include both when reporting an issue. The screenshot shows an example.

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.4/docs/images/windows-updates.png" width="360" alt="Automatic update schedule, next check and Check now button">

### Install or update

**Coming from preview 3 or earlier?** Quit FreeDisplay, extract the ZIP into your existing folder and reopen **FreeDisplay.exe**. This one-time manual upgrade adds the updater. For a first installation, choose a folder you can write to.

Preview builds follow Windows previews and stable releases. The macOS release stays separate. Brightness controls continue to work offline.

<table>
  <tr>
    <td align="center" valign="top" width="50%">
      <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.4/docs/images/windows-panel.png" width="325" alt="Brightness panel with Logitech and Apple sun keys enabled"><br>
      <sub><b>MX Keys</b> · Use the sun keys without holding Fn.</sub><br><br>
      <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.4/docs/images/windows-reconnect.png" width="325" alt="G32QC A monitor unavailable with Reconnecting status in place of the slider"><br>
      <sub><b>Automatic reconnect</b> · The slider returns when the monitor responds.</sub>
    </td>
    <td align="center" valign="top" width="50%">
      <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.4/docs/images/windows-settings.png" width="325" alt="Tray icons, update frequency and example lowercase build ID"><br>
      <sub><b>Settings</b> · Choose an icon, schedule updates and find your build ID.</sub><br><br>
      <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.4/docs/images/windows-hud.png" width="284" alt="G32QC A on-screen brightness indicator at 48 percent"><br>
      <sub><b>On-screen indicator</b> · See the level without opening the panel.</sub>
    </td>
  </tr>
</table>

### System tray

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.4/docs/images/windows-tray-icon.png" width="20" alt="FreeDisplay white monitor outline"> To keep the icon visible, drag it from **Show hidden icons** to the tray beside the clock. Click for sliders or right-click to change the target and step size.

<img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.4/docs/images/windows-tray-choices.png" width="360" alt="White monitor, sun, half-lit circle and color monitor previews">

Scroll over the icon to adjust brightness. You can also use the MX Keys sun buttons, **F1/F2** or **Ctrl+Alt+↓/↑**. Hold **Shift** for 1% steps.

<table>
  <tr>
    <td align="center" valign="top" width="50%">
      <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.4/docs/images/windows-tray-display.png" width="417" alt="Tray menu with the Control display submenu open"><br>
      <b>Control display</b>
    </td>
    <td align="center" valign="top" width="50%">
      <img src="https://raw.githubusercontent.com/teezyyoxo/FreeDisplay/windows-v0.2.0-preview.4/docs/images/windows-tray-step.png" width="340" alt="Tray menu with the Step per press submenu open"><br>
      <b>Step per press</b>
    </td>
  </tr>
</table>

[Windows guide and MX Keys setup](https://github.com/teezyyoxo/FreeDisplay/blob/windows-v0.2.0-preview.4/Windows/README.md) · [Report an issue](https://github.com/teezyyoxo/FreeDisplay/issues)
