using System;
using System.Runtime.InteropServices;

namespace FreeDisplay
{
    // GUID_SESSION_DISPLAY_STATUS is independent of system suspend. A screen
    // can sleep while the PC and its desktop layout stay exactly as they were.
    internal static class DisplayPower
    {
        static readonly Guid SessionDisplayStatus = new Guid("2B84C20E-AD23-4DDF-93DB-05FFBD7EFCA5");

        internal static IntPtr Listen(IntPtr hwnd)
        {
            Guid setting = SessionDisplayStatus;
            return RegisterPowerSettingNotification(hwnd, ref setting, 0);
        }

        internal static bool? IsOff(IntPtr data)
        {
            // POWERBROADCAST_SETTING contains a GUID, the payload size and
            // then the setting-specific data. Only read a matching DWORD.
            if (data == IntPtr.Zero || (Guid)Marshal.PtrToStructure(data, typeof(Guid)) != SessionDisplayStatus ||
                Marshal.ReadInt32(data, 16) != 4) return null;
            int state = Marshal.ReadInt32(data, 20);
            if (state == 0) return true;
            if (state == 1 || state == 2) return false;
            return null;
        }

        [DllImport("user32.dll")]
        static extern IntPtr RegisterPowerSettingNotification(IntPtr window, ref Guid setting, uint flags);
        [DllImport("user32.dll")]
        internal static extern bool UnregisterPowerSettingNotification(IntPtr registration);
    }
}
