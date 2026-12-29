using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace FreeDisplay
{
    internal static class Views
    {
        internal static T Load<T>(string name) where T : FrameworkElement
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name + ".xaml"))
                return (T)XamlReader.Load(stream);
        }

        internal static void Text(TextBlock label, string text)
        {
            label.Text = text;
            label.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
        }

        internal static Border Card(Display display)
        {
            var card = Load<Border>("DisplayCard");
            var level = (Slider)card.FindName("Level");
            var percent = (TextBlock)card.FindName("Percent");
            var error = (TextBlock)card.FindName("Error");
            var model = (TextBlock)card.FindName("Model");
            model.Text = display.Name;
            model.ToolTip = display.Name;
            ((TextBlock)card.FindName("Details")).Text = (display.Primary ? "Primary" : "Extended") +
                "  ·  " + display.Bounds.Width + " × " + display.Bounds.Height +
                (display.Available ? "  ·  " + display.Method : "");
            if (!display.Available)
            {
                ((DockPanel)card.FindName("Controls")).Visibility = Visibility.Collapsed;
                Text(error, "No brightness response. Retrying automatically. Check DDC/CI if this persists.");
                return card;
            }
            AutomationProperties.SetName(level, display.Name + " brightness");
            bool syncing = false;
            Action update = delegate
            {
                syncing = true;
                level.Value = Math.Round(display.Level, MidpointRounding.AwayFromZero);
                percent.Text = Brightness.Percent(display.Level);
                Text(error, display.Error);
                syncing = false;
            };
            update();
            display.Changed += d =>
            {
                update();
                if (!d.Available)
                {
                    ((DockPanel)card.FindName("Controls")).Visibility = Visibility.Collapsed;
                    percent.Visibility = Visibility.Collapsed;
                }
            };
            level.ValueChanged += (sender, args) => { if (!syncing) display.Set(args.NewValue); };
            return card;
        }

        internal static void Choose(Button anchor, string[] labels, int selected, Action<int> picked)
        {
            var menu = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Bottom };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                var item = new MenuItem { Header = labels[i], IsChecked = i == selected, Padding = new Thickness(8,5,12,5) };
                item.Click += delegate { picked(index); };
                menu.Items.Add(item);
            }
            menu.IsOpen = true;
        }

        // Screen bounds use physical pixels. WPF sizes are device-independent.
        internal static void Position(Window window, System.Drawing.Rectangle area, bool center)
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;
            var scale = HwndSource.FromHwnd(hwnd).CompositionTarget.TransformToDevice;
            int width = (int)Math.Ceiling(window.ActualWidth * scale.M11);
            int height = (int)Math.Ceiling(window.ActualHeight * scale.M22);
            int inset = (int)Math.Round((center ? 48 : 12) * scale.M22);
            int x = center ? area.Left + (area.Width - width) / 2 : area.Right - width - inset;
            SetWindowPos(hwnd, IntPtr.Zero, Math.Max(area.Left, x), Math.Max(area.Top, area.Bottom - height - inset),
                0, 0, 0x15); // NOSIZE | NOZORDER | NOACTIVATE
        }

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);
    }

    internal sealed class Hud
    {
        internal readonly Window Window = Views.Load<Window>("Hud");
        readonly DispatcherTimer timeout = new DispatcherTimer();
        readonly UniformGrid meter;
        readonly Brush on = new SolidColorBrush(Color.FromRgb(255, 178, 97));
        readonly Brush off = new SolidColorBrush(Color.FromRgb(69, 82, 105));

        internal Hud()
        {
            meter = (UniformGrid)Window.FindName("Meter");
            for (int i = 0; i < Brightness.Segments; i++)
                meter.Children.Add(new Border { CornerRadius = new CornerRadius(2), Margin = new Thickness(1,0,1,0) });
            timeout.Tick += delegate { Hide(); };
            Window.SourceInitialized += delegate
            {
                var handle = new WindowInteropHelper(Window).Handle;
                SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x08000020); // NOACTIVATE | TRANSPARENT
            };
        }

        internal void Show(Display display, string message)
        {
            ((TextBlock)Window.FindName("Name")).Text = display == null ? "FreeDisplay" : display.Name;
            ((TextBlock)Window.FindName("Percent")).Text = display == null ? "" : Brightness.Percent(display.Level);
            ((TextBlock)Window.FindName("Subtitle")).Text = message ?? "Hardware brightness";
            meter.Visibility = display == null ? Visibility.Collapsed : Visibility.Visible;
            if (display != null)
                for (int i = 0; i < meter.Children.Count; i++)
                {
                    double fill = Math.Max(0, Math.Min(1, display.Level / Brightness.DefaultStep - i));
                    ((Border)meter.Children[i]).Background = fill == 1 ? on : fill == 0 ? off :
                        new LinearGradientBrush(new GradientStopCollection {
                            new GradientStop(((SolidColorBrush)on).Color, fill),
                            new GradientStop(((SolidColorBrush)off).Color, fill) }, 0);
                }
            var screen = Forms.Screen.FromPoint(display == null ? Forms.Cursor.Position : display.Bounds.Location);
            Window.Show();
            Window.UpdateLayout();
            Views.Position(Window, screen.WorkingArea, true);
            timeout.Stop();
            timeout.Interval = TimeSpan.FromMilliseconds(message == null ? 1200 : 2400);
            timeout.Start();
        }

        internal void Hide() { timeout.Stop(); Window.Hide(); }
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd, int index, int style);
    }
}
