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
        internal TrayIconStyle IconStyle { get { return settings.TrayIcon; } }
        internal bool CanRestart
        {
            get { return !closed && !sleeping && !Window.IsVisible && !displays.Any(d => d.Busy); }
        }
        internal event Action TrayIconChanged = delegate { };
        readonly Settings settings;
        internal readonly Window Window = Views.Load<Window>("Panel");
        readonly DispatcherTimer check = new DispatcherTimer();
        readonly Func<List<Display>> scan;
        readonly BrightnessKeys keys;
        readonly List<Display> displays = new List<Display>();
        readonly Dictionary<string, Hud> indicators = new Dictionary<string, Hud>();
        readonly HwndSource source;
        readonly StackPanel cards;
        System.Drawing.Rectangle area;
        IntPtr powerRegistration;
        int generation, changes, misses;
        bool closed, sleeping, checking, queued;
        string shortcutWarning, settingsWarning, wheelWarning;

        T Find<T>(string name) { return (T)Window.FindName(name); }

        internal Panel(Settings settings, System.Drawing.Icon icon, Func<List<Display>> scan = null)
        {
            this.settings = settings;
            this.scan = scan ?? MonitorService.Scan;
            cards = Find<StackPanel>("Cards");
            var hwnd = new WindowInteropHelper(Window).EnsureHandle();
            source = HwndSource.FromHwnd(hwnd);
            source.AddHook(Message);
            keys = new BrightnessKeys(source, Adjust);
            Window.Icon = Imaging.CreateBitmapSourceFromHIcon(icon.Handle,
                Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            Find<Image>("Logo").Source = Views.Logo;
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
            Toggle("Vendor", settings.VendorKeys, b => settings.VendorKeys = b);
            Toggle("ScrollTray", settings.ScrollTray, b => { settings.ScrollTray = b; ScrollTrayChanged(); });
            Toggle("Hud", settings.ShowHud, b => settings.ShowHud = b);
            Find<CheckBox>("AutoUpdates").IsChecked = settings.AutomaticUpdates;
            Find<RadioButton>(settings.CheckFrequency.ToString()).IsChecked = true;
            Find<TextBlock>("UpdateStatus").Text = settings.AutomaticUpdates ? "Check for updates" : "Manual updates";
            AddTrayChoice(TrayIconStyle.Monitor, "White monitor outline");
            AddTrayChoice(TrayIconStyle.Sun, "Sun");
            AddTrayChoice(TrayIconStyle.Half, "Half-lit circle");
            AddTrayChoice(TrayIconStyle.Color, "Color monitor");
            Find<TextBlock>("Build").Text = "Version " + BuildInfo.Version + "   ·   Build " + BuildInfo.Id;
            Find<TextBlock>("FineHint").Text = "Hold Shift for smaller increments (" + Brightness.FineStep + "%)";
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
            check.Tick += delegate { CheckDisplays(); };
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

        void AddTrayChoice(TrayIconStyle style, string name)
        {
            var preview = new Image { Width = 22, Height = 22 };
            using (var icon = TrayArtwork.CreateIcon(style, 44))
                preview.Source = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
            var radio = new RadioButton { Content = preview, ToolTip = name,
                Style = (Style)Window.Resources["ChoiceTile"], IsChecked = style == IconStyle };
            System.Windows.Automation.AutomationProperties.SetName(radio, name);
            radio.Checked += delegate
            {
                settings.TrayIcon = style;
                TrayIconChanged();
                SavePreferences();
            };
            Find<StackPanel>("TrayIcons").Children.Add(radio);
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

        internal void SavePreferences()
        {
            settingsWarning = settings.Save() ? null : "Couldn’t save settings. Changes apply until you quit.";
            Warnings();
        }

        void Save()
        {
            SavePreferences();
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
            Find<TextBlock>("Hint").Text = Targets[(int)settings.Destination] + "   ·   Steps: " + settings.Step + "%";
        }

        void BindKeys()
        {
            if (displays.Any(d => d.Available)) shortcutWarning = keys.Configure(settings);
            else { keys.Clear(); shortcutWarning = null; }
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
            if (!checking && !displays.Any(d => d.Available)) CheckDisplays();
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

        internal void Start()
        {
            powerRegistration = DisplayPower.Listen(source.Handle);
            Refresh(false);
        }

        IntPtr Message(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            // WM_DISPLAYCHANGE or resume from suspend.
            if (message == 0x007e || (message == 0x0218 && (wParam.ToInt32() == 18 || wParam.ToInt32() == 7)))
                Refresh(true);
            else if (message == 0x0218 && wParam.ToInt32() == 0x8013) // PBT_POWERSETTINGCHANGE
            {
                bool? off = DisplayPower.IsOff(lParam);
                if (off.HasValue) DisplayPowerChanged(off.Value);
            }
            return IntPtr.Zero;
        }

        internal void DisplayPowerChanged(bool off)
        {
            if (sleeping == off) return;
            sleeping = off;
            Refresh(true);
        }

        void ClearDisplays()
        {
            foreach (var display in displays) display.Dispose();
            displays.Clear();
            cards.Children.Clear();
            foreach (var hud in indicators.Values) { hud.Hide(); hud.Window.Close(); }
            indicators.Clear();
        }

        internal void Refresh(bool delayed)
        {
            if (closed) return;
            generation++;
            misses = 0;
            check.Stop();
            queued = false;
            ClearDisplays();
            BindKeys();
            Views.Text(Find<TextBlock>("Status"), sleeping ? "Waiting for the display to wake…" : "Detecting displays…");
            if (delayed) Schedule(1.5);
            else CheckDisplays();
        }

        bool NeedsScan { get { return displays.Count == 0 || displays.Any(d => !d.Available); } }

        void Schedule(double seconds)
        {
            check.Stop();
            if (closed || sleeping) return;
            check.Interval = TimeSpan.FromSeconds(seconds);
            check.Start();
        }

        // Some input switches leave the Windows desktop topology unchanged.
        // Check working handles cheaply and enumerate again only after a loss.
        // Never overlap scans, including a wake during an outstanding DDC read.
        internal async void CheckDisplays()
        {
            check.Stop();
            if (closed || sleeping) return;
            if (checking) { queued = true; return; }
            checking = true;
            int session = generation;
            try
            {
                if (!NeedsScan)
                {
                    await Task.WhenAll(displays.Select(d => d.SyncAsync()));
                    return;
                }
                if (displays.Any(d => d.Busy)) { Schedule(1.5); return; }
                int snapshot = changes;
                List<Display> found;
                try { found = await Task.Run(scan); }
                catch (Win32Exception)
                {
                    if (displays.Count != 0) return;
                    found = new List<Display>();
                }
                // Never interrupt another monitor's slider or replace a newer
                // topology with stale results. Unchanged retries stay invisible.
                if (closed || session != generation || snapshot != changes || displays.Any(d => d.Busy))
                {
                    foreach (var display in found) display.Dispose();
                    if (session == generation) Schedule(1.5);
                    return;
                }
                if (displays.Count != 0 && displays.Count == found.Count && displays.Zip(found, SameDisplay).All(same => same))
                {
                    foreach (var display in found) display.Dispose();
                    return;
                }
                ClearDisplays();
                Present(found);
            }
            finally
            {
                checking = false;
                if (queued) { queued = false; Schedule(0.05); }
                else if (session == generation && !check.IsEnabled)
                {
                    if (NeedsScan)
                    {
                        Schedule(RetrySeconds[misses]);
                        misses = Math.Min(RetrySeconds.Length - 1, misses + 1);
                    }
                    else { misses = 0; Schedule(15); }
                }
            }
        }

        static readonly double[] RetrySeconds = { 1.5, 3, 6, 10 };

        static bool SameDisplay(Display a, Display b)
        {
            return a.Device == b.Device && a.Name == b.Name && a.Bounds == b.Bounds &&
                a.Primary == b.Primary && a.Available == b.Available;
        }

        void DisplayChanged(Display display)
        {
            changes++;
            if (display.Error == null) return;
            if (display.Available) { ShowHud(display, display.Error); return; }
            if (!displays.Any(d => d.Available)) BindKeys();
            misses = 0;
            Schedule(1.5);
        }

        internal void Present(IEnumerable<Display> found)
        {
            displays.AddRange(found);
            foreach (var display in displays.OrderByDescending(d => d.Primary))
            {
                cards.Children.Add(Views.Card(display));
                display.Changed += DisplayChanged;
            }
            Views.Text(Find<TextBlock>("Status"), displays.Count == 0 ? "Waiting for a display. Retrying automatically…" : null);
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
            foreach (var display in targets) AdjustOne(display, direction * (fine ? Brightness.FineStep : settings.Step));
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
            check.Stop();
            if (powerRegistration != IntPtr.Zero) DisplayPower.UnregisterPowerSettingNotification(powerRegistration);
            source.RemoveHook(Message);
            keys.Dispose();
            foreach (var display in displays) display.Dispose();
        }
    }
}
