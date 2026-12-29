using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace FreeDisplay
{
    internal sealed class Panel : IDisposable
    {
        internal static readonly string[] Targets = { "Under pointer", "Primary display", "Secondary displays", "All displays" };
        internal static readonly string[] Steps = Brightness.Steps.Select(s => s + "%").ToArray();
        internal int TargetIndex { get { return (int)settings.Destination; } }
        internal int StepIndex { get { return Array.IndexOf(Brightness.Steps, settings.Step); } }
        internal bool ScrollTray { get { return settings.ScrollTray; } }
        internal event Action ScrollTrayChanged = delegate { };
        readonly Settings settings;
        internal readonly Window Window = Views.Load<Window>("Panel");
        readonly DispatcherTimer settle = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        readonly BrightnessKeys keys;
        readonly List<Display> displays = new List<Display>();
        readonly Dictionary<string, Hud> indicators = new Dictionary<string, Hud>();
        readonly HwndSource source;
        readonly StackPanel cards;
        System.Drawing.Rectangle area;
        int generation;
        bool closed;
        string shortcutWarning, settingsWarning, wheelWarning;

        T Find<T>(string name) { return (T)Window.FindName(name); }

        internal Panel(Settings settings, System.Drawing.Icon icon)
        {
            this.settings = settings;
            cards = Find<StackPanel>("Cards");
            var hwnd = new WindowInteropHelper(Window).EnsureHandle();
            source = HwndSource.FromHwnd(hwnd);
            source.AddHook(Message);
            keys = new BrightnessKeys(source, Adjust);
            Find<Image>("Logo").Source = Imaging.CreateBitmapSourceFromHIcon(icon.Handle,
                Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            Find<Button>("Close").Click += delegate { Window.Hide(); };
            Find<Button>("Quit").Click += delegate { Application.Current.Shutdown(); };
            Find<Button>("Refresh").Click += delegate { Refresh(false); };
            Find<Button>("Options").Click += delegate
            {
                var prefs = Find<StackPanel>("Preferences");
                prefs.Visibility = prefs.IsVisible ? Visibility.Collapsed : Visibility.Visible;
            };
            Toggle("Function", settings.FunctionKeys, b => settings.FunctionKeys = b);
            Toggle("Arrows", settings.ArrowKeys, b => settings.ArrowKeys = b);
            Toggle("Media", settings.MediaKeys, b => settings.MediaKeys = b);
            Toggle("ScrollTray", settings.ScrollTray, b => { settings.ScrollTray = b; ScrollTrayChanged(); });
            Toggle("Hud", settings.ShowHud, b => settings.ShowHud = b);
            try { Toggle("Startup", Settings.AtLogin, b => Settings.AtLogin = b); }
            catch (Exception ex) { StartupError(ex); }

            var arrow = Find<Button>("ArrowMode");
            arrow.Click += delegate
            {
                Views.Choose(arrow, new[] { "Ctrl + Alt + ↓ / ↑", "Ctrl + Alt + ← / →" }, (int)settings.ArrowMode,
                    i => { settings.ArrowMode = (Arrows)i; Save(); });
            };
            var target = Find<Button>("Target");
            target.Click += delegate { Views.Choose(target, Targets, TargetIndex, ChooseTarget); };
            var step = Find<Button>("Step");
            step.Click += delegate { Views.Choose(step, Steps, StepIndex, ChooseStep); };
            ShowOptions();
            settle.Tick += delegate { settle.Stop(); Scan(generation); };
            Window.Deactivated += delegate { Window.Hide(); };
            Window.Closing += (s,e) => { if (!closed) { e.Cancel = true; Window.Hide(); } };
            Window.PreviewKeyDown += (s,e) => { if (e.Key == Key.Escape) Window.Hide(); };
            Window.SizeChanged += delegate { if (Window.IsVisible) Views.Position(Window, area, false); };
        }

        internal void ChooseTarget(int index)
        {
            if (index == TargetIndex) return;
            settings.Destination = (Target)index;
            Save();
        }

        internal void ChooseStep(int index)
        {
            if (index == StepIndex) return;
            settings.Step = Brightness.Steps[index];
            Save();
        }

        internal void OpenSettings()
        {
            Find<StackPanel>("Preferences").Visibility = Visibility.Visible;
            Open();
            Find<ScrollViewer>("Scroll").ScrollToBottom();
        }

        void Toggle(string name, bool initial, Action<bool> update)
        {
            var control = Find<CheckBox>(name);
            control.IsChecked = initial;
            control.Click += delegate
            {
                try { update(control.IsChecked == true); }
                catch (Exception ex) { StartupError(ex); return; }
                Save();
            };
        }

        void StartupError(Exception error)
        {
            var control = Find<CheckBox>("Startup");
            control.IsEnabled = false;
            control.IsChecked = false;
            control.ToolTip = error.Message;
            settingsWarning = "Windows sign-in settings unavailable.";
            Warnings();
        }

        void Save()
        {
            settingsWarning = settings.Save() ? null : "Couldn’t save settings. Changes apply until you quit.";
            ShowOptions();
            BindKeys();
        }

        void ShowOptions()
        {
            var row = Find<StackPanel>("ArrowCaps");
            row.Children.Clear();
            bool vertical = settings.ArrowMode == Arrows.Vertical;
            foreach (string text in new[] { "Ctrl", "Alt", vertical ? "↓" : "←", vertical ? "↑" : "→" })
                row.Children.Add(new Border { Style = (Style)Window.Resources["Cap"],
                    Child = new TextBlock { Text = text, TextAlignment = TextAlignment.Center } });
            Find<Button>("Target").Content = Targets[(int)settings.Destination] + "  ▾";
            Find<Button>("Step").Content = settings.Step + "%  ▾";
            Find<TextBlock>("Hint").Text = Targets[(int)settings.Destination] + "   ·   " + settings.Step + "%   ·   Shift for 1%";
        }

        void BindKeys()
        {
            shortcutWarning = displays.Any(d => d.Available) ? keys.Configure(settings) : null;
            Warnings();
        }

        void Warnings()
        {
            Views.Text(Find<TextBlock>("Warnings"), (shortcutWarning + " " + settingsWarning + " " + wheelWarning).Trim());
        }

        internal void WheelUnavailable(bool failed)
        {
            wheelWarning = failed ? "Tray scrolling unavailable. Move off the icon and try again." : null;
            Warnings();
        }

        internal void Open()
        {
            if (displays.Count != 0 && !displays.Any(d => d.Available)) Refresh(false);
            foreach (var display in displays) RefreshLevel(display);
            area = Forms.Screen.FromPoint(Forms.Cursor.Position).WorkingArea;
            double scale = source.CompositionTarget.TransformToDevice.M22;
            Window.MaxHeight = Math.Max(100, area.Height / scale - 24);
            Window.Show();
            Window.UpdateLayout();
            Views.Position(Window, area, false);
            Window.Activate();
        }

        static async void RefreshLevel(Display display) { await display.SyncAsync(); }

        IntPtr Message(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            // WM_DISPLAYCHANGE or resume from suspend.
            if (message == 0x007e || (message == 0x0218 && (wParam.ToInt32() == 18 || wParam.ToInt32() == 7)))
                Refresh(true);
            return IntPtr.Zero;
        }

        internal void Refresh(bool delayed)
        {
            generation++;
            settle.Stop();
            keys.Clear();
            foreach (var display in displays) display.Dispose();
            displays.Clear();
            cards.Children.Clear();
            foreach (var hud in indicators.Values) { hud.Hide(); hud.Window.Close(); }
            indicators.Clear();
            Views.Text(Find<TextBlock>("Status"), "Detecting displays…");
            if (delayed) settle.Start();
            else Scan(generation);
        }

        async void Scan(int session, bool retry = true)
        {
            List<Display> found;
            try { found = await Task.Run(() => MonitorService.Scan()); }
            catch (Win32Exception) { found = new List<Display>(); }
            if (closed || session != generation)
            {
                foreach (var display in found) display.Dispose();
                return;
            }
            if (retry && !found.Any(d => d.Available))
            {
                // Reacquire handles once if the bus wasn't ready on wake.
                foreach (var display in found) display.Dispose();
                await Task.Delay(1500);
                if (!closed && session == generation) Scan(session, false);
                return;
            }
            Present(found);
        }

        internal void Present(IEnumerable<Display> found)
        {
            displays.AddRange(found);
            foreach (var display in displays.OrderByDescending(d => d.Primary))
                cards.Children.Add(Views.Card(display, d => ShowHud(d, d.Error)));
            Views.Text(Find<TextBlock>("Status"), displays.Count == 0 ? "No displays detected. Reconnect and refresh." :
                displays.Any(d => d.Available) ? null : "Shortcuts are paused until a monitor responds.");
            BindKeys();
        }

        internal void Adjust(int direction, bool fine, string key)
        {
            AdjustAt(direction, fine, key, Forms.Cursor.Position);
        }

        internal void ScrollBrightness(int steps, bool fine, System.Drawing.Point position)
        {
            if (!settings.ScrollTray || steps == 0 || !displays.Any(d => d.Available)) return;
            AdjustAt(steps, fine, steps > 0 ? "Wheel up" : "Wheel down", position);
        }

        void AdjustAt(int direction, bool fine, string key, System.Drawing.Point position)
        {
            Find<TextBlock>("LastKey").Text = (fine ? "Shift + " : "") + key;
            var targets = Display.Select(displays, settings.Destination, position).ToList();
            if (targets.Count == 0) ShowHud(null, "No controllable display for this shortcut.");
            foreach (var display in targets) AdjustOne(display, direction * (fine ? 1 : settings.Step));
        }

        async void AdjustOne(Display display, double delta)
        {
            if (!await display.SyncAsync() || closed || !displays.Contains(display)) return;
            display.Set(display.Level + delta);
            ShowHud(display, null);
        }

        void ShowHud(Display display, string message)
        {
            if (!settings.ShowHud) return;
            string id = display == null ? "" : display.Device;
            Hud hud;
            if (!indicators.TryGetValue(id, out hud)) indicators[id] = hud = new Hud();
            hud.Show(display, message);
        }

        public void Dispose()
        {
            closed = true;
            settle.Stop();
            source.RemoveHook(Message);
            keys.Dispose();
            foreach (var display in displays) display.Dispose();
        }
    }
}
