using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace LunaShell
{
    /// <summary>
    /// Windows 11 recovery helpers. Recovery always works from the real Windows 11
    /// taskbar rectangle instead of trusting a work area saved by an earlier (possibly
    /// crashed) run, so a stale 30px-inset work area can never be saved and restored forever.
    /// </summary>
    internal static class Windows11Recovery
    {
        /// <summary>
        /// Put the Windows 11 taskbar back in charge and restore its work area.
        /// Primarily derives the work area from the live Shell_TrayWnd rectangle; the
        /// optional fallback is used only when that window is not enumerable.
        /// </summary>
        public static bool RestoreDesktopEnvironment(Native.RECT? fallback)
        {
            bool applied = false;
            try
            {
                int w = Native.GetSystemMetrics(0), h = Native.GetSystemMetrics(1);
                if (w <= 0 || h <= 0) { Rectangle b = Screen.PrimaryScreen.Bounds; w = b.Width; h = b.Height; }
                Native.RECT work = new Native.RECT();
                work.Left = 0; work.Top = 0; work.Right = w; work.Bottom = h;
                bool haveWork = false;

                IntPtr tray = Native.FindWindow("Shell_TrayWnd", null);
                Native.RECT tr;
                if (tray != IntPtr.Zero && Native.GetWindowRect(tray, out tr))
                {
                    if (tr.Width >= w / 2 && tr.Height > 0 && tr.Height < h / 3)
                    {
                        // Horizontal taskbar. A rect sitting in the last few pixels is the
                        // auto-hide variant and leaves the full screen as the work area.
                        if (tr.Top >= h / 2 && tr.Top < h - 3) { work.Bottom = tr.Top; haveWork = true; }
                        else if (tr.Bottom <= h / 2 && tr.Bottom > 3) { work.Top = tr.Bottom; haveWork = true; }
                        else if (tr.Top >= h - 3) { work.Bottom = h; haveWork = true; }
                    }
                    else if (tr.Height >= h / 2 && tr.Width > 0 && tr.Width < w / 3)
                    {
                        if (tr.Left >= w / 2 && tr.Left < w - 3) { work.Right = tr.Left; haveWork = true; }
                        else if (tr.Right <= w / 2 && tr.Right > 3) { work.Left = tr.Right; haveWork = true; }
                    }
                }
                if (!haveWork && fallback.HasValue)
                {
                    Native.RECT f = fallback.Value;
                    if (f.Width > 0 && f.Height > 0 && f.Width <= w && f.Height <= h && f.Top >= 0 && f.Left >= 0)
                    {
                        work = f;
                        haveWork = true;
                    }
                }
                // With no taskbar window and no usable fallback, the sensible work area is the
                // full screen (e.g. explorer.exe is restarting). Never leave a stale inset.
                if (work.Width > 0 && work.Height > 0)
                {
                    applied = Native.SystemParametersInfo(Native.SPI_SETWORKAREA, 0, ref work,
                        Native.SPIF_SENDCHANGE | Native.SPIF_UPDATEINIFILE);
                    if (!applied) Log.Write("恢复 Windows 11 工作区失败 (Win32 " + System.Runtime.InteropServices.Marshal.GetLastWin32Error() + ")");
                }

                // Defensive: also undo the old prototype's hiding behaviour if it left the
                // real taskbar / desktop icon host without WS_VISIBLE.
                if (tray != IntPtr.Zero && !Native.IsWindowVisible(tray)) Native.ShowWindowAsync(tray, Native.SW_SHOW);
                IntPtr defView = Native.FindDesktopDefView();
                if (defView != IntPtr.Zero && !Native.IsWindowVisible(defView)) Native.ShowWindowAsync(defView, Native.SW_SHOW);
                foreach (IntPtr secondary in Native.FindTopLevelWindows("Shell_SecondaryTrayWnd"))
                    if (!Native.IsWindowVisible(secondary)) Native.ShowWindowAsync(secondary, Native.SW_SHOW);
            }
            catch (Exception ex)
            {
                Log.Write("恢复 Windows 11 桌面失败: " + ex.Message);
            }
            return applied;
        }

        /// <summary>
        /// Hides Explorer's taskbar at startup and is also called by the 120ms active-shield
        /// watchdog to keep it hidden while LunaShell owns the desktop. The taskbar is
        /// restored by RestoreDesktopEnvironment on deactivation, normal exit, caught
        /// startup errors and ProcessExit, and by the recovery CLI after a hard kill.
        /// </summary>
        public static bool SuppressWindows11Taskbar()
        {
            try
            {
                IntPtr tray = Native.FindWindow("Shell_TrayWnd", null);
                if (tray != IntPtr.Zero && Native.IsWindowVisible(tray))
                    return Native.ShowWindowAsync(tray, Native.SW_HIDE);
            }
            catch (Exception ex) { Log.Write("屏蔽层：隐藏 Win11 任务栏失败: " + ex.Message); }
            return false;
        }

        /// <summary>
        /// Implements --restore-windows11. If a LunaShell instance is running, ask its
        /// background control watcher to exit normally (no activation, no window focus).
        /// If it does not exit within five seconds, terminate it and repair the work area.
        /// Running with no active LunaShell instance simply repairs the work area.
        /// </summary>
        public static void RunCli(Mutex instanceMutex, bool createdNew)
        {
            if (!createdNew)
            {
                try
                {
                    using (EventWaitHandle request = EventWaitHandle.OpenExisting(ShellController.ExitRequestEventName))
                        request.Set();
                }
                catch (Exception ex) { Log.Write("恢复：无法通知正在运行的外壳，将直接强制恢复: " + ex.Message); }

                bool acquired = false;
                try { acquired = instanceMutex.WaitOne(5000); }
                catch (AbandonedMutexException) { acquired = true; }
                if (!acquired)
                {
                    foreach (Process p in Process.GetProcessesByName("LunaShellXP"))
                    {
                        if (p.Id == Process.GetCurrentProcess().Id) continue;
                        try { p.Kill(); } catch (Exception ex) { Log.Write("恢复：结束外壳进程失败: " + ex.Message); }
                    }
                    try { acquired = instanceMutex.WaitOne(2000); }
                    catch (AbandonedMutexException) { acquired = true; }
                }
                if (acquired) { try { instanceMutex.ReleaseMutex(); } catch { } }
            }
            RestoreDesktopEnvironment(null);
        }
    }
}
