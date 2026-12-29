using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace FreeDisplay
{
    // Replace only the executable. The running process still owns its original
    // image until exit. The new process must start from the exact same path.
    internal sealed class UpdateInstall
    {
        readonly string path;
        readonly string id = Guid.NewGuid().ToString("N");
        const string ReadyPrefix = @"Local\FreeDisplay.Update.";
        string Backup { get { return path + ".previous-" + id; } }

        internal UpdateInstall(string path) { this.path = path; }

        internal void Replace(byte[] image, string version)
        {
            string staged = path + ".new-" + id;
            bool created = false;
            try
            {
                using (var file = new FileStream(staged, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    file.Write(image, 0, image.Length);
                    file.Flush(true);
                }
                var info = FileVersionInfo.GetVersionInfo(staged);
                if (info.ProductVersion != version || info.ProductName != "FreeDisplay for Windows" ||
                    info.OriginalFilename != "FreeDisplay.exe" ||
                    AssemblyName.GetAssemblyName(staged).Name != "FreeDisplay")
                    throw new InvalidDataException("Wrong application or version.");
                File.Replace(staged, path, Backup);
            }
            finally { if (created && File.Exists(staged)) File.Delete(staged); }
        }

        void Restore()
        {
            // Windows still has our original image mapped. It can be read, but
            // cannot be the source of ReplaceFile until this process exits.
            string copy = path + ".restore-" + id;
            File.Copy(Backup, copy);
            try { File.Replace(copy, path, null); }
            finally { if (File.Exists(copy)) File.Delete(copy); }
        }

        Process Launch(string options)
        {
            return Process.Start(new ProcessStartInfo(path, "--background " + options)
            {
                WorkingDirectory = Path.GetDirectoryName(path),
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }

        // Called after WPF has released the tray, shortcuts and single-instance event.
        internal void Restart()
        {
            try
            {
                using (var ready = new EventWaitHandle(false, EventResetMode.ManualReset, ReadyPrefix + id))
                using (var child = Launch("--updated " + id))
                {
                    var elapsed = Stopwatch.StartNew();
                    while (!child.HasExited && elapsed.Elapsed < TimeSpan.FromSeconds(30))
                        if (ready.WaitOne(100)) return;
                    if (!child.HasExited)
                    {
                        child.Kill();
                        child.WaitForExit(5000);
                    }
                }
            }
            catch (System.ComponentModel.Win32Exception) { }
            catch (InvalidOperationException) { }
            Restore();
            using (Launch("--update-failed")) { }
        }

        // Only the newly started copy with a waiting installer should announce an update.
        internal static bool Confirm(string updateId)
        {
            Guid parsed;
            EventWaitHandle ready;
            if (!Guid.TryParseExact(updateId, "N", out parsed) ||
                !EventWaitHandle.TryOpenExisting(ReadyPrefix + updateId, out ready)) return false;
            using (ready)
            {
                if (ready.WaitOne(0) || !ready.Set()) return false;
            }

            // Give the previous process time to exit and release its executable.
            string backup = Assembly.GetExecutingAssembly().Location + ".previous-" + updateId;
            Task.Run(async delegate
            {
                for (int attempt = 0; attempt < 10; attempt++)
                {
                    await Task.Delay(1000);
                    try { File.Delete(backup); return; }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            });
            return true;
        }
    }
}
