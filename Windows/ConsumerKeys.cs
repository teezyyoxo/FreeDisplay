using System;
using System.Runtime.InteropServices;

namespace FreeDisplay
{
    // Some function rows emit HID Consumer Control reports instead of F-keys.
    // Restrict subscriptions to media controls and vendor HID collections.
    // No keyboard hook or registration for typing.
    internal static class ConsumerKeys
    {
        const ushort Consumer = 0x0c;
        const uint Input = 0x10000003, PreparsedData = 0x20000005, DeviceInfo = 0x2000000b;
        const int Success = 0x00110000; // HIDP_STATUS_SUCCESS

        [StructLayout(LayoutKind.Sequential)]
        struct Device
        {
            public ushort Page, Usage;
            public uint Flags;
            public IntPtr Window;
        }

        internal static bool Register(IntPtr window, ushort page = Consumer, ushort usage = 1)
        {
            var device = new Device { Page = page, Usage = usage, Window = window,
                Flags = (window == IntPtr.Zero ? 1u : 0x100u) | (usage == 0 ? 0x20u : 0u) }; // REMOVE or INPUTSINK [+ PAGEONLY]
            return RegisterRawInputDevices(ref device, 1, Marshal.SizeOf(device));
        }

        internal static bool RegisterApple(IntPtr window)
        {
            bool keyboard = Register(window, SunKeys.AppleKeyboard, 0);
            bool topCase = Register(window, SunKeys.AppleTopCase, 0);
            if (window != IntPtr.Zero && (!keyboard || !topCase))
            {
                if (keyboard) Register(IntPtr.Zero, SunKeys.AppleKeyboard, 0);
                if (topCase) Register(IntPtr.Zero, SunKeys.AppleTopCase, 0);
            }
            return keyboard && topCase;
        }

        internal static int Direction(ushort usage)
        {
            return usage == 0x6f ? 1 : usage == 0x70 ? -1 : 0;
        }

        internal static void Process(IntPtr input, SunKeys sun, bool media, bool logitech, bool apple,
            Action<int, BrightnessSource> adjust)
        {
            int header = 8 + 2 * IntPtr.Size;
            uint size = 0;
            if (GetRawInputData(input, Input, null, ref size, header) != 0 ||
                size < header + 8 || size > 65536) return;
            byte[] data = new byte[size];
            if (GetRawInputData(input, Input, data, ref size, header) != data.Length ||
                BitConverter.ToUInt32(data, 0) != 2) return; // RIM_TYPEHID
            var device = IntPtr.Size == 8 ? new IntPtr(BitConverter.ToInt64(data, 8))
                                         : new IntPtr(BitConverter.ToInt32(data, 8));
            int bytes = BitConverter.ToInt32(data, header);
            int count = BitConverter.ToInt32(data, header + 4);
            if (bytes <= 0 || count <= 0 || count > (data.Length - header - 8) / bytes) return;
            var info = new byte[32]; // RID_DEVICE_INFO with cbSize initialized
            uint infoSize = info[0] = 32;
            bool known = GetRawInputDeviceInfo(device, DeviceInfo, info, ref infoSize) == info.Length;
            int vendor = known ? BitConverter.ToInt32(info, 8) : 0;
            ushort page = known ? BitConverter.ToUInt16(info, 20) : Consumer;
            ushort usage = known ? BitConverter.ToUInt16(info, 22) : (ushort)1;
            if (page == SunKeys.LogitechPage)
            {
                if (!logitech || vendor != SunKeys.Logitech || usage != 2 || bytes != 20) return;
                for (int i = 0; i < count; i++)
                {
                    int direction = sun.LogitechDirection(device, vendor, page, usage, data,
                        header + 8 + i * bytes, bytes, Environment.TickCount);
                    if (direction != 0) adjust(direction, BrightnessSource.Logitech);
                }
                return;
            }
            bool standard = media && page == Consumer && usage == 1;
            bool vendorApple = apple && vendor == SunKeys.Apple &&
                (page == SunKeys.AppleKeyboard || page == SunKeys.AppleTopCase || page == Consumer);
            if (!standard && !vendorApple) return;
            uint length = 0;
            if (GetRawInputDeviceInfo(device, PreparsedData, null, ref length) != 0 ||
                length == 0 || length > 1048576) return;
            byte[] descriptor = new byte[length];
            if (GetRawInputDeviceInfo(device, PreparsedData, descriptor, ref length) != descriptor.Length) return;
            byte[] report = new byte[bytes];
            ushort[] usages = new ushort[64];
            for (int i = 0; i < count; i++)
            {
                Buffer.BlockCopy(data, header + 8 + i * bytes, report, 0, bytes);
                int direction = standard ? ReadDirection(Consumer, vendor, usages, descriptor, report) : 0;
                if (direction != 0) adjust(direction, BrightnessSource.Media);
                else if (vendorApple)
                {
                    direction = ReadDirection(SunKeys.AppleKeyboard, vendor, usages, descriptor, report);
                    if (direction == 0) direction = ReadDirection(SunKeys.AppleTopCase, vendor, usages, descriptor, report);
                    if (direction != 0) adjust(direction, BrightnessSource.Apple);
                }
            }
        }

        static int ReadDirection(ushort page, int vendor, ushort[] usages, byte[] descriptor, byte[] report)
        {
            uint used = (uint)usages.Length;
            if (HidP_GetUsages(0, page, 0, usages, ref used, descriptor, report, report.Length) != Success) return 0;
            for (int j = 0; j < used; j++)
            {
                int direction = page == Consumer ? Direction(usages[j]) : SunKeys.AppleDirection(vendor, page, usages[j]);
                if (direction != 0) return direction;
            }
            return 0;
        }

        [DllImport("user32.dll")]
        static extern bool RegisterRawInputDevices(ref Device device, int count, int size);
        [DllImport("user32.dll")]
        static extern uint GetRawInputData(IntPtr input, uint command, [Out] byte[] data, ref uint size, int header);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, [In, Out] byte[] data, ref uint size);
        [DllImport("hid.dll")]
        static extern int HidP_GetUsages(int type, ushort page, ushort collection, [Out] ushort[] usages,
            ref uint count, byte[] descriptor, byte[] report, int bytes);
    }
}
