using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Point = System.Drawing.Point;
using Forms = System.Windows.Forms;

namespace FreeDisplay
{
    // No real monitor connections or global shortcut registrations in this suite.
    internal static partial class Tests
    {
        static int passed;
        static int result;

        sealed class Fake : IBacklight
        {
            public uint Value = 48;
            public bool Reject, Disposed, Offline;
            public int Writes;
            public bool Write(uint value)
            {
                Thread.Sleep(15);
                Writes++;
                if (!Reject && !Offline) Value = value;
                return !Reject && !Offline;
            }
            public bool Read(out uint value) { value = Value; return !Offline; }
            public void Dispose() { Disposed = true; }
        }

        static Display Make(bool primary)
        {
            return new Display { Backlight = new Fake(), Confirmed = 48, Level = 48, Maximum = 100, Method = "DDC/CI",
                Bounds = new Rectangle(primary ? 0 : -2560, 0, 2560, 1440), Device = primary ? "1" : "2",
                Primary = primary, Name = primary ? "G32QC A" : "HP 27b Curved" };
        }

        static void Check(bool ok, string text)
        {
            if (!ok) throw new Exception("FAILED " + text);
            Console.WriteLine("PASS " + text);
            passed++;
        }

        [STAThread]
        static int Main(string[] args)
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Startup += async delegate
            {
                try
                {
                    if (args.Length == 1 && args[0] == "--verify-hardware") await VerifyHardware();
                    else await Run();
                    Console.WriteLine("{0} checks passed", passed);
                }
                catch (Exception ex) { Console.Error.WriteLine(ex); result = 1; }
                app.Shutdown();
            };
            app.Run();
            return result;
        }

