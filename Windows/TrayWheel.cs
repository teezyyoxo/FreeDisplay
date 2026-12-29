using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FreeDisplay
{
    // Explorer owns the taskbar. A NotifyIcon move is a fast path, not a
    // prerequisite: its callback may be missing, late or sent synchronously.
    internal sealed class TrayWheel : NativeWindow, IDisposable
    {
        const int WmInput = 0xff;
        const uint RidInput = 0x10000003;
        const uint InputSink = 0x100, Remove = 1;
        const int HeaderSize = 24; // RAWINPUTHEADER in this x64 build
        readonly byte[] packet = new byte[HeaderSize + 24]; // RAWMOUSE
        readonly NotifyIcon icon;
        readonly Panel panel;
        readonly Timer checkHover = new Timer { Interval = 80 };
        readonly TrayIconLocation location;
        readonly WheelGesture gesture = new WheelGesture();
        Point confirmedPoint;
        TrayIconLocation.Host confirmedHost;
        bool registered, unavailable;

        internal TrayWheel(NotifyIcon icon, Panel panel)
        {
            this.icon = icon;
            this.panel = panel;
            location = new TrayIconLocation(icon);
            // Keep mouse input separate from the panel's HID Consumer Control reports.
            CreateHandle(new CreateParams { Parent = new IntPtr(-3) }); // HWND_MESSAGE
            icon.MouseMove += Hover;
            icon.ContextMenuStrip.Opening += MenuOpening;
            panel.ScrollTrayChanged += Configure;
            checkHover.Tick += delegate { UpdateHover(); };
            Configure();
        }

        void Configure()
        {
            if (panel.ScrollTray) checkHover.Start();
            else
            {
                checkHover.Stop();
                Leave();
                panel.WheelUnavailable(false);
            }
            icon.Text = panel.ScrollTray ? "FreeDisplay · Scroll for brightness · Shift for 1%" : "FreeDisplay";
        }

        void MenuOpening(object sender, System.ComponentModel.CancelEventArgs args) { Leave(); }

        void Hover(object sender, MouseEventArgs args)
        {
            if (!panel.ScrollTray || icon.ContextMenuStrip.Visible) return;
            confirmedPoint = Cursor.Position;
            confirmedHost = location.At(confirmedPoint);
            if (!registered) UpdateHover();
        }

        void UpdateHover()
        {
            if (!OverIcon(Cursor.Position)) { Leave(false); return; }
            if (registered || unavailable) return;
            registered = Register(Handle);
            unavailable = !registered;
            panel.WheelUnavailable(unavailable);
        }

        bool OverIcon(Point point)
        {
            if (!panel.ScrollTray || !icon.Visible || icon.ContextMenuStrip.Visible)
            {
                location.ClearCandidate();
                return false;
            }
            var host = location.At(point);
            if (host == TrayIconLocation.Host.Other) { location.ClearCandidate(); return false; }
            Rectangle bounds;
            int result = location.Bounds(out bounds);
            bool inside = result == 0 && bounds.Contains(point);
            bool confirmed = host == confirmedHost &&
                (point == confirmedPoint || (inside && bounds.Contains(confirmedPoint)));
            bool identify = host == TrayIconLocation.Host.Taskbar && inside && !confirmed;
            if (!identify) location.ClearCandidate();
            return TrayIconLocation.Hit(host, result, bounds, point, confirmed,
                identify && location.Identified(bounds, icon.Text));
        }

        void Leave(bool clearCandidate = true)
        {
            if (clearCandidate) location.ClearCandidate();
            if (registered) Register(IntPtr.Zero);
            registered = unavailable = false;
            confirmedHost = TrayIconLocation.Host.Other;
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
                        // Recheck the live rectangle for every wheel event. The
                        // pointer can move inside the icon between messages.
                        var position = Cursor.Position;
                        if (OverIcon(position))
                        {
                            bool fine = (Control.ModifierKeys & Keys.Shift) != 0;
                            int steps = gesture.Add(delta, fine);
                            if (steps != 0) panel.ScrollBrightness(steps, fine, position);
                        }
                        else Leave();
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
            checkHover.Stop();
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
    }

    internal sealed class WheelGesture
    {
        const int Notch = 120;
        int remainder;
        bool precise;

        internal int Add(int delta, bool fine)
        {
            if (precise != fine || Math.Sign(delta) != Math.Sign(remainder)) Reset();
            precise = fine;
            remainder += delta;
            int steps = remainder / Notch;
            remainder %= Notch;
            return steps;
        }

        internal void Reset() { remainder = 0; }
    }
}
