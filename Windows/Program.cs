using System;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("FreeDisplay")]
[assembly: AssemblyProduct("FreeDisplay for Windows")]
[assembly: AssemblyDescription("Hardware brightness controls for external monitors")]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyInformationalVersion("0.1.0-preview.1")]

namespace FreeDisplay
{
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
            using (var tray = new Forms.NotifyIcon { Icon = icon, Text = "FreeDisplay" })
            {
                app.Startup += delegate
                {
                    var panel = new Panel(Settings.Load(), icon);
                    var wait = ThreadPool.RegisterWaitForSingleObject(reopen,
                        (state, timedOut) => app.Dispatcher.BeginInvoke(new Action(panel.Open)), null, -1, false);
                    tray.MouseClick += delegate { panel.Open(); };
                    app.Exit += delegate
                    {
                        wait.Unregister(null);
                        tray.Visible = false;
                        panel.Dispose();
                    };
                    tray.Visible = true;
                    panel.Refresh(false);
                    if (!background) panel.Open();
                };
                app.Run();
            }
        }
    }
}
