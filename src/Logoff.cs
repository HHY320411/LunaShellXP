using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LunaShell
{
    /// <summary>
    /// Minimal P/Invoke wrapper for a normal, non-forced Windows logoff. It only enables
    /// SeShutdownPrivilege for this process and calls ExitWindowsEx(EWX_LOGOFF, 0).
    /// It never touches accounts, services, policies, lock screen or UAC.
    /// </summary>
    internal static class WindowsLogoffNative
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct LUID { public uint LowPart; public int HighPart; }

        [StructLayout(LayoutKind.Sequential)]
        private struct TOKEN_PRIVILEGES { public uint PrivilegeCount; public LUID Luid; public uint Attributes; }

        [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool CloseHandle(IntPtr handle);
        [DllImport("advapi32.dll", SetLastError = true)] private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)] private static extern bool LookupPrivilegeValue(string system, string name, out LUID luid);
        [DllImport("advapi32.dll", SetLastError = true)] private static extern bool AdjustTokenPrivileges(IntPtr token, bool disableAll, ref TOKEN_PRIVILEGES state, int bufferLength, IntPtr previous, IntPtr returnedLength);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool ExitWindowsEx(uint flags, uint reason);

        private static bool EnableShutdownPrivilege(out int error)
        {
            error = 0;
            IntPtr token;
            if (!OpenProcessToken(GetCurrentProcess(), 0x0028, out token))
            {
                error = Marshal.GetLastWin32Error();
                return false;
            }
            try
            {
                LUID luid;
                if (!LookupPrivilegeValue(null, "SeShutdownPrivilege", out luid))
                {
                    error = Marshal.GetLastWin32Error();
                    return false;
                }
                TOKEN_PRIVILEGES tp = new TOKEN_PRIVILEGES();
                tp.PrivilegeCount = 1;
                tp.Luid = luid;
                tp.Attributes = 0x00000002; // SE_PRIVILEGE_ENABLED
                if (!AdjustTokenPrivileges(token, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero))
                {
                    error = Marshal.GetLastWin32Error();
                    return false;
                }
                error = Marshal.GetLastWin32Error();
                // ERROR_NOT_ALL_ASSIGNED: the account is not granted SeShutdownPrivilege.
                if (error == 1300) return false;
                error = 0;
                return true;
            }
            finally { CloseHandle(token); }
        }

        public static bool RequestLogoff(out int error)
        {
            if (!EnableShutdownPrivilege(out error)) return false;
            // EWX_LOGOFF = 0x00000000. Deliberately NO EWX_FORCE / EWX_FORCEIFHUNG:
            // other apps keep their chance to prompt or veto a logoff.
            if (!ExitWindowsEx(0x00000000, 0)) { error = Marshal.GetLastWin32Error(); return false; }
            error = 0;
            return true;
        }
    }

    /// <summary>XP-style "Log Off Windows" chooser opened from the Start menu footer.</summary>
    internal class XpLogoffDialog : XpWindowForm
    {
        private readonly ShellController shell;
        private int hoverIndex = -1;
        private int pressedIndex = -1;
        private const int OptionW = 156, OptionH = 126;

        public XpLogoffDialog(ShellController controller)
        {
            shell = controller;
            IsDialogWindow = true;
            WindowIconKind = IconKind.Logoff;
            Text = "注销 Windows";
            SetFixedSize(400, 258);
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintDialog(e.Graphics); };
            Body.MouseMove += delegate(object s, MouseEventArgs e)
            {
                int h = HitOption(e.Location);
                if (h != hoverIndex) { hoverIndex = h; Body.Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Body.Invalidate(); }
            };
            Body.MouseLeave += delegate { if (hoverIndex != -1) { hoverIndex = -1; Body.Invalidate(); } };
            Body.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) pressedIndex = HitOption(e.Location); Body.Invalidate(); };
            Body.MouseUp += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                int p = pressedIndex; pressedIndex = -1; Body.Invalidate();
                if (p >= 0 && p == HitOption(e.Location)) Choose(p);
            };
        }

        private Rectangle OptionRect(int i)
        {
            int total = OptionW * 2 + 14;
            int startX = (Body.Width - total) / 2;
            return new Rectangle(startX + i * (OptionW + 14), 62, OptionW, OptionH);
        }

        private int HitOption(Point p)
        {
            for (int i = 0; i < 2; i++) if (OptionRect(i).Contains(p)) return i;
            return -1;
        }

        private void Choose(int index)
        {
            DialogResult = DialogResult.OK;
            Close();
            if (index == 0) shell.Deactivate();
            else if (index == 1) shell.RequestWindowsLogoff();
        }

        private void PaintDialog(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            Rectangle full = new Rectangle(0, 0, Body.Width, Body.Height);
            using (LinearGradientBrush bg = new LinearGradientBrush(full, Color.FromArgb(13, 78, 203), Color.FromArgb(9, 55, 164), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(4);
                cb.Colors = new Color[] { Color.FromArgb(13, 82, 211), Color.FromArgb(34, 116, 235), Color.FromArgb(23, 92, 216), Color.FromArgb(9, 54, 161) };
                cb.Positions = new float[] { 0f, 0.36f, 0.66f, 1f };
                bg.InterpolationColors = cb;
                g.FillRectangle(bg, full);
            }
            using (LinearGradientBrush glow = new LinearGradientBrush(new Rectangle(0, 0, Body.Width, 100), Color.FromArgb(62, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                g.FillRectangle(glow, 0, 0, Body.Width, 100);
            using (Pen top = new Pen(Color.FromArgb(125, 185, 224, 255))) g.DrawLine(top, 0, 0, Body.Width, 0);
            DialogPaint.Text(g, "注销 Windows", Theme.FontBigTitle, Color.White, 0, 12, Body.Width, 24, StringAlignment.Center, StringAlignment.Center);
            DialogPaint.Text(g, "您希望执行什么操作？", Theme.FontUi, Color.FromArgb(215, 232, 247, 255), 0, 37, Body.Width, 18, StringAlignment.Center, StringAlignment.Center);
            string[] labels = new string[] { "切换用户", "注销" };
            string[] subs = new string[] { "返回 Windows 11 桌面", "结束当前 Windows 会话" };
            IconKind[] icons = new IconKind[] { IconKind.Logoff, IconKind.User };
            for (int i = 0; i < 2; i++)
            {
                Rectangle r = OptionRect(i);
                bool hot = i == hoverIndex;
                bool pressed = i == pressedIndex;
                if (hot)
                {
                    using (GraphicsPath hp = Theme.RoundRect(new RectangleF(r.X, r.Y, r.Width, r.Height), 8f))
                    {
                        using (SolidBrush hb = new SolidBrush(Color.FromArgb(pressed ? 75 : 38, 255, 255, 255))) g.FillPath(hb, hp);
                        using (Pen pen = new Pen(Color.FromArgb(150, 215, 235, 255), 1.5f)) g.DrawPath(pen, hp);
                    }
                }
                Rectangle circle = new Rectangle(r.X + (r.Width - 72) / 2, r.Y + 8, 72, 72);
                using (GraphicsPath cp = new GraphicsPath())
                {
                    cp.AddEllipse(circle);
                    using (LinearGradientBrush cb = new LinearGradientBrush(circle, Color.FromArgb(95, 255, 255, 255), Color.FromArgb(22, 255, 255, 255), LinearGradientMode.Vertical)) g.FillPath(cb, cp);
                    using (Pen pen = new Pen(Color.FromArgb(170, 234, 244, 255), 2f)) g.DrawPath(pen, cp);
                }
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(XpIcons.Get(icons[i], 50), new Rectangle(circle.X + 11, circle.Y + 11, 50, 50));
                DialogPaint.Text(g, labels[i], Theme.FontUiBold, Color.White, r.X, r.Y + 85, r.Width, 20, StringAlignment.Center, StringAlignment.Center);
                DialogPaint.Text(g, subs[i], Theme.FontSmall, Color.FromArgb(225, 224, 239, 255), r.X, r.Y + 104, r.Width, 18, StringAlignment.Center, StringAlignment.Center);
            }
            DialogPaint.Text(g, "注销后显示 Windows 11 登录界面；操作前请保存所有工作。", Theme.FontSmall, Color.FromArgb(200, 222, 238, 255), 10, Body.Height - 24, Body.Width - 20, 18, StringAlignment.Center, StringAlignment.Center);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
        }
    }

    /// <summary>Short XP-styled logoff transition shown only while we prepare the normal Windows logoff.</summary>
    internal sealed class XpLogoffScreenForm : Form
    {
        private readonly ShellController shell;
        private readonly System.Windows.Forms.Timer timer;

        public XpLogoffScreenForm(ShellController controller)
        {
            shell = controller;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Bounds = Screen.PrimaryScreen.Bounds;
            TopMost = true;
            BackColor = Color.FromArgb(12, 66, 180);
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 900;
            timer.Tick += delegate
            {
                timer.Stop();
                if (shell != null) shell.CommitWindowsLogoff(this);
            };
            Shown += delegate { timer.Start(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle r = ClientRectangle;
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, r.Width, r.Height + 1), Color.FromArgb(8, 62, 170), Color.FromArgb(17, 95, 207), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { Color.FromArgb(7, 49, 145), Color.FromArgb(25, 108, 222), Color.FromArgb(7, 49, 145) };
                cb.Positions = new float[] { 0f, 0.5f, 1f };
                bg.InterpolationColors = cb;
                g.FillRectangle(bg, r);
            }
            int cx = r.Width / 2;
            int cy = r.Height / 2;
            using (Bitmap flag = XpIcons.Get(IconKind.WindowsFlag, 96))
                g.DrawImage(flag, new Rectangle(cx - 48, cy - 150, 96, 96));
            using (Font big = new Font("宋体", 22f, FontStyle.Bold))
            using (Font small = new Font("宋体", 10f, FontStyle.Regular))
            {
                DialogPaint.Text(g, "正在注销...", big, Color.White, 0, cy - 34, r.Width, 42, StringAlignment.Center, StringAlignment.Center);
                DialogPaint.Text(g, "正在保存设置并关闭当前 Windows 会话", small, Color.FromArgb(220, 232, 250), 0, cy + 14, r.Width, 24, StringAlignment.Center, StringAlignment.Center);
            }
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(170, 222, 236, 255)))
            using (Font f = new Font("Tahoma", 8.25f, FontStyle.Regular))
                g.DrawString("LunaShell XP", f, tb, new RectangleF(0, r.Height - 40, r.Width, 20), new StringFormat { Alignment = StringAlignment.Center });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && timer != null) { try { timer.Stop(); timer.Dispose(); } catch { } }
            base.Dispose(disposing);
        }
    }
}
