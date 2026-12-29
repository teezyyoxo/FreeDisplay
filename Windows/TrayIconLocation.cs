using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;

namespace FreeDisplay
{
    // Explorer reports the screen rectangle for an icon identified by its
    // callback window and ID. The .NET Framework NotifyIcon API hides both.
    internal sealed class TrayIconLocation
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        readonly NativeWindow window;
        readonly int id;
        readonly StringBuilder name = new StringBuilder(128);
        Rectangle candidate;
        Task<bool> identification;

        internal TrayIconLocation(NotifyIcon icon)
        {
            var type = typeof(NotifyIcon);
            var windowField = type.GetField("window", Private);
            var idField = type.GetField("id", Private);
            if (windowField == null || idField == null || idField.FieldType != typeof(int)) return;
            try
            {
                window = windowField.GetValue(icon) as NativeWindow;
                id = (int)idField.GetValue(icon);
            }
            catch (MemberAccessException) { }
        }

        internal int Bounds(out Rectangle bounds)
        {
            bounds = Rectangle.Empty;
            if (window == null || window.Handle == IntPtr.Zero) return -1;
            var key = new Identifier { Size = Marshal.SizeOf(typeof(Identifier)), Window = window.Handle, Id = id };
            Rect box;
            int result = Shell_NotifyIconGetRect(ref key, out box);
            if (result >= 0) bounds = Rectangle.FromLTRB(box.Left, box.Top, box.Right, box.Bottom);
            return result;
        }

        internal enum Host { Other, Taskbar, Overflow }

        internal Host At(Point point)
        {
            var root = GetAncestor(WindowFromPoint(point), 2); // GA_ROOT, including XAML child windows
            if (root == IntPtr.Zero || GetClassName(root, name, name.Capacity) == 0) return Host.Other;
            switch (name.ToString())
            {
                case "Shell_TrayWnd":
                case "Shell_SecondaryTrayWnd":
                    return Host.Taskbar;
                case "NotifyIconOverflowWindow":
                case "TopLevelWindowForOverflowXamlIsland":
                    return Host.Overflow;
                default:
                    return Host.Other;
            }
        }

        // Windows 11 can return S_OK and the same chevron rectangle for every
        // hidden icon. Without an Explorer hover, verify the button's name once
        // per visit. Keep the cross-process accessibility call off the UI thread.
        internal bool Identified(Rectangle bounds, string tooltip)
        {
            if (candidate != bounds)
            {
                if (identification != null && !identification.IsCompleted) return false;
                candidate = bounds;
                identification = Task.Run(() => MatchesButton(bounds, tooltip));
            }
            return identification != null && identification.Status == TaskStatus.RanToCompletion && identification.Result;
        }

        internal void ClearCandidate() { candidate = Rectangle.Empty; }

        static bool MatchesButton(Rectangle bounds, string tooltip)
        {
            try
            {
                var center = new System.Windows.Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
                var button = AutomationElement.FromPoint(center);
                if (button == null) return false;
                string label = button.Current.Name;
                return label == "FreeDisplay" || label == tooltip;
            }
            catch (ElementNotAvailableException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (COMException) { return false; }
        }

        internal static bool Hit(Host host, int result, Rectangle bounds, Point cursor, bool confirmed, bool identified = false)
        {
            if (host == Host.Other) return false;
            if (result == 0 && bounds.Contains(cursor))
                return host == Host.Overflow || confirmed || identified;
            if (host == Host.Overflow) return confirmed;
            return result < 0 && confirmed;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Identifier
        {
            public int Size;
            public IntPtr Window;
            public int Id;
            public Guid Guid;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Rect { public int Left, Top, Right, Bottom; }

        [DllImport("shell32.dll", ExactSpelling=true)]
        static extern int Shell_NotifyIconGetRect(ref Identifier key, out Rect bounds);
        [DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll")]
        static extern IntPtr GetAncestor(IntPtr window, uint flags);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)]
        static extern int GetClassName(IntPtr window, StringBuilder name, int count);
    }
}
