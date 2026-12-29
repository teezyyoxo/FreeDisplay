using System;
using System.IO;
using System.Reflection;
using System.Xml.Serialization;
using Microsoft.Win32;

namespace FreeDisplay
{
    public enum Arrows { Vertical, Horizontal }

    public sealed class Settings
    {
        public bool FunctionKeys = true;
        public bool ArrowKeys = true;
        public Arrows ArrowMode;
        public bool MediaKeys = true;
        public bool VendorKeys = true;
        public bool ScrollTray = true;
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
