using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;

namespace FreeDisplay
{
    // Same 16 normal steps and Shift for precision as BrightnessScale on macOS.
    internal static class Brightness
    {
        internal const int Segments = 16;
        internal const double DefaultStep = 100.0 / Segments;
        internal const double FineStep = 1;
        internal static readonly double[] Steps = { 1, 2, 5, DefaultStep, 10, 20 };

        internal static double Clamp(double level)
        {
            return Math.Max(0, Math.Min(level, 100));
        }

        internal static uint ToRaw(double level, uint min, uint max)
        {
            return min + (uint)Math.Round(Clamp(level) * (max - min) / 100, MidpointRounding.AwayFromZero);
        }

        internal static double FromRaw(uint value, uint min, uint max)
        {
            return 100.0 * (value - min) / (max - min);
        }

        internal static string Percent(double value)
        {
            return Math.Round(value, MidpointRounding.AwayFromZero) + "%";
        }
    }

    public enum Target { Pointer, Primary, Secondary, All }

    internal interface IBacklight : IDisposable
    {
        bool Read(out uint value);
        bool Write(uint value);
    }

    internal sealed class Display : IDisposable
    {
        internal string Name;
        internal string Device;
        internal Rectangle Bounds;
        internal bool Primary;
        internal IBacklight Backlight;
        internal string Method;
        internal uint Minimum, Maximum, Confirmed;
        internal double Level;
        internal string Error;
        bool disposed;
        int revision;
        DateTime lastSample = DateTime.UtcNow;
        Task<bool> sampling;
        internal Task Pending { get; private set; }
        internal event Action<Display> Changed = delegate { };

        internal bool Available { get { return Backlight != null && !disposed; } }
        bool Writing { get { return Pending != null && !Pending.IsCompleted; } }
        internal bool Busy { get { return Writing || (sampling != null && !sampling.IsCompleted); } }

        internal static IEnumerable<Display> Select(IEnumerable<Display> displays, Target target, Point pointer)
        {
            // Clones share a desktop rectangle. Only include endpoints that actually answered DDC.
            return displays.Where(d => d.Available && (target == Target.All ||
                (target == Target.Pointer && d.Bounds.Contains(pointer)) ||
                (target == Target.Primary && d.Primary) ||
                (target == Target.Secondary && !d.Primary)));
        }

        // Share an in-flight read between the idle check and the next shortcut.
        internal Task<bool> SyncAsync(bool force = false)
        {
            if (disposed || !Available) return Task.FromResult(false);
            if (sampling != null && !sampling.IsCompleted) return sampling;
            if (Writing || (!force && DateTime.UtcNow - lastSample < TimeSpan.FromSeconds(4)))
                return Task.FromResult(true);
            sampling = ReadCurrentAsync(revision);
            return sampling;
        }

        async Task<bool> ReadCurrentAsync(int request)
        {
            try
            {
                uint value = 0;
                bool ok = await Task.Run(() => Backlight.Read(out value));
                if (!ok && !disposed && request == revision)
                {
                    await Task.Delay(170);
                    if (!disposed && request == revision) ok = await Task.Run(() => Backlight.Read(out value));
                }
                if (disposed || request != revision) return false;
                if (!ok) { Disconnect(); return false; }
                bool changed = value != Confirmed || Error != null;
                Error = null;
                if (value != Confirmed) Level = Brightness.FromRaw(value, Minimum, Maximum);
                Confirmed = value;
                lastSample = DateTime.UtcNow;
                if (changed) Changed(this);
                return true;
            }
            finally
            {
                if (disposed && !Writing && Backlight != null) Backlight.Dispose();
            }
        }

        // Called on the UI thread. While one transaction is in flight the slider
        // and held keys update just the desired value, never an unbounded queue.
        internal void Set(double level)
        {
            if (disposed || !Available) return;
            Level = Brightness.Clamp(level);
            Error = null;
            revision++;
            Changed(this);
            if (!Writing) Pending = ApplyAsync();
        }

        async Task ApplyAsync()
        {
            try
            {
                if (sampling != null && !sampling.IsCompleted) await sampling;
                while (!disposed)
                {
                    int request = revision;
                    uint raw = Brightness.ToRaw(Level, Minimum, Maximum);
                    await Task.Run(() => Backlight.Write(raw));
                    if (disposed) return;
                    if (request != revision) continue;

                    // Some panels report the previous setting for a short time.
                    uint value = 0;
                    bool read = false;
                    for (int i = 0; i < 3; i++)
                    {
                        await Task.Delay(i == 0 ? 90 : 220);
                        if (disposed || request != revision) break;
                        read = await Task.Run(() => Backlight.Read(out value));
                        if (read && value == raw) break;
                        if (read && i == 1 && !disposed && request == revision)
                        {
                            await Task.Delay(140);
                            if (disposed || request != revision) break;
                            await Task.Run(() => Backlight.Write(raw));
                        }
                    }
                    if (disposed) return;
                    if (request != revision) continue;
                    if (!read) { Disconnect(); return; }
                    Confirmed = value;
                    lastSample = DateTime.UtcNow;
                    if (value != raw)
                    {
                        Error = "Monitor reported " + Brightness.Percent(Brightness.FromRaw(value, Minimum, Maximum)) +
                            ". Check DDC/CI and HDR settings.";
                        Level = Brightness.FromRaw(Confirmed, Minimum, Maximum);
                        Changed(this);
                    }
                    // Keep the fractional target on success, so 16 presses span 100%.
                    return;
                }
            }
            finally
            {
                if (disposed && Backlight != null) Backlight.Dispose();
            }
        }

        // All attempts on this handle have finished. A returning display gets
        // a fresh handle and its own current level, never a queued adjustment.
        void Disconnect()
        {
            Backlight.Dispose();
            Backlight = null;
            Error = "Monitor unavailable. Reconnecting…";
            Changed(this);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (Backlight != null && !Busy) Backlight.Dispose();
        }
    }
}
