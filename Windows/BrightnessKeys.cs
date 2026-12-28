using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace FreeDisplay
{
    internal sealed class BrightnessKeys : IDisposable
    {
        readonly HwndSource source;
        readonly Action<int, bool, string> change;
        readonly Dictionary<int, int> directions = new Dictionary<int, int>();
        readonly List<string> errors = new List<string>();
        bool media;
        int nextId;

        internal BrightnessKeys(HwndSource source, Action<int, bool, string> change)
        {
            this.source = source;
            this.change = change;
            source.AddHook(Message);
        }

        internal string Configure(Settings settings)
        {
            Clear();
            errors.Clear();
            if (settings.FunctionKeys) Pair(Key.F1, Key.F2, 0, "F1 / F2");
            if (settings.ArrowKeys)
            {
                bool vertical = settings.ArrowMode == Arrows.Vertical;
                Pair(vertical ? Key.Down : Key.Left, vertical ? Key.Up : Key.Right, 3, "Arrow keys");
            }
            if (settings.MediaKeys)
            {
                media = ConsumerKeys.Register(source.Handle);
                if (!media) errors.Add("Media keys unavailable.");
            }
            return string.Join(" ", errors);
        }

        void Pair(Key down, Key up, int modifiers, string label)
        {
            // Roll back partial registrations. Never swallow just one direction.
            for (int shift = 0; shift <= 4; shift += 4)
            {
                if (nextId > 0xbff0) nextId = 0;
                int first = ++nextId, second = ++nextId;
                int mods = modifiers | shift;
                bool lower = RegisterHotKey(source.Handle, first, mods, KeyInterop.VirtualKeyFromKey(down));
                if (!lower || !RegisterHotKey(source.Handle, second, mods, KeyInterop.VirtualKeyFromKey(up)))
                {
                    if (lower) UnregisterHotKey(source.Handle, first);
                    errors.Add((shift == 4 ? "Shift + " : "") + label + " unavailable. Check other apps, then refresh.");
                    return;
                }
                directions.Add(first, -1);
                directions.Add(second, 1);
            }
        }

        IntPtr Message(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            int direction;
            if (message == 0x0312 && directions.TryGetValue(wParam.ToInt32(), out direction)) // WM_HOTKEY
            {
                handled = true;
                int key = (int)((lParam.ToInt64() >> 16) & 0xffff);
                string name = KeyInterop.KeyFromVirtualKey(key).ToString();
                if ((lParam.ToInt64() & 3) == 3) name = "Ctrl + Alt + " + name;
                change(direction, (lParam.ToInt64() & 4) != 0, name);
            }
            else if (message == 0xff && media) // WM_INPUT
                ConsumerKeys.Process(lParam, d => change(d, (Keyboard.Modifiers & ModifierKeys.Shift) != 0,
                    d > 0 ? "Brightness up (media)" : "Brightness down (media)"));
            return IntPtr.Zero;
        }

        internal void Clear()
        {
            foreach (int id in directions.Keys) UnregisterHotKey(source.Handle, id);
            directions.Clear();
            if (media) ConsumerKeys.Register(IntPtr.Zero);
            media = false;
        }

        public void Dispose()
        {
            Clear();
            source.RemoveHook(Message);
        }

        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr window, int id, int modifiers, int key);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr window, int id);
    }
}
