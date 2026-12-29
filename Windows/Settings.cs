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
        public bool ShowHud = true;
        public double Step = Brightness.DefaultStep;
        public Target Destination = Target.Pointer;

        static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FreeDisplay", "settings.xml");

        internal static Settings Load()
        {
            try
            {
                using (var stream = File.OpenRead(FilePath))
                {
                    var settings = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(stream);
                    if (Array.IndexOf(Brightness.Steps, settings.Step) < 0) settings.Step = Brightness.DefaultStep;
                    return settings;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (InvalidOperationException) { }
            return new Settings();
        }

        internal bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                using (var stream = File.Create(FilePath + ".tmp"))
                    new XmlSerializer(typeof(Settings)).Serialize(stream, this);
                if (File.Exists(FilePath)) File.Replace(FilePath + ".tmp", FilePath, null);
                else File.Move(FilePath + ".tmp", FilePath);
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
