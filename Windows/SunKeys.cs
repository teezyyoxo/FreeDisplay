using System;
using System.Collections.Generic;

namespace FreeDisplay
{
    internal enum BrightnessSource { Shortcut, Media, Logitech, Apple }

    // Only use notifications already available to Windows. Do not divert
    // buttons, set Fn mode, or send HID commands to the keyboard/receiver.
    internal sealed class SunKeys
    {
        internal const ushort LogitechPage = 0xff00, AppleKeyboard = 0xff01, AppleTopCase = 0x00ff;
        internal const int Logitech = 0x046d, Apple = 0x05ac;
        readonly Dictionary<IntPtr, Press> held = new Dictionary<IntPtr, Press>();
        struct Press
        {
            public int Slot, Feature, Direction, Time;
        }

        internal static int AppleDirection(int vendor, ushort page, ushort usage)
        {
            if (vendor != Apple) return 0;
            if (page == AppleKeyboard) return usage == 0x20 ? 1 : usage == 0x21 ? -1 : 0;
            if (page == AppleTopCase) return usage == 4 ? 1 : usage == 5 ? -1 : 0;
            return 0;
        }

        // Logitech HID++ long report, event zero. Accept only an isolated
        // Brightness Down/Up control ID, or the matching all-released event.
        internal int LogitechDirection(IntPtr device, int vendor, ushort page, ushort usage,
            byte[] data, int offset, int length, int now)
        {
            if (vendor != Logitech || page != LogitechPage || usage != 2 || length != 20 ||
                offset < 0 || offset > data.Length - length || data[offset] != 0x11) return 0;
            int slot = data[offset + 1], feature = data[offset + 2];
            if ((slot != 0xff && (slot < 1 || slot > 6)) || feature == 0 || feature >= 0x80 ||
                data[offset + 3] != 0 || data[offset + 4] != 0) return 0;
            int cid = data[offset + 5];
            if (cid != 0 && cid != 0xc7 && cid != 0xc8) return 0;
            for (int i = 6; i < length; i++) if (data[offset + i] != 0) return 0;

            Press prior;
            bool match = held.TryGetValue(device, out prior) && prior.Slot == slot && prior.Feature == feature;
            if (cid == 0)
            {
                if (match) held.Remove(device);
                return 0;
            }
            int direction = cid == 0xc7 ? -1 : 1;
            held[device] = new Press { Slot=slot, Feature=feature, Direction=direction, Time=now };
            if (match && prior.Direction == direction && unchecked((uint)(now - prior.Time)) < 1500) return 0;
            return direction;
        }

        int lastTime, lastDirection;
        BrightnessSource lastSource;

        // A driver can translate a vendor event into a second media event or
        // a mapped shortcut. Keep repeats from the same source intact.
        internal bool Accept(int direction, BrightnessSource source, int now)
        {
            if (lastDirection == direction && lastSource != source &&
                (IsVendor(source) || IsVendor(lastSource)) && unchecked((uint)(now - lastTime)) < 100)
                return false;
            lastTime = now;
            lastDirection = direction;
            lastSource = source;
            return true;
        }

        static bool IsVendor(BrightnessSource source)
        {
            return source == BrightnessSource.Logitech || source == BrightnessSource.Apple;
        }

        internal void Clear()
        {
            held.Clear();
            lastDirection = 0;
        }
    }
}
