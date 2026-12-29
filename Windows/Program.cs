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
[assembly: AssemblyFileVersion("0.2.0.3")]
[assembly: AssemblyInformationalVersion("0.2.0-preview.3")]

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
            bool first;
            using (var reopen = new EventWaitHandle(false, EventResetMode.AutoReset,
                @"Local\FreeDisplay.ShowPanel", out first))
            {
                if (!first) { reopen.Set(); return; }
                try { Run(reopen, Array.IndexOf(args, "--background") >= 0); }
                catch (Exception error)
                {
                    MessageBox.Show(error.GetBaseException().Message, "FreeDisplay", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        static void Run(EventWaitHandle reopen, bool background)
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FreeDisplay.ico"))
            using (var icon = new Icon(stream, 64, 64))
            using (var tray = new Forms.NotifyIcon { Text = "FreeDisplay" })
            {
                app.Startup += delegate
                {
                    var panel = new Panel(Settings.Load(), icon);
                    var wait = ThreadPool.RegisterWaitForSingleObject(reopen,
                        (state, timedOut) => app.Dispatcher.BeginInvoke(new Action(panel.Open)), null, -1, false);
                    var menu = new TrayMenu(panel, tray);
                    tray.ContextMenuStrip = menu;
                    var wheel = new TrayWheel(tray, panel);
                    tray.MouseClick += (sender, e) =>
                    {
                        if (e.Button == Forms.MouseButtons.Left) panel.Open();
                    };
                    app.Exit += delegate
                    {
                        wait.Unregister(null);
                        wheel.Dispose();
                        tray.Visible = false;
                        tray.ContextMenuStrip = null;
                        menu.Dispose();
                        panel.Dispose();
                    };
                    tray.Visible = true;
                    panel.Start();
                    if (!background) panel.Open();
                };
                app.Run();
            }
        }
    }
}
