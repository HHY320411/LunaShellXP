using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace LunaShell
{
    internal class TaskInfo
    {
        public IntPtr Hwnd;
        public XpWindowForm Form;
        public string Title = string.Empty;
        public Image Icon;
        public bool Active;
        public bool External;
    }

    internal class TaskbarForm : Form
    {
        private readonly ShellController shell;
        private List<TaskInfo> tasks = new List<TaskInfo>();
        private string lastSignature = string.Empty;
        private string clockText = string.Empty;

        // Windows XP Luna defaults: a 30px taskbar, Start button flush left and no
        // Quick Launch toolbar (it is disabled by default on a fresh XP installation).
        private const int StartW = 100;
        private const int TaskStart = StartW + 4;
        private const int ButtonH = 24;

        private int hoverZone = -1;
        private int hoverIndex = -1;
        private int pressedZone = -1;
        private int pressedIndex = -1;
        private XpBalloonForm balloon;
        private static readonly Font UserFont = new Font("宋体", 11f, FontStyle.Bold);
        // The XP bar is 30px, but the Windows 11 taskbar underneath is 48px tall (in this
        // process's virtualized coordinates). The window is extended upward by `barInset`
        // and that strip is painted as the desktop wallpaper, so Windows 11's taskbar can
        // never peek out above the XP bar even while Explorer temporarily raises it.
        private const int BarHeight = 30;
        private readonly int barInset = 18;

        public TaskbarForm(ShellController controller)
        {
            shell = controller;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            barInset = ComputeBarInset(controller);
            Bounds = new Rectangle(controller.TaskbarBounds.X, controller.TaskbarBounds.Y - barInset,
                controller.TaskbarBounds.Width, controller.TaskbarBounds.Height + barInset);
            TopMost = true;
            BackColor = Color.FromArgb(30, 100, 212);
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        private static int ComputeBarInset(ShellController controller)
        {
            try
            {
                IntPtr tray = Native.FindWindow("Shell_TrayWnd", null);
                Native.RECT tr;
                if (tray != IntPtr.Zero && Native.GetWindowRect(tray, out tr))
                {
                    int barTop = controller.TaskbarBounds.Top;
                    // Cover the full height of the real Windows 11 taskbar (normally 48px:
                    // 866..914 logical while our XP bar is 884..914).
                    if (tr.Top < barTop && tr.Top >= controller.ScreenBounds.Bottom - 96)
                        return Math.Min(60, barTop - tr.Top);
                }
            }
            catch { }
            return 18;
        }

        public bool IsBalloonShowing
        {
            get { return balloon != null && !balloon.IsDisposed && balloon.Visible; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW so it never shows in Alt+Tab
                return cp;
            }
        }

        public void ApplyActiveState()
        {
            clockText = CurrentClockText();
            RefreshTasks();
            EnsureOnTop();
            Invalidate();
        }

        public void EnsureOnTop()
        {
            if (IsDisposed || !IsHandleCreated || !Visible) return;
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }

        private static bool IsWindowAbove(IntPtr aboveCandidate, IntPtr below)
        {
            // Walk from `below` towards the top of the Z-order. If our candidate appears
            // in that chain, it is above the Windows 11 taskbar.
            for (IntPtr h = Native.GetWindow(below, Native.GW_HWNDPREV); h != IntPtr.Zero; h = Native.GetWindow(h, Native.GW_HWNDPREV))
                if (h == aboveCandidate) return true;
            return false;
        }

        /// <summary>
        /// Cheap Z-order watchdog: most ticks our taskbar is already above Explorer's
        /// taskbar and nothing is changed. If Windows 11's Shell_TrayWnd temporarily rose
        /// above us (animation, Win-key overlay, shell startup), bring the whole 48px cover
        /// back to the top of the topmost band immediately.
        /// </summary>
        public void EnsureAboveShellTaskbar()
        {
            if (IsDisposed || !IsHandleCreated || !Visible) return;
            IntPtr tray = Native.FindWindow("Shell_TrayWnd", null);
            if (tray == IntPtr.Zero) return;
            if (IsWindowAbove(Handle, tray)) return;
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            if (!IsWindowAbove(Handle, tray))
            {
                // Some Windows 11 shells ignore HWND_TOPMOST when the window is already
                // topmost. Dropping the band for one call reliably reorders it to the top.
                Native.SetWindowPos(Handle, Native.HWND_NOTOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
                Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            }
        }

        private string CurrentClockText()
        {
            return DateTime.Now.ToString(Core.Settings.ShowClockSeconds ? "HH:mm:ss" : "HH:mm");
        }

        private int ClockWidth(string text)
        {
            return Math.Max(44, TextRenderer.MeasureText(text, Theme.FontClock).Width + 8);
        }

        private int TrayWidth()
        {
            return 70 + ClockWidth(clockText.Length == 0 ? CurrentClockText() : clockText);
        }

        private int TrayLeft()
        {
            return Width - TrayWidth();
        }

        private int ClockLeft()
        {
            return TrayLeft() + 62;
        }

        private int ClockRight()
        {
            return Width - 8;
        }

        private int ButtonWidth(int count)
        {
            int avail = TrayLeft() - TaskStart - 4;
            if (count <= 0) return 0;
            int w = (avail - (count - 1) * 2) / count;
            if (w > 160) w = 160;
            if (w < 60) w = 60;
            return w;
        }

        private Rectangle TaskRect(int index)
        {
            int w = ButtonWidth(tasks.Count);
            return new Rectangle(TaskStart + index * (w + 2), 3, w, ButtonH);
        }

        public void RefreshTasks()
        {
            if (IsDisposed || !IsHandleCreated) return;
            List<TaskInfo> list = new List<TaskInfo>();
            IntPtr fg = Native.GetForegroundWindow();
            foreach (XpWindowForm w in shell.GetWindowList())
            {
                if (w.IsDisposed || !w.IsTaskbarWindow) continue;
                if (w.Owner != null) continue;
                TaskInfo ti = new TaskInfo();
                ti.Hwnd = w.Handle;
                ti.Form = w;
                ti.Title = w.Text ?? string.Empty;
                ti.Icon = w.WindowIconImage != null ? w.WindowIconImage : XpIcons.Get(w.WindowIconKind, 16);
                ti.Active = fg == w.Handle || w.WindowState == FormWindowState.Minimized && Form.ActiveForm == w;
                ti.External = false;
                list.Add(ti);
            }
            uint myPid = (uint)Process.GetCurrentProcess().Id;
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!ShellController.IsTaskbarWindowCandidate(h)) return true;
                uint pid;
                Native.GetWindowThreadProcessId(h, out pid);
                if (pid == myPid) return true;
                TaskInfo ti = new TaskInfo();
                ti.Hwnd = h;
                ti.Title = Native.GetWindowTitle(h);
                ti.Icon = ShellIcons.GetWindowIcon(h, 16);
                ti.Active = fg == h;
                ti.External = true;
                list.Add(ti);
                return true;
            }, IntPtr.Zero);

            string nowClock = CurrentClockText();
            StringBuilder sb = new StringBuilder();
            sb.Append(nowClock).Append('|').Append(shell.StartMenu.Visible ? '1' : '0').Append('|');
            foreach (TaskInfo t in list) sb.Append(t.Hwnd.ToInt64()).Append(',').Append(t.Active ? '1' : '0').Append(',').Append(t.Title).Append(';');
            string sig = sb.ToString();
            tasks = list;
            clockText = nowClock;
            if (sig != lastSignature)
            {
                lastSignature = sig;
                Invalidate();
            }
            else Invalidate(new Rectangle(Math.Max(0, TrayLeft()), barInset, Width - Math.Max(0, TrayLeft()), BarHeight));
        }

        private void UpdateHover(Point p)
        {
            int zone, index;
            GetZone(p, out zone, out index);
            if (zone != hoverZone || index != hoverIndex)
            {
                hoverZone = zone; hoverIndex = index;
                Cursor = zone == 1 || zone == 4 || zone == 5 || zone == 6 || zone == 7 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        private void GetZone(Point p, out int zone, out int index)
        {
            zone = -1; index = -1;
            p.Y -= barInset;
            if (p.Y < 0 || p.Y > BarHeight) return;
            if (p.X < StartW) { zone = 1; return; }
            if (p.X < TaskStart) return;
            if (p.X >= TrayLeft())
            {
                if (new Rectangle(TrayLeft() + 4, 4, 22, 22).Contains(p)) { zone = 5; return; }
                if (new Rectangle(TrayLeft() + 27, 4, 22, 22).Contains(p)) { zone = 6; return; }
                if (p.X >= ClockLeft() - 2) { zone = 7; return; }
                zone = 8; return;
            }
            int bw = ButtonWidth(tasks.Count);
            int taskAreaWidth = tasks.Count * (bw + 2);
            if (p.X >= TaskStart && p.X < TaskStart + taskAreaWidth && tasks.Count > 0)
            {
                int idx = (p.X - TaskStart) / (bw + 2);
                if (idx >= 0 && idx < tasks.Count)
                {
                    Rectangle r = new Rectangle(TaskStart + idx * (bw + 2), 0, bw, BarHeight);
                    if (r.Contains(p)) { zone = 4; index = idx; return; }
                }
            }
            zone = 0;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            UpdateHover(e.Location);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverZone != -1) { hoverZone = -1; hoverIndex = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                int z, i;
                GetZone(e.Location, out z, out i);
                pressedZone = z; pressedIndex = i;
                hoverZone = z; hoverIndex = i;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int z, i;
            GetZone(e.Location, out z, out i);
            if (e.Button == MouseButtons.Left)
            {
                int pz = pressedZone, pi = pressedIndex;
                pressedZone = -1; pressedIndex = -1;
                Invalidate();
                if (z == pz && i == pi && z != -1) ExecuteZone(z, i);
            }
            else if (e.Button == MouseButtons.Right)
            {
                Point screen = PointToScreen(e.Location);
                if (z == 1) ShowStartButtonMenu(screen);
                else if (z == 4 && i >= 0 && i < tasks.Count) ShowTaskMenu(i, screen);
                else ShowTaskbarMenu(screen);
            }
        }

        private void ExecuteZone(int zone, int index)
        {
            if (zone == 1)
            {
                shell.ToggleStartMenu();
            }
            else if (zone == 4 && index >= 0 && index < tasks.Count)
            {
                ActivateTask(tasks[index]);
            }
            else if (zone == 5)
            {
                shell.ShowAbout(this);
            }
            else if (zone == 6)
            {
                shell.ShowXpNotice("声音和音频设备", "XP 接管模式已屏蔽 Windows 11 的现代声音设置。\r\n\r\n音量图标位于 XP 任务栏的通知区域；音频驱动仍由 Windows 11 提供。\r\n按 Ctrl+Alt+Q 返回 Windows 11 后可调整更多声音设备。", this);
            }
            else if (zone == 7)
            {
                shell.ShowDateTime(this);
            }
        }

        private void ActivateTask(TaskInfo task)
        {
            if (task == null) return;
            if (task.Form != null)
            {
                XpWindowForm w = task.Form;
                if (w.IsDisposed) return;
                if (Native.GetForegroundWindow() == w.Handle && w.WindowState != FormWindowState.Minimized)
                    w.MinimizeWindow();
                else
                    w.RestoreAndActivate();
                RefreshTasks();
                return;
            }
            IntPtr h = task.Hwnd;
            if (!Native.IsWindow(h)) { RefreshTasks(); return; }
            if (Native.GetForegroundWindow() == h && !Native.IsIconic(h)) Native.ShowWindowAsync(h, Native.SW_MINIMIZE);
            else
            {
                if (Native.IsIconic(h)) Native.ShowWindowAsync(h, Native.SW_RESTORE);
                else Native.ShowWindowAsync(h, Native.SW_SHOW);
                Native.SetForegroundWindow(h);
            }
            RefreshTasks();
        }

        private void ShowTaskMenu(int index, Point screen)
        {
            if (index < 0 || index >= tasks.Count) return;
            TaskInfo t = tasks[index];
            List<XpMenuItem> list = new List<XpMenuItem>();
            bool minimized = t.Form != null ? t.Form.WindowState == FormWindowState.Minimized : Native.IsIconic(t.Hwnd);
            bool maximized = t.Form != null ? t.Form.IsMaximized : Native.IsZoomed(t.Hwnd);
            bool canMax = t.Form != null ? t.Form.CanMaximize : true;
            list.Add(XpMenuItem.Make("还原(R)", delegate
            {
                if (t.Form != null) { if (t.Form.WindowState == FormWindowState.Minimized) t.Form.RestoreAndActivate(); }
                else Native.ShowWindowAsync(t.Hwnd, Native.SW_RESTORE);
                RefreshTasks();
            }).DisableIf(!minimized && !maximized));
            list.Add(XpMenuItem.Make("移动(M)", delegate { }).Disable());
            list.Add(XpMenuItem.Make("大小(S)", delegate { }).Disable());
            list.Add(XpMenuItem.Make("最小化(N)", delegate
            {
                if (t.Form != null) t.Form.MinimizeWindow(); else Native.ShowWindowAsync(t.Hwnd, Native.SW_MINIMIZE);
                RefreshTasks();
            }).DisableIf(minimized));
            list.Add(XpMenuItem.Make("最大化(X)", delegate
            {
                if (t.Form != null) { if (!t.Form.IsMaximized) { t.Form.RestoreAndActivate(); if (t.Form.CanMaximize) t.Form.ToggleMaximize(); } }
                else Native.ShowWindowAsync(t.Hwnd, Native.SW_MAXIMIZE);
                RefreshTasks();
            }).DisableIf(!canMax || maximized));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("关闭(C)", delegate
            {
                if (t.Form != null) t.Form.Close(); else Native.PostMessage(t.Hwnd, 0x0010, IntPtr.Zero, IntPtr.Zero);
                RefreshTasks();
            }));
            XpMenu.ShowAt(screen, list);
        }

        private void ShowTaskbarMenu(Point screen)
        {
            List<XpMenuItem> list = new List<XpMenuItem>();
            list.Add(XpMenuItem.Make("层叠窗口(D)", delegate { shell.ArrangeWindows(0); }));
            list.Add(XpMenuItem.Make("横向平铺窗口(H)", delegate { shell.ArrangeWindows(1); }));
            list.Add(XpMenuItem.Make("纵向平铺窗口(V)", delegate { shell.ArrangeWindows(2); }));
            list.Add(XpMenuItem.Make("显示桌面(S)", delegate { shell.ToggleShowDesktop(); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("任务管理器(K)", IconKind.Window, delegate
            {
                try { Process.Start(new ProcessStartInfo("taskmgr.exe") { UseShellExecute = true }); }
                catch (Exception ex) { XpMessageBox.Error(shell.GetDialogOwner(this), "无法启动任务管理器。\r\n" + ex.Message, "任务管理器"); }
            }));
            list.Add(XpMenuItem.Check("锁定任务栏(L)", Core.Settings.LockTaskbar, delegate { Core.Settings.LockTaskbar = !Core.Settings.LockTaskbar; Core.Settings.Save(); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("属性(R)", IconKind.Display, delegate { shell.ShowDisplayProperties(this); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("返回 Windows 11 (Ctrl+Alt+Q)", IconKind.Logoff, delegate { shell.Deactivate(); }));
            XpMenu.ShowAt(screen, list);
        }

        private void ShowStartButtonMenu(Point screen)
        {
            List<XpMenuItem> list = new List<XpMenuItem>();
            list.Add(XpMenuItem.Make("资源管理器(E)", IconKind.Folder, delegate { shell.OpenExplorerSpecial(SpecialLocation.MyComputer); }));
            list.Add(XpMenuItem.Make("搜索(S)", IconKind.Search, delegate { shell.OpenSearch(null); }));
            list.Add(XpMenuItem.Make("运行(R)...", IconKind.Run, delegate { shell.ShowRunDialog(this); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("显示桌面(D)", IconKind.Desktop, delegate { shell.ToggleShowDesktop(); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("返回 Windows 11", IconKind.Logoff, delegate { shell.Deactivate(); }));
            list.Add(XpMenuItem.Make("退出 LunaShell XP...", IconKind.Power, delegate { shell.ExitShell(); }));
            XpMenu.ShowAt(screen, list);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            // Upper collar: paint the real desktop wallpaper slice so the 48px window is
            // visually identical to the classic 30px taskbar while masking the taller
            // Windows 11 taskbar underneath.
            if (barInset > 0)
            {
                GraphicsState cs = g.Save();
                try
                {
                    g.SetClip(new Rectangle(0, 0, Width, barInset), CombineMode.Intersect);
                    if (shell != null && shell.Desktop != null)
                        shell.Desktop.PaintScreenRegion(g, new Rectangle(Left, Top, Width, barInset), 0, 0);
                    else
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(28, 108, 190))) g.FillRectangle(b, 0, 0, Width, barInset);
                }
                finally { g.Restore(cs); }
            }
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(new Rectangle(0, barInset, Width, BarHeight), CombineMode.Intersect);
                g.TranslateTransform(0, barInset);
                PaintBar(g);
            }
            finally { g.Restore(state); }
        }

        /// <summary>Paints only the classic 30px XP bar (used by the off-screen previewer).</summary>
        public void PaintBarForPreview(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            PaintBar(g);
        }

        private void PaintBar(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Authentic XP Luna taskbar gradient: overall #245EDC blue with a bright top rim
            // and deep #1941A5 bottom edge (pixel colors sampled from the original XP taskbar).
            using (LinearGradientBrush tb = new LinearGradientBrush(new Rectangle(0, 0, Width, BarHeight + 1), Color.FromArgb(56, 136, 233), Color.FromArgb(25, 65, 165), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(9);
                cb.Colors = new Color[] { Color.FromArgb(56, 136, 233), Color.FromArgb(73, 147, 230), Color.FromArgb(48, 123, 229), Color.FromArgb(39, 101, 220), Color.FromArgb(34, 87, 213), Color.FromArgb(36, 94, 220), Color.FromArgb(38, 99, 224), Color.FromArgb(30, 80, 196), Color.FromArgb(25, 65, 165) };
                cb.Positions = new float[] { 0f, 0.06f, 0.12f, 0.18f, 0.27f, 0.52f, 0.83f, 0.94f, 1f };
                tb.InterpolationColors = cb;
                g.FillRectangle(tb, 0, 0, Width, BarHeight);
            }
            using (Pen topLine = new Pen(Color.FromArgb(95, 176, 225, 255))) g.DrawLine(topLine, StartW, 1, Width, 1);

            // task buttons
            int bw = ButtonWidth(tasks.Count);
            for (int i = 0; i < tasks.Count; i++)
            {
                Rectangle tr = TaskRect(i);
                if (tr.Right > TrayLeft() - 1) break;
                TaskInfo t = tasks[i];
                bool active = t.Active;
                bool hot = hoverZone == 4 && hoverIndex == i;
                bool pressed = (pressedZone == 4 && pressedIndex == i) || active;
                Color top, mid, bottom, border;
                if (pressed)
                {
                    top = hot ? Color.FromArgb(31, 86, 190) : Color.FromArgb(29, 77, 172);
                    mid = Color.FromArgb(27, 71, 163);
                    bottom = Color.FromArgb(22, 58, 142);
                    border = Color.FromArgb(16, 47, 126);
                }
                else if (hot)
                {
                    top = Color.FromArgb(86, 155, 247); mid = Color.FromArgb(54, 121, 233); bottom = Color.FromArgb(38, 100, 216); border = Color.FromArgb(28, 82, 190);
                }
                else
                {
                    top = Color.FromArgb(62, 136, 242); mid = Color.FromArgb(40, 104, 221); bottom = Color.FromArgb(34, 86, 199); border = Color.FromArgb(27, 75, 181);
                }
                using (GraphicsPath p = Theme.RoundRect(new RectangleF(tr.X, tr.Y, tr.Width - 1, tr.Height), 3f))
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(tr.X, tr.Y, tr.Width, tr.Height + 1), top, bottom, LinearGradientMode.Vertical))
                    {
                        ColorBlend cb = new ColorBlend(3);
                        cb.Colors = new Color[] { top, mid, bottom };
                        cb.Positions = new float[] { 0f, 0.48f, 1f };
                        b.InterpolationColors = cb;
                        g.FillPath(b, p);
                    }
                    using (Pen bp = new Pen(border)) g.DrawPath(bp, p);
                    if (!pressed)
                    {
                        using (Pen gl = new Pen(Color.FromArgb(70, 255, 255, 255))) g.DrawLine(gl, 4, 2, tr.Width - 5, 2);
                    }
                }
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(t.Icon, new Rectangle(tr.X + 7, tr.Y + 4, 16, 16));
                Rectangle textRect = new Rectangle(tr.X + 28, tr.Y + 2, Math.Max(10, tr.Width - 34), tr.Height - 3);
                using (StringFormat sf = new StringFormat())
                using (SolidBrush shadow = new SolidBrush(Color.FromArgb(100, 0, 22, 90)))
                using (SolidBrush text = new SolidBrush(Color.White))
                {
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    if (!pressed)
                        g.DrawString(t.Title, Theme.FontUi, shadow, new RectangleF(textRect.X + 1, textRect.Y + 1, textRect.Width, textRect.Height), sf);
                    g.DrawString(t.Title, Theme.FontUi, text, textRect, sf);
                }
            }

            // notification area
            DrawTray(g);
            // start button on top of everything else (left)
            DrawStartButton(g);
        }

        private void DrawStartButton(Graphics g)
        {
            bool hot = hoverZone == 1 || shell.StartMenu.Visible;
            bool pressed = (pressedZone == 1) || shell.StartMenu.Visible;
            Image sprite = XpAssets.Get("start-button-sprite.png");
            if (sprite != null)
            {
                int state = pressed ? 2 : (hot ? 1 : 0);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(sprite, new Rectangle(0, 0, StartW, BarHeight), 0, state * 33, 99, 33, GraphicsUnit.Pixel);
            }
            else
            {
                using (GraphicsPath p = Theme.RoundRect(new RectangleF(0, 0, StartW, BarHeight), 10f))
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, StartW, BarHeight + 1), Color.FromArgb(140, 192, 142), Color.FromArgb(52, 131, 53), LinearGradientMode.Vertical))
                {
                    g.FillPath(b, p);
                    using (Pen bp = new Pen(Color.FromArgb(15, 79, 15))) g.DrawPath(bp, p);
                }
            }
            // Original Windows flag artwork (25x20)
            Image logo = XpAssets.Get("start-logo.png");
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (logo != null) g.DrawImage(logo, new Rectangle(8, 5, 25, 20));
            else g.DrawImage(XpIcons.Get(IconKind.WindowsFlag, 22), new Rectangle(9, 4, 22, 22));
            // Chinese Luna caption in bold italic white with soft dark-green drop shadow
            using (StringFormat sf = new StringFormat())
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(105, 12, 55, 14)))
            using (SolidBrush tb = new SolidBrush(Color.White))
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.DrawString("开始", Theme.FontStart, sh, new RectangleF(38, 4, 56, 25), sf);
                g.DrawString("开始", Theme.FontStart, tb, new RectangleF(37, 3, 56, 25), sf);
            }
        }

        private void DrawTray(Graphics g)
        {
            int left = TrayLeft();
            int cw = ClockWidth(clockText);
            // XP notification area: brighter cyan-blue gradient than the rest of the taskbar.
            using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(left, 0, Width - left + 1, BarHeight + 1), Color.FromArgb(25, 185, 243), Color.FromArgb(9, 91, 201), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(6);
                cb.Colors = new Color[] { Color.FromArgb(22, 173, 240), Color.FromArgb(25, 185, 243), Color.FromArgb(15, 142, 234), Color.FromArgb(13, 154, 239), Color.FromArgb(17, 157, 234), Color.FromArgb(9, 91, 201) };
                cb.Positions = new float[] { 0f, 0.05f, 0.25f, 0.68f, 0.86f, 1f };
                b.InterpolationColors = cb;
                g.FillRectangle(b, left, 0, Width - left, BarHeight);
            }
            using (Pen sep = new Pen(Color.FromArgb(8, 56, 158))) g.DrawLine(sep, left, 1, left, BarHeight - 2);
            using (Pen sepHi = new Pen(Color.FromArgb(85, 123, 213, 255))) g.DrawLine(sepHi, left + 1, 1, left + 1, BarHeight - 2);
            using (Pen top = new Pen(Color.FromArgb(95, 190, 236, 255))) g.DrawLine(top, left + 2, 1, Width, 1);
            // hover backgrounds
            if (hoverZone == 5 || pressedZone == 5) DrawTrayHover(g, new Rectangle(left + 4, 4, 22, 22));
            if (hoverZone == 6 || pressedZone == 6) DrawTrayHover(g, new Rectangle(left + 27, 4, 22, 22));
            if (hoverZone == 7 || pressedZone == 7) DrawTrayHover(g, new Rectangle(ClockLeft() - 3, 3, ClockRight() - ClockLeft() + 5, 24));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Image logo = XpAssets.Get("start-logo.png");
            if (logo != null) g.DrawImage(logo, new Rectangle(left + 7, 8, 17, 14));
            else g.DrawImage(XpIcons.Get(IconKind.WindowsFlag, 16), new Rectangle(left + 7, 7, 16, 16));
            g.DrawImage(XpIcons.Get(IconKind.Volume, 16), new Rectangle(left + 30, 7, 16, 16));
            // clock
            using (StringFormat sf = new StringFormat())
            using (SolidBrush text = new SolidBrush(Color.White))
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(95, 0, 28, 100)))
            {
                sf.Alignment = StringAlignment.Far;
                sf.LineAlignment = StringAlignment.Center;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                RectangleF cr = new RectangleF(left + 61, 0, Width - left - 61 - 8, BarHeight);
                g.DrawString(clockText, Theme.FontClock, sh, new RectangleF(cr.X + 1, cr.Y + 1, cr.Width, cr.Height), sf);
                g.DrawString(clockText, Theme.FontClock, text, cr, sf);
            }
        }

        private void DrawTrayHover(Graphics g, Rectangle r)
        {
            using (GraphicsPath p = Theme.RoundRect(new RectangleF(r.X, r.Y, r.Width, r.Height), 3f))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(45, 255, 255, 255))) g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(95, 190, 232, 255))) g.DrawPath(pen, p);
            }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_MOUSEACTIVATE = 0x0021;
            if (m.Msg == WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)3; // MA_NOACTIVATE: keep the foreground app active when clicking the taskbar
                return;
            }
            if (m.Msg == 0x0084 && barInset > 0)
            {
                // WM_NCHITTEST: make the wallpaper collar click-through to our own desktop
                // window so the extra mask strip behaves exactly like the old 30px bar.
                long lp = m.LParam.ToInt64();
                int sx = (short)(lp & 0xFFFF), sy = (short)((lp >> 16) & 0xFFFF);
                Point client = PointToClient(new Point(sx, sy));
                if (client.Y < barInset) { m.Result = new IntPtr(-1); return; } // HTTRANSPARENT
            }
            base.WndProc(ref m);
        }

        public void ShowWelcomeBalloon()
        {
            if (balloon != null && !balloon.IsDisposed) { balloon.Close(); balloon = null; }
            balloon = new XpBalloonForm("LunaShell XP", "Windows XP 经典桌面已启用。\r\n按 Ctrl+Alt+Q 可随时返回 Windows 11。");
            Rectangle wa = shell.WorkArea;
            balloon.Location = new Point(Math.Max(wa.Left + 8, shell.ScreenBounds.Right - balloon.Width - 14), shell.TaskbarBounds.Top - balloon.Height - 8);
            balloon.Show();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (balloon != null && !balloon.IsDisposed) balloon.Close();
            base.OnFormClosed(e);
        }
    }

    internal class XpBalloonForm : Form
    {
        private readonly string title;
        private readonly string message;
        private readonly System.Windows.Forms.Timer timer;
        private Rectangle closeRect;
        private bool closeHover;

        public XpBalloonForm(string titleText, string messageText)
        {
            title = titleText;
            message = messageText;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(255, 255, 225);
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(284, 88);
            closeRect = new Rectangle(Width - 23, 6, 16, 16);
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 9000;
            timer.Tick += delegate { timer.Stop(); Close(); };
            Shown += delegate { timer.Start(); };
            FormClosed += delegate { timer.Stop(); timer.Dispose(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            g.Clear(Color.FromArgb(255, 255, 225));
            using (Pen border = new Pen(Color.FromArgb(135, 132, 104))) g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            using (Pen inner = new Pen(Color.FromArgb(255, 255, 246))) g.DrawRectangle(inner, 1, 1, Width - 3, Height - 3);
            g.DrawImage(XpIcons.Get(IconKind.WindowsFlag, 16), 10, 9, 16, 16);
            Theme.DrawString(g, title, Theme.FontUiBold, Theme.ControlText, 32, 8);
            using (SolidBrush tb = new SolidBrush(Theme.ControlText))
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.Word;
                g.DrawString(message, Theme.FontUi, tb, new RectangleF(14, 32, Width - 28, Height - 38), sf);
            }
            using (Pen xp = new Pen(closeHover ? Color.FromArgb(190, 40, 20) : Color.FromArgb(105, 101, 82), 1.5f))
            {
                g.DrawLine(xp, closeRect.X + 4, closeRect.Y + 4, closeRect.X + 11, closeRect.Y + 11);
                g.DrawLine(xp, closeRect.X + 11, closeRect.Y + 4, closeRect.X + 4, closeRect.Y + 11);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool h = closeRect.Contains(e.Location);
            if (h != closeHover) { closeHover = h; Invalidate(closeRect); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (closeRect.Contains(e.Location)) Close();
        }
    }

}
