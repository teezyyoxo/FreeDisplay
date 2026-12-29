using System;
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
    internal static class Tests
    {
        static int passed;
        static int result;

        sealed class Fake : IBacklight
        {
            public uint Value = 48;
            public bool Reject, Disposed;
            public int Writes;
            public bool Write(uint value)
            {
                Thread.Sleep(15);
                Writes++;
                if (!Reject) Value = value;
                return !Reject;
            }
            public bool Read(out uint value) { value = Value; return true; }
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
            using (var panel = new Panel(new Settings { FunctionKeys=false, ArrowKeys=false, MediaKeys=false,
                ShowHud=false, Destination=Target.All }, icon))
            {
                var display = Make(true);
                panel.Present(new[] { display });
                CheckTray(panel, icon);
                var root = (FrameworkElement)panel.Window.Content;
                var options = (Button)panel.Window.FindName("Options");
                ((StackPanel)panel.Window.FindName("Preferences")).Visibility = Visibility.Visible;
                SavePreview(root, "Settings", 400);
                var cards = (StackPanel)panel.Window.FindName("Cards");
                var card = (Border)cards.Children[0];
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
            var point = new Point(-40, 120);
            var window = (IntPtr)3;
            bool fine;
            wheel.Reset();
            wheel.Defer(point, 120, true, 300);
            wheel.Defer(point, 120, true, 301);
            Check(wheel.Confirm(point, 310, out fine) == 2 && fine && wheel.Confirm(point, 312, out fine) == 0,
                "motion followed by hover applies queued notches exactly once");
            wheel.Defer(point, -120, false, 400);
            Check(wheel.Confirm(Point.Empty, 402, out fine) == 0, "never apply queued input from a neighbouring icon");
            wheel.Defer(point, -120, false, 500);
            Check(wheel.Confirm(point, 602, out fine) == 0, "drop late hover confirmations");
            Check(TrayWheel.IsCurrent(point, window, point, window) &&
                !TrayWheel.IsCurrent(point, window, new Point(-41, 120), window) &&
                !TrayWheel.IsCurrent(point, window, point, (IntPtr)7) &&
                !TrayWheel.IsCurrent(point, IntPtr.Zero, point, IntPtr.Zero),
                "ignore motion to a neighbour, covered icon and closed flyout");
            using (var old = new StringReader("<Settings><Step>10</Step></Settings>"))
            {
                var settings = (Settings)new System.Xml.Serialization.XmlSerializer(typeof(Settings)).Deserialize(old);
                Check(settings.ScrollTray && settings.Step == 10, "enable wheel on upgrade without changing saved step");
            }
        }

        static async Task CheckScrollTargets(Icon icon)
        {
            var settings = new Settings { FunctionKeys=false, ArrowKeys=false, MediaKeys=false, ShowHud=false, Step=5 };
            using (var panel = new Panel(settings, icon))
            using (var menu = new TrayMenu(panel, icon))
            using (var tray = new Forms.NotifyIcon { ContextMenuStrip = menu })
            using (var wheel = new TrayWheel(tray, panel))
            {
                var left = Make(false);
                var main = Make(true);
                panel.Present(new[] { main, left });
                Check(tray.Text.Contains("Scroll") && ((CheckBox)panel.Window.FindName("ScrollTray")).IsChecked == true,
                    "tray tooltip and scroll preference");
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

        static void CheckTray(Panel panel, Icon icon)
        {
            // Check the GDI+ path used by the menu, including small icon frames.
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
            using (var menu = new TrayMenu(panel, icon))
            {
                var parents = menu.Items.OfType<Forms.ToolStripMenuItem>().Where(i => i.HasDropDownItems).ToArray();
                Check(parents.Length == 2, "tray menu contains display and step submenus");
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
