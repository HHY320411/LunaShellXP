using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace LunaShell
{
    /// <summary>
    /// Windows XP Luna Start menu, laid out after Microsoft's original XP Start-menu
    /// reference (382x478): 64px account header, two columns, green arrow "All Programs"
    /// row and logoff/power on the right side of the footer.
    /// </summary>
    internal class StartMenuForm : Form
    {
        private readonly ShellController shell;
        private int hoverId = -1;
        private int pressedId = -1;
        private bool suppressingDeactivate;

        private const int W = 382, H = 478;
        private const int HeaderH = 64, FooterH = 46;
        private const int BodyBottom = H - FooterH;
        private const int LeftW = 190;
        private const int PinBase = 100, RecentBase = 200, RightBase = 300, AllProgramsId = 400, LogoffId = 500, PowerId = 501;

        private static readonly int[] RightY = new int[] { 68, 92, 116, 140, 164, 197, 221, 245, 278, 302, 326 };
        private static readonly string[] RightText = new string[] { "我的文档", "我最近的文档", "我的图片", "我的音乐", "我的电脑", "控制面板", "网络连接", "打印机和传真", "帮助和支持", "搜索", "运行..." };
        private static readonly IconKind[] RightIcons = new IconKind[] { IconKind.MyDocuments, IconKind.RecentDocuments, IconKind.MyPictures, IconKind.MyMusic, IconKind.Computer, IconKind.ControlPanel, IconKind.NetworkConnections, IconKind.Printer, IconKind.Help, IconKind.Search, IconKind.Run };
        private static readonly bool[] RightBold = new bool[] { true, true, true, true, true, true, false, false, true, false, false };
        private static readonly bool[] RightArrow = new bool[] { false, true, false, false, false, false, true, false, false, false, false };
        private static readonly string[] RecentText = new string[] { "我的电脑", "画图", "计算器", "命令提示符", "帮助和支持" };
        private static readonly IconKind[] RecentIcons = new IconKind[] { IconKind.Computer, IconKind.Paint, IconKind.Calculator, IconKind.Run, IconKind.Help };
        private static readonly Font UserFont = new Font("宋体", 11f, FontStyle.Bold);
        private static readonly Font PinnedSubFont = new Font("宋体", 8.25f, FontStyle.Regular);

        public StartMenuForm(ShellController controller)
        {
            shell = controller;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(W, H);
            DoubleBuffered = true;
            KeyPreview = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }
        }

        public void PreparePosition()
        {
            Rectangle wa = shell.WorkArea;
            int x = wa.Left;
            int y = wa.Bottom - H;
            if (y < wa.Top) y = wa.Top;
            Bounds = new Rectangle(x, y, W, H);
            using (GraphicsPath p = Theme.RoundRectTop(new RectangleF(0, 0, W, H), 7f))
            {
                Region old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        public void HideWithoutClosing()
        {
            if (!Visible) return;
            suppressingDeactivate = true;
            Hide();
            suppressingDeactivate = false;
            hoverId = -1; pressedId = -1;
            if (shell != null) shell.NotifyStartMenuHidden();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (suppressingDeactivate || Core.TestNoPopupAutoHide) return;
            HideWithoutClosing();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { HideWithoutClosing(); e.Handled = true; }
        }

        private Rectangle PinnedRect(int i) { return new Rectangle(4, HeaderH + 1 + i * 35, LeftW - 8, 35); }
        private Rectangle RecentRect(int i) { return new Rectangle(3, 149 + i * 25, LeftW - 6, 25); }
        private Rectangle RightRect(int i) { return new Rectangle(LeftW + 3, RightY[i], W - LeftW - 6, 24); }
        private Rectangle AllProgramsRect { get { return new Rectangle(0, BodyBottom - 30, LeftW, 30); } }
        private Rectangle LogoffRect { get { return new Rectangle(LeftW, BodyBottom + 1, 86, FooterH - 2); } }
        private Rectangle PowerRect { get { return new Rectangle(LeftW + 84, BodyBottom + 1, W - LeftW - 86, FooterH - 2); } }

        private int GetHoverId(Point p)
        {
            for (int i = 0; i < 2; i++) if (PinnedRect(i).Contains(p)) return PinBase + i;
            for (int i = 0; i < RecentText.Length; i++) if (RecentRect(i).Contains(p)) return RecentBase + i;
            for (int i = 0; i < RightText.Length; i++) if (RightRect(i).Contains(p)) return RightBase + i;
            if (AllProgramsRect.Contains(p)) return AllProgramsId;
            if (LogoffRect.Contains(p)) return LogoffId;
            if (PowerRect.Contains(p)) return PowerId;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int id = GetHoverId(e.Location);
            if (id != hoverId)
            {
                hoverId = id;
                Cursor = id >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverId != -1) { hoverId = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                pressedId = GetHoverId(e.Location);
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                int id = pressedId;
                pressedId = -1;
                Invalidate();
                if (id >= 0 && id == GetHoverId(e.Location)) Execute(id);
            }
        }

        private void Execute(int id)
        {
            Point allMenuPoint = PointToScreen(new Point(8, BodyBottom - 36));
            HideWithoutClosing();
            shell.NotifyStartMenuHidden();

            if (id == PinBase + 0) { shell.OpenInternetExplorer(); return; }
            if (id == PinBase + 1) { shell.OpenNotepad(null); return; }
            if (id >= RecentBase && id < RecentBase + RecentText.Length)
            {
                int i = id - RecentBase;
                if (i == 0) shell.OpenExplorerSpecial(SpecialLocation.MyComputer);
                else if (i == 1) shell.OpenPaint();
                else if (i == 2) shell.OpenCalculator();
                else if (i == 3) shell.OpenCommandPrompt();
                else if (i == 4) shell.ShowHelp(shell.Taskbar);
                return;
            }
            if (id >= RightBase && id < RightBase + RightText.Length)
            {
                int i = id - RightBase;
                switch (i)
                {
                    case 0: shell.OpenExplorerSpecial(SpecialLocation.MyDocuments); break;
                    case 1:
                        string recent = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
                        if (!string.IsNullOrEmpty(recent) && System.IO.Directory.Exists(recent)) shell.OpenExplorer(recent);
                        else shell.ShowMessage(shell.Taskbar, "“我最近的文档”文件夹当前不可用。", "我最近的文档");
                        break;
                    case 2: shell.OpenExplorerSpecial(SpecialLocation.MyPictures); break;
                    case 3: shell.OpenExplorerSpecial(SpecialLocation.MyMusic); break;
                    case 4: shell.OpenExplorerSpecial(SpecialLocation.MyComputer); break;
                    case 5: shell.OpenExplorerSpecial(SpecialLocation.ControlPanel); break;
                    case 6: shell.OpenExplorerSpecial(SpecialLocation.NetworkPlaces); break;
                    case 7:
                        shell.ShowXpNotice("打印机和传真", "XP 接管模式已屏蔽 Windows 11 的打印机和传真设置。\r\n\r\n打印后台处理程序与驱动仍由 Windows 11 提供；按 Ctrl+Alt+Q 返回 Windows 11 后可管理打印机。", shell.Taskbar);
                        break;
                    case 8: shell.ShowHelp(shell.Taskbar); break;
                    case 9: shell.OpenSearch(null); break;
                    case 10: shell.ShowRunDialog(shell.Taskbar); break;
                }
                return;
            }
            if (id == AllProgramsId)
            {
                List<XpMenuItem> list = new List<XpMenuItem>();
                list.Add(XpMenuItem.Make("记事本", IconKind.Notepad, delegate { shell.OpenNotepad(null); }));
                list.Add(XpMenuItem.Make("画图", IconKind.Paint, delegate { shell.OpenPaint(); }));
                list.Add(XpMenuItem.Make("计算器", IconKind.Calculator, delegate { shell.OpenCalculator(); }));
                list.Add(XpMenuItem.Make("命令提示符", IconKind.Run, delegate { shell.OpenCommandPrompt(); }));
                list.Add(XpMenuItem.Make("Internet Explorer", IconKind.InternetExplorer, delegate { shell.OpenInternetExplorer(); }));
                list.Add(XpMenuItem.Make("Windows 资源管理器", IconKind.Folder, delegate { shell.OpenExplorerSpecial(SpecialLocation.MyComputer); }));
                list.Add(XpMenuItem.SeparatorItem());
                list.Add(XpMenuItem.Make("系统属性", IconKind.Computer, delegate { shell.ShowSystemProperties(shell.Taskbar); }));
                list.Add(XpMenuItem.Make("帮助和支持", IconKind.Help, delegate { shell.ShowHelp(shell.Taskbar); }));
                list.Add(XpMenuItem.SeparatorItem());
                list.Add(XpMenuItem.Make("返回 Windows 11", IconKind.Logoff, delegate { shell.Deactivate(); }));
                XpMenu.ShowAt(allMenuPoint, list);
                return;
            }
            if (id == LogoffId) { shell.ShowLogoffDialog(shell.Taskbar); return; }
            if (id == PowerId) { shell.ShowPowerDialog(shell.Taskbar); return; }
        }

        private static void DrawLightHover(Graphics g, Rectangle r)
        {
            using (GraphicsPath p = Theme.RoundRect(new RectangleF(r.X, r.Y, r.Width, r.Height), 2f))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, r.Height + 1), Color.FromArgb(255, 255, 255), Color.FromArgb(197, 224, 252), LinearGradientMode.Vertical)) g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(126, 166, 221))) g.DrawPath(pen, p);
            }
        }

        private void DrawPinnedRow(Graphics g, int i, string primary, string subtitle, IconKind icon, bool hot)
        {
            Rectangle r = PinnedRect(i);
            if (hot) DrawLightHover(g, new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(icon, 28), new Rectangle(r.X + 6, r.Y + 4, 28, 28));
            Color tc = hot ? Color.FromArgb(12, 46, 113) : Color.Black;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush tb = new SolidBrush(tc))
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(primary, Theme.FontStartBold, tb, new RectangleF(r.X + 42, r.Y + 3, r.Width - 46, 17), sf);
            }
            using (SolidBrush sb = new SolidBrush(hot ? Color.FromArgb(25, 66, 138) : Color.FromArgb(56, 86, 133)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(subtitle, PinnedSubFont, sb, new RectangleF(r.X + 42, r.Y + 18, r.Width - 46, 15), sf);
            }
            // thin separator under each pinned shortcut
            using (Pen sep = new Pen(Color.FromArgb(236, 238, 243))) g.DrawLine(sep, r.X + 8, r.Bottom, r.Right - 8, r.Bottom);
        }

        private void DrawRecentRow(Graphics g, Rectangle r, string text, IconKind icon, bool hot)
        {
            if (hot) DrawLightHover(g, new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height - 1));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(icon, 24), new Rectangle(r.X + 6, r.Y + (r.Height - 24) / 2, 24, 24));
            Color tc = hot ? Color.FromArgb(12, 46, 113) : Color.Black;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush tb = new SolidBrush(tc))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(text, Theme.FontStartItem, tb, new RectangleF(r.X + 38, r.Y, r.Width - 42, r.Height), sf);
            }
        }

        private void DrawRightRow(Graphics g, int index, Rectangle r, bool hot)
        {
            if (hot)
            {
                Rectangle hr = new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height - 1);
                using (GraphicsPath p = Theme.RoundRect(new RectangleF(hr.X, hr.Y, hr.Width, hr.Height), 2f))
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(hr.X, hr.Y, hr.Width, hr.Height + 1), Color.FromArgb(79, 141, 238), Color.FromArgb(34, 94, 200), LinearGradientMode.Vertical))
                    g.FillPath(b, p);
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(RightIcons[index], 24), new Rectangle(r.X + 3, r.Y + (r.Height - 24) / 2, 24, 24));
            Color tc = hot ? Color.White : Color.FromArgb(8, 43, 119);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush tb = new SolidBrush(tc))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                Font f = RightBold[index] ? Theme.FontStartBold : Theme.FontStartItem;
                g.DrawString(RightText[index], f, tb, new RectangleF(r.X + 33, r.Y, r.Width - (RightArrow[index] ? 48 : 38), r.Height), sf);
            }
            if (RightArrow[index])
            {
                using (SolidBrush ab = new SolidBrush(hot ? Color.White : Color.FromArgb(11, 55, 133)))
                    g.FillPolygon(ab, new PointF[] { new PointF(r.Right - 16, r.Y + r.Height / 2f - 4), new PointF(r.Right - 10, r.Y + r.Height / 2f), new PointF(r.Right - 16, r.Y + r.Height / 2f + 4) });
            }
        }

        private void DrawFooterItem(Graphics g, Rectangle r, string text, IconKind icon, bool hot)
        {
            if (hot)
            {
                using (GraphicsPath p = Theme.RoundRect(new RectangleF(r.X + 1, r.Y + 2, r.Width - 2, r.Height - 4), 3f))
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(44, 255, 255, 255))) g.FillPath(b, p);
                    using (Pen pen = new Pen(Color.FromArgb(95, 195, 228, 255))) g.DrawPath(pen, p);
                }
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(icon, 24), new Rectangle(r.X + 5, r.Y + (r.Height - 24) / 2, 24, 24));
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Theme.DrawShadowString(g, text, Theme.FontUi, Color.White, r.X + 33, r.Y + (r.Height - 15) / 2f - 1f);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            g.Clear(Color.FromArgb(0, 62, 170));
            Rectangle header = new Rectangle(0, 0, W, HeaderH);
            Rectangle left = new Rectangle(0, HeaderH, LeftW, BodyBottom - HeaderH);
            Rectangle right = new Rectangle(LeftW, HeaderH, W - LeftW, BodyBottom - HeaderH);
            Rectangle footer = new Rectangle(0, BodyBottom, W, FooterH);

            // columns
            using (SolidBrush wb = new SolidBrush(Color.White)) g.FillRectangle(wb, left);
            using (LinearGradientBrush rb = new LinearGradientBrush(new Rectangle(right.X, right.Y, right.Width, right.Height + 1), Color.FromArgb(211, 229, 251), Color.FromArgb(232, 243, 253), LinearGradientMode.Vertical)) g.FillRectangle(rb, right);
            using (LinearGradientBrush rl = new LinearGradientBrush(new Rectangle(right.X, right.Y, 60, right.Height), Color.FromArgb(70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Horizontal)) g.FillRectangle(rl, right.X, right.Y, 60, right.Height);
            using (Pen div = new Pen(Color.FromArgb(172, 194, 228))) g.DrawLine(div, LeftW - 1, HeaderH, LeftW - 1, BodyBottom);
            using (Pen divHi = new Pen(Color.White)) g.DrawLine(divHi, LeftW, HeaderH, LeftW, BodyBottom);

            // header: vertical blue gradient sampled from the original XP Start menu
            using (LinearGradientBrush hb = new LinearGradientBrush(new Rectangle(0, 0, W, HeaderH + 1), Color.FromArgb(11, 91, 200), Color.FromArgb(63, 140, 234), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(4);
                cb.Colors = new Color[] { Color.FromArgb(11, 91, 200), Color.FromArgb(24, 106, 208), Color.FromArgb(43, 124, 224), Color.FromArgb(63, 140, 234) };
                cb.Positions = new float[] { 0f, 0.35f, 0.7f, 1f };
                hb.InterpolationColors = cb;
                g.FillRectangle(hb, header);
            }
            // soft glossy wave inside the header (original Luna has a luminous blue sheen, not white gloss)
            using (GraphicsPath wave = new GraphicsPath())
            {
                wave.AddBezier(-20, 26, 70, -6, 210, 6, W + 10, 34);
                wave.AddLine(W + 10, 74, -20, 74);
                wave.CloseFigure();
                using (LinearGradientBrush wg = new LinearGradientBrush(new Rectangle(0, 0, W, 70), Color.FromArgb(34, 155, 219, 255), Color.FromArgb(0, 155, 219, 255), LinearGradientMode.Vertical)) g.FillPath(wg, wave);
            }
            using (Pen hh = new Pen(Color.FromArgb(135, 140, 210, 255))) g.DrawLine(hh, 4, 0, W - 5, 0);
            using (Pen hbline = new Pen(Color.FromArgb(190, 7, 64, 169))) g.DrawLine(hbline, 0, HeaderH - 1, W, HeaderH - 1);

            // account picture and user name
            Rectangle av = new Rectangle(8, 9, 46, 46);
            using (GraphicsPath shadowPath = Theme.RoundRect(new RectangleF(av.X + 2, av.Y + 2, av.Width, av.Height), 3f))
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(65, 0, 24, 98))) g.FillPath(sh, shadowPath);
            using (GraphicsPath avp = Theme.RoundRect(new RectangleF(av.X, av.Y, av.Width, av.Height), 3f))
            {
                using (LinearGradientBrush ab = new LinearGradientBrush(new Rectangle(av.X, av.Y, av.Width, av.Height + 1), Color.White, Color.FromArgb(202, 221, 249), LinearGradientMode.Vertical)) g.FillPath(ab, avp);
                using (Pen pen = new Pen(Color.FromArgb(27, 61, 127))) g.DrawPath(pen, avp);
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(IconKind.User, 40), new Rectangle(av.X + 3, av.Y + 3, 40, 40));
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Theme.DrawShadowString(g, Core.UserDisplayName, UserFont, Color.White, 64, 21);

            // pinned list
            DrawPinnedRow(g, 0, "Internet", "Internet Explorer", IconKind.InternetExplorer, hoverId == PinBase);
            DrawPinnedRow(g, 1, "记事本", "Notepad", IconKind.Notepad, hoverId == PinBase + 1);
            using (Pen sep = new Pen(Color.FromArgb(211, 214, 222))) g.DrawLine(sep, 10, 138, LeftW - 10, 138);
            using (Pen sepHi = new Pen(Color.White)) g.DrawLine(sepHi, 10, 139, LeftW - 10, 139);

            // most recently used programs
            for (int i = 0; i < RecentText.Length; i++)
                DrawRecentRow(g, RecentRect(i), RecentText[i], RecentIcons[i], hoverId == RecentBase + i);

            // all programs row
            Rectangle ap = AllProgramsRect;
            bool apHot = hoverId == AllProgramsId;
            if (apHot)
            {
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddArc(ap.X + 3, ap.Y + 1, 8, 8, 180, 90);
                    gp.AddArc(ap.Right - 11, ap.Y + 1, 8, 8, 270, 90);
                    gp.AddLine(ap.Right - 3, ap.Bottom, ap.X + 3, ap.Bottom);
                    gp.CloseFigure();
                    using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(ap.X, ap.Y, ap.Width, ap.Height + 1), Color.FromArgb(164, 232, 130), Color.FromArgb(35, 132, 32), LinearGradientMode.Vertical))
                    {
                        ColorBlend cb = new ColorBlend(3);
                        cb.Colors = new Color[] { Color.FromArgb(164, 232, 130), Color.FromArgb(73, 178, 55), Color.FromArgb(35, 132, 32) };
                        cb.Positions = new float[] { 0f, 0.55f, 1f };
                        b.InterpolationColors = cb;
                        g.FillPath(b, gp);
                    }
                    using (Pen bp = new Pen(Color.FromArgb(37, 111, 33))) g.DrawPath(bp, gp);
                }
            }
            Theme.DrawString(g, "所有程序", Theme.FontStartBold, apHot ? Color.White : Color.Black, 42f, ap.Y + 6f);
            using (GraphicsPath arrow = new GraphicsPath())
            {
                arrow.AddPolygon(new PointF[] { new PointF(ap.Right - 32, ap.Y + 8), new PointF(ap.Right - 18, ap.Y + 15), new PointF(ap.Right - 32, ap.Y + 22) });
                using (LinearGradientBrush ab = new LinearGradientBrush(new Rectangle(ap.Right - 33, ap.Y + 7, 17, 17), apHot ? Color.White : Color.FromArgb(123, 207, 88), apHot ? Color.FromArgb(230, 244, 255) : Color.FromArgb(40, 145, 44), LinearGradientMode.Vertical)) g.FillPath(ab, arrow);
                using (Pen apen = new Pen(apHot ? Color.FromArgb(200, 255, 255, 255) : Color.FromArgb(31, 113, 35), 1.3f)) g.DrawPath(apen, arrow);
            }

            // right column items and group separators
            for (int i = 0; i < RightText.Length; i++) DrawRightRow(g, i, RightRect(i), hoverId == RightBase + i);
            using (Pen sep = new Pen(Color.FromArgb(166, 189, 224))) g.DrawLine(sep, LeftW + 10, 190, W - 10, 190);
            using (Pen sep2 = new Pen(Color.FromArgb(166, 189, 224))) g.DrawLine(sep2, LeftW + 10, 270, W - 10, 270);

            // footer: sampled blue vertical gradient; logoff and shutdown sit on the right half
            using (LinearGradientBrush fb = new LinearGradientBrush(new Rectangle(0, BodyBottom, W, FooterH + 1), Color.FromArgb(73, 147, 232), Color.FromArgb(12, 87, 194), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(5);
                cb.Colors = new Color[] { Color.FromArgb(77, 150, 233), Color.FromArgb(55, 132, 225), Color.FromArgb(33, 111, 215), Color.FromArgb(20, 96, 204), Color.FromArgb(11, 82, 190) };
                cb.Positions = new float[] { 0f, 0.2f, 0.5f, 0.8f, 1f };
                fb.InterpolationColors = cb;
                g.FillRectangle(fb, footer);
            }
            using (Pen ft = new Pen(Color.FromArgb(208, 151, 205, 255))) g.DrawLine(ft, 1, BodyBottom, W - 2, BodyBottom);
            using (Pen ft2 = new Pen(Color.FromArgb(120, 140, 92, 170))) g.DrawLine(ft2, LeftW, BodyBottom + 1, LeftW, H - 2);
            DrawFooterItem(g, LogoffRect, "注销", IconKind.Logoff, hoverId == LogoffId);
            DrawFooterItem(g, PowerRect, "关闭计算机", IconKind.Power, hoverId == PowerId);

            using (Pen border = new Pen(Color.FromArgb(10, 60, 165))) g.DrawRectangle(border, 0, 0, W - 1, H - 1);
        }
    }
}
