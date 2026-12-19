using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace LunaShell
{
    public class XpMenuItem
    {
        public string Text = string.Empty;
        public string Shortcut = string.Empty;
        public Image Image;
        public IconKind IconKind = IconKind.None;
        public Action Action;
        public bool Separator;
        public bool Checked;
        public bool Enabled = true;
        public bool Bold;

        public static XpMenuItem Make(string text, Action action)
        {
            XpMenuItem i = new XpMenuItem();
            i.Text = text;
            i.Action = action;
            return i;
        }

        public static XpMenuItem Make(string text, IconKind icon, Action action)
        {
            XpMenuItem i = Make(text, action);
            i.IconKind = icon;
            return i;
        }

        public static XpMenuItem Make(string text, IconKind icon, string shortcut, Action action)
        {
            XpMenuItem i = Make(text, icon, action);
            i.Shortcut = shortcut;
            return i;
        }

        public static XpMenuItem Make(string text, string shortcut, Action action)
        {
            XpMenuItem i = Make(text, action);
            i.Shortcut = shortcut;
            return i;
        }

        public static XpMenuItem Check(string text, bool isChecked, Action action)
        {
            XpMenuItem i = Make(text, action);
            i.Checked = isChecked;
            return i;
        }

        public static XpMenuItem SeparatorItem()
        {
            XpMenuItem i = new XpMenuItem();
            i.Separator = true;
            i.Enabled = false;
            return i;
        }

        public XpMenuItem Disable()
        {
            this.Enabled = false;
            return this;
        }
    }

    internal class XpMenu : Form
    {
        private const int ItemHeight = 22;
        private const int SepHeight = 7;
        private const int Gutter = 27;

        private class LayoutItem
        {
            public XpMenuItem Item;
            public Rectangle Bounds;
        }

        private readonly List<XpMenuItem> items;
        private readonly List<LayoutItem> layout = new List<LayoutItem>();
        private int hoverIndex = -1;
        private int pressedIndex = -1;
        private bool dismissing;

        private XpMenu(List<XpMenuItem> source)
        {
            items = new List<XpMenuItem>(source);
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            // A private copy: WinForms disposes control fonts when the menu is closed.
            Font = new Font(Theme.FontUi.FontFamily, Theme.FontUi.Size, Theme.FontUi.Style);
            BuildLayout();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;
                return cp;
            }
        }

        private void BuildLayout()
        {
            int maxText = 100, maxShortcut = 0, y = 4;
            layout.Clear();
            foreach (XpMenuItem it in items)
            {
                LayoutItem li = new LayoutItem();
                li.Item = it;
                if (it.Separator)
                {
                    li.Bounds = new Rectangle(0, y, 10, SepHeight);
                    y += SepHeight;
                }
                else
                {
                    int w = TextRenderer.MeasureText(it.Text, it.Bold ? Theme.FontUiBold : Theme.FontUi).Width;
                    if (w > maxText) maxText = w;
                    if (!string.IsNullOrEmpty(it.Shortcut))
                    {
                        int sw = TextRenderer.MeasureText(it.Shortcut, Theme.FontUi).Width;
                        if (sw > maxShortcut) maxShortcut = sw + 22;
                    }
                    li.Bounds = new Rectangle(0, y, 10, ItemHeight);
                    y += ItemHeight;
                }
                layout.Add(li);
            }
            int width = Gutter + maxText + 24 + maxShortcut;
            if (width < 156) width = 156;
            int height = y + 4;
            foreach (LayoutItem li in layout) li.Bounds = new Rectangle(0, li.Bounds.Y, width, li.Bounds.Height);
            this.ClientSize = new Size(width, height);
        }

        public static XpMenu ShowAt(Point screenPoint, List<XpMenuItem> items)
        {
            if (items == null || items.Count == 0) return null;
            XpMenu menu = new XpMenu(items);
            Rectangle area = Core.Shell != null && Core.Shell.IsActive ? Core.Shell.WorkArea : Screen.FromPoint(screenPoint).WorkingArea;
            int x = screenPoint.X;
            int y = screenPoint.Y;
            if (x + menu.Width > area.Right) x = area.Right - menu.Width;
            if (y + menu.Height > area.Bottom) y = screenPoint.Y - menu.Height;
            if (y < area.Top) y = area.Top;
            if (x < area.Left) x = area.Left;
            menu.Location = new Point(x, y);
            menu.Show();
            menu.Activate();
            return menu;
        }

        public static XpMenu ShowBelow(Control anchor, int xOffset)
        {
            if (anchor == null) return null;
            Point p = anchor.PointToScreen(new Point(xOffset, anchor.Height));
            return ShowAt(p, null);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (!dismissing && !Core.TestNoPopupAutoHide) Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.MenuBg);
            Rectangle all = new Rectangle(0, 0, Width, Height);
            using (SolidBrush gutter = new SolidBrush(Theme.MenuGutter)) g.FillRectangle(gutter, 1, 1, Gutter - 2, Height - 2);
            using (Pen sep = new Pen(Color.FromArgb(209, 206, 194))) g.DrawLine(sep, Gutter - 1, 1, Gutter - 1, Height - 2);
            using (Pen sep2 = new Pen(Color.FromArgb(255, 255, 253))) g.DrawLine(sep2, Gutter, 1, Gutter, Height - 2);

            for (int i = 0; i < layout.Count; i++)
            {
                LayoutItem li = layout[i];
                XpMenuItem it = li.Item;
                if (it.Separator)
                {
                    int yy = li.Bounds.Y + 3;
                    using (Pen p = new Pen(Color.FromArgb(198, 195, 183))) g.DrawLine(p, 32, yy, Width - 9, yy);
                    using (Pen p = new Pen(Color.White)) g.DrawLine(p, 32, yy + 1, Width - 9, yy + 1);
                    continue;
                }
                bool hot = (i == hoverIndex) && it.Enabled;
                if (hot)
                {
                    // Authentic XP Luna menu selection: solid #316AC5 across the whole item
                    // row (including the icon gutter), not a gradient pill limited to the
                    // text area. This is also what the XP CSS reference records.
                    Rectangle r = new Rectangle(2, li.Bounds.Y, Width - 4, li.Bounds.Height);
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(49, 106, 197))) g.FillRectangle(b, r);
                    using (Pen bp = new Pen(Color.FromArgb(42, 92, 179))) g.DrawRectangle(bp, r.X, r.Y, r.Width - 1, r.Height - 1);
                }
                Color textColor = it.Enabled ? (hot ? Color.White : Theme.ControlText) : Theme.ButtonTextDisabled;
                if (it.Checked)
                {
                    DrawCheck(g, 9, li.Bounds.Y + 5, hot ? Color.White : Color.FromArgb(20, 66, 150));
                }
                Image img = it.Image;
                if (img == null && it.IconKind != IconKind.None) img = XpIcons.Get(it.IconKind, 16);
                if (img != null)
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    if (!it.Enabled)
                    {
                        using (ImageAttributes ia = new ImageAttributes())
                        {
                            // draw faded icon
                            ColorMatrix cm = new ColorMatrix(new float[][] {
                                new float[] { 0.62f, 0, 0, 0, 0 }, new float[] { 0, 0.62f, 0, 0, 0 }, new float[] { 0, 0, 0.62f, 0, 0 },
                                new float[] { 0, 0, 0, 0.62f, 0 }, new float[] { 0.28f, 0.28f, 0.28f, 0, 1 } });
                            ia.SetColorMatrix(cm);
                            g.DrawImage(img, new Rectangle(6, li.Bounds.Y + 3, 16, 16), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
                        }
                    }
                    else g.DrawImage(img, new Rectangle(6, li.Bounds.Y + 3, 16, 16));
                }
                Font f = it.Bold ? Theme.FontUiBold : Theme.FontUi;
                using (SolidBrush tb = new SolidBrush(textColor))
                using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                {
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    RectangleF tr = new RectangleF(33, li.Bounds.Y, Width - 33 - (string.IsNullOrEmpty(it.Shortcut) ? 10 : TextRenderer.MeasureText(it.Shortcut, Theme.FontUi).Width + 26), li.Bounds.Height);
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.DrawString(it.Text, f, tb, tr, sf);
                    if (!string.IsNullOrEmpty(it.Shortcut))
                    {
                        sf.Alignment = StringAlignment.Far;
                        using (SolidBrush sb = new SolidBrush(hot ? Color.FromArgb(238, 245, 255) : Color.FromArgb(95, 95, 92)))
                            g.DrawString(it.Shortcut, Theme.FontUi, sb, new RectangleF(33, li.Bounds.Y, Width - 33 - 13, li.Bounds.Height), sf);
                    }
                }
            }
            using (Pen border = new Pen(Theme.MenuBorder)) g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            using (Pen inner = new Pen(Color.FromArgb(185, 255, 255, 253))) g.DrawRectangle(inner, 1, 1, Width - 3, Height - 3);
        }

        private static void DrawCheck(Graphics g, int x, int y, Color color)
        {
            using (Pen p = new Pen(color, 2.2f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                g.DrawLines(p, new PointF[] { new PointF(x, y + 5), new PointF(x + 4, y + 9), new PointF(x + 11, y) });
            }
        }

        private int HitIndex(Point p)
        {
            for (int i = 0; i < layout.Count; i++)
            {
                if (layout[i].Item.Separator) continue;
                if (layout[i].Bounds.Contains(p.X, p.Y)) return i;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitIndex(e.Location);
            if (hit >= 0 && !items[hit].Enabled) hit = -1;
            if (hit != hoverIndex) { hoverIndex = hit; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1) { hoverIndex = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                int hit = HitIndex(e.Location);
                if (hit >= 0 && items[hit].Enabled) { pressedIndex = hit; Invalidate(); }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                int hit = HitIndex(e.Location);
                int pressed = pressedIndex;
                pressedIndex = -1;
                if (hit >= 0 && hit == pressed && items[hit].Enabled) DismissAndInvoke(hit);
            }
        }

        private void DismissAndInvoke(int index)
        {
            Action action = items[index].Action;
            dismissing = true;
            Close();
            if (action != null) action();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { dismissing = true; Close(); return; }
            if (e.KeyCode == Keys.Enter)
            {
                if (hoverIndex >= 0 && items[hoverIndex].Enabled) DismissAndInvoke(hoverIndex);
                return;
            }
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up)
            {
                int dir = e.KeyCode == Keys.Down ? 1 : -1;
                int idx = hoverIndex;
                for (int n = 0; n < layout.Count; n++)
                {
                    idx = (idx + dir + layout.Count) % layout.Count;
                    if (!items[idx].Separator && items[idx].Enabled) { hoverIndex = idx; Invalidate(); break; }
                }
                e.Handled = true;
            }
        }
    }
}
