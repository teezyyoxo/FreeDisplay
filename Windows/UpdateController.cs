using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace FreeDisplay
{
    internal sealed class UpdateController : IDisposable
    {
        readonly Settings settings;
        readonly TextBlock status;
        readonly Button button;
        readonly DispatcherTimer timer = new DispatcherTimer();
        readonly Func<bool> idle;
        readonly Action<byte[], string> install;
        readonly Func<CancellationToken, WindowsRelease> check;
        readonly Func<WindowsRelease, CancellationToken, byte[]> download;
        readonly Func<DateTime> utcNow;
        readonly Action<string> openUrl;
        DateTime? lastCheck;
        CancellationTokenSource request;
        WindowsRelease available;
        byte[] verified;
        bool closed;

        internal UpdateController(Panel panel, Settings settings, Func<bool> idle, Action<byte[], string> install,
            Func<CancellationToken, WindowsRelease> check = null,
            Func<WindowsRelease, CancellationToken, byte[]> download = null, Func<DateTime> utcNow = null,
            Action<string> openUrl = null)
        {
            this.settings = settings;
            this.idle = idle;
            this.install = install;
            this.check = check ?? WindowsRelease.Check;
            this.download = download ?? ((release, token) => release.Download(token));
            this.utcNow = utcNow ?? (() => DateTime.UtcNow);
            this.openUrl = openUrl ?? OpenBrowser;
            lastCheck = settings.ReadLastCheck();
            status = (TextBlock)panel.Window.FindName("UpdateStatus");
            button = (Button)panel.Window.FindName("CheckUpdates");
            var toggle = (CheckBox)panel.Window.FindName("AutoUpdates");
            toggle.IsChecked = settings.AutomaticUpdates;
            toggle.Click += delegate
            {
                settings.AutomaticUpdates = toggle.IsChecked == true;
                panel.SavePreferences();
                Cancel();
                Reschedule(2);
            };
            foreach (UpdateFrequency frequency in Enum.GetValues(typeof(UpdateFrequency)))
            {
                var choice = (RadioButton)panel.Window.FindName(frequency.ToString());
                choice.Checked += delegate
                {
                    settings.CheckFrequency = frequency;
                    panel.SavePreferences();
                    // Do not interrupt a download or discard an already verified update.
                    if (request == null && available == null) Reschedule(2);
                };
            }
            button.Click += async delegate { await Run(true); };
            var notes = (Button)panel.Window.FindName("ReleaseNotes");
            notes.Click += delegate { OpenReleaseNotes(); };
            timer.Tick += async delegate { await Run(false); };
        }

        internal void ShowUpdateNotification(Forms.NotifyIcon tray)
        {
            if (closed) return;
            tray.BalloonTipTitle = "FreeDisplay updated to " + BuildInfo.Version;
            tray.BalloonTipText = "Build " + BuildInfo.Id + Environment.NewLine + "Click to view release notes.";
            tray.BalloonTipIcon = Forms.ToolTipIcon.Info;
            tray.BalloonTipClicked += delegate { OpenReleaseNotes(); };
            try { tray.ShowBalloonTip(10000); }
            catch (Win32Exception) { } // A shell failure must not interrupt the new app.
        }

        static void OpenBrowser(string url)
        {
            using (Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })) { }
        }

        void OpenReleaseNotes()
        {
            try { openUrl(WindowsRelease.NotesUrl(BuildInfo.Version)); }
            catch (Win32Exception) { status.Text = "Couldn’t open the browser."; }
            catch (InvalidOperationException) { status.Text = "Couldn’t open the browser."; }
        }

        internal void Start(bool rolledBack)
        {
            Reschedule(30);
            if (rolledBack)
            {
                Show("Update failed. Previous version restored.");
                Schedule(TimeSpan.FromDays(1));
            }
        }

        internal DateTime? NextCheckUtc
        {
            get
            {
                if (!settings.AutomaticUpdates || !lastCheck.HasValue || lastCheck.Value > utcNow()) return null;
                switch (settings.CheckFrequency)
                {
                    case UpdateFrequency.Monthly: return lastCheck.Value.AddMonths(1);
                    case UpdateFrequency.Weekly: return lastCheck.Value.AddDays(7);
                    default: return lastCheck.Value.AddDays(1);
                }
            }
        }

        void Reschedule(int graceSeconds, bool upToDate = false)
        {
            DateTime? next = NextCheckUtc;
            var delay = next.HasValue ? next.Value - utcNow() : TimeSpan.Zero;
            if (!settings.AutomaticUpdates) Show("Manual updates");
            else if (delay <= TimeSpan.Zero) Show("Checking soon…");
            else if (upToDate) Show("Up to date · Next " + next.Value.ToLocalTime().ToString("MMM d"));
            else Show("Next check " + next.Value.ToLocalTime().ToString("g"));
            // A calendar month can exceed DispatcherTimer's Int32 millisecond
            // limit. Re-evaluate the deadline locally before contacting GitHub.
            if (delay > TimeSpan.FromHours(1)) delay = TimeSpan.FromHours(1);
            Schedule(delay > TimeSpan.Zero ? delay : TimeSpan.FromSeconds(graceSeconds));
        }

        void Show(string message)
        {
            status.Text = message;
            button.Content = available == null ? "Check now" : "Install now";
            button.IsEnabled = request == null;
        }

        void Schedule(TimeSpan delay)
        {
            timer.Stop();
            if (closed || !settings.AutomaticUpdates) return;
            timer.Interval = delay;
            timer.Start();
        }

        internal async Task Run(bool manual)
        {
            if (closed || request != null || (!manual && !settings.AutomaticUpdates)) return;
            timer.Stop();
            if (!manual && available == null && NextCheckUtc > utcNow())
            {
                Reschedule(2);
                return;
            }
            bool installNow = manual && available != null;
            var operation = new CancellationTokenSource(TimeSpan.FromSeconds(90));
            request = operation;
            var token = operation.Token;
            string message = "Up to date";
            TimeSpan? delay = null;
            try
            {
                if (available == null)
                {
                    Show("Checking GitHub…");
                    var found = await Task.Run(() => check(token), token);
                    token.ThrowIfCancellationRequested();
                    available = found;
                }
                if (available == null)
                {
                    RecordCheck();
                    return;
                }
                message = available.VersionText + " available";
                if (!installNow && !settings.AutomaticUpdates) return;

                if (verified == null)
                {
                    var release = available;
                    Show("Verifying " + release.VersionText + "…");
                    var bytes = await Task.Run(() => download(release, token), token);
                    token.ThrowIfCancellationRequested();
                    verified = bytes;
                }
                if (!installNow && !idle())
                {
                    message = "Ready when the panel closes";
                    delay = TimeSpan.FromSeconds(3);
                    return;
                }
                Show("Restarting FreeDisplay…");
                install(verified, available.VersionText);
                RecordCheck();
            }
            catch (Exception error)
            {
                if (request != operation) return;
                message = error is InvalidDataException ? "Update verification failed" :
                    error is UnauthorizedAccessException || verified != null ? "Can’t update in this folder" :
                    "GitHub unavailable. Try again later.";
                available = null;
                verified = null;
                delay = TimeSpan.FromHours(3);
            }
            finally
            {
                if (request == operation)
                {
                    request = null;
                    if (!closed)
                    {
                        if (!delay.HasValue && settings.AutomaticUpdates && available == null)
                            Reschedule(2, true);
                        else Show(message);
                        if (delay.HasValue) Schedule(delay.Value);
                    }
                }
                operation.Dispose();
            }
        }

        void RecordCheck()
        {
            lastCheck = utcNow();
            settings.RecordCheck(lastCheck.Value);
        }

        void Cancel()
        {
            timer.Stop();
            var pending = request;
            request = null;
            if (pending != null) pending.Cancel();
            available = null;
            verified = null;
        }

        public void Dispose()
        {
            closed = true;
            Cancel();
        }
    }
}