        static async Task Run()
        {
            Check(Brightness.ToRaw(-5, 20, 200) == 20 && Brightness.ToRaw(120, 20, 200) == 200, "limits");
            Check(Brightness.FromRaw(110, 20, 200) == 50 && Brightness.ToRaw(50, 20, 200) == 110, "nonstandard range");
            Check(Brightness.DefaultStep * 16 == 100 && Brightness.Percent(12.5) == "13%", "16-step scale");
            Check(ConsumerKeys.Direction(0x6f) == 1 && ConsumerKeys.Direction(0x70) == -1 &&
                ConsumerKeys.Direction(0x79) == 0 && ConsumerKeys.Direction(0xe9) == 0, "screen vs keyboard light and volume");
            var defaults = new Settings();
            Check(defaults.FunctionKeys && defaults.ArrowKeys && defaults.MediaKeys &&
                defaults.ArrowMode == Arrows.Vertical && defaults.Destination == Target.Pointer, "shortcut defaults");
            CheckWheelInput();
            CheckSunKeys();
            using (var main = Make(true))
            using (var other = Make(false))
            {
                var unavailable = new Display { Bounds = main.Bounds, Primary = true, Name = "Capture device" };
                var screens = new[] { unavailable, other, main };
                Check(Display.Select(screens, Target.Pointer, new Point(-1,100)).Single() == other, "negative coordinates");
                Check(Display.Select(screens, Target.Pointer, Point.Empty).Single() == main, "boundary and unavailable clone");
                Check(Display.Select(screens, Target.Primary, Point.Empty).Single() == main &&
                    Display.Select(screens, Target.Secondary, Point.Empty).Single() == other &&
                    Display.Select(screens, Target.All, Point.Empty).Count() == 2, "explicit targets");
                Check(!Display.Select(screens, Target.Pointer, new Point(3500,0)).Any(), "no fallback to another monitor");
                var hardware = (Fake)main.Backlight;
                for (int i = 0; i < 8; i++) main.Set(main.Level + Brightness.DefaultStep);
                await main.Pending;
                Check(hardware.Value == 98 && hardware.Writes <= 2 && main.Error == null, "rapid repeat coalesced");
                Check(((Fake)other.Backlight).Writes == 0, "monitor isolation");
                var external = (Fake)other.Backlight;
                external.Value = 77;
                Check(await other.SyncAsync(true) && other.Level == 77 && external.Writes == 0,
                    "resync after a change from another input without writing");
                Task<bool> reading = other.SyncAsync(true);
                other.Set(35);
                await other.Pending;
                Check(!await reading && other.Confirmed == 35, "newer slider input wins during refresh");
                hardware.Reject = true;
                main.Set(17);
                await main.Pending;
                Check(main.Level == 98 && main.Error != null, "failed write restores readback");
                main.Set(20);
                main.Set(25);
                main.Dispose();
                await main.Pending;
                Check(hardware.Disposed && hardware.Writes <= 5, "disconnect drops queued work and closes handle");
            }

            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FreeDisplay.ico"))
            using (var icon = new Icon(stream, 64, 64))
            using (var panel = new Panel(new Settings { FunctionKeys=false, ArrowKeys=false, MediaKeys=false, VendorKeys=false,
                ShowHud=false, Destination=Target.All }, icon))
            {
                var display = Make(true);
                panel.Present(new[] { display });
                CheckTray(panel, icon);
                CheckTrayChoices(icon);
                await CheckUpdates(icon);
                CheckVendorRegistration(panel);
                var root = (FrameworkElement)panel.Window.Content;
                var options = (Button)panel.Window.FindName("Options");
                ((StackPanel)panel.Window.FindName("Preferences")).Visibility = Visibility.Visible;
                SavePreview(root, "Settings", 400);
                var footer = (Grid)panel.Window.FindName("Footer");
                var hints = (StackPanel)panel.Window.FindName("Hints");
                var center = hints.TranslatePoint(new System.Windows.Point(hints.ActualWidth / 2,
                    hints.ActualHeight / 2), footer);
                Check(Math.Abs(center.X - footer.ActualWidth / 2) <= 1 &&
                    Math.Abs(center.Y - footer.ActualHeight / 2) <= 1, "center both footer lines independently of Quit");
                Check(((TextBlock)panel.Window.FindName("Hint")).Text == "All displays   ·   Steps: " +
                    Brightness.DefaultStep + "%" && ((TextBlock)panel.Window.FindName("FineHint")).Text ==
                    "Hold Shift for smaller increments (1%)", "show steps and precise adjustment in the footer");
                Check(BuildInfo.Id.Length == 8 && BuildInfo.Id.All(c => (c >= 'a' && c <= 'z') || (c >= '2' && c <= '9')) &&
                    BuildInfo.Id.Any(char.IsDigit) && BuildInfo.Id.Any(char.IsLower) &&
                    ((TextBlock)panel.Window.FindName("Build")).Text == "Version " + BuildInfo.Version +
                    "   ·   Build " + BuildInfo.Id, "show the embedded version and lowercase alphanumeric build ID in Settings");
                var cards = (StackPanel)panel.Window.FindName("Cards");
                var card = (Border)cards.Children[0];
                CheckMonitorGlyph((Border)panel.Window.FindName("LogoTile"), "header");
                CheckMonitorGlyph((Border)card.FindName("MonitorTile"), "display card");
                var slider = (Slider)card.FindName("Level");
                Check(slider.Value == 48 && ((Fake)display.Backlight).Writes == 0 && options != null, "panel opens without writing");
                slider.Value = 65;
                await display.Pending;
                Check(display.Confirmed == 65, "slider sends hardware brightness");
                panel.Adjust(-1, false, "F1");
                panel.Adjust(1, true, "Ctrl + Alt + Up");
                await display.Pending;
                Check(display.Confirmed == 60 && slider.Value == 60 &&
                    ((TextBlock)panel.Window.FindName("LastKey")).Text == "Shift + Ctrl + Alt + Up", "keys, Shift, slider and input indicator");
                var hud = new Hud();
                Check(!hud.Window.ShowActivated && !hud.Window.IsHitTestVisible, "non-activating HUD");
                await CheckScrollTargets(icon);
                await CheckReconnect(icon);
                await CheckPowerChanges(icon);
                await CheckOverlappingScans(icon);
                await CheckScanDuringAdjustment(icon);
            }
        }

