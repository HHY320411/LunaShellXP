using System;
using System.Threading;
using System.Windows.Forms;

namespace LunaShell
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\LunaShellXP.SingleInstance", out createdNew))
            {
                bool restoreWindows11 = false, suppressWelcome = false, testNoAutoHide = false;
                int previewIndex = -1;
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--restore-windows11", StringComparison.OrdinalIgnoreCase)) restoreWindows11 = true;
                    else if (string.Equals(args[i], "--no-welcome", StringComparison.OrdinalIgnoreCase)) suppressWelcome = true;
                    else if (string.Equals(args[i], "--test-no-popup-autohide", StringComparison.OrdinalIgnoreCase)) testNoAutoHide = true;
                    else if (string.Equals(args[i], "--render-preview", StringComparison.OrdinalIgnoreCase)) previewIndex = i;
                }

                // Emergency / scripted return to Windows 11. Works both when LunaShellXP is
                // running (request a clean exit; force-kill + repair only if it is hung) and
                // when it is not running at all (repair the Windows 11 taskbar/work area).
                if (restoreWindows11)
                {
                    Windows11Recovery.RunCli(mutex, createdNew);
                    return;
                }
                if (!createdNew)
                {
                    MessageBox.Show("LunaShell XP 已经在运行。\r\n\r\n按 Ctrl+Alt+Q 可在 XP 桌面与 Windows 11 之间切换。\r\n如果热键或托盘不可用，请运行“恢复Windows11.cmd”。", "LunaShell XP", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // These three WinForms calls must precede creation of ANY window handle.
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    Log.Write("UI 线程异常:\r\n" + e.Exception);
                    try { if (Core.Shell != null) Core.Shell.EmergencyExit(); } catch { }
                    try { BootCover.Hide(); } catch { }
                    try { Windows11Recovery.RestoreDesktopEnvironment(null); } catch { }
                    try { MessageBox.Show("LunaShell XP 遇到错误，已尝试恢复 Windows 11 任务栏。\r\n\r\n" + e.Exception.Message + "\r\n\r\n详细信息已写入：\r\n" + Log.LogPath, "LunaShell XP", MessageBoxButtons.OK, MessageBoxIcon.Error); } catch { }
                    Application.Exit();
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    Log.Write("未处理异常:\r\n" + (e.ExceptionObject == null ? "unknown" : e.ExceptionObject.ToString()));
                    try { if (Core.Shell != null) Core.Shell.EmergencyExit(); } catch { }
                    try { BootCover.Hide(); } catch { }
                    try { Windows11Recovery.RestoreDesktopEnvironment(null); } catch { }
                };

                Core.SuppressWelcome = suppressWelcome;
                Core.TestNoPopupAutoHide = testNoAutoHide;

                if (previewIndex >= 0 && previewIndex + 1 < args.Length)
                {
                    try
                    {
                        Core.Settings = ShellSettings.Load();
                        UiPreview.Run(args[previewIndex + 1]);
                    }
                    catch (Exception ex) { Log.Write("生成预览失败:\r\n" + ex); }
                    return;
                }

                bool bootStarted = false;
                try
                {
                    Core.Settings = ShellSettings.Load();
                    // Early safety net: if anything fails after we touch the real taskbar,
                    // the OS tears the process down through ProcessExit and this restores it.
                    AppDomain.CurrentDomain.ProcessExit += delegate
                    {
                        try { BootCover.Hide(); } catch { }
                        try { Windows11Recovery.RestoreDesktopEnvironment(null); } catch { }
                    };
                    Application.ApplicationExit += delegate
                    {
                        try { if (Core.Shell != null) Core.Shell.EmergencyExit(); } catch { }
                        try { BootCover.Hide(); } catch { }
                        try { Windows11Recovery.RestoreDesktopEnvironment(null); } catch { }
                    };

                    bootStarted = true;
                    // Hide the real taskbar at the earliest safe moment, then immediately show
                    // a lightweight topmost blue cover. The real XP taskbar (a 48px window with
                    // a wallpaper collar) replaces the cover once it has been synchronously painted.
                    // The taskbar stays hidden while LunaShell is active (strong XP takeover) and
                    // is restored by every deactivate/exit/error/recovery path.
                    Windows11Recovery.SuppressWindows11Taskbar();
                    BootCover.Show();

                    Core.Shell = new ShellController(Core.Settings);
                    Core.Shell.Run();
                }
                catch (Exception ex)
                {
                    Log.Write("启动或运行失败:\r\n" + ex);
                    try { if (Core.Shell != null) Core.Shell.EmergencyExit(); } catch { }
                    try { BootCover.Hide(); } catch { }
                    try { Windows11Recovery.RestoreDesktopEnvironment(null); } catch { }
                    try { MessageBox.Show("LunaShell XP 无法启动或已异常退出。\r\n\r\n" + ex.Message + "\r\n\r\n详细信息已写入：\r\n" + Log.LogPath, "LunaShell XP", MessageBoxButtons.OK, MessageBoxIcon.Error); } catch { }
                }
                finally
                {
                    if (bootStarted)
                    {
                        try { BootCover.Hide(); } catch { }
                        try { Windows11Recovery.RestoreDesktopEnvironment(null); } catch { }
                    }
                }
            }
        }
    }
}
