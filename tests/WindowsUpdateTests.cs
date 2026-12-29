using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace FreeDisplay
{
    internal static partial class Tests
    {
        static WindowsRelease.Asset Asset(string name, byte[] bytes)
        {
            using (var sha = SHA256.Create())
            {
                return new WindowsRelease.Asset { Name = name, Size = bytes.Length, State = "uploaded",
                    Digest = "sha256:" + BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant() };
            }
        }

        static WindowsRelease Release(string version, byte[] zip, out byte[] sum)
        {
            var release = new WindowsRelease { Tag = "windows-v" + version, Preview = version.Contains("-preview.") };
            var archive = Asset(release.ZipName, zip);
            sum = Encoding.ASCII.GetBytes(archive.Digest.Substring(7) + "  " + archive.Name + "\r\n");
            release.Assets = new[] { archive, Asset(archive.Name + ".sha256", sum) };
            return release;
        }

        static byte[] Json(params WindowsRelease[] releases)
        {
            using (var output = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(WindowsRelease[])).WriteObject(output, releases);
                return output.ToArray();
            }
        }

        static byte[] Zip(string executable)
        {
            using (var output = new MemoryStream())
            {
                using (var archive = new ZipArchive(output, ZipArchiveMode.Create, true))
                    foreach (string name in new[] { executable, "README.md", "LICENSE.txt" })
                        using (var stream = archive.CreateEntry(name).Open()) stream.WriteByte(42);
                return output.ToArray();
            }
        }

        static void Rejected(Action action, string label)
        {
            try { action(); }
            catch (InvalidDataException) { Check(true, label); return; }
            throw new Exception("Accepted invalid " + label);
        }

        static async Task CheckUpdates(Icon icon)
        {
            CheckUpdateNotification(icon);
            byte[] sum;
            var zip = Zip("FreeDisplay.exe");
            var nine = Release("0.2.0-preview.9", zip, out sum);
            var ten = Release("0.2.0-preview.10", zip, out sum);
            var mac = new WindowsRelease { Tag = "v99.0.0" };
            var draft = new WindowsRelease { Tag = "windows-v3.0.0", Draft = true };
            var feed = Json(mac, draft, new WindowsRelease { Tag = "windows-v3.1.0/other" }, ten, nine);
            Check(WindowsRelease.Select(feed, nine.VersionText).Tag == ten.Tag, "order Windows previews numerically and skip Mac, draft and unsupported tags");
            Check(WindowsRelease.Select(feed, ten.VersionText) == null &&
                WindowsRelease.Select(feed, "0.3.0-preview.1") == null, "never reinstall or downgrade a published version");
            Check(WindowsRelease.Select(feed, ten.VersionText + "-dev").Tag == ten.Tag,
                "local preview can upgrade to its published counterpart");
            Check(WindowsRelease.Select(feed, "0.1.0") == null, "stable installs skip previews");
            byte[] stableSum;
            var stable = Release("0.2.0", zip, out stableSum);
            Check(WindowsRelease.Select(Json(stable, ten), nine.VersionText).Tag == stable.Tag,
                "stable beats preview at the same version");
            Check(ten.Verify(zip, sum).SequenceEqual(new byte[] { 42 }), "check both GitHub digests and checksum before extraction");
            var bad = (byte[])zip.Clone();
            bad[0] ^= 1;
            Rejected(() => ten.Verify(bad, sum), "modified archive");
            Rejected(() => ten.Verify(zip, stableSum), "unrelated checksum");
            var wrong = Release(ten.VersionText, zip, out stableSum);
            wrong.Assets[1] = Asset(ten.ZipName + ".sha256", new byte[] { 42 });
            Rejected(() => wrong.Verify(zip, new byte[] { 42 }), "authenticated but incorrect checksum contents");
            wrong.Assets[1].State = "open";
            Rejected(() => WindowsRelease.Select(Json(wrong), nine.VersionText), "incomplete asset upload");
            var unsafeZip = Zip("../FreeDisplay.exe");
            var other = Release(ten.VersionText, unsafeZip, out stableSum);
            Rejected(() => other.Verify(unsafeZip, stableSum), "unexpected ZIP path");
            Check(WindowsRelease.Allowed(new Uri("https://release-assets.githubusercontent.com/data")) &&
                !WindowsRelease.Allowed(new Uri("http://github.com/data")) &&
                !WindowsRelease.Allowed(new Uri("https://github.com.example.org/data")) &&
                !WindowsRelease.Allowed(new Uri("https://example.org@github.com/data")), "restrict redirects to GitHub over HTTPS");

            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "<Settings><Step>10</Step><TrayIcon>Sun</TrayIcon><VendorKeys>false</VendorKeys></Settings>");
                var settings = Settings.Load(path);
                Check(settings.AutomaticUpdates && settings.TrayIcon == TrayIconStyle.Sun && settings.Step == 10 &&
                    !settings.VendorKeys && new Settings().TrayIcon == TrayIconStyle.Monitor, "upgrade keeps icon and preferences, new users get the outline");
                bool idle = false;
                int checks = 0, downloads = 0, installs = 0;
                using (var panel = new Panel(settings, icon))
                using (var controller = new UpdateController(panel, settings, () => idle,
                    (bytes, version) => { if (bytes[0] == 42 && version == ten.VersionText) installs++; },
                    token => { checks++; return ten; }, (r, token) => { downloads++; return r.Verify(zip, sum); }))
                {
                    controller.Start(false);
                    await controller.Run(false);
                    Check(checks == 1 && downloads == 1 && installs == 0, "defer restart while panel or monitor is busy");
                    idle = true;
                    await controller.Run(false);
                    Check(checks == 1 && downloads == 1 && installs == 1, "apply the verified update once idle");
                    var toggle = (CheckBox)panel.Window.FindName("AutoUpdates");
                    toggle.IsChecked = false;
                    toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    await controller.Run(false);
                    var saved = Settings.Load(path);
                    Check(checks == 1 && !saved.AutomaticUpdates && saved.TrayIcon == TrayIconStyle.Sun &&
                        saved.Step == 10 && !saved.VendorKeys, "opting out disables background requests and preserves settings");
                    await controller.Run(true);
                    Check(checks == 2 && downloads == 1 && installs == 1, "manual check waits for explicit installation when opted out");
                    await controller.Run(true);
                    Check(downloads == 2 && installs == 2, "manual installation after confirmation");
                }

                var started = new TaskCompletionSource<bool>();
                settings.AutomaticUpdates = true;
                using (var panel = new Panel(settings, icon))
                using (var controller = new UpdateController(panel, settings, () => true, (bytes, version) => installs++,
                    token => ten, (r, token) => { started.SetResult(true); token.WaitHandle.WaitOne(3000); return zip; }))
                {
                    var pending = controller.Run(true);
                    await started.Task;
                    var toggle = (CheckBox)panel.Window.FindName("AutoUpdates");
                    toggle.IsChecked = false;
                    toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    await pending;
                    Check(installs == 2, "opting out mid-download cancels installation");
                }
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".lastcheck");
            }
            await CheckUpdateSchedule(icon);
        }

        static void CheckUpdateNotification(Icon icon)
        {
            Check(!UpdateInstall.Confirm(null) && !UpdateInstall.Confirm("bad") &&
                !UpdateInstall.Confirm(Guid.NewGuid().ToString("N")),
                "ordinary launches, invalid and stale update IDs cannot trigger a notification");
            const string releases = "https://github.com/teezyyoxo/FreeDisplay/releases";
            Check(WindowsRelease.NotesUrl("0.2.0-preview.10") == releases + "/tag/windows-v0.2.0-preview.10" &&
                WindowsRelease.NotesUrl("1.0.0") == releases + "/tag/windows-v1.0.0" &&
                WindowsRelease.NotesUrl("1.0.0-dev") == releases &&
                WindowsRelease.NotesUrl("1.0.0/other") == releases, "link to the installed Windows tag only");

            string opened = null;
            int clicks = 0;
            var settings = new Settings { AutomaticUpdates = false };
            // Keep the real NotifyIcon hidden and exercise its click event without launching a browser.
            using (var tray = new System.Windows.Forms.NotifyIcon())
            using (var panel = new Panel(settings, icon))
            using (var controller = new UpdateController(panel, settings, () => true, delegate { },
                openUrl: url => { opened = url; clicks++; }))
            {
                controller.Start(false);
                controller.ShowUpdateNotification(tray);
                Check(tray.BalloonTipTitle.Contains(BuildInfo.Version) && tray.BalloonTipText.Contains(BuildInfo.Id) &&
                    tray.BalloonTipText.Contains("release notes") && clicks == 0,
                    "announce the running version and build without opening a browser");
                var clicked = tray.GetType().GetMethod("OnBalloonTipClicked",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                clicked.Invoke(tray, null);
                Check(clicks == 1 && opened == WindowsRelease.NotesUrl(BuildInfo.Version),
                    "click the Windows notification to open release notes");
                var notes = (Button)panel.Window.FindName("ReleaseNotes");
                notes.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(clicks == 2 && opened == WindowsRelease.NotesUrl(BuildInfo.Version),
                    "release notes stay available in Settings with automatic updates off");
            }
        }

        static async Task CheckUpdateSchedule(Icon icon)
        {
            string path = Path.GetTempFileName();
            var start = new DateTime(2028, 1, 31, 12, 30, 0, DateTimeKind.Utc);
            var now = start;
            int checks = 0;
            Func<CancellationToken, WindowsRelease> check = token => { checks++; return null; };
            try
            {
                const string legacy = "<Settings><Step>5</Step><TrayIcon>Half</TrayIcon></Settings>";
                File.WriteAllText(path, legacy);
                var settings = Settings.Load(path);
                using (var panel = new Panel(settings, icon))
                using (var updates = new UpdateController(panel, settings, () => true, delegate { },
                    check, utcNow: () => now))
                {
                    updates.Start(false);
                    Check(((RadioButton)panel.Window.FindName("Daily")).IsChecked == true &&
                        settings.CheckFrequency == UpdateFrequency.Daily, "older preferences default to Daily");
                    await updates.Run(false);
                    Check(checks == 1 && updates.NextCheckUtc == start.AddDays(1) &&
                        File.ReadAllText(path) == legacy, "daily check keeps the original preferences file intact");
                    ((RadioButton)panel.Window.FindName("Weekly")).IsChecked = true;
                    Check(updates.NextCheckUtc == start.AddDays(7) && Settings.Load(path).CheckFrequency ==
                        UpdateFrequency.Weekly, "Weekly applies immediately and persists");
                    now = start.AddDays(6);
                    await updates.Run(false);
                    Check(checks == 1, "no early weekly request");
                    ((RadioButton)panel.Window.FindName("Monthly")).IsChecked = true;
                    Check(updates.NextCheckUtc == new DateTime(2028, 2, 29, 12, 30, 0, DateTimeKind.Utc),
                        "Monthly handles leap years and short months");
                }
                settings = Settings.Load(path);
                using (var panel = new Panel(settings, icon))
                using (var updates = new UpdateController(panel, settings, () => true, delegate { },
                    check, utcNow: () => now))
                {
                    updates.Start(false);
                    now = start.AddMonths(1).AddSeconds(-1);
                    await updates.Run(false);
                    Check(checks == 1 && ((RadioButton)panel.Window.FindName("Monthly")).IsChecked == true &&
                        settings.Step == 5 && settings.TrayIcon == TrayIconStyle.Half, "restart respects the monthly deadline and existing preferences");
                    now = start.AddMonths(1);
                    await updates.Run(false);
                    Check(checks == 2 && updates.NextCheckUtc == now.AddMonths(1), "run once on the monthly deadline");
                    now = new DateTime(2028, 3, 1, 12, 30, 0, DateTimeKind.Utc);
                    await updates.Run(true);
                    Check(checks == 3 && updates.NextCheckUtc == now.AddDays(31), "Check now bypasses the schedule and supports 31-day months");
                    now = now.AddDays(2);
                    ((RadioButton)panel.Window.FindName("Daily")).IsChecked = true;
                    await updates.Run(false);
                    Check(checks == 4 && updates.NextCheckUtc == now.AddDays(1), "shortening the interval catches up when overdue");
                    var toggle = (CheckBox)panel.Window.FindName("AutoUpdates");
                    toggle.IsChecked = false;
                    toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    now = now.AddDays(30);
                    await updates.Run(false);
                    Check(checks == 4 && updates.NextCheckUtc == null &&
                        !((RadioButton)panel.Window.FindName("Daily")).IsEnabled, "manual mode disables the automatic schedule and frequency controls");
                }
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".lastcheck");
            }
        }
    }
}