        static void CheckMonitorGlyph(Border tile, string label)
        {
            var image = (System.Windows.Controls.Image)tile.Child;
            var source = image.Source as DrawingImage;
            Check(source != null && source.IsFrozen && source.Drawing.Bounds == new Rect(0, 0, 20, 16),
                label + " uses the complete vector outline and stand");
            foreach (int dpi in new[] { 96, 120, 144, 168, 192 })
            {
                double side = tile.ActualWidth * dpi / 96;
                int size = (int)Math.Ceiling(side);
                var visual = new DrawingVisual();
                using (var dc = visual.RenderOpen())
                    dc.DrawRectangle(new VisualBrush(tile), null, new Rect(0, 0, tile.ActualWidth, tile.ActualHeight));
                var bitmap = new RenderTargetBitmap(size, size, dpi, dpi, PixelFormats.Pbgra32);
                bitmap.Render(visual);
                var pixels = new byte[size * size * 4];
                bitmap.CopyPixels(pixels, size * 4, 0);
                int left = size, top = size, right = -1, bottom = -1;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int i = (y * size + x) * 4;
                    // Only the light outline and stand pass the red threshold.
                    if (pixels[i + 2] < 100) continue;
                    left = Math.Min(left, x);
                    top = Math.Min(top, y);
                    right = Math.Max(right, x);
                    bottom = Math.Max(bottom, y);
                }
                Check(right > left && bottom > top && Math.Abs(left + right + 1 - side) <= 1 &&
                    Math.Abs(top + bottom + 1 - side) <= 1,
                    label + " glyph centered to half a pixel at " + dpi + " DPI (" +
                    left + "," + top + " to " + right + "," + bottom + " in " + side + ")");
            }
        }

        static void CheckSunKeys()
        {
            var keys = new SunKeys();
            var receiver = (IntPtr)42;
            var packet = new byte[20];
            packet[0] = 0x11;
            packet[1] = 1;
            packet[2] = 9;
            packet[5] = 0xc7;
            Func<int, int> read = t => keys.LogitechDirection(receiver, 0x046d, 0xff00, 2, packet, 0, 20, t);
            Check(read(1) == -1 && read(2) == 0, "one step for the Logitech sun-down press");
            packet[5] = 0;
            Check(read(4) == 0, "Logitech release never changes brightness");
            packet[5] = 0xc7;
            Check(read(6) == -1, "quick second tap after release");
            packet[5] = 0xc8;
            Check(read(7) == 1, "Logitech sun up");
            packet[1] = 0xff;
            Check(read(8) == 1, "direct Logitech device uses a separate slot");
            packet[5] = 0x59;
            Check(read(9) == 0, "ignore unrelated Logitech controls");
            packet[5] = 0xc7;
            packet[3] = 0x12;
            Check(read(10) == 0, "ignore HID++ replies");
            packet[3] = 0;
            packet[9] = 0x01;
            Check(read(11) == 0, "reject unrelated payloads containing a brightness ID");
            packet[9] = 0;
            Check(keys.LogitechDirection(receiver, 0x05ac, 0xff00, 2, packet, 0, 20, 12) == 0 &&
                keys.LogitechDirection(receiver, 0x046d, 0x0c, 1, packet, 0, 20, 12) == 0 &&
                keys.LogitechDirection(receiver, 0x046d, 0xff00, 2, packet, 1, 20, 12) == 0,
                "require Logitech vendor, collection and a complete report");
            Check(SunKeys.AppleDirection(0x05ac, 0xff01, 0x20) == 1 &&
                SunKeys.AppleDirection(0x05ac, 0xff01, 0x21) == -1 &&
                SunKeys.AppleDirection(0x05ac, 0xff, 4) == 1 &&
                SunKeys.AppleDirection(0x05ac, 0xff, 5) == -1, "Apple display brightness usages");
            Check(SunKeys.AppleDirection(0x05ac, 0xff, 8) == 0 && SunKeys.AppleDirection(0x05ac, 0xff, 9) == 0 &&
                SunKeys.AppleDirection(0x05ac, 0xff01, 3) == 0 && SunKeys.AppleDirection(0x046d, 0xff, 5) == 0,
                "ignore Apple keyboard lighting, Fn and other vendors");
            Check(keys.Accept(1, BrightnessSource.Logitech, 12) && !keys.Accept(1, BrightnessSource.Shortcut, 25) &&
                keys.Accept(1, BrightnessSource.Logitech, 37) && keys.Accept(-1, BrightnessSource.Shortcut, 38),
                "deduplicate an Options+ mapping and preserve intentional repeats and reversals");
            Check(keys.Accept(1, BrightnessSource.Media, 100) && !keys.Accept(1, BrightnessSource.Apple, 113) &&
                keys.Accept(1, BrightnessSource.Apple, 270), "deduplicate media reports in either order");
            keys.Clear();
            Check(keys.Accept(1, BrightnessSource.Media, 275), "disabling the feature clears duplicate suppression");
        }

        [DllImport("user32.dll")]
        static extern uint GetRegisteredRawInputDevices(IntPtr devices, ref uint count, int size);

        static uint RegistrationCount()
        {
            uint count = 0;
            if (GetRegisteredRawInputDevices(IntPtr.Zero, ref count, 16) != 0) throw new Exception("Raw input enumeration");
            return count;
        }

        static void CheckVendorRegistration(Panel panel)
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(panel.Window).Handle;
            uint initial = RegistrationCount();
            Check(ConsumerKeys.Register(hwnd) && ConsumerKeys.Register(hwnd, SunKeys.LogitechPage, 2) &&
                ConsumerKeys.RegisterApple(hwnd) && RegistrationCount() == initial + 4,
                "media and vendor registrations coexist");
            Check(ConsumerKeys.Register(IntPtr.Zero) && ConsumerKeys.Register(IntPtr.Zero, SunKeys.LogitechPage, 2) &&
                ConsumerKeys.RegisterApple(IntPtr.Zero) && RegistrationCount() == initial,
                "release all vendor collections on disable");
        }

        static Settings SilentSettings()
        {
            return new Settings { FunctionKeys=false, ArrowKeys=false, MediaKeys=false, VendorKeys=false, ShowHud=false, Step=5 };
        }

        static async Task WaitFor(Func<bool> condition, string message)
        {
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            while (!condition() && elapsed.ElapsedMilliseconds < 8000) await Task.Delay(25);
            Check(condition(), message);
        }

        static Slider SliderAt(Panel panel, int index)
        {
            var cards = (StackPanel)panel.Window.FindName("Cards");
            if (cards.Children.Count <= index) return null;
            var card = (Border)cards.Children[index];
            if (((DockPanel)card.FindName("Controls")).Visibility == Visibility.Collapsed) return null;
            return (Slider)card.FindName("Level");
        }

        static async Task CheckReconnect(Icon icon)
        {
            int scans = 0;
            var first = Make(true);
            var returned = Make(true);
            var backlight = (Fake)returned.Backlight;
            returned.Level = returned.Confirmed = backlight.Value = 77;
            var settings = SilentSettings();
            settings.Destination = Target.Primary;
            using (var panel = new Panel(settings, icon, delegate {
                // No topology event when DDC becomes available again.
                int n = Interlocked.Increment(ref scans);
                if (n == 1) return new List<Display>();
                if (n == 2) return new List<Display> { new Display { Name="G32QC A", Device="1" } };
                return new List<Display> { n == 3 ? first : returned };
            }))
            {
                panel.Refresh(false);
                await WaitFor(() => SliderAt(panel, 0) != null, "automatic retry after multiple offline scans");
                var old = (Fake)first.Backlight;
                Check(scans == 3 && old.Writes == 0, "read-only discovery after starting with the monitor off");
                old.Offline = true;
                Check(!await first.SyncAsync(true) && old.Disposed && !first.Available && SliderAt(panel, 0) == null,
                    "silent input switch retires failed handle and hides stale controls");
                panel.ScrollBrightness(1, false, Point.Empty);
                await WaitFor(() => SliderAt(panel, 0) != null, "reconnect after losing DDC without opening the panel");
                Check(SliderAt(panel, 0).Value == 77 && backlight.Writes == 0 && old.Writes == 0,
                    "keep brightness changed on another input and drop offline scrolls");
                panel.Adjust(-1, false, "F1");
                await WaitFor(() => returned.Pending != null, "first key after idle reads before adjusting");
                await returned.Pending;
                panel.ScrollBrightness(1, true, Point.Empty);
                await returned.Pending;
                Check(returned.Confirmed == 73 && scans == 4, "keys and wheel use the newly acquired handle");
                backlight.Offline = true;
                returned.Set(32);
                await returned.Pending;
                Check(!returned.Available && backlight.Disposed && backlight.Writes == 3,
                    "lost readback retires handle without repeating an unverified write");
            }
        }

        static async Task CheckPowerChanges(Icon icon)
        {
            int scans = 0;
            var first = Make(true);
            var old = (Fake)first.Backlight;
            using (var panel = new Panel(SilentSettings(), icon, delegate {
                Interlocked.Increment(ref scans);
                return new List<Display> { Make(true) };
            }))
            {
                panel.Present(new[] { first });
                IntPtr data = Marshal.AllocHGlobal(24);
                try
                {
                    Marshal.StructureToPtr(new Guid("2B84C20E-AD23-4DDF-93DB-05FFBD7EFCA5"), data, false);
                    Marshal.WriteInt32(data, 16, 0);
                    Check(DisplayPower.IsOff(data) == null, "ignore truncated power notifications");
                    Marshal.WriteInt32(data, 16, 4);
                    Marshal.WriteInt32(data, 20, 0);
                    var hwnd = new System.Windows.Interop.WindowInteropHelper(panel.Window).Handle;
                    SendMessage(hwnd, 0x218, (IntPtr)0x8013, data);
                    panel.CheckDisplays();
                    Check(old.Disposed && scans == 0 && SliderAt(panel, 0) == null,
                        "session display sleep pauses checks and releases monitors");
                    Marshal.WriteInt32(data, 20, 1);
                    SendMessage(hwnd, 0x218, (IntPtr)0x8013, data);
                    await WaitFor(() => SliderAt(panel, 0) != null, "session display wake reconnects with no manual refresh");
                    Check(scans == 1, "wake triggers a single settled scan");
                }
                finally { Marshal.FreeHGlobal(data); }
            }
        }

        static async Task CheckOverlappingScans(Icon icon)
        {
            int scans = 0;
            var stale = Make(true);
            var discarded = (Fake)stale.Backlight;
            using (var resume = new ManualResetEventSlim(false))
            using (var panel = new Panel(SilentSettings(), icon, delegate {
                if (Interlocked.Increment(ref scans) == 1)
                {
                    resume.Wait(5000);
                    return new List<Display> { stale };
                }
                return new List<Display> { Make(true), Make(false) };
            }))
            {
                panel.Refresh(false);
                await WaitFor(() => Volatile.Read(ref scans) == 1, "discovery runs in the background");
                panel.Refresh(false);
                panel.Refresh(false);
                await Task.Delay(80);
                Check(scans == 1, "repeated refresh requests do not overlap scans");
                resume.Set();
                await WaitFor(() => SliderAt(panel, 1) != null, "latest display layout wins");
                Check(scans == 2 && discarded.Disposed, "discard superseded handles and coalesce repeated requests");
            }

            var working = Make(true);
            var restored = Make(false);
            using (var panel = new Panel(SilentSettings(), icon, () => new List<Display> { Make(true), restored }))
            {
                panel.Present(new[] { working, new Display { Device="2" } });
                panel.CheckDisplays();
                await WaitFor(() => SliderAt(panel, 1) != null, "one monitor recovers while another is online");
                panel.ScrollBrightness(1, false, new Point(-10, 0));
                await restored.Pending;
                Check(restored.Confirmed == 53, "recovered secondary display accepts targeted scrolling");
            }
        }

        static async Task CheckScanDuringAdjustment(Icon icon)
        {
            var main = Make(true);
            var previous = Make(true);
            var stale = (Fake)previous.Backlight;
            var current = Make(true);
            current.Level = current.Confirmed = ((Fake)current.Backlight).Value = 61;
            int scans = 0;
            using (var finish = new ManualResetEventSlim(false))
            using (var panel = new Panel(SilentSettings(), icon, delegate {
                int n = Interlocked.Increment(ref scans);
                finish.Wait(5000);
                return new List<Display> { n == 1 ? previous : current, Make(false) };
            }))
            {
                panel.Present(new[] { main, new Display { Device="2" } });
                panel.CheckDisplays();
                await WaitFor(() => Volatile.Read(ref scans) == 1, "secondary recovery started");
                SliderAt(panel, 0).Value = 61;
                await main.Pending;
                finish.Set();
                await WaitFor(() => stale.Disposed, "discard scan made stale by a completed slider adjustment");
                Check(main.Available && SliderAt(panel, 0).Value == 61, "active monitor keeps the new brightness");
                await WaitFor(() => SliderAt(panel, 1) != null, "recovery continues after slider activity");
                Check(scans == 2 && SliderAt(panel, 0).Value == 61 && ((Fake)current.Backlight).Writes == 0,
                    "reconnection does not write a cached level to a working monitor");
            }
        }

        static void CheckWheelInput()
        {
            byte[] raw = new byte[48];
            raw[29] = 4; // RI_MOUSE_WHEEL in x64 RAWINPUT
            BitConverter.GetBytes((short)-120).CopyTo(raw, 30);
            Check(TrayWheel.VerticalDelta(raw) == -120, "signed vertical wheel delta");
            raw[29] = 8;
            Check(TrayWheel.VerticalDelta(raw) == 0, "ignore horizontal scrolling");
            raw[29] = 4;
            raw[0] = 2;
            Check(TrayWheel.VerticalDelta(raw) == 0 && TrayWheel.VerticalDelta(new byte[31]) == 0,
                "ignore HID and truncated input");
            var wheel = new WheelGesture();
            Check(wheel.Add(30, false) == 0 && wheel.Add(60, false) == 0 && wheel.Add(30, false) == 1,
                "high-resolution deltas combine into one notch");
            Check(wheel.Add(-300, false) == -2 && wheel.Add(-60, false) == -1, "multi-notch scroll and remainder");
            Check(wheel.Add(-90, false) == 0 && wheel.Add(120, false) == 1, "reversal clears partial movement");
            Check(wheel.Add(80, false) == 0 && wheel.Add(40, true) == 0, "Shift starts a new fine adjustment");
            wheel.Reset();
            Check(wheel.Add(80, true) == 0, "leaving the icon discards a partial notch");
            var tray = TrayIconLocation.Host.Taskbar;
            var overflow = TrayIconLocation.Host.Overflow;
            var rect = new Rectangle(-55, 100, 32, 40);
            var point = new Point(-40, 120);
            Check(TrayIconLocation.Hit(tray, 0, rect, point, false, true) &&
                TrayIconLocation.Hit(tray, 0, rect, new Point(-24, 139), true),
                "identified icon accepts wheel without a mouse-move callback and across its full bounds");
            Check(!TrayIconLocation.Hit(tray, 0, rect, point, false),
                "ignore the shared overflow arrow even when Explorer reports S_OK");
            Check(!TrayIconLocation.Hit(tray, 0, rect, new Point(-23, 120), true) &&
                !TrayIconLocation.Hit(tray, 0, rect, new Point(-55, 140), true),
                "stale hover never authorizes an adjacent icon");
            Check(!TrayIconLocation.Hit(tray, 1, rect, point, true) &&
                !TrayIconLocation.Hit(tray, 0, Rectangle.Empty, point, false),
                "collapsed overflow arrow and empty icon bounds are ignored");
            Check(!TrayIconLocation.Hit(TrayIconLocation.Host.Other, 0, rect, point, true),
                "do not scroll through a covering window");
            Check(TrayIconLocation.Hit(overflow, 0, rect, point, false) &&
                TrayIconLocation.Hit(overflow, 1, Rectangle.Empty, point, true) &&
                !TrayIconLocation.Hit(overflow, 1, Rectangle.Empty, point, false),
                "open overflow uses the icon rectangle or an explicit Explorer hover");
            Check(!TrayIconLocation.Hit(tray, -1, Rectangle.Empty, point, false) &&
                TrayIconLocation.Hit(tray, -1, Rectangle.Empty, point, true),
                "unavailable shell geometry requires an explicit icon hover");
            using (var old = new StringReader("<Settings><Step>10</Step></Settings>"))
            {
                var settings = (Settings)new System.Xml.Serialization.XmlSerializer(typeof(Settings)).Deserialize(old);
                Check(settings.ScrollTray && settings.Step == 10, "enable wheel on upgrade without changing saved step");
            }
        }

        static async Task CheckScrollTargets(Icon icon)
        {
            var settings = SilentSettings();
            using (var panel = new Panel(settings, icon))
            using (var tray = new Forms.NotifyIcon())
            using (var menu = new TrayMenu(panel, tray))
            {
                tray.ContextMenuStrip = menu;
                using (var wheel = new TrayWheel(tray, panel))
                    Check(tray.Text.Contains("Scroll") && ((CheckBox)panel.Window.FindName("ScrollTray")).IsChecked == true,
                        "tray tooltip and scroll preference");
                var left = Make(false);
                var main = Make(true);
                panel.Present(new[] { main, left });
                panel.ScrollBrightness(2, false, new Point(-40, 120));
                await left.Pending;
                Check(left.Confirmed == 58 && main.Pending == null, "wheel uses event display and configured step");
                settings.Destination = Target.All;
                panel.ScrollBrightness(-1, true, Point.Empty);
                await Task.WhenAll(left.Pending, main.Pending);
                Check(main.Confirmed == 47 && left.Confirmed == 57 &&
                    ((TextBlock)panel.Window.FindName("LastKey")).Text == "Shift + Wheel down",
                    "precise scrolling on all displays and last input");
                settings.Destination = Target.Primary;
                panel.ScrollBrightness(15, false, Point.Empty);
                await main.Pending;
                Check(main.Confirmed == 100 && left.Confirmed == 57, "fast scroll stops at hardware maximum");
                settings.ScrollTray = false;
                var writes = ((Fake)main.Backlight).Writes;
                panel.ScrollBrightness(-1, false, Point.Empty);
                Check(main.Level == 100 && ((Fake)main.Backlight).Writes == writes,
                    "disabled tray scrolling does not write");
            }
        }

        static void CheckTrayChoices(Icon icon)
        {
            foreach (TrayIconStyle style in Enum.GetValues(typeof(TrayIconStyle)))
            using (var frame = TrayArtwork.CreateIcon(style, 16))
            using (var actual = new Bitmap(16, 16))
            using (var graphics = Graphics.FromImage(actual))
            {
                graphics.Clear(System.Drawing.Color.Black);
                graphics.DrawIcon(frame, new Rectangle(0, 0, 16, 16));
                int lit = 0;
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                        if (actual.GetPixel(x, y).R >= 140) lit++;
                Check(frame.Width == 16 && frame.Height == 16 && lit >= 30,
                    "legible 16 px Windows tray icon for " + style);
            }

            foreach (int size in new[] { 16, 20, 24, 32, 40, 48 })
            using (var image = TrayArtwork.Render(TrayIconStyle.Monitor, size))
            {
                int left = size, top = size, right = 0, bottom = 0;
                bool white = true;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var pixel = image.GetPixel(x, y);
                    if (pixel.A < 128) continue;
                    white &= pixel.R >= 250 && pixel.G >= 250 && pixel.B >= 250;
                    top = Math.Min(top, y);
                    left = Math.Min(left, x);
                    bottom = Math.Max(bottom, y);
                    right = Math.Max(right, x);
                }
                Check(white && right - left + 1 >= size * .90 && bottom - top + 1 >= size * .83 &&
                    top > 0 && top + bottom == size - 1 && left + right == size - 1 &&
                    image.GetPixel(size / 2, size / 2).A == 0, size + " px centered white monitor outline");
            }

            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "<Settings><Step>10</Step><ScrollTray>false</ScrollTray></Settings>");
                var settings = Settings.Load(path);
                using (var panel = new Panel(settings, icon))
                using (var tray = new Forms.NotifyIcon())
                using (var menu = new TrayMenu(panel, tray))
                {
                    var row = (StackPanel)panel.Window.FindName("TrayIcons");
                    var options = row.Children.OfType<RadioButton>().ToArray();
                    Check(options.Length == 4 && options[0].IsChecked == true && panel.IconStyle == TrayIconStyle.Monitor &&
                        options.All(option => ((System.Windows.Controls.Image)option.Content).Source != null &&
                            !string.IsNullOrEmpty(System.Windows.Automation.AutomationProperties.GetName(option))),
                        "existing settings get the outline and four named previews");
                    foreach (int i in new[] { 1, 2, 3, 0 })
                    {
                        var previous = tray.Icon;
                        var previousImage = menu.Items[0].Image;
                        options[i].IsChecked = true;
                        var saved = Settings.Load(path);
                        Check(options.Count(o => o.IsChecked == true) == 1 && saved.TrayIcon == (TrayIconStyle)i &&
                            panel.IconStyle == saved.TrayIcon && !saved.ScrollTray && saved.Step == 10 &&
                            tray.Icon != previous && tray.Icon.Handle != IntPtr.Zero && menu.Items[0].Image != previousImage,
                            "preview applies live and persists without changing wheel preferences: " + (TrayIconStyle)i);
                    }
                }
            }
            finally { File.Delete(path); }
        }

        static void CheckTray(Panel panel, Icon icon)
        {
            // Check the Windows executable's embedded icon, including small frames.
            foreach (int size in new[] { 16, 32, 64 })
            using (var frame = new Icon(icon, size, size))
            using (var decoded = frame.ToBitmap())
            using (var source = new Bitmap(Path.Combine("FreeDisplay", "Assets.xcassets",
                "AppIcon.appiconset", "icon_" + size + ".png")))
            {
                bool matches = decoded.Size == source.Size;
                for (int y = 0; matches && y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        var pixel = source.GetPixel(x, y);
                        if (pixel.A == 255 && pixel.ToArgb() != decoded.GetPixel(x, y).ToArgb()) matches = false;
                    }
                Check(matches, size + " px Windows icon matches opaque artwork");
            }
            using (var tray = new Forms.NotifyIcon())
            using (var menu = new TrayMenu(panel, tray))
            {
                var parents = menu.Items.OfType<Forms.ToolStripMenuItem>().Where(i => i.HasDropDownItems).ToArray();
                Check(parents.Length == 2, "tray menu contains display and step submenus");
                if (!Forms.SystemInformation.HighContrast)
                {
                    using (var bitmap = new Bitmap(260, 64))
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        foreach (var item in new[] { parents[0], parents[1].DropDownItems[0] })
                        {
                            item.Size = new System.Drawing.Size(230, 40);
                            var args = new Forms.ToolStripItemTextRenderEventArgs(graphics, item, item.Text,
                                new Rectangle(30, 3, 160, 17), System.Drawing.Color.White, item.Font, Forms.TextFormatFlags.Left);
                            menu.Renderer.DrawItemText(args);
                            Check(args.TextRectangle == new Rectangle(30, 0, 160, item.Height) &&
                                (args.TextFormat & Forms.TextFormatFlags.VerticalCenter) != 0,
                                "center padded menu text in " + item.Text);
                        }
                    }
                }
                Check(parents[0].DropDownItems.Cast<Forms.ToolStripItem>().Select(i => i.Text).SequenceEqual(Panel.Targets)
                    && parents[1].DropDownItems.Cast<Forms.ToolStripItem>().Select(i => i.Text).SequenceEqual(Panel.Steps),
                    "tray choices match Settings");
                Check(parents[0].DropDownItems[panel.TargetIndex].Text == "All displays" &&
                    parents[1].DropDownItems[panel.StepIndex].Text == Brightness.DefaultStep + "%",
                    "tray and panel agree on active options");
            }
        }

        // Explicit opt-in only. Deliver WM_HOTKEY to this test window, never
        // simulate keystrokes into the active program or change startup settings.
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        static async Task VerifyHardware()
        {
            var displays = MonitorService.Scan();
            Check(displays.Count == 1 && displays[0].Available, "one controllable monitor");
            var display = displays.Single();
            uint before = display.Confirmed;
            Console.WriteLine("{0} starts at {1}", display.Name, before);
            Check(display.Maximum == 100 && display.Minimum == 0 && before > 0 && before <= 100,
                "standard brightness range with room to adjust");
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FreeDisplay.ico"))
            using (var icon = new Icon(stream, 64, 64))
            using (var panel = new Panel(new Settings(), icon))
            {
                panel.Present(displays);
                var window = panel.Window;
                var hwnd = new System.Windows.Interop.WindowInteropHelper(window).Handle;
                var warning = ((TextBlock)window.FindName("Warnings")).Text;
                Check(warning == "", "all shortcut registrations and sign-in status " + warning);
                SavePreview((FrameworkElement)window.Content, "Panel", 400);
                // Registration order is F1, F2, Shift+F1, Shift+F2 then arrows.
                try
                {
                    foreach (var command in new[] { new[] { 3, 112, 4 }, new[] { 8, 38, 7 },
                        new[] { 7, 40, 7 }, new[] { 4, 113, 4 } })
                    {
                        SendMessage(hwnd, 0x312, (IntPtr)command[0], (IntPtr)((command[1] << 16) | command[2]));
                        Check(display.Pending != null, "WM_HOTKEY delivered to FreeDisplay");
                        await display.Pending;
                        uint expected = command[0] == 3 || command[0] == 7 ? before - 1 : before;
                        string label = ((TextBlock)window.FindName("LastKey")).Text;
                        Check(display.Error == null && display.Confirmed == expected,
                            label + " reported " + display.Confirmed + ", expected " + expected + " " + display.Error);
                    }
                    var hud = Application.Current.Windows.Cast<Window>().First(w => w.IsVisible);
                    SavePreview((FrameworkElement)hud.Content, "Hud", 316);
                    window.ShowActivated = false;
                    panel.Open();
                    ((Button)window.FindName("Options")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    await Task.Delay(150);
                    SavePreview((FrameworkElement)window.Content, "Preferences", 400);
                    window.Hide();
                }
                finally
                {
                    uint value = 0;
                    bool restored = false;
                    for (int i = 0; i < 4; i++)
                    {
                        Thread.Sleep(250);
                        if (!display.Backlight.Read(out value)) continue;
                        if (value == before) { restored = true; break; }
                        if (i < 3) display.Backlight.Write(before);
                    }
                    Check(restored, "restoration target " + before + ", final readback " + value);
                }
            }
        }

        static void SavePreview(FrameworkElement root, string name, int width)
        {
            root.Measure(new System.Windows.Size(width, double.PositiveInfinity));
            int height = (int)Math.Ceiling(root.DesiredSize.Height);
            root.Arrange(new Rect(0, 0, width, height));
            root.UpdateLayout();
            var bitmap = new RenderTargetBitmap(width*2, height*2, 192, 192, PixelFormats.Pbgra32);
            bitmap.Render(root);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bitmap));
            using (var file = File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name + ".png"))) png.Save(file);
        }
    }
}
