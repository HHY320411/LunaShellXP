using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace LunaShell
{
    public class ShellSettings
    {
        public string Wallpaper = "bliss";
        public string CustomWallpaperPath = string.Empty;
        public int WallpaperStyle = 0; // 0 stretch, 1 tile, 2 center
        public bool ShowDesktopFiles = true;
        public bool ShowClockSeconds = false;
        public bool LockTaskbar = false;

        public static string ConfigDirectory
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LunaShell"); }
        }

        public static string ConfigPath
        {
            get { return Path.Combine(ConfigDirectory, "settings.ini"); }
        }

        public static ShellSettings Load()
        {
            ShellSettings s = new ShellSettings();
            try
            {
                if (File.Exists(ConfigPath))
                {
                    foreach (string raw in File.ReadAllLines(ConfigPath, Encoding.UTF8))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                        string val = line.Substring(eq + 1).Trim();
                        if (key == "wallpaper") s.Wallpaper = val;
                        else if (key == "customwallpaper") s.CustomWallpaperPath = val;
                        else if (key == "wallpaperstyle") { int v; if (int.TryParse(val, out v)) s.WallpaperStyle = Math.Max(0, Math.Min(2, v)); }
                        else if (key == "showdesktopfiles") s.ShowDesktopFiles = val != "0" && !val.Equals("false", StringComparison.OrdinalIgnoreCase);
                        else if (key == "showclockseconds") s.ShowClockSeconds = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase);
                        else if (key == "locktaskbar") s.LockTaskbar = val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
            catch (Exception ex) { Log.Write("读取设置失败: " + ex.Message); }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(ConfigDirectory);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# LunaShell XP settings");
                sb.AppendLine("wallpaper=" + Wallpaper);
                sb.AppendLine("customwallpaper=" + CustomWallpaperPath);
                sb.AppendLine("wallpaperstyle=" + WallpaperStyle.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("showdesktopfiles=" + (ShowDesktopFiles ? "1" : "0"));
                sb.AppendLine("showclockseconds=" + (ShowClockSeconds ? "1" : "0"));
                sb.AppendLine("locktaskbar=" + (LockTaskbar ? "1" : "0"));
                File.WriteAllText(ConfigPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex) { Log.Write("保存设置失败: " + ex.Message); }
        }

        public ShellSettings Clone()
        {
            return (ShellSettings)this.MemberwiseClone();
        }
    }

    internal static class Log
    {
        private static readonly object Sync = new object();

        public static string LogPath
        {
            get { return Path.Combine(ShellSettings.ConfigDirectory, "error.log"); }
        }

        public static void Write(string text)
        {
            try
            {
                lock (Sync)
                {
                    Directory.CreateDirectory(ShellSettings.ConfigDirectory);
                    File.AppendAllText(LogPath, "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + text + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { }
        }

        public static void Write(Exception ex)
        {
            Write(ex == null ? "unknown error" : ex.ToString());
        }
    }
}
