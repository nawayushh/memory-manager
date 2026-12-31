using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MemoryManager
{
    public class AppSettings
    {
        public int IdleMinutes { get; set; }
        public int MinRamMb { get; set; }
        public int RefreshSeconds { get; set; }
        public bool AutoCloseEnabled { get; set; }
        public bool QuitOnClose { get; set; }
        public bool StartOnStartup { get; set; }
        public bool EnableNotifications { get; set; }
        public string ThemeName { get; set; }
        public string TextSize { get; set; }
        public HashSet<string> Whitelist { get; set; }

        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "MemoryManager";

        public AppSettings()
        {
            IdleMinutes = 60;
            MinRamMb = 100;
            RefreshSeconds = 2;
            AutoCloseEnabled = false;
            QuitOnClose = false;
            StartOnStartup = false;
            EnableNotifications = true;
            ThemeName = "white";
            TextSize = "normal";
            Whitelist = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        private static string GetPath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "MemoryManager"
            );
            return Path.Combine(dir, "settings.txt");
        }

        public static AppSettings Load()
        {
            var s = new AppSettings();
            try
            {
                string path = GetPath();
                if (File.Exists(path))
                {
                    foreach (string raw in File.ReadAllLines(path))
                    {
                        string line = raw.Trim();
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = line.Substring(0, eq).Trim();
                        string val = line.Substring(eq + 1).Trim();
                        int iv;
                        bool bv;

                        if (key == "IdleMinutes" && int.TryParse(val, out iv) && iv >= 1 && iv <= 1440) s.IdleMinutes = iv;
                        else if (key == "MinRamMb" && int.TryParse(val, out iv) && iv >= 0 && iv <= 32768) s.MinRamMb = iv;
                        else if (key == "RefreshSeconds" && int.TryParse(val, out iv) && iv >= 1 && iv <= 30) s.RefreshSeconds = iv;
                        else if (key == "AutoCloseEnabled" && bool.TryParse(val, out bv)) s.AutoCloseEnabled = bv;
                        else if (key == "QuitOnClose" && bool.TryParse(val, out bv)) s.QuitOnClose = bv;
                        else if (key == "StartOnStartup" && bool.TryParse(val, out bv)) s.StartOnStartup = bv;
                        else if (key == "EnableNotifications" && bool.TryParse(val, out bv)) s.EnableNotifications = bv;
                        else if (key == "ThemeName" && (val == "black" || val == "white" || val == "blue")) s.ThemeName = val;
                        else if (key == "TextSize" && (val == "small" || val == "normal" || val == "large")) s.TextSize = val;
                        else if (key == "Whitelist")
                        {
                            s.Whitelist.Clear();
                            foreach (string item in val.Split('|'))
                                if (item.Trim().Length > 0) s.Whitelist.Add(item.Trim());
                        }
                    }
                }
            }
            catch { }
            s.StartOnStartup = IsStartupRegistered();
            return s;
        }

        public void Save()
        {
            try
            {
                string path = GetPath();
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                var lines = new List<string>
                {
                    "IdleMinutes=" + IdleMinutes,
                    "MinRamMb=" + MinRamMb,
                    "RefreshSeconds=" + RefreshSeconds,
                    "AutoCloseEnabled=" + AutoCloseEnabled,
                    "QuitOnClose=" + QuitOnClose,
                    "StartOnStartup=" + StartOnStartup,
                    "EnableNotifications=" + EnableNotifications,
                    "ThemeName=" + ThemeName,
                    "TextSize=" + TextSize,
                    "Whitelist=" + string.Join("|", new List<string>(Whitelist).ToArray())
                };
                string tmp = path + ".tmp";
                File.WriteAllLines(tmp, lines.ToArray());
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch { }
            ApplyStartupRegistration(StartOnStartup);
        }

        public void Reset()
        {
            IdleMinutes = 60;
            MinRamMb = 100;
            RefreshSeconds = 2;
            AutoCloseEnabled = false;
            QuitOnClose = false;
            StartOnStartup = false;
            EnableNotifications = true;
            ThemeName = "white";
            TextSize = "normal";
            Save();
        }

        private static bool IsStartupRegistered()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    return key != null && key.GetValue(RunValueName) != null;
                }
            }
            catch { return false; }
        }

        private static void ApplyStartupRegistration(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return;
                    if (enabled)
                        key.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\"");
                    else
                        key.DeleteValue(RunValueName, false);
                }
            }
            catch { }
        }
    }
}
