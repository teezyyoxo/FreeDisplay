using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;

[assembly: AssemblyProduct("FreeDisplay for Windows")]
#if CANDIDATE
[assembly: AssemblyInformationalVersion("0.2.0-preview.10")]
#else
[assembly: AssemblyInformationalVersion("0.2.0-preview.9")]
#endif

namespace FreeDisplay
{
    // Isolated processes with no tray, monitor access, real settings or network.
    // Run from a unique test directory created by build.ps1.
    class InstallerSmoke
    {
        static int Main(string[] args)
        {
            string exe = Assembly.GetExecutingAssembly().Location;
            string root = Path.GetDirectoryName(exe);
            string marker = Path.Combine(root, "started.txt");
            try
            {
                if (args.Length > 0 && args[0] == "--background")
                {
#if CANDIDATE
                    if (File.Exists(Path.Combine(root, "fail.txt"))) return 1;
                    if (!UpdateInstall.Confirm(args[2]) || UpdateInstall.Confirm(args[2])) return 1;
                    Thread.Sleep(1500);
#else
                    if (args.Length != 2 || args[1] != "--update-failed") return 1;
#endif
                    File.WriteAllText(marker, FileVersionInfo.GetVersionInfo(exe).ProductVersion);
                    return 0;
                }
                var installer = new UpdateInstall(exe);
                byte[] image = File.ReadAllBytes(Path.Combine(root, "candidate", "FreeDisplay.exe"));
                try
                {
                    installer.Replace(image, "0.2.0-preview.11");
                    throw new Exception("Accepted mismatched version");
                }
                catch (InvalidDataException) { }
                installer.Replace(image, "0.2.0-preview.10");
                installer.Restart();
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }
    }
}
