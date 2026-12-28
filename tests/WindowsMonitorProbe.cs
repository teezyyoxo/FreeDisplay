using System;

namespace FreeDisplay
{
    internal static class MonitorProbe
    {
        static void Main()
        {
            foreach (var display in MonitorService.Scan())
            using (display)
            {
                Console.WriteLine("{0} {1} {2} {3}", display.Device, display.Bounds, display.Name,
                    display.Available ? string.Format("{0} {1} [{2}..{3}]", display.Method,
                        display.Confirmed, display.Minimum, display.Maximum) : "no brightness response");
            }
        }
    }
}
