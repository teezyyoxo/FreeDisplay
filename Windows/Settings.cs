using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Xml.Serialization;
using Microsoft.Win32;

namespace FreeDisplay
{
    public enum Arrows { Vertical, Horizontal }
    public enum UpdateFrequency { Daily, Weekly, Monthly }

    public sealed class Settings
    {
        public bool FunctionKeys = true;
        public bool ArrowKeys = true;
        public Arrows ArrowMode;
        public bool MediaKeys = true;
        public bool VendorKeys = true;
        public bool ScrollTray = true;
        public bool AutomaticUpdates = true;
        public UpdateFrequency CheckFrequency = UpdateFrequency.Daily;
        public TrayIconStyle TrayIcon = TrayIconStyle.Monitor;
        public bool ShowHud = true;
        public double Step = Brightness.DefaultStep;
        public Target Destination = Target.Pointer;

        static readonly string DefaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FreeDisplay", "settings.xml");
        string filePath = DefaultPath;

        internal static Settings Load(string path = null)
        {
            path = path ?? DefaultPath;
            try
            {
                using (var stream = File.OpenRead(path))
                {
                    var settings = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(stream);
                    settings.filePath = path;
                    if (Array.IndexOf(Brightness.Steps, settings.Step) < 0) settings.Step = Brightness.DefaultStep;
                    return settings;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (InvalidOperationException) { }
            return new Settings { filePath = path };
        }

        internal bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                using (var stream = File.Create(filePath + ".tmp"))
                    new XmlSerializer(typeof(Settings)).Serialize(stream, this);
                if (File.Exists(filePath)) File.Replace(filePath + ".tmp", filePath, null);
                else File.Move(filePath + ".tmp", filePath);
                return true;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (InvalidOperationException) { }
            return false;
        }

        // A background check should never rewrite the user's preferences.
        internal DateTime? ReadLastCheck()
        {
            try
            {
                DateTime time;
                if (DateTime.TryParseExact(File.ReadAllText(filePath + ".lastcheck"), "O",
                    CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out time) &&
                    time.Kind == DateTimeKind.Utc) return time;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return null;
        }

        internal void RecordCheck(DateTime utc)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                File.WriteAllText(filePath + ".lastcheck", utc.ToString("O", CultureInfo.InvariantCulture));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string AppName = "FreeDisplay";
        static string Command { get { return "\"" + Assembly.GetExecutingAssembly().Location + "\" --background"; } }

        internal static bool AtLogin
        {
            get
            {
                return string.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\" + Run, AppName, null) as string,
                    Command, StringComparison.OrdinalIgnoreCase);
            }
            set
            {
                using (var key = Registry.CurrentUser.CreateSubKey(Run))
                {
                    if (value) key.SetValue(AppName, Command);
                    else key.DeleteValue(AppName, false);
                }
            }
        }
    }
}
