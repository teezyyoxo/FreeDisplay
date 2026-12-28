using System;
using System.Runtime.InteropServices;

namespace FreeDisplay
{
    // Some function rows emit HID Consumer Control reports instead of F-keys.
    // Subscribe only to page 0x0C / usage 1. No keyboard hook or text input.
    internal static class ConsumerKeys
    {
        const ushort Consumer = 0x0c;
        const uint Input = 0x10000003, PreparsedData = 0x20000005;
        const int Success = 0x00110000; // HIDP_STATUS_SUCCESS

        [StructLayout(LayoutKind.Sequential)]
        struct Device
        {
            public ushort Page, Usage;
            public uint Flags;
            public IntPtr Window;
        }

        internal static bool Register(IntPtr window)
        {
            var device = new Device { Page = Consumer, Usage = 1, Window = window,
                Flags = window == IntPtr.Zero ? 1u : 0x100u }; // REMOVE or INPUTSINK
            return RegisterRawInputDevices(ref device, 1, Marshal.SizeOf(device));
        }

        internal static int Direction(ushort usage)
        {
            return usage == 0x6f ? 1 : usage == 0x70 ? -1 : 0;
        }

        internal static void Process(IntPtr input, Action<int> adjust)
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
                uint used = (uint)usages.Length;
                if (HidP_GetUsages(0, Consumer, 0, usages, ref used, descriptor, report, bytes) != Success) continue;
                for (int j = 0; j < used; j++)
                {
                    int direction = Direction(usages[j]);
                    if (direction != 0) { adjust(direction); break; }
                }
            }
        }

        [DllImport("user32.dll")]
        static extern bool RegisterRawInputDevices(ref Device device, int count, int size);
        [DllImport("user32.dll")]
        static extern uint GetRawInputData(IntPtr input, uint command, [Out] byte[] data, ref uint size, int header);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, [Out] byte[] data, ref uint size);
        [DllImport("hid.dll")]
        static extern int HidP_GetUsages(int type, ushort page, ushort collection, [Out] ushort[] usages,
            ref uint count, byte[] descriptor, byte[] report, int bytes);
    }
}
