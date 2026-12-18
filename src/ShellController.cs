using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace LunaShell
{
    public class FileClipboard
    {
        public readonly List<string> Paths = new List<string>();
        public bool Cut;

        public bool HasFiles { get { return Paths.Count > 0; } }
        public void Clear() { Paths.Clear(); Cut = false; }
    }

    internal static class Core
    {
        public static ShellSettings Settings = new ShellSettings();
        public static ShellController Shell;
        public static readonly FileClipboard Clipboard = new FileClipboard();
        public static bool SuppressWelcome = false;
        // Only set by the explicit --test-no-popup-autohide smoke-test switch: keeps Start
        // menu and context menus open on an isolated automation desktop where foreground
        // activation is unavailable.
        public static bool TestNoPopupAutoHide = false;
        public static IntPtr PreviewActiveHandle = IntPtr.Zero;

        public static string UserDisplayName
        {
            get
            {
                try
                {
                    string name = Environment.UserName;
                    if (string.IsNullOrEmpty(name)) return "Administrator";
                    return name;
                }
                catch { return "Administrator"; }
            }
        }
    }

    internal partial class ShellController : ApplicationContext
    {
        private const int HOTKEY_ID = 0x4C58;
        private const int FALLBACK_HOTKEY_ID = 0x4C59;
        private const int TaskbarHeight = 30;
        public const string ExitRequestEventName = "Local\\LunaShellXP.ExitRequest";
        public const string ReturnRequestEventName = "Local\\LunaShellXP.ReturnToWindows";

        public ShellSettings Settings { get; private set; }
        public TaskbarForm Taskbar { get; private set; }
        public DesktopForm Desktop { get; private set; }
        public StartMenuForm StartMenu { get; private set; }
        public bool IsActive { get; private set; }
        public Rectangle ScreenBounds { get; private set; }
        public Rectangle WorkArea { get; private set; }
        public Rectangle TaskbarBounds { get; private set; }
        public int HotkeyId { get { return HOTKEY_ID; } }
        public bool HotkeyRegistered { get; private set; }
        public int FallbackHotkeyId { get { return FALLBACK_HOTKEY_ID; } }
        public bool FallbackHotkeyRegistered { get; private set; }

        private readonly List<XpWindowForm> windows = new List<XpWindowForm>();
        private readonly List<IntPtr> minimizedByUs = new List<IntPtr>();
        private readonly List<XpWindowForm> minimizedForms = new List<XpWindowForm>();
        private NotifyIcon notifyIcon;
        private ContextMenuStrip trayMenu;
        private System.Windows.Forms.Timer syncTimer;
        private System.Windows.Forms.Timer zorderTimer;
        private IntPtr keyboardHook = IntPtr.Zero;
        private Native.LowLevelKeyboardProc keyboardProc;
        private EventWaitHandle exitRequestEvent;
        private EventWaitHandle returnRequestEvent;
        private Thread controlWatcherThread;
        private bool winDown;
        private int zorderTicks;
        private bool swallowAltTabUp;
        private bool winComboUsed;
        private IntPtr lastActiveWindow = IntPtr.Zero;
        private bool savedWorkAreaValid;
        private Native.RECT savedWorkArea;
        private bool shuttingDown;
        private int tickCount;

        public ShellController(ShellSettings settings)
        {
            Settings = settings;
            ScreenBounds = Screen.PrimaryScreen.Bounds;
            WorkArea = new Rectangle(ScreenBounds.Left, ScreenBounds.Top, ScreenBounds.Width, ScreenBounds.Height - TaskbarHeight);
            TaskbarBounds = new Rectangle(ScreenBounds.Left, ScreenBounds.Bottom - TaskbarHeight, ScreenBounds.Width, TaskbarHeight);

            Taskbar = new TaskbarForm(this);
            Desktop = new DesktopForm(this);
            StartMenu = new StartMenuForm(this);
            SetupTrayIcon();
            syncTimer = new System.Windows.Forms.Timer();
            syncTimer.Interval = 450;
            syncTimer.Tick += SyncTimer_Tick;
            zorderTimer = new System.Windows.Forms.Timer();
            zorderTimer.Interval = 120;
            zorderTimer.Tick += delegate
            {
                if (!IsActive) return;
                zorderTicks++;
                EnsureWindowsShellHidden();
                // Every ~360ms sweep Win11 Settings and the modern shell UI windows too.
                if (zorderTicks % 3 == 0)
                {
                    Win11Shield.Enforce(this);
                    if (Win11Shield.TakeSecurityWindowHit())
                        Taskbar.BeginInvoke((Action)(delegate { if (IsActive && !shuttingDown) ShowSecurityCenter(Taskbar); }));
                    if (Win11Shield.TakeSoundWindowHit())
                        Taskbar.BeginInvoke((Action)(delegate { if (IsActive && !shuttingDown) ShowSoundProperties(Taskbar); }));
                }
            };
        }

        public void Run()
        {
            KeyboardHookFallbackCheck();
            Activate(true);
            syncTimer.Start();
            StartControlWatcher();
            if (!Core.SuppressWelcome)
            {
                Taskbar.BeginInvoke((Action)(delegate { Taskbar.ShowWelcomeBalloon(); }));
            }
            Application.Run(this);
        }

        private void KeyboardHookFallbackCheck()
        {
            // Registration happens after the desktop handle has been created in Activate.
        }

        private void SetupTrayIcon()
        {
            notifyIcon = new NotifyIcon();
            try { notifyIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            if (notifyIcon.Icon == null)
            {
                using (Bitmap b = XpIcons.Get(IconKind.WindowsFlag, 16)) notifyIcon.Icon = Icon.FromHandle(b.GetHicon());
            }
            notifyIcon.Text = "LunaShell XP - Windows XP 桌面外壳";
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("启用 LunaShell XP 桌面", null, delegate { if (!IsActive) Activate(true); });
            trayMenu.Items.Add("返回 Windows 11 桌面", null, delegate { if (IsActive) Deactivate(); });
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("退出 LunaShell XP", null, delegate { ExitShell(); });
            trayMenu.Opening += delegate(object s, System.ComponentModel.CancelEventArgs e)
            {
                trayMenu.Items[0].Enabled = !IsActive;
                trayMenu.Items[1].Enabled = IsActive;
            };
            notifyIcon.ContextMenuStrip = trayMenu;
            notifyIcon.DoubleClick += delegate { ToggleFromHotkey(); };
            notifyIcon.Visible = false;
        }

        // ------------------------------------------------------------------
        // Activation / restoration
        // ------------------------------------------------------------------
        public void Activate(bool minimizeExisting)
        {
            if (shuttingDown || IsActive) return;
            IsActive = true;
            HideWindowsShell();
            // 1) Put our own full-height (48px) topmost cover on screen FIRST. It is
            //    synchronously painted before any slow desktop/icons/activation work.
            Taskbar.Show();
            Taskbar.ApplyActiveState();
            Taskbar.EnsureOnTop();
            Taskbar.Refresh();
            // 2) Strong takeover: keep Explorer's taskbar hidden while LunaShell is active.
            //    Re-hide it here on reactivation too (it was visible on the Windows 11 desktop).
            Windows11Recovery.SuppressWindows11Taskbar();
            Taskbar.EnsureOnTop();
            BootCover.Hide();
            Taskbar.EnsureOnTop();
            zorderTicks = 0;
            if (zorderTimer != null) zorderTimer.Start();
            // 3) Now the expensive desktop/window minimization/activation work.
            Desktop.Show();
            Desktop.SendToDesktopBottom();
            Taskbar.EnsureOnTop();
            foreach (XpWindowForm w in new List<XpWindowForm>(windows))
            {
                if (!w.IsDisposed && !w.Visible) w.Show();
            }
            if (minimizeExisting) MinimizeAllExternal();
            Taskbar.EnsureOnTop();
            InstallKeyboardHook();
            RegisterHotkeyOnce();
            notifyIcon.Visible = false;
            Desktop.Activate();
            lastActiveWindow = Desktop.Handle;
            Desktop.Invalidate();
            Taskbar.Invalidate();
            Taskbar.EnsureOnTop();
            Native.RECT dr, trr;
            Native.GetWindowRect(Desktop.Handle, out dr);
            Native.GetWindowRect(Taskbar.Handle, out trr);
        }

        public void Deactivate()
        {
            if (!IsActive)
            {
                // Even when already inactive, make sure a stale work area is not left behind.
                try { RestoreWindowsShell(); } catch { }
                return;
            }
            HideStartMenu();
            IsActive = false;
            if (zorderTimer != null) zorderTimer.Stop();
            // Keep the low-level hook installed while inactive so Ctrl+Alt+Q can also bring
            // the XP desktop back when RegisterHotKey is unavailable (the hook then only
            // watches that single chord and passes every other key straight through).
            winDown = false;
            winComboUsed = false;
            swallowAltTabUp = false;
            // Every cleanup step is isolated: a failure (e.g. a window that refuses to hide)
            // must never prevent the Windows 11 taskbar/work area from being restored.
            try
            {
                foreach (XpWindowForm w in new List<XpWindowForm>(windows))
                {
                    if (!w.IsDisposed && w.Visible) w.Hide();
                }
            }
            catch (Exception ex) { Log.Write("返回 Windows 11：隐藏内置窗口时出错: " + ex.Message); }
            try { Taskbar.Hide(); } catch (Exception ex) { Log.Write("返回 Windows 11：隐藏任务栏时出错: " + ex.Message); }
            try { Desktop.Hide(); } catch (Exception ex) { Log.Write("返回 Windows 11：隐藏桌面时出错: " + ex.Message); }
            try { RestoreExternalWindows(); } catch (Exception ex) { Log.Write("返回 Windows 11：恢复外部窗口时出错: " + ex.Message); }
            try { RestoreWindowsShell(); } catch (Exception ex) { Log.Write("返回 Windows 11：恢复工作区时出错: " + ex.Message); }
            try { if (notifyIcon != null) notifyIcon.Visible = true; } catch { }
        }

        private void StartControlWatcher()
        {
            // A second command-line instance (--restore-windows11) can request a clean exit
            // or a return to Windows 11 through these named events. This works without any
            // hotkey, tray access, visible window or foreground focus.
            try
            {
                exitRequestEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ExitRequestEventName);
                returnRequestEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ReturnRequestEventName);
                controlWatcherThread = new Thread(delegate()
                {
                    WaitHandle[] waits = new WaitHandle[] { returnRequestEvent, exitRequestEvent };
                    while (true)
                    {
                        int which;
                        try { which = WaitHandle.WaitAny(waits); }
                        catch { break; }
                        try
                        {
                            if (Desktop == null || Desktop.IsDisposed) break;
                            if (which == 1) Desktop.BeginInvoke((Action)(delegate { ExitShell(false); }));
                            else Desktop.BeginInvoke((Action)(delegate { Deactivate(); }));
                        }
                        catch (Exception ex) { Log.Write("外部恢复请求无法送达 UI 线程: " + ex.Message); }
                    }
                });
                controlWatcherThread.IsBackground = true;
                controlWatcherThread.Name = "LunaShell exit/recovery watcher";
                controlWatcherThread.Start();
            }
            catch (Exception ex) { Log.Write("退出控制事件初始化失败: " + ex.Message); }
        }

        private void RegisterHotkeyOnce()
        {
            if (HotkeyRegistered || FallbackHotkeyRegistered) return;
            bool ok = Native.RegisterHotKey(Desktop.Handle, HOTKEY_ID, Native.MOD_CONTROL | Native.MOD_ALT, (uint)Keys.Q);
            HotkeyRegistered = ok;
            if (ok) return;
            int primaryError = Marshal.GetLastWin32Error();
            // Ctrl+Alt+Q is often stolen by IM / gaming overlays. Register an independent
            // secondary chord so returning from Windows 11 never depends only on the low-level hook.
            bool fallbackOk = Native.RegisterHotKey(Desktop.Handle, FALLBACK_HOTKEY_ID, Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_SHIFT, (uint)Keys.Q);
            FallbackHotkeyRegistered = fallbackOk;
            if (fallbackOk) Log.Write("Ctrl+Alt+Q 已被其它程序占用 (Win32 " + primaryError + ")，启用备用热键 Ctrl+Alt+Shift+Q。");
            else Log.Write("Ctrl+Alt+Q 与备用热键 Ctrl+Alt+Shift+Q 均注册失败，由键盘钩子兜底。");
        }

        public void ToggleFromHotkey()
        {
            if (shuttingDown) return;
            if (IsActive) Deactivate(); else Activate(true);
        }

        public void EmergencyExit()
        {
            // Stop every watchdog/input source BEFORE restoring Windows 11 so timers or
            // queued hotkey work cannot re-hide the real taskbar while an error dialog is up.
            shuttingDown = true;
            IsActive = false;
            winDown = false; winComboUsed = false; swallowAltTabUp = false;
            try { if (zorderTimer != null) zorderTimer.Stop(); } catch { }
            try { if (syncTimer != null) syncTimer.Stop(); } catch { }
            try { BootCover.Hide(); } catch { }
            try
            {
                foreach (XpWindowForm w in new List<XpWindowForm>(windows)) { if (!w.IsDisposed) w.Hide(); }
                if (Taskbar != null) Taskbar.Hide();
                if (Desktop != null) Desktop.Hide();
                if (StartMenu != null) StartMenu.Hide();
            }
            catch { }
            try { UninstallKeyboardHook(); } catch { }
            try { RestoreExternalWindows(); } catch { }
            try { RestoreWindowsShell(); } catch { }
            try { UnregisterHotkeys(); } catch { }
        }

        private void UnregisterHotkeys()
        {
            if (Desktop == null || !Desktop.IsHandleCreated) return;
            if (HotkeyRegistered) { Native.UnregisterHotKey(Desktop.Handle, HOTKEY_ID); HotkeyRegistered = false; }
            if (FallbackHotkeyRegistered) { Native.UnregisterHotKey(Desktop.Handle, FALLBACK_HOTKEY_ID); FallbackHotkeyRegistered = false; }
        }

        public void RestartShell()
        {
            ExitShell(true);
        }

        public void ExitShell()
        {
            ExitShell(false);
        }

        public void ExitShell(bool relaunch)
        {
            if (shuttingDown) return;
            // Ask each app window to close; unsaved documents can cancel the exit. This is
            // done WITHOUT reactivating the shell when it is hidden, so "exit" from the
            // Windows 11 tray icon never flashes the XP desktop or minimizes your windows.
            try
            {
                foreach (XpWindowForm w in new List<XpWindowForm>(windows))
                {
                    if (w.IsDisposed) continue;
                    if (w is XpNotepadForm && !((XpNotepadForm)w).ConfirmClose()) return;
                }
            }
            catch (Exception ex)
            {
                Log.Write("退出前检查未保存文档失败: " + ex.Message);
                return;
            }
            shuttingDown = true;
            try { HideStartMenu(); } catch { }
            foreach (XpWindowForm w in new List<XpWindowForm>(windows))
            {
                if (!w.IsDisposed) { try { w.Close(); } catch (Exception ex) { Log.Write("关闭内置窗口出错: " + ex.Message); } }
            }
            IsActive = false;
            winDown = false; winComboUsed = false; swallowAltTabUp = false;
            // Restore Windows 11 first, then release every input hook / hotkey. Each step
            // is isolated so exiting the process can never strand the taskbar or work area.
            try { UninstallKeyboardHook(); } catch { }
            try { RestoreExternalWindows(); } catch (Exception ex) { Log.Write("退出：恢复外部窗口出错: " + ex.Message); }
            try { RestoreWindowsShell(); } catch (Exception ex) { Log.Write("退出：恢复工作区出错: " + ex.Message); }
            try { UnregisterHotkeys(); } catch { }
            try { if (notifyIcon != null) { notifyIcon.Visible = false; notifyIcon.Dispose(); notifyIcon = null; } } catch { }
            try { if (zorderTimer != null) { zorderTimer.Stop(); zorderTimer.Dispose(); zorderTimer = null; } } catch { }
            try { if (syncTimer != null) { syncTimer.Stop(); syncTimer.Dispose(); syncTimer = null; } } catch { }
            try { StartMenu.Dispose(); Desktop.Dispose(); Taskbar.Dispose(); } catch { }
            try { if (exitRequestEvent != null) exitRequestEvent.Dispose(); if (returnRequestEvent != null) returnRequestEvent.Dispose(); } catch { }
            if (relaunch)
            {
                try
                {
                    string exe = Application.ExecutablePath;
                    ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c timeout /t 1 /nobreak >nul & start \"\" \"" + exe + "\" --no-welcome");
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    Process.Start(psi);
                }
                catch (Exception ex) { Log.Write("重新启动外壳失败: " + ex.Message); }
            }
            ExitThread();
        }

        private void HideWindowsShell()
        {
            // We deliberately cover the Windows 11 taskbar and desktop icons with our own
            // topmost/opaque windows instead of hiding them. The real taskbar therefore
            // remains available as a safety net: if LunaShell XP exits or crashes, hiding
            // our taskbar immediately reveals the untouched Windows 11 taskbar again.
            if (!savedWorkAreaValid)
            {
                savedWorkArea = new Native.RECT();
                if (Native.SystemParametersInfo(Native.SPI_GETWORKAREA, 0, ref savedWorkArea, 0)) savedWorkAreaValid = true;
            }
            Native.RECT work = new Native.RECT();
            work.Left = ScreenBounds.Left;
            work.Top = ScreenBounds.Top;
            work.Right = ScreenBounds.Right;
            work.Bottom = ScreenBounds.Bottom - TaskbarHeight;
            Native.SystemParametersInfo(Native.SPI_SETWORKAREA, 0, ref work, Native.SPIF_SENDCHANGE);
        }

        private void RestoreWindowsShell()
        {
            // Derive the real Windows 11 work area from Shell_TrayWnd instead of trusting
            // a saved rectangle (which could itself be stale after a previous hard kill).
            Native.RECT? fallback = null;
            if (savedWorkAreaValid && savedWorkArea.Width > 0 && savedWorkArea.Height > 0) fallback = savedWorkArea;
            Windows11Recovery.RestoreDesktopEnvironment(fallback);
            savedWorkAreaValid = false;
        }

        private void EnsureWindowsShellHidden()
        {
            if (!IsActive) return;
            // Strong takeover: the real Windows 11 taskbar stays hidden (not just covered)
            // for the whole active session. The 48px topmost cover below is still kept in
            // place so explorer restarts / delayed taskbar reveals cannot leak through.
            Windows11Recovery.SuppressWindows11Taskbar();
            // Hidden taskbar = no z-order competition at all. Walking the top-level window
            // chain (~400 windows here) every 120ms is pure CPU burn and was making all
            // redraws/video stutter. Only pay for z-order work if Explorer re-showed the tray.
            if (!Native.IsWindowVisible(Native.FindWindow("Shell_TrayWnd", null))) return;
            // Keep our topmost XP bar + wallpaper collar above the Windows 11 taskbar.
            // Avoid disturbing our own open popup menus / start menu / balloon, which are
            // topmost windows as well and must remain above the taskbar.
            if (StartMenu != null && StartMenu.Visible) return;
            Form af = Form.ActiveForm;
            if (af is XpMenu) return;
            if (Taskbar != null && Taskbar.IsBalloonShowing) return;
            if (Taskbar != null) Taskbar.EnsureAboveShellTaskbar();
        }

        internal static bool IsTaskbarWindowCandidate(IntPtr h)
        {
            if (h == IntPtr.Zero || !Native.IsWindow(h) || !Native.IsWindowVisible(h)) return false;
            if (h == Native.GetShellWindow()) return false;
            if (Native.GetWindow(h, Native.GW_OWNER) != IntPtr.Zero) return false;
            int style = Native.GetWindowLong(h, Native.GWL_EXSTYLE);
            if ((style & Native.WS_EX_TOOLWINDOW) != 0) return false;
            if (Native.IsCloaked(h)) return false;
            if (Native.GetWindowTextLength(h) == 0) return false;
            string cls = Native.GetWindowClass(h);
            string[] skip = new string[] { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "ApplicationManager_ImmersiveShellWindow", "Shell_InputSwitchTopLevelWindow", "MultitaskingViewFrame", "ForegroundStaging", "Xaml_WindowedPopupClass", "TaskListThumbnailWnd", "StartMenuExperienceHost", "ShellExperienceHost", "SearchApp", "SearchHost", "LockScreenBackstopFrame", "DVUI_ModalDialogHost" };
            foreach (string s in skip) if (string.Equals(cls, s, StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        public void MinimizeAllExternal()
        {
            List<IntPtr> toMin = new List<IntPtr>();
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!IsTaskbarWindowCandidate(h)) return true;
                if (!Native.IsIconic(h)) toMin.Add(h);
                return true;
            }, IntPtr.Zero);
            uint myPid = (uint)Process.GetCurrentProcess().Id;
            foreach (IntPtr h in toMin)
            {
                try
                {
                    uint pid;
                    Native.GetWindowThreadProcessId(h, out pid);
                    if (pid == myPid) continue;
                    if (!minimizedByUs.Contains(h)) minimizedByUs.Add(h);
                    Native.ShowWindowAsync(h, Native.SW_MINIMIZE);
                }
                catch { }
            }
        }

        public void RestoreExternalWindows()
        {
            List<IntPtr> copy = new List<IntPtr>(minimizedByUs);
            minimizedByUs.Clear();
            foreach (IntPtr h in copy)
            {
                try
                {
                    if (Native.IsWindow(h) && Native.IsIconic(h)) Native.ShowWindowAsync(h, Native.SW_RESTORE);
                }
                catch { }
            }
        }

        public void ArrangeWindows(int mode)
        {
            if (!IsActive) return;
            HideStartMenu();
            List<XpWindowForm> list = new List<XpWindowForm>();
            foreach (XpWindowForm w in windows)
            {
                if (w.IsDisposed || !w.Visible) continue;
                if (w.WindowState == FormWindowState.Minimized) w.WindowState = FormWindowState.Normal;
                if (w.IsMaximized) w.ToggleMaximize();
                list.Add(w);
            }
            if (list.Count == 0) return;
            Rectangle wa = WorkArea;
            if (mode == 0)
            {
                int step = 28;
                int maxOffset = Math.Max(0, Math.Min((wa.Width - 560) / Math.Max(1, list.Count - 1), (wa.Height - 340) / Math.Max(1, list.Count - 1)));
                if (maxOffset > step) maxOffset = step;
                for (int i = 0; i < list.Count; i++)
                {
                    Rectangle old = list[i].Bounds;
                    Size size = old.Size;
                    if (size.Width < 560) size = new Size(760, 520);
                    if (size.Width > wa.Width) size.Width = wa.Width;
                    if (size.Height > wa.Height) size.Height = wa.Height;
                    int x = wa.Left + 16 + i * maxOffset;
                    int y = wa.Top + 14 + i * maxOffset;
                    if (x + size.Width > wa.Right) x = wa.Right - size.Width;
                    if (y + size.Height > wa.Bottom) y = wa.Bottom - size.Height;
                    list[i].Bounds = new Rectangle(x, y, size.Width, size.Height);
                    list[i].Activate();
                }
                list[list.Count - 1].Activate();
            }
            else if (mode == 1)
            {
                // Tile horizontally: two columns.
                int cols = (int)Math.Ceiling(Math.Sqrt(list.Count));
                int rows = (int)Math.Ceiling(list.Count / (double)cols);
                int gap = 4;
                int cw = (wa.Width - gap * (cols + 1)) / cols;
                int ch = (wa.Height - gap * (rows + 1)) / rows;
                for (int i = 0; i < list.Count; i++)
                {
                    int c = i % cols, r = i / cols;
                    list[i].Bounds = new Rectangle(wa.Left + gap + c * (cw + gap), wa.Top + gap + r * (ch + gap), cw, ch);
                }
            }
            else
            {
                // Tile vertically: stacked stripes.
                int gap = 4;
                int ch = (wa.Height - gap * (list.Count + 1)) / list.Count;
                for (int i = 0; i < list.Count; i++)
                    list[i].Bounds = new Rectangle(wa.Left + gap, wa.Top + gap + i * (ch + gap), wa.Width - gap * 2, ch);
            }
            Taskbar.RefreshTasks();
        }

        public void ToggleShowDesktop()
        {
            if (!IsActive) return;
            HideStartMenu();
            List<XpWindowForm> toMin = new List<XpWindowForm>();
            foreach (XpWindowForm w in windows)
            {
                if (!w.IsDisposed && w.Visible && w.WindowState != FormWindowState.Minimized) toMin.Add(w);
            }
            bool anyExternal = false;
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (IsTaskbarWindowCandidate(h) && !Native.IsIconic(h))
                {
                    uint pid; Native.GetWindowThreadProcessId(h, out pid);
                    if (pid != (uint)Process.GetCurrentProcess().Id) { anyExternal = true; return false; }
                }
                return true;
            }, IntPtr.Zero);

            if (toMin.Count > 0 || anyExternal)
            {
                foreach (XpWindowForm w in toMin)
                {
                    w.WindowState = FormWindowState.Minimized;
                    if (!minimizedForms.Contains(w)) minimizedForms.Add(w);
                }
                MinimizeAllExternal();
                Desktop.Activate();
            }
            else
            {
                foreach (XpWindowForm w in new List<XpWindowForm>(minimizedForms))
                {
                    if (!w.IsDisposed && w.Visible) w.WindowState = FormWindowState.Normal;
                }
                minimizedForms.Clear();
                RestoreExternalWindows();
                Desktop.Activate();
            }
        }

        private void CleanupMinimizedTracking()
        {
            for (int i = minimizedByUs.Count - 1; i >= 0; i--)
            {
                IntPtr h = minimizedByUs[i];
                if (!Native.IsWindow(h)) minimizedByUs.RemoveAt(i);
                else if (!Native.IsIconic(h)) minimizedByUs.RemoveAt(i);
            }
            for (int i = minimizedForms.Count - 1; i >= 0; i--)
            {
                XpWindowForm f = minimizedForms[i];
                if (f.IsDisposed || !f.Visible || f.WindowState != FormWindowState.Minimized) minimizedForms.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------
        // Keyboard hook / hotkeys
        // ------------------------------------------------------------------
        private void InstallKeyboardHook()
        {
            if (keyboardHook != IntPtr.Zero) return;
            keyboardProc = KeyboardHookProc;
            keyboardHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, keyboardProc, Native.GetModuleHandle(null), 0);
            if (keyboardHook == IntPtr.Zero) Log.Write("SetWindowsHookEx(WH_KEYBOARD_LL) 失败");
            winDown = false;
            winComboUsed = false;
        }

        private void UninstallKeyboardHook()
        {
            if (keyboardHook != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(keyboardHook);
                keyboardHook = IntPtr.Zero;
            }
            winDown = false;
        }

        private IntPtr KeyboardHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                Native.KBDLLHOOKSTRUCT k = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                int vk = (int)k.vkCode;
                int msg = wParam.ToInt32();
                bool down = msg == Native.WM_KEYDOWN || msg == Native.WM_SYSKEYDOWN;
                bool up = msg == Native.WM_KEYUP || msg == Native.WM_SYSKEYUP;

                if (!IsActive)
                {
                    swallowAltTabUp = false;
                    if (down && vk == (int)Keys.Q && !HotkeyRegistered && (Native.GetAsyncKeyState(Native.VK_CONTROL) & 0x8000) != 0 && (Native.GetAsyncKeyState(Native.VK_MENU) & 0x8000) != 0)
                    {
                        Native.PostMessage(Desktop.Handle, Native.WM_HOTKEY, (IntPtr)HOTKEY_ID, IntPtr.Zero);
                        return (IntPtr)1;
                    }
                    return Native.CallNextHookEx(keyboardHook, nCode, wParam, lParam);
                }

                if (vk == Native.VK_LWIN || vk == Native.VK_RWIN)
                {
                    if (down)
                    {
                        if (!winDown) { winDown = true; winComboUsed = false; }
                    }
                    else if (up)
                    {
                        bool toggle = winDown && !winComboUsed;
                        winDown = false;
                        if (toggle && Desktop != null) Native.PostMessage(Desktop.Handle, Native.WM_APP_TOGGLE_START, IntPtr.Zero, IntPtr.Zero);
                    }
                    return (IntPtr)1;
                }

                // Replace the Windows 11 Task Switcher with a simple XP-style Alt+Tab cycle
                // through our own top-level windows. Shift+Alt+Tab cycles backwards. The
                // original key events are swallowed so Task View can never appear.
                if (vk == (int)Keys.Tab && (down || up))
                {
                    if (down && (Native.GetAsyncKeyState(Native.VK_MENU) & 0x8000) != 0)
                    {
                        swallowAltTabUp = true;
                        bool backward = (Native.GetAsyncKeyState(Native.VK_SHIFT) & 0x8000) != 0;
                        Native.PostMessage(Desktop.Handle, Native.WM_APP_CYCLE_WINDOW, backward ? new IntPtr(1) : IntPtr.Zero, IntPtr.Zero);
                        return (IntPtr)1;
                    }
                    if (up && swallowAltTabUp) { swallowAltTabUp = false; return (IntPtr)1; }
                }

                if (winDown && (down || up))
                {
                    // Do not swallow the modifier keys themselves: their physical state must
                    // stay consistent for Alt+Tab, Ctrl+Alt+Q, etc. Any real Win+<key>
                    // combination is fully consumed below, so Windows never sees Win+<key>.
                    if (vk == Native.VK_CONTROL || vk == Native.VK_MENU || vk == Native.VK_SHIFT)
                    {
                        if (down) winComboUsed = true;
                        return Native.CallNextHookEx(keyboardHook, nCode, wParam, lParam);
                    }
                    if (down)
                    {
                        bool repeatedTab = vk == (int)Keys.Tab;
                        if (!winComboUsed || repeatedTab)
                        {
                            winComboUsed = true;
                            int m = 0;
                            IntPtr arg = IntPtr.Zero;
                            switch (vk)
                            {
                                case (int)Keys.E: m = Native.WM_APP_OPEN_EXPLORER; break;
                                case (int)Keys.D: m = Native.WM_APP_SHOW_DESKTOP; break;
                                case (int)Keys.R: m = Native.WM_APP_RUN; break;
                                case (int)Keys.F: m = Native.WM_APP_FIND; break;          // XP Search (replaces Win+S / Win+F)
                                case (int)Keys.S: m = Native.WM_APP_FIND; break;          // replaces Windows Search
                                case (int)Keys.Q: m = Native.WM_APP_FIND; break;          // legacy Win+Q search
                                case (int)Keys.I: m = Native.WM_APP_OPEN_DISPLAY; break;  // replaces Windows Settings
                                case (int)Keys.A: m = Native.WM_APP_OPEN_CONTROL_PANEL; break; // replaces Quick Settings
                                case (int)Keys.X: m = Native.WM_APP_OPEN_SYSTEM; break;   // replaces Win+X Quick Link menu
                                case (int)Keys.P: m = Native.WM_APP_OPEN_DISPLAY; break;  // replaces Project pane
                                case (int)Keys.Tab:
                                    m = Native.WM_APP_CYCLE_WINDOW;
                                    arg = (Native.GetAsyncKeyState(Native.VK_SHIFT) & 0x8000) != 0 ? new IntPtr(1) : IntPtr.Zero;
                                    break;
                            }
                            if (m != 0) Native.PostMessage(Desktop.Handle, m, arg, IntPtr.Zero);
                        }
                    }
                    // Swallow every non-modifier key while Win is held, including unknown
                    // shortcuts such as Win+V, Win+., Win+L, Win+PrintScreen, etc. This keeps
                    // Windows 11 shell surfaces from appearing instead of typing stray letters.
                    return (IntPtr)1;
                }

                if (down && vk == (int)Keys.Q && !HotkeyRegistered)
                {
                    if ((Native.GetAsyncKeyState(Native.VK_CONTROL) & 0x8000) != 0 && (Native.GetAsyncKeyState(Native.VK_MENU) & 0x8000) != 0)
                    {
                        Native.PostMessage(Desktop.Handle, Native.WM_HOTKEY, (IntPtr)HOTKEY_ID, IntPtr.Zero);
                        return (IntPtr)1;
                    }
                }
            }
            return Native.CallNextHookEx(keyboardHook, nCode, wParam, lParam);
        }

        private void SyncTimer_Tick(object sender, EventArgs e)
        {
            tickCount++;
            // Windows can silently drop a low-level hook that ever misses its timeout.
            // Re-arm it every ~9 seconds; while inactive this is the lifeline back into XP.
            if (tickCount % 20 == 0)
            {
                if (keyboardHook != IntPtr.Zero) { try { Native.UnhookWindowsHookEx(keyboardHook); } catch { } keyboardHook = IntPtr.Zero; }
                winDown = false; winComboUsed = false; swallowAltTabUp = false;
                InstallKeyboardHook();
                if (!HotkeyRegistered && !FallbackHotkeyRegistered) RegisterHotkeyOnce();
            }
            if (!IsActive) return;
            CleanupMinimizedTracking();
            // prune closed windows from our own list
            for (int i = windows.Count - 1; i >= 0; i--) if (windows[i].IsDisposed) windows.RemoveAt(i);
            Taskbar.RefreshTasks();
        }

        // ------------------------------------------------------------------
        // Window registry and helpers
        // ------------------------------------------------------------------
        public void RegisterWindow(XpWindowForm form)
        {
            if (!windows.Contains(form))
            {
                windows.Add(form);
                form.Activated += delegate { lastActiveWindow = form.Handle; };
            }
            if (Taskbar != null) Taskbar.RefreshTasks();
        }

        public void UnregisterWindow(XpWindowForm form)
        {
            windows.Remove(form);
            minimizedForms.Remove(form);
            if (lastActiveWindow == form.Handle) lastActiveWindow = Desktop != null ? Desktop.Handle : IntPtr.Zero;
            if (Taskbar != null) Taskbar.RefreshTasks();
        }

        public List<XpWindowForm> GetWindowList()
        {
            List<XpWindowForm> list = new List<XpWindowForm>();
            foreach (XpWindowForm w in windows) if (!w.IsDisposed) list.Add(w);
            return list;
        }

        public void NotifyWindowActivated(XpWindowForm form)
        {
            if (form != null) lastActiveWindow = form.Handle;
        }

        public bool IsActiveModalFor(Form f)
        {
            if (f == null) return false;
            Form af = Form.ActiveForm;
            if (af == f) return true;
            if (lastActiveWindow != f.Handle) return false;
            return (af is XpMenu) || (af is StartMenuForm);
        }

        public XpWindowForm FindWindowByHandle(IntPtr handle)
        {
            foreach (XpWindowForm w in windows) if (!w.IsDisposed && w.Handle == handle) return w;
            return null;
        }

        public IWin32Window GetDialogOwner(IWin32Window hint)
        {
            Form hintForm = hint as Form;
            if (hintForm != null && hintForm.Visible && !(hintForm is XpMenu)) return hintForm;
            Form active = Form.ActiveForm;
            if (active != null && active.Visible && !(active is XpMenu) && !(active is StartMenuForm)) return active;
            XpWindowForm last = null;
            if (lastActiveWindow != IntPtr.Zero) last = FindWindowByHandle(lastActiveWindow);
            if (last != null && last.Visible) return last;
            // When the shell is hidden behind Windows 11 there is no visible owner. Returning
            // null lets callers show their prompt top-most (e.g. unsaved Notepad on exit).
            if (Taskbar != null && Taskbar.Visible) return Taskbar;
            return null;
        }

        public DialogResult ShowDialog(Form dialog, IWin32Window ownerHint)
        {
            HideStartMenu();
            IWin32Window owner = GetDialogOwner(ownerHint);
            if (owner == null) { dialog.TopMost = true; return dialog.ShowDialog(); }
            return dialog.ShowDialog(owner);
        }

        public void ShowMessage(IWin32Window ownerHint, string text, string caption)
        {
            XpMessageBox.Info(GetDialogOwner(ownerHint), text, caption);
        }

        public void ShowError(IWin32Window ownerHint, string text, string caption)
        {
            XpMessageBox.Error(GetDialogOwner(ownerHint), text, caption);
        }

        // ------------------------------------------------------------------
        // Start menu
        // ------------------------------------------------------------------
        public void ToggleStartMenu()
        {
            if (!IsActive) return;
            if (StartMenu.Visible) HideStartMenu();
            else ShowStartMenu();
        }

        public void ShowStartMenu()
        {
            if (!IsActive) return;
            StartMenu.PreparePosition();
            StartMenu.Show();
            StartMenu.Activate();
            Taskbar.Invalidate();
        }

        public void HideStartMenu()
        {
            if (StartMenu != null && StartMenu.Visible)
            {
                StartMenu.HideWithoutClosing();
            }
            if (Taskbar != null) Taskbar.Invalidate();
        }

        public void NotifyStartMenuHidden()
        {
            if (Taskbar != null) Taskbar.Invalidate();
        }

        public void OpenAllProgramsMenu(Point buttonScreenPoint, List<XpMenuItem> items)
        {
            HideStartMenu();
            XpMenu.ShowAt(buttonScreenPoint, items);
        }

        // ------------------------------------------------------------------
        // Applications
        // ------------------------------------------------------------------
        public Point NextWindowLocation(int w, int h)
        {
            int cascade = windows.Count % 7;
            Rectangle wa = WorkArea;
            int x = wa.Left + Math.Max(10, (wa.Width - w) / 2 - 110) + cascade * 24;
            int y = wa.Top + Math.Max(10, (wa.Height - h) / 2 - 70) + cascade * 22;
            if (x + w > wa.Right) x = Math.Max(wa.Left, wa.Right - w);
            if (y + h > wa.Bottom) y = Math.Max(wa.Top, wa.Bottom - h);
            return new Point(x, y);
        }

        private void PresentWindow(XpWindowForm w, int width, int height)
        {
            HideStartMenu();
            w.StartPosition = FormStartPosition.Manual;
            Point loc = NextWindowLocation(width, height);
            w.Location = loc;
            w.Show();
            w.Activate();
            lastActiveWindow = w.Handle;
        }

        public void OpenExplorer(string path)
        {
            XpExplorerForm f = new XpExplorerForm(path);
            PresentWindow(f, 900, 590);
        }

        public void OpenExplorerSpecial(SpecialLocation location)
        {
            XpExplorerForm f = new XpExplorerForm(location);
            PresentWindow(f, 900, 590);
        }

        public void OpenNotepad(string path)
        {
            XpNotepadForm f = new XpNotepadForm(path);
            PresentWindow(f, 720, 520);
        }

        public void OpenImageViewer(string path)
        {
            XpImageViewerForm f = new XpImageViewerForm(path);
            PresentWindow(f, 860, 640);
        }

        public void OpenCalculator()
        {
            XpCalculatorForm f = new XpCalculatorForm();
            PresentWindow(f, 300, 366);
        }

        public void OpenSearch(string folder)
        {
            XpSearchForm f = new XpSearchForm(folder);
            PresentWindow(f, 820, 570);
        }

        public void OpenInternetExplorer()
        {
            HideStartMenu();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("https://www.bing.com/");
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                ShowError(Taskbar, "无法启动默认浏览器。\r\n" + ex.Message, "Internet Explorer");
            }
        }

        public void OpenPaint()
        {
            HideStartMenu();
            try
            {
                Process.Start(new ProcessStartInfo("mspaint.exe") { UseShellExecute = true });
            }
            catch (Exception ex) { ShowError(Taskbar, "无法启动“画图”。\r\n" + ex.Message, "画图"); }
        }

        public void OpenCommandPrompt()
        {
            HideStartMenu();
            try { Process.Start(new ProcessStartInfo("cmd.exe") { UseShellExecute = true }); }
            catch (Exception ex) { ShowError(Taskbar, "无法启动命令提示符。\r\n" + ex.Message, "命令提示符"); }
        }

        public void ShowRunDialog(IWin32Window ownerHint)
        {
            using (XpRunDialog dlg = new XpRunDialog()) ShowDialog(dlg, ownerHint);
        }

        public void ShowDisplayProperties(IWin32Window ownerHint)
        {
            using (XpDisplayPropertiesDialog dlg = new XpDisplayPropertiesDialog()) ShowDialog(dlg, ownerHint);
        }

        public void ShowHelp(IWin32Window ownerHint)
        {
            using (XpHelpDialog dlg = new XpHelpDialog()) ShowDialog(dlg, ownerHint);
        }

        public void ShowAbout(IWin32Window ownerHint)
        {
            using (XpAboutDialog dlg = new XpAboutDialog()) ShowDialog(dlg, ownerHint);
        }

        public void ShowPowerDialog(IWin32Window ownerHint)
        {
            using (XpPowerDialog dlg = new XpPowerDialog(this)) ShowDialog(dlg, ownerHint);
        }

        public void ShowSystemProperties(IWin32Window ownerHint)
        {
            using (XpSystemPropertiesDialog dlg = new XpSystemPropertiesDialog()) ShowDialog(dlg, ownerHint);
        }

        public void ShowDateTime(IWin32Window ownerHint)
        {
            using (XpDateTimeDialog dlg = new XpDateTimeDialog()) ShowDialog(dlg, ownerHint);
        }

        public void ShowProperties(string path, IWin32Window ownerHint)
        {
            using (XpPropertiesDialog dlg = new XpPropertiesDialog(path)) ShowDialog(dlg, ownerHint);
        }

        public void RefreshWallpaper()
        {
            WallpaperPainter.Invalidate();
            Desktop.ReloadIconsAndInvalidate();
            Taskbar.Invalidate();
        }

        public void ApplySettings()
        {
            Settings.Save();
            RefreshWallpaper();
        }

        public void ToggleDesktopFiles()
        {
            Settings.ShowDesktopFiles = !Settings.ShowDesktopFiles;
            Settings.Save();
            Desktop.ReloadIconsAndInvalidate();
        }

        public void ActivateExternal(IntPtr hwnd)
        {
            try
            {
                if (hwnd != IntPtr.Zero && hwnd != IntPtr.Zero)
                {
                    if (Native.IsIconic(hwnd)) Native.ShowWindow(hwnd, Native.SW_RESTORE);
                    Native.SetForegroundWindow(hwnd);
                }
            }
            catch { }
        }

        /// <summary>
        /// XP-style Alt+Tab replacement: cycle through our visible top-level windows. With
        /// no own windows, focus returns to the desktop. Shift+Alt+Tab cycles backwards.
        /// </summary>
        public void CycleXpWindows(bool backward)
        {
            if (!IsActive) return;
            List<XpWindowForm> list = new List<XpWindowForm>();
            foreach (XpWindowForm w in windows)
            {
                if (w.IsDisposed || !w.Visible || !w.IsTaskbarWindow || w.Owner != null) continue;
                list.Add(w);
            }
            if (list.Count == 0) { Desktop.Activate(); return; }
            int idx = list.IndexOf(Form.ActiveForm as XpWindowForm);
            int next = backward ? (idx <= 0 ? list.Count - 1 : idx - 1) : (idx + 1) % list.Count;
            XpWindowForm target = list[next];
            if (target.WindowState == FormWindowState.Minimized) target.WindowState = FormWindowState.Normal;
            target.Activate();
        }

        public void ShowXpNotice(string title, string message, IWin32Window ownerHint)
        {
            try { XpMessageBox.Info(GetDialogOwner(ownerHint), message, title); } catch { }
        }

        /// <summary>
        /// Reversible bridge for Windows 11 settings requests. Instead of opening the modern
        /// Settings app, route the request to the matching XP Luna dialog or to XP Control
        /// Panel. Also catches ms-settings:, control.exe ... and *.cpl commands from Run or
        /// Explorer so they cannot bypass the shell's Win11 shield.
        /// </summary>
        public bool OpenWindowsSettingsInXp(string target, IWin32Window ownerHint)
        {
            string t = (target ?? string.Empty).Trim().Trim('"').ToLowerInvariant();
            if (t.Length == 0) return false;
            if (t.StartsWith("windowsdefender:") || t.StartsWith("windowsdefender://") || t.Contains("windowsdefender") || t.Contains("wscui.cpl"))
            {
                ShowSecurityCenter(ownerHint);
                return true;
            }
            if (t.StartsWith("ms-settings"))
            {
                if (t.Contains("windowsdefender") || t.Contains("windowssecurity") || t.Contains("securityhealth"))
                {
                    ShowSecurityCenter(ownerHint);
                    return true;
                }
                if (t.Contains("sound") || t.Contains("audio") || t.Contains("volume") || t.Contains("speech") || t.Contains("voice"))
                {
                    ShowSoundProperties(ownerHint);
                    return true;
                }
                if (t.Contains("display") || t.Contains("project") || t.Contains("nightlight")) { ShowDisplayProperties(ownerHint); return true; }
                if (t.Contains("dateandtime") || t.Contains("timeanddate") || t.Contains("time") || t.Contains("region") || t.Contains("language")) { ShowDateTime(ownerHint); return true; }
                if (t.Contains("about") || t.Contains("system") || t.Contains("activation") || t.Contains("update") || t.Contains("recovery")) { ShowSystemProperties(ownerHint); return true; }
                OpenExplorerSpecial(SpecialLocation.ControlPanel); return true;
            }
            if (t.EndsWith(".cpl") || t.Contains(".cpl,") || t.StartsWith("control.exe ") || t.StartsWith("control "))
            {
                if (t.Contains("mmsys.cpl")) { ShowSoundProperties(ownerHint); return true; }
                if (t.Contains("wscui.cpl")) { ShowSecurityCenter(ownerHint); return true; }
                if (t.Contains("desk.cpl")) { ShowDisplayProperties(ownerHint); return true; }
                if (t.Contains("timedate.cpl")) { ShowDateTime(ownerHint); return true; }
                if (t.Contains("sysdm.cpl")) { ShowSystemProperties(ownerHint); return true; }
                OpenExplorerSpecial(SpecialLocation.ControlPanel); return true;
            }
            return false;
        }

        public void OpenExternalFile(string path)
        {
            HideStartMenu();
            if (OpenWindowsSettingsInXp(path, GetDialogOwner(Taskbar))) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(path);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                ShowError(Taskbar, "Windows 找不到文件“" + path + "”。\r\n请确定文件名是否正确后，再试一次。\r\n\r\n" + ex.Message, "LunaShell XP");
            }
        }

        public void OpenPathOrUrl(string target, IWin32Window ownerHint)
        {
            // Open in the shell environment, preferring our XP applications for known types.
            string t = (target ?? string.Empty).Trim().Trim('"');
            if (t.Length == 0) return;
            string lower = t.ToLowerInvariant();
            if (OpenWindowsSettingsInXp(t, ownerHint)) return;
            if (lower == "notepad" || lower == "notepad.exe") { OpenNotepad(null); return; }
            if (lower == "calc" || lower == "calc.exe") { OpenCalculator(); return; }
            if (lower == "sndvol" || lower == "sndvol.exe") { ShowSoundProperties(ownerHint); return; }
            if (lower == "explorer" || lower == "explorer.exe") { OpenExplorerSpecial(SpecialLocation.MyComputer); return; }
            if (lower == "control" || lower == "control.exe") { OpenExplorerSpecial(SpecialLocation.ControlPanel); return; }
            string expanded = Environment.ExpandEnvironmentVariables(t);
            if (File.Exists(expanded) || Directory.Exists(expanded))
            {
                if (Directory.Exists(expanded)) { OpenExplorer(expanded); return; }
                string ext = (Path.GetExtension(expanded) ?? string.Empty).ToLowerInvariant();
                if (ShellIcons.IsTextExtension(ext)) { OpenNotepad(expanded); return; }
                if (ShellIcons.IsImageExtension(ext)) { OpenImageViewer(expanded); return; }
                OpenExternalFile(expanded);
                return;
            }
            if (expanded.IndexOf("://", StringComparison.Ordinal) > 0 || lower.StartsWith("mailto:"))
            {
                try { Process.Start(new ProcessStartInfo(expanded) { UseShellExecute = true }); }
                catch (Exception ex) { ShowError(GetDialogOwner(ownerHint), "Windows 无法打开该 Internet 地址。\r\n" + ex.Message, "运行"); }
                return;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(expanded);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                ShowError(GetDialogOwner(ownerHint), "Windows 找不到文件“" + t + "”。请确定文件名是否正确后，再试一次。\r\n\r\n" + ex.Message, "运行");
            }
        }
    }
}
