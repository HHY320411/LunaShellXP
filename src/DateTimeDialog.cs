using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace LunaShell
{
    // Modelled on the original Windows XP "Date and Time Properties" property sheet:
    // three tabs, a white page, Date group on the left and Time group with a simple
    // teal-marked analog clock on the right.
    internal class XpDateTimeDialog : XpWindowForm
    {
        private readonly Timer timer;
        private readonly XpButton okButton;
        private readonly XpButton cancelButton;
        private readonly XpButton applyButton;
        private int activeTab;
        private readonly string[] tabNames = new string[] { "日期和时间", "时区", "Internet 时间" };

        public XpDateTimeDialog()
        {
            IsDialogWindow = true;
            WindowIconKind = IconKind.Clock;
            Text = "日期和时间 属性";
            SetFixedSize(404, 348);
            okButton = MakeButton("确定", Body.Width - 228); okButton.IsDefault = true; okButton.DialogResult = DialogResult.OK;
            cancelButton = MakeButton("取消", Body.Width - 154); cancelButton.DialogResult = DialogResult.Cancel;
            applyButton = MakeButton("应用(A)", Body.Width - 80); applyButton.Enabled = false;
            Body.Controls.Add(okButton); Body.Controls.Add(cancelButton); Body.Controls.Add(applyButton);
            AcceptButton = okButton; CancelButton = cancelButton;
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintDialog(e.Graphics); };
            Body.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                Rectangle[] tabs = TabRects();
                for (int i = 0; i < tabs.Length; i++)
                    if (tabs[i].Contains(e.Location)) { activeTab = i; Body.Invalidate(); break; }
            };
            timer = new Timer(); timer.Interval = 500;
            timer.Tick += delegate { Body.Invalidate(new Rectangle(10, 30, Body.Width - 20, Body.Height - 70)); };
            timer.Start();
            FormClosed += delegate { timer.Stop(); timer.Dispose(); };
        }

        private XpButton MakeButton(string text, int x)
        {
            XpButton b = new XpButton();
            b.Text = text; b.Size = new Size(70, 23); b.Location = new Point(x, Body.Height - 29); b.BackColor = Theme.WindowBg;
            return b;
        }

        private Rectangle[] TabRects()
        {
            int[] widths = new int[] { 104, 78, 104 };
            Rectangle[] r = new Rectangle[3]; int x = 8;
            for (int i = 0; i < 3; i++) { r[i] = new Rectangle(x, 4, widths[i], 23); x += widths[i]; }
            return r;
        }

        private Rectangle PageRect() { return new Rectangle(8, 26, Body.Width - 16, Body.Height - 67); }

        private void PaintDialog(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            g.Clear(Theme.WindowBg);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle page = PageRect();
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, page);
            using (Pen bd = new Pen(Color.FromArgb(172, 168, 153))) g.DrawRectangle(bd, page);
            Rectangle[] tabs = TabRects();
            for (int i = 0; i < 3; i++)
            {
                bool active = i == activeTab;
                Rectangle tr = tabs[i];
                using (SolidBrush fill = new SolidBrush(active ? Color.White : Color.FromArgb(236, 233, 216))) g.FillRectangle(fill, tr);
                using (Pen p = new Pen(active ? Color.FromArgb(172, 168, 153) : Color.FromArgb(196, 194, 182)))
                {
                    g.DrawLine(p, tr.Left, tr.Top, tr.Right - 1, tr.Top);
                    g.DrawLine(p, tr.Left, tr.Top, tr.Left, active ? tr.Bottom + 1 : tr.Bottom - 1);
                    g.DrawLine(p, tr.Right - 1, tr.Top, tr.Right - 1, active ? tr.Bottom + 1 : tr.Bottom - 1);
                }
                if (active)
                {
                    using (Pen orange = new Pen(Color.FromArgb(255, 196, 56), 2f)) g.DrawLine(orange, tr.Left + 2, tr.Top + 2, tr.Right - 3, tr.Top + 2);
                    using (Pen erase = new Pen(Color.White, 2f)) g.DrawLine(erase, tr.Left + 2, tr.Bottom, tr.Right - 3, tr.Bottom);
                }
                DialogPaint.Text(g, tabNames[i], active ? Theme.FontUiBold : Theme.FontUi, Theme.ControlText, tr.X, tr.Y + 1, tr.Width, tr.Height - 2, StringAlignment.Center, StringAlignment.Center);
            }
            if (activeTab == 0) DrawDateTimePage(g, page);
            else if (activeTab == 1) DrawTimeZonePage(g, page);
            else DrawInternetTimePage(g, page);
        }

        private static void DrawGroupBox(Graphics g, Rectangle r, string title)
        {
            DialogPaint.Text(g, title, Theme.FontUi, Theme.ControlText, r.X + 7, r.Y - 8, r.Width - 14, 18, StringAlignment.Near, StringAlignment.Center);
            using (Pen p = new Pen(Color.FromArgb(202, 200, 188))) g.DrawRectangle(p, r.X, r.Y + 2, r.Width - 1, r.Height - 3);
        }

        private void DrawDateTimePage(Graphics g, Rectangle page)
        {
            DateTime now = DateTime.Now;
            int gx = 20, gy = 44;
            Rectangle dg = new Rectangle(gx, gy, 164, 186);
            Rectangle tg = new Rectangle(page.Right - 180, gy, 170, 148);
            DrawGroupBox(g, dg, "日期");
            DrawGroupBox(g, tg, "时间");

            // Month drop-down (blue current selection) and year spin box.
            Rectangle mr = new Rectangle(dg.X + 10, dg.Y + 15, 86, 22);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, mr);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(49, 106, 197))) g.FillRectangle(b, new Rectangle(mr.X + 1, mr.Y + 1, mr.Width - 2, mr.Height - 2));
            using (Pen p = new Pen(Color.FromArgb(127, 157, 185))) g.DrawRectangle(p, mr.X, mr.Y, mr.Width - 1, mr.Height - 1);
            DialogPaint.Text(g, now.Month.ToString() + "月", Theme.FontUi, Color.White, mr.X + 4, mr.Y, mr.Width - 10, mr.Height, StringAlignment.Near, StringAlignment.Center);
            using (SolidBrush ab = new SolidBrush(Color.FromArgb(32, 83, 172))) g.FillPolygon(ab, new PointF[] { new PointF(mr.Right - 14, mr.Y + 8), new PointF(mr.Right - 6, mr.Y + 8), new PointF(mr.Right - 10, mr.Y + 14) });

            Rectangle yr = new Rectangle(dg.X + 104, dg.Y + 15, 50, 22);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, yr);
            using (Pen p = new Pen(Color.FromArgb(127, 157, 185))) g.DrawRectangle(p, yr.X, yr.Y, yr.Width, yr.Height);
            DialogPaint.Text(g, now.Year.ToString(), Theme.FontUi, Theme.ControlText, yr.X + 4, yr.Y, yr.Width - 4, yr.Height, StringAlignment.Near, StringAlignment.Center);
            DrawSpinner(g, new Rectangle(yr.Right + 1, yr.Y, 14, 22));

            // Blue weekday header and calendar grid.
            Rectangle cr = new Rectangle(dg.X + 10, dg.Y + 46, dg.Width - 20, 122);
            using (Pen p = new Pen(Color.FromArgb(127, 157, 185))) g.DrawRectangle(p, cr.X, cr.Y, cr.Width, cr.Height);
            string[] week = new string[] { "日", "一", "二", "三", "四", "五", "六" };
            int colW = cr.Width / 7;
            using (SolidBrush hb = new SolidBrush(Color.FromArgb(58, 110, 200))) g.FillRectangle(hb, cr.X + 1, cr.Y + 1, cr.Width - 1, 20);
            for (int c = 0; c < 7; c++) DialogPaint.Text(g, week[c], Theme.FontSmall, Color.White, cr.X + c * colW, cr.Y + 1, colW, 20, StringAlignment.Center, StringAlignment.Center);
            DateTime first = new DateTime(now.Year, now.Month, 1);
            int offset = (int)first.DayOfWeek;
            int days = DateTime.DaysInMonth(now.Year, now.Month);
            for (int d = 1; d <= days; d++)
            {
                int idx = offset + d - 1, col = idx % 7, row = idx / 7;
                Rectangle dr = new Rectangle(cr.X + col * colW + 2, cr.Y + 23 + row * 16, colW - 4, 16);
                bool today = d == now.Day;
                if (today) using (SolidBrush sb = new SolidBrush(Color.FromArgb(49, 106, 197))) g.FillRectangle(sb, dr.X, dr.Y, dr.Width, dr.Height);
                DialogPaint.Text(g, d.ToString(), Theme.FontSmall, today ? Color.White : Theme.ControlText, dr.X, dr.Y, dr.Width, dr.Height, StringAlignment.Center, StringAlignment.Center);
            }

            // Simple XP analog clock (white face, teal markers/hands) and time spinner.
            DrawClockFace(g, new Rectangle(tg.X + 50, tg.Y + 14, 92, 92), now);
            Rectangle tr = new Rectangle(tg.X + 36, tg.Y + 116, 92, 22);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, tr);
            using (Pen p = new Pen(Color.FromArgb(127, 157, 185))) g.DrawRectangle(p, tr.X, tr.Y, tr.Width, tr.Height);
            DialogPaint.Text(g, now.ToString("HH:mm:ss"), Theme.FontUi, Theme.ControlText, tr.X + 4, tr.Y, tr.Width - 4, tr.Height, StringAlignment.Near, StringAlignment.Center);
            DrawSpinner(g, new Rectangle(tr.Right + 1, tr.Y, 16, 22));

            DialogPaint.Text(g, "当前时区: 中国标准时间", Theme.FontUi, Theme.ControlText, page.X + 12, page.Bottom - 28, page.Width - 24, 20, StringAlignment.Near, StringAlignment.Center);
        }

        private static void DrawSpinner(Graphics g, Rectangle r)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(236, 233, 216))) g.FillRectangle(b, r);
            using (Pen p = new Pen(Color.FromArgb(172, 168, 153))) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            using (SolidBrush a = new SolidBrush(Color.Black))
            {
                g.FillPolygon(a, new PointF[] { new PointF(r.X + 4, r.Y + 8), new PointF(r.X + 10, r.Y + 8), new PointF(r.X + 7, r.Y + 4) });
                g.FillPolygon(a, new PointF[] { new PointF(r.X + 4, r.Y + 13), new PointF(r.X + 10, r.Y + 13), new PointF(r.X + 7, r.Y + 17) });
            }
        }

        private static void DrawClockFace(Graphics g, Rectangle r, DateTime now)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
            float rad = r.Width / 2f - 5f;
            using (SolidBrush face = new SolidBrush(Color.White)) g.FillEllipse(face, cx - rad, cy - rad, rad * 2, rad * 2);
            using (SolidBrush tick = new SolidBrush(Color.FromArgb(38, 139, 148)))
            {
                for (int i = 0; i < 12; i++)
                {
                    double a = i * Math.PI / 6;
                    float tx = cx + (float)Math.Cos(a) * rad, ty = cy + (float)Math.Sin(a) * rad;
                    g.FillRectangle(tick, tx - 2f, ty - 2f, 4f, 4f);
                }
            }
            double ha = ((now.Hour % 12) + now.Minute / 60.0) * Math.PI / 6 - Math.PI / 2;
            double ma = (now.Minute + now.Second / 60.0) * Math.PI / 30 - Math.PI / 2;
            using (Pen hp = new Pen(Color.FromArgb(20, 126, 136), 3f)) { hp.EndCap = LineCap.Round; g.DrawLine(hp, cx, cy, cx + (float)Math.Cos(ha) * rad * 0.46f, cy + (float)Math.Sin(ha) * rad * 0.46f); }
            using (Pen mp = new Pen(Color.FromArgb(20, 126, 136), 2.2f)) { mp.EndCap = LineCap.Round; g.DrawLine(mp, cx, cy, cx + (float)Math.Cos(ma) * rad * 0.72f, cy + (float)Math.Sin(ma) * rad * 0.72f); }
            using (SolidBrush cb = new SolidBrush(Color.FromArgb(20, 126, 136))) g.FillEllipse(cb, cx - 2.5f, cy - 2.5f, 5f, 5f);
        }

        private void DrawTimeZonePage(Graphics g, Rectangle page)
        {
            Rectangle gb = new Rectangle(page.X + 14, page.Y + 22, page.Width - 28, 118);
            DrawGroupBox(g, gb, "时区(Z)");
            Rectangle cb = new Rectangle(gb.X + 14, gb.Y + 24, gb.Width - 28, 23);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, cb);
            using (Pen p = new Pen(Color.FromArgb(127, 157, 185))) g.DrawRectangle(p, cb.X, cb.Y, cb.Width, cb.Height);
            DialogPaint.Text(g, "中国标准时间 (UTC+08:00)", Theme.FontUi, Theme.ControlText, cb.X + 4, cb.Y, cb.Width - 30, cb.Height, StringAlignment.Near, StringAlignment.Center);
            using (SolidBrush ab = new SolidBrush(Color.FromArgb(49, 106, 197))) g.FillRectangle(ab, cb.Right - 22, cb.Y + 1, 21, cb.Height - 1);
            using (SolidBrush wa = new SolidBrush(Color.White)) g.FillPolygon(wa, new PointF[] { new PointF(cb.Right - 17, cb.Y + 9), new PointF(cb.Right - 6, cb.Y + 9), new PointF(cb.Right - 12, cb.Y + 15) });
            DialogPaint.Wrap(g, "LunaShell XP 不会更改 Windows 11 的日期、时间或时区。\r\n自动设置时钟与同步设置由 Windows 11 管理。", Theme.FontSmall, Theme.ControlText, gb.X + 14, gb.Y + 56, gb.Width - 28, 46);
        }

        private void DrawInternetTimePage(Graphics g, Rectangle page)
        {
            Rectangle gb = new Rectangle(page.X + 14, page.Y + 22, page.Width - 28, 140);
            DrawGroupBox(g, gb, "Internet 时间");
            Rectangle chk = new Rectangle(gb.X + 14, gb.Y + 22, 13, 13);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(236, 233, 216))) g.FillRectangle(b, chk);
            using (Pen p = new Pen(Color.FromArgb(172, 168, 153))) g.DrawRectangle(p, chk.X, chk.Y, chk.Width, chk.Height);
            DialogPaint.Text(g, "自动与 Internet 时间服务器同步(A)", Theme.FontUi, Color.FromArgb(120, 120, 120), gb.X + 34, gb.Y + 17, gb.Width - 44, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "服务器(S):  time.windows.com", Theme.FontUi, Theme.ControlText, gb.X + 14, gb.Y + 48, gb.Width - 28, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Wrap(g, "LunaShell XP 为只读界面；时间同步由 Windows 11 管理。", Theme.FontSmall, Theme.ControlText, gb.X + 14, gb.Y + 82, gb.Width - 28, 42);
        }
    }
}
