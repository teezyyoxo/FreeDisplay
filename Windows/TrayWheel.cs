using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FreeDisplay
{
    // NotifyIcon reports MouseMove, but Explorer owns the wheel messages. Only
    // subscribe to raw mouse input while hovering this specific notification
    // icon. In particular, its collapsed overflow arrow is not a hover.
    internal sealed class TrayWheel : NativeWindow, IDisposable
    {
        const int WmInput = 0xff;
        const uint RidInput = 0x10000003;
        const uint InputSink = 0x100, Remove = 1;
        const int HeaderSize = 24; // RAWINPUTHEADER in this x64 build
        readonly byte[] packet = new byte[HeaderSize + 24]; // RAWMOUSE
        readonly NotifyIcon icon;
        readonly Panel panel;
        readonly Timer checkHover = new Timer { Interval = 100 };
        readonly WheelGesture gesture = new WheelGesture();
        Point position;
        IntPtr hoverWindow;
        bool registered;

        internal TrayWheel(NotifyIcon icon, Panel panel)
        {
            this.icon = icon;
            this.panel = panel;
            // Keep mouse input separate from the panel's HID Consumer Control reports.
            CreateHandle(new CreateParams { Parent = new IntPtr(-3) }); // HWND_MESSAGE
            icon.MouseMove += Hover;
            icon.ContextMenuStrip.Opening += MenuOpening;
            panel.ScrollTrayChanged += Configure;
            checkHover.Tick += delegate { if (!StillHovering()) Leave(); };
            Configure();
        }

        void Configure()
        {
            if (!panel.ScrollTray)
            {
                Leave();
                panel.WheelUnavailable(false);
            }
            icon.Text = panel.ScrollTray ? "FreeDisplay · Scroll for brightness · Shift for 1%" : "FreeDisplay";
        }

        void MenuOpening(object sender, System.ComponentModel.CancelEventArgs args) { Leave(); }

        void Hover(object sender, MouseEventArgs args)
        {
            if (!panel.ScrollTray || icon.ContextMenuStrip.Visible) return;
            // A new notification from Explorer confirms the new point belongs
            // to FreeDisplay, including when the hidden-icons flyout is open.
            // Use the position when the shell queued the event. A delayed
            // notification must not arm a neighbouring icon under the cursor.
            int packed = GetMessagePos();
            var point = new Point((short)packed, (short)(packed >> 16));
            if (Cursor.Position != point) return;
            position = point;
            hoverWindow = WindowFromPoint(position);
            if (hoverWindow == IntPtr.Zero) return;
            if (registered)
            {
                bool fine;
                int steps = gesture.Confirm(position, Environment.TickCount, out fine);
                if (steps != 0) panel.ScrollBrightness(steps, fine, position);
                return;
            }
            if (checkHover.Enabled) return;
            registered = Register(Handle);
            panel.WheelUnavailable(!registered);
            checkHover.Start();
        }

        bool StillHovering()
        {
            return panel.ScrollTray && icon.Visible && !icon.ContextMenuStrip.Visible &&
                IsCurrent(position, hoverWindow, Cursor.Position, WindowFromPoint(position));
        }

        internal static bool IsCurrent(Point hover, IntPtr window, Point cursor, IntPtr currentWindow)
        {
            return window != IntPtr.Zero && hover == cursor && window == currentWindow;
        }

        void Leave()
        {
            checkHover.Stop();
            if (registered) Register(IntPtr.Zero);
            registered = false;
            gesture.Reset();
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == WmInput && registered)
            {
                uint size = (uint)packet.Length;
                if (GetRawInputData(message.LParam, RidInput, packet, ref size, HeaderSize) == packet.Length)
                {
                    int delta = VerticalDelta(packet);
                    if (delta != 0)
                    {
                        bool fine = (Control.ModifierKeys & Keys.Shift) != 0;
                        if (StillHovering())
                        {
                            int steps = gesture.Add(delta, fine);
                            if (steps != 0) panel.ScrollBrightness(steps, fine, position);
                        }
                        else
                        {
                            // WM_INPUT can precede the shell's MouseMove. Only
                            // use this tick if Explorer confirms the new point.
                            var cursor = Cursor.Position;
                            if (cursor != position && WindowFromPoint(cursor) == hoverWindow)
                                gesture.Defer(cursor, delta, fine, Environment.TickCount);
                            else Leave();
                        }
                    }
                }
            }
            base.WndProc(ref message);
        }

        internal static int VerticalDelta(byte[] input)
        {
            const ushort Vertical = 0x0400; // RI_MOUSE_WHEEL
            if (input.Length < HeaderSize + 24 || BitConverter.ToUInt32(input, 0) != 0 ||
                (BitConverter.ToUInt16(input, HeaderSize + 4) & Vertical) == 0) return 0;
            return BitConverter.ToInt16(input, HeaderSize + 6);
        }

        static bool Register(IntPtr target)
        {
            var device = new Device { UsagePage = 1, Usage = 2, Target = target,
                Flags = target == IntPtr.Zero ? Remove : InputSink };
            return RegisterRawInputDevices(ref device, 1, Marshal.SizeOf(device));
        }

        public void Dispose()
        {
            icon.MouseMove -= Hover;
            icon.ContextMenuStrip.Opening -= MenuOpening;
            panel.ScrollTrayChanged -= Configure;
            Leave();
            checkHover.Dispose();
            DestroyHandle();
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Device
        {
            public ushort UsagePage, Usage;
            public uint Flags;
            public IntPtr Target;
        }

        [DllImport("user32.dll")]
        static extern bool RegisterRawInputDevices(ref Device device, int count, int size);
        [DllImport("user32.dll")]
        static extern uint GetRawInputData(IntPtr input, uint command, [Out] byte[] data, ref uint size, int header);
        [DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll")]
        static extern int GetMessagePos();
    }

    internal sealed class WheelGesture
    {
        const int Notch = 120;
        int remainder, deferred, recorded;
        bool precise, deferredFine;
        Point pendingPoint;

        internal void Defer(Point point, int delta, bool fine, int now)
        {
            if (pendingPoint != point || deferredFine != fine || unchecked((uint)(now - recorded)) > 100)
                deferred = 0;
            pendingPoint = point;
            deferredFine = fine;
            recorded = now;
            deferred += delta;
        }

        internal int Confirm(Point point, int now, out bool fine)
        {
            fine = deferredFine;
            int delta = deferred;
            deferred = 0;
            return delta != 0 && pendingPoint == point && unchecked((uint)(now - recorded)) <= 100
                ? Add(delta, fine) : 0;
        }

        internal int Add(int delta, bool fine)
        {
            if (precise != fine || Math.Sign(delta) != Math.Sign(remainder)) Reset();
            precise = fine;
            remainder += delta;
            int steps = remainder / Notch;
            remainder %= Notch;
            return steps;
        }

        internal void Reset() { remainder = deferred = 0; }
    }
}
