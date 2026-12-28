using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace FreeDisplay
{
    // Keep the exact physical handle that answered the query. A device name, model,
    // or array index is not sufficient to find the same monitor after a hotplug.
    internal sealed class MonitorService : IBacklight
    {
        const byte Luminance = 0x10;
        readonly MonitorHandle handle;
        bool useVcp;
        uint minimum, maximum;

        MonitorService(IntPtr physical)
        {
            handle = new MonitorHandle(physical);
        }

        sealed class MonitorHandle : SafeHandleZeroOrMinusOneIsInvalid
        {
            internal MonitorHandle(IntPtr value) : base(true) { SetHandle(value); }
            protected override bool ReleaseHandle() { return DestroyPhysicalMonitor(handle); }
        }

        public void Dispose() { handle.Dispose(); }

        bool Query(out uint min, out uint value, out uint max)
        {
            min = 0;
            bool ok = useVcp
                ? GetVCPFeatureAndVCPFeatureReply(handle, Luminance, IntPtr.Zero, out value, out max)
                : GetMonitorBrightness(handle, out min, out value, out max);
            return ok && min < max && max <= ushort.MaxValue && min <= value && value <= max;
        }

        bool Connect(Display display)
        {
            uint value;
            if (!Query(out minimum, out value, out maximum))
            {
                useVcp = true;
                if (!Query(out minimum, out value, out maximum))
                {
                    // A panel coming out of sleep, or another DDC client using
                    // the bus, can briefly cause both reads to time out.
                    Thread.Sleep(300);
                    useVcp = false;
                    if (!Query(out minimum, out value, out maximum)) return false;
                }
            }
            display.Minimum = minimum;
            display.Maximum = maximum;
            display.Confirmed = value;
            display.Level = Brightness.FromRaw(value, minimum, maximum);
            display.Method = useVcp ? "VCP 0x10" : "DDC/CI";
            display.Backlight = this;
            return true;
        }

        public bool Read(out uint value)
        {
            uint min, max;
            return Query(out min, out value, out max) && min == minimum && max == maximum;
        }

        public bool Write(uint value)
        {
            if (value < minimum || value > maximum) return false;
            return useVcp ? SetVCPFeature(handle, Luminance, value) : SetMonitorBrightness(handle, value);
        }

        internal static List<Display> Scan()
        {
            var result = new List<Display>();
            var monitors = new List<IntPtr>();
            if (!EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr h, IntPtr dc, IntPtr r, IntPtr data)
            {
                monitors.Add(h);
                return true;
            }, IntPtr.Zero)) throw new Win32Exception();

            try
            {
                foreach (var monitor in monitors)
                {
                    var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
                    if (!GetMonitorInfo(monitor, ref info)) continue;
                    uint count;
                    if (!GetNumberOfPhysicalMonitorsFromHMONITOR(monitor, out count)) count = 0;
                    var physical = new Physical[count];
                    if (count == 0 || !GetPhysicalMonitorsFromHMONITOR(monitor, count, physical))
                    {
                        result.Add(Describe(info, null));
                        continue;
                    }
                    try
                    {
                        for (int i = 0; i < physical.Length; i++)
                        {
                            var display = Describe(info, count == 1
                                ? FriendlyName(info.Device) ?? physical[i].Description
                                : physical[i].Description);
                            result.Add(display);
                            var service = new MonitorService(physical[i].Handle);
                            physical[i].Handle = IntPtr.Zero;
                            if (!service.Connect(display)) service.Dispose();
                        }
                    }
                    finally
                    {
                        foreach (var p in physical)
                            if (p.Handle != IntPtr.Zero) DestroyPhysicalMonitor(p.Handle);
                    }
                }
                for (int i = 0; i < result.Count; i++)
                    if (result.Count > 1) result[i].Name = (i + 1) + "  ·  " + result[i].Name;
                return result;
            }
            catch
            {
                foreach (var display in result) display.Dispose();
                throw;
            }
        }

        // Windows often labels everything "Generic PnP Monitor". Only use the
        // EDID for presentation, and only for an unambiguous single endpoint.
        static string FriendlyName(string device)
        {
            var child = new ChildDevice { Size = Marshal.SizeOf(typeof(ChildDevice)) };
            string id = null;
            for (int i = 0; EnumDisplayDevices(device, i, ref child, 1); i++)
            {
                if ((child.Flags & 1) == 0) continue;
                if (id != null) return null;
                id = child.Id;
            }
            if (id == null) return null;
            var parts = id.Split('#');
            if (parts.Length != 4 || !parts[0].Equals(@"\\?\DISPLAY", StringComparison.OrdinalIgnoreCase))
                return null;
            try
            {
                string path = @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Enum\DISPLAY\" +
                    parts[1] + @"\" + parts[2] + @"\Device Parameters";
                var data = Registry.GetValue(path, "EDID", null) as byte[];
                if (data != null && data.Length >= 128)
                    for (int i = 54; i <= 108; i += 18)
                        if (data[i] == 0 && data[i+1] == 0 && data[i+3] == 0xfc)
                            return Encoding.ASCII.GetString(data, i + 5, 13).Trim('\0', ' ', '\n', '\r');
            }
            catch (System.Security.SecurityException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.IO.IOException) { }
            return null;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct ChildDevice
        {
            public int Size;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
            public int Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Key;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool EnumDisplayDevices(string device, int index, ref ChildDevice child, int flags);

        static Display Describe(MonitorInfo info, string description)
        {
            return new Display {
                Name = string.IsNullOrWhiteSpace(description) ? info.Device.Replace(@"\\.\DISPLAY", "Display ") : description.Trim(),
                Device = info.Device,
                Primary = (info.Flags & 1) != 0,
                Bounds = Rectangle.FromLTRB(info.Left, info.Top, info.Right, info.Bottom)
            };
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct MonitorInfo
        {
            public int Size, Left, Top, Right, Bottom, WorkLeft, WorkTop, WorkRight, WorkBottom, Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
        struct Physical
        {
            public IntPtr Handle;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        }

        delegate bool MonitorCallback(IntPtr monitor, IntPtr dc, IntPtr rect, IntPtr data);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorCallback callback, IntPtr data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("dxva2.dll")]
        static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor, out uint count);
        [DllImport("dxva2.dll")]
        static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr monitor, uint count, [Out] Physical[] physical);
        [DllImport("dxva2.dll")]
        static extern bool DestroyPhysicalMonitor(IntPtr handle);
        [DllImport("dxva2.dll")]
        static extern bool GetMonitorBrightness(MonitorHandle handle, out uint min, out uint current, out uint max);
        [DllImport("dxva2.dll")]
        static extern bool SetMonitorBrightness(MonitorHandle handle, uint value);
        [DllImport("dxva2.dll")]
        static extern bool GetVCPFeatureAndVCPFeatureReply(MonitorHandle handle, byte code, IntPtr type, out uint current, out uint max);
        [DllImport("dxva2.dll")]
        static extern bool SetVCPFeature(MonitorHandle handle, byte code, uint value);
    }
}
