using System;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("FreeDisplay")]
[assembly: AssemblyProduct("FreeDisplay for Windows")]
[assembly: AssemblyDescription("Hardware brightness controls for external monitors")]
[assembly: AssemblyVersion("0.2.0.0")]
[assembly: AssemblyFileVersion("0.2.0.6")]
[assembly: AssemblyInformationalVersion("0.2.0-preview.6"
#if LOCAL_PREVIEW
    + "-dev"
#endif
)]

namespace FreeDisplay
{
    internal static class BuildInfo
    {
        internal static readonly string Version = typeof(BuildInfo).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;
        internal static readonly string Id = ReadId();

        static string ReadId()
        {
            using (var stream = typeof(BuildInfo).Assembly.GetManifestResourceStream("BuildId.txt"))
            using (var reader = new System.IO.StreamReader(stream))
                return reader.ReadToEnd().Trim();
        }
    }

    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            string updateId = args.Length == 3 && args[0] == "--background" && args[1] == "--updated"
                ? args[2] : null;
            UpdateInstall pending;
            bool first;
            try
            {
                using (var reopen = new EventWaitHandle(false, EventResetMode.AutoReset,
                    @"Local\FreeDisplay.ShowPanel", out first))
                {
                    if (!first) { reopen.Set(); return; }
                    pending = Run(reopen, Array.IndexOf(args, "--background") >= 0, updateId,
                        Array.IndexOf(args, "--update-failed") >= 0);
                }
                if (pending != null) pending.Restart();
            }
            catch (Exception error)
            {
                // Let the previous process restore its backup if startup failed.
                if (updateId == null)
                    MessageBox.Show(error.GetBaseException().Message, "FreeDisplay", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        static UpdateInstall Run(EventWaitHandle reopen, bool background, string updateId, bool rolledBack)
        {
            UpdateInstall pending = null;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FreeDisplay.ico"))
            using (var icon = new Icon(stream, 64, 64))
            using (var tray = new Forms.NotifyIcon { Text = "FreeDisplay" })
            {
                app.Startup += delegate
                {
                    var settings = Settings.Load();
                    var panel = new Panel(settings, icon);
                    var wait = ThreadPool.RegisterWaitForSingleObject(reopen,
                        (state, timedOut) => app.Dispatcher.BeginInvoke(new Action(panel.Open)), null, -1, false);
                    var menu = new TrayMenu(panel, tray);
                    tray.ContextMenuStrip = menu;
                    var wheel = new TrayWheel(tray, panel);
                    var updates = new UpdateController(panel, settings, () => panel.CanRestart && !menu.Visible,
                        (bytes, version) =>
                        {
                            var install = new UpdateInstall(Assembly.GetExecutingAssembly().Location);
                            install.Replace(bytes, version);
                            pending = install;
                            app.Shutdown();
                        });
                    tray.MouseClick += (sender, e) =>
                    {
                        if (e.Button == Forms.MouseButtons.Left) panel.Open();
                    };
                    app.Exit += delegate
                    {
                        wait.Unregister(null);
                        updates.Dispose();
                        wheel.Dispose();
                        tray.Visible = false;
                        tray.ContextMenuStrip = null;
                        menu.Dispose();
                        panel.Dispose();
                    };
                    tray.Visible = true;
                    panel.Start();
                    updates.Start(rolledBack);
                    if (!background) panel.Open();
                    if (UpdateInstall.Confirm(updateId))
                        app.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,
                            new Action(() => updates.ShowUpdateNotification(tray)));
                };
                app.Run();
            }
            return pending;
        }
    }
}
