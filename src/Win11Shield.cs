using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace LunaShell
{
    /// <summary>
    /// Reversible runtime shield used while LunaShell is the active desktop. It does not
    /// uninstall packages, change registry policies or disable Windows services. Instead
    /// it keeps Explorer's taskbar hidden and suppresses the visible windows of Windows 11
    /// Settings and the modern shell (Start / Search / Quick Settings / Action Center /
    /// Widgets). When LunaShell returns to Windows 11, every suppressed surface is available
    /// again; the recovery script also re-shows the real taskbar after a hard kill.
    /// </summary>
    internal static class Win11Shield
    {
        private const int WM_CLOSE = 0x0010;
        private static DateTime lastSettingsRedirect = DateTime.MinValue;
        private static DateTime lastSecurityRedirect = DateTime.MinValue;
        private static DateTime lastSoundRedirect = DateTime.MinValue;
        private static DateTime lastCacheReset = DateTime.UtcNow;
        private static bool securityWindowHit;
        private static bool soundWindowHit;
        private static readonly Dictionary<int, string> ProcessNameCache = new Dictionary<int, string>();
        private static readonly string[] ShellUiProcesses = new string[]
        {
            "startmenuexperiencehost", "searchhost", "searchapp",
            "shellexperiencehost", "widgets", "widgetsboard"
        };

        private static string ProcessName(uint pid)
        {
            // Process.GetProcessById is unexpectedly expensive when called for every
            // visible top-level window several times a second. Process names are stable
            // for a given PID, so remember them and only reset the small cache periodically.
            int key = (int)pid;
            lock (ProcessNameCache)
            {
                string cached;
                if (ProcessNameCache.TryGetValue(key, out cached)) return cached;
            }
            string name = string.Empty;
            try { name = Process.GetProcessById(key).ProcessName.ToLowerInvariant(); }
            catch { }
            lock (ProcessNameCache)
            {
                if (ProcessNameCache.Count > 512 || (DateTime.UtcNow - lastCacheReset).TotalSeconds > 30)
                {
                    ProcessNameCache.Clear();
                    lastCacheReset = DateTime.UtcNow;
                }
                ProcessNameCache[key] = name;
            }
            return name;
        }

        private static bool IsSettingsWindow(string title)
        {
            if (string.IsNullOrEmpty(title)) return false;
            string t = title.Trim();
            return t == "设置" || t == "Settings" || t.StartsWith("设置 ", StringComparison.Ordinal)
                || t.StartsWith("设置-", StringComparison.Ordinal) || t.StartsWith("Settings ", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsSecurityWindow(string title)
        {
            if (string.IsNullOrEmpty(title)) return false;
            string t = title.Trim().ToLowerInvariant();
            return t == "windows security" || t == "windows 安全中心"
                || t.StartsWith("windows security ") || t.StartsWith("windows 安全中心")
                || t.StartsWith("windows安全中心");
        }

        public static bool TakeSecurityWindowHit()
        {
            bool hit = securityWindowHit; securityWindowHit = false; return hit;
        }

        public static bool TakeSoundWindowHit()
        {
            bool hit = soundWindowHit; soundWindowHit = false; return hit;
        }

        public static void Enforce(ShellController shell)
        {
            if (shell == null || !shell.IsActive) return;
            uint myPid = (uint)Process.GetCurrentProcess().Id;
            int settingsHits = 0;
            int securityHits = 0;
            int soundHits = 0;
            try
            {
                Native.EnumWindows(delegate(IntPtr h, IntPtr l)
                {
                    if (!Native.IsWindowVisible(h)) return true;
                    uint pid;
                    Native.GetWindowThreadProcessId(h, out pid);
                    if (pid == myPid) return true;
                    string cls = Native.GetWindowClass(h);
                    if (cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd")
                    {
                        Native.ShowWindowAsync(h, Native.SW_HIDE);
                        return true;
                    }
                    // Zero-sized UWP/explorer host windows cannot disturb the user. Skip them
                    // before any process lookup, title read or window call.
                    Native.RECT wr;
                    if (Native.GetWindowRect(h, out wr) && (wr.Width <= 2 || wr.Height <= 2)) return true;
                    string proc = ProcessName(pid);
                    string title = Native.GetWindowTitle(h);
                    if (proc == "systemsettings" || (cls == "ApplicationFrameWindow" && IsSettingsWindow(title)))
                    {
                        // Close the modern Settings window and immediately offer the XP home
                        // for settings. The process/window is hidden even if closing is slow.
                        Native.ShowWindowAsync(h, Native.SW_HIDE);
                        Native.PostMessage(h, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                        settingsHits++;
                        return true;
                    }
                    // Windows Security is a UWP app hosted by ApplicationFrameHost on
                    // Windows 11. Match its visible host window (but never its tray/process).
                    if ((proc == "applicationframehost" || proc == "sechealthui" || proc == "securityhealthui" || proc == "securityhealthhost")
                        && IsSecurityWindow(title))
                    {
                        Native.ShowWindowAsync(h, Native.SW_HIDE);
                        Native.PostMessage(h, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                        securityHits++;
                        return true;
                    }
                    // Legacy Sound / Volume Mixer surfaces that can still be launched by
                    // mmsys.cpl or sndvol.exe. Only touch visible dialogs, never audio services.
                    string titleTrim = (title ?? string.Empty).Trim();
                    bool legacySound = (proc == "rundll32" && (titleTrim == "声音" || titleTrim == "Sound" || titleTrim == "音量合成器" || titleTrim == "Volume Mixer"))
                        || (proc == "sndvol" && (titleTrim == "音量合成器" || titleTrim == "Volume Mixer" || titleTrim == "音量" || titleTrim == "Volume"));
                    if (legacySound)
                    {
                        Native.ShowWindowAsync(h, Native.SW_HIDE);
                        Native.PostMessage(h, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                        soundHits++;
                        return true;
                    }
                    bool shellUi = false;
                    foreach (string name in ShellUiProcesses)
                        if (proc == name) { shellUi = true; break; }
                    if (shellUi || (proc == "explorer" && cls == "XamlExplorerHostIslandWindow_WASDK"))
                    {
                        Native.RECT r;
                        if (Native.GetWindowRect(h, out r) && r.Width > 2 && r.Height > 2)
                            Native.ShowWindowAsync(h, Native.SW_HIDE);
                    }
                    return true;
                }, IntPtr.Zero);

                if (settingsHits > 0 && (DateTime.UtcNow - lastSettingsRedirect).TotalMilliseconds > 1500)
                {
                    lastSettingsRedirect = DateTime.UtcNow;
                    try
                    {
                        // Reuse an already-open XP Control Panel instead of piling duplicates.
                        XpWindowForm existing = null;
                        foreach (XpWindowForm w in shell.GetWindowList())
                            if (!w.IsDisposed && w.Visible && w.Text == "控制面板") { existing = w; break; }
                        if (existing != null)
                        {
                            if (existing.WindowState == System.Windows.Forms.FormWindowState.Minimized)
                                existing.WindowState = System.Windows.Forms.FormWindowState.Normal;
                            existing.Activate();
                        }
                        else shell.OpenExplorerSpecial(SpecialLocation.ControlPanel);
                    }
                    catch { }
                }
                if (securityHits > 0 && (DateTime.UtcNow - lastSecurityRedirect).TotalMilliseconds > 1500)
                {
                    lastSecurityRedirect = DateTime.UtcNow;
                    securityWindowHit = true;
                }
                if (soundHits > 0 && (DateTime.UtcNow - lastSoundRedirect).TotalMilliseconds > 1500)
                {
                    lastSoundRedirect = DateTime.UtcNow;
                    soundWindowHit = true;
                }
            }
            catch (Exception ex)
            {
                Log.Write("Win11 屏蔽层检查失败: " + ex.Message);
            }
        }
    }
}
