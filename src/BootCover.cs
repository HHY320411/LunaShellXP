using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LunaShell
{
    /// <summary>
    /// Temporary 48px topmost cover shown during the few hundred milliseconds between
    /// hiding Explorer's taskbar at process start and our real XP taskbar being painted.
    /// It completes the "no Windows 11 taskbar flash" guarantee without leaving the
    /// bottom of the screen empty while WinForms/resources are being initialized.
    /// </summary>
    internal sealed class BootCoverForm : Form
    {
        public BootCoverForm(Rectangle bounds)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Bounds = bounds;
            TopMost = true;
            BackColor = Color.FromArgb(32, 96, 210);
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            Rectangle r = ClientRectangle;
            using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, r.Width, r.Height + 1), Color.FromArgb(56, 136, 233), Color.FromArgb(25, 65, 165), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(4);
                cb.Colors = new Color[] { Color.FromArgb(73, 147, 230), Color.FromArgb(39, 101, 220), Color.FromArgb(34, 87, 213), Color.FromArgb(25, 65, 165) };
                cb.Positions = new float[] { 0f, 0.25f, 0.55f, 1f };
                b.InterpolationColors = cb;
                g.FillRectangle(b, r);
            }
            using (Pen hi = new Pen(Color.FromArgb(95, 176, 225, 255))) g.DrawLine(hi, 0, 1, r.Width, 1);
            // Windows flag colors as a tiny five-block motif while assets are still loading.
            Rectangle[] flags = new Rectangle[] {
                new Rectangle(18, 15, 9, 8), new Rectangle(29, 14, 9, 8), new Rectangle(18, 25, 9, 8), new Rectangle(29, 24, 9, 8) };
            Color[] fc = new Color[] { Color.FromArgb(244, 85, 50), Color.FromArgb(120, 190, 65), Color.FromArgb(47, 154, 235), Color.FromArgb(247, 190, 48) };
            for (int i = 0; i < flags.Length; i++) using (SolidBrush fb = new SolidBrush(fc[i])) g.FillRectangle(fb, flags[i]);
            using (SolidBrush tb = new SolidBrush(Color.White))
            using (Font f = new Font("宋体", 9.5f, FontStyle.Italic))
                g.DrawString("LunaShell XP  正在启动桌面…", f, tb, new PointF(50, 15));
            // Moving-looking highlight line gives immediate visual feedback that startup is alive.
            using (Pen accent = new Pen(Color.FromArgb(120, 150, 215, 255), 2f)) g.DrawLine(accent, 0, r.Height - 2, r.Width * 0.35f, r.Height - 2);
        }
    }

    internal static class BootCover
    {
        private static BootCoverForm current;

        public static void Show()
        {
            Hide();
            try
            {
                int w = Native.GetSystemMetrics(0), h = Native.GetSystemMetrics(1);
                if (w <= 0 || h <= 0) { Rectangle b = Screen.PrimaryScreen.Bounds; w = b.Width; h = b.Height; }
                int top = h - 48;
                IntPtr tray = Native.FindWindow("Shell_TrayWnd", null);
                Native.RECT tr;
                if (tray != IntPtr.Zero && Native.GetWindowRect(tray, out tr) && tr.Width >= w / 2 && tr.Height > 0 && tr.Height <= 96 && tr.Top >= h - 120 && tr.Top < h)
                    top = Math.Min(top, tr.Top);
                current = new BootCoverForm(new Rectangle(0, top, w, h - top));
                current.Show();
                current.Refresh();
            }
            catch (Exception ex)
            {
                Log.Write("启动遮罩创建失败: " + ex.Message);
                Hide();
            }
        }

        public static void Hide()
        {
            BootCoverForm f = current;
            current = null;
            if (f != null)
            {
                try { f.Hide(); f.Dispose(); } catch { }
            }
        }
    }
}
