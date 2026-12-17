using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace LunaShell
{
    internal static class Theme
    {
        // Luna palette
        public static readonly Color WindowBg = Color.FromArgb(236, 233, 216);
        public static readonly Color WindowBgLight = Color.FromArgb(245, 243, 234);
        public static readonly Color ControlText = Color.FromArgb(20, 20, 20);
        public static readonly Color LinkBlue = Color.FromArgb(8, 74, 183);
        public static readonly Color TitleActiveLeft = Color.FromArgb(0, 82, 228);
        public static readonly Color TitleActiveMid = Color.FromArgb(21, 117, 246);
        public static readonly Color TitleActiveRight = Color.FromArgb(61, 151, 255);
        public static readonly Color TitleInactiveLeft = Color.FromArgb(104, 148, 229);
        public static readonly Color TitleInactiveRight = Color.FromArgb(165, 194, 243);
        public static readonly Color BorderActive = Color.FromArgb(8, 85, 221);
        public static readonly Color BorderInactive = Color.FromArgb(136, 166, 222);
        public static readonly Color SelectionBlue = Color.FromArgb(49, 106, 197);
        public static readonly Color SelectionHover = Color.FromArgb(69, 126, 219);
        public static readonly Color MenuBg = Color.FromArgb(248, 247, 242);
        public static readonly Color MenuGutter = Color.FromArgb(236, 233, 222);
        public static readonly Color MenuBorder = Color.FromArgb(128, 128, 120);
        public static readonly Color ButtonTextDisabled = Color.FromArgb(150, 150, 145);

        // Mutable so EnsureFontsAlive can recreate a shared font if a disposed WinForms
        // control (which owns and disposes any Font explicitly assigned to it) released it.
        public static Font FontUi = MakeFont("宋体", 9f, FontStyle.Regular);
        public static Font FontUiBold = MakeFont("宋体", 9f, FontStyle.Bold);
        public static Font FontSmall = MakeFont("宋体", 8.25f, FontStyle.Regular);
        public static Font FontTitle = MakeFont("宋体", 9.75f, FontStyle.Bold);
        public static Font FontBigTitle = MakeFont("宋体", 12f, FontStyle.Bold);
        public static Font FontStart = MakeFont("宋体", 12.5f, FontStyle.Bold | FontStyle.Italic);
        public static Font FontStartItem = MakeFont("宋体", 9f, FontStyle.Regular);
        public static Font FontStartBold = MakeFont("宋体", 9f, FontStyle.Bold);
        public static Font FontDesktop = MakeFont("宋体", 9f, FontStyle.Regular);
        public static Font FontClock = MakeFont("Tahoma", 9f, FontStyle.Regular);
        public static Font FontDialog = MakeFont("宋体", 9f, FontStyle.Regular);
        public static Font FontHeading = MakeFont("宋体", 10f, FontStyle.Bold);

        /// <summary>Returns a private copy safe to assign to a Control.Font (controls dispose it).</summary>
        public static Font CloneFont(Font f)
        {
            if (f == null) return null;
            return new Font(f.FontFamily, f.SizeInPoints, f.Style, GraphicsUnit.Point);
        }

        private static Font Live(Font f, string name, float size, FontStyle style)
        {
            if (f != null)
            {
                try { f.GetHeight(); return f; }
                catch (Exception ex)
                {
                    Log.Write("共享主题字体已失效，已重建: " + name + " (" + ex.Message + ")");
                }
            }
            return MakeFont(name, size, style);
        }

        /// <summary>Call after disposing forms/controls to restore any shared theme fonts that they released.</summary>
        public static void EnsureFontsAlive()
        {
            FontUi = Live(FontUi, "宋体", 9f, FontStyle.Regular);
            FontUiBold = Live(FontUiBold, "宋体", 9f, FontStyle.Bold);
            FontSmall = Live(FontSmall, "宋体", 8.25f, FontStyle.Regular);
            FontTitle = Live(FontTitle, "宋体", 9.75f, FontStyle.Bold);
            FontBigTitle = Live(FontBigTitle, "宋体", 12f, FontStyle.Bold);
            FontStart = Live(FontStart, "宋体", 12.5f, FontStyle.Bold | FontStyle.Italic);
            FontStartItem = Live(FontStartItem, "宋体", 9f, FontStyle.Regular);
            FontStartBold = Live(FontStartBold, "宋体", 9f, FontStyle.Bold);
            FontDesktop = Live(FontDesktop, "宋体", 9f, FontStyle.Regular);
            FontClock = Live(FontClock, "Tahoma", 9f, FontStyle.Regular);
            FontDialog = Live(FontDialog, "宋体", 9f, FontStyle.Regular);
            FontHeading = Live(FontHeading, "宋体", 10f, FontStyle.Bold);
        }

        private static Font MakeFont(string name, float size, FontStyle style)
        {
            try { return new Font(name, size, style, GraphicsUnit.Point); }
            catch { return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point); }
        }

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius <= 0.1f) { p.AddRectangle(r); return p; }
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static GraphicsPath RoundRectTop(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            p.CloseFigure();
            return p;
        }

        public static LinearGradientBrush VGrad(Rectangle r, Color top, Color bottom)
        {
            if (r.Width <= 0) r.Width = 1;
            if (r.Height <= 0) r.Height = 1;
            return new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, r.Height + 1), top, bottom, LinearGradientMode.Vertical);
        }

        public static LinearGradientBrush HGrad(Rectangle r, Color left, Color right)
        {
            if (r.Width <= 0) r.Width = 1;
            if (r.Height <= 0) r.Height = 1;
            return new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width + 1, r.Height), left, right, LinearGradientMode.Horizontal);
        }

        public static void FillVGrad(Graphics g, Rectangle r, Color top, Color bottom)
        {
            using (LinearGradientBrush b = VGrad(r, top, bottom)) g.FillRectangle(b, r);
        }

        public static void FillHGrad(Graphics g, Rectangle r, Color left, Color right)
        {
            using (LinearGradientBrush b = HGrad(r, left, right)) g.FillRectangle(b, r);
        }

        public static void FillVGrad3(Graphics g, Rectangle r, Color top, Color mid, Color bottom, float midPos)
        {
            using (LinearGradientBrush b = VGrad(r, top, bottom))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { top, mid, bottom };
                cb.Positions = new float[] { 0f, midPos, 1f };
                b.InterpolationColors = cb;
                g.FillRectangle(b, r);
            }
        }

        public static void FillHGrad3(Graphics g, Rectangle r, Color left, Color mid, Color right, float midPos)
        {
            using (LinearGradientBrush b = HGrad(r, left, right))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { left, mid, right };
                cb.Positions = new float[] { 0f, midPos, 1f };
                b.InterpolationColors = cb;
                g.FillRectangle(b, r);
            }
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color top, Color bottom)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(r.X, r.Y, Math.Max(1f, r.Width), Math.Max(1f, r.Height + 1f)), top, bottom, LinearGradientMode.Vertical))
                g.FillPath(b, p);
        }

        public static void DrawString(Graphics g, string text, Font font, Color color, float x, float y)
        {
            using (SolidBrush b = new SolidBrush(color)) g.DrawString(text, font, b, x, y, StringFormat.GenericTypographic);
        }

        public static void DrawString(Graphics g, string text, Font font, Color color, RectangleF rect, StringFormat format)
        {
            using (SolidBrush b = new SolidBrush(color)) g.DrawString(text, font, b, rect, format);
        }

        public static void DrawShadowString(Graphics g, string text, Font font, Color color, float x, float y)
        {
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
                g.DrawString(text, font, sb, x + 1f, y + 1f, StringFormat.GenericTypographic);
            DrawString(g, text, font, color, x, y);
        }

        public static void DrawSunkenBorder(Graphics g, Rectangle r, Color outer, Color inner)
        {
            using (Pen p = new Pen(outer)) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            using (Pen p = new Pen(Color.FromArgb(140, inner))) g.DrawLine(p, r.X + 1, r.Y + 1, r.Right - 2, r.Y + 1);
            using (Pen p = new Pen(Color.FromArgb(120, Color.White))) g.DrawLine(p, r.X + 1, r.Bottom - 2, r.Right - 2, r.Bottom - 2);
        }

        public static void ConfigureGraphics(Graphics g)
        {
            // Shared fonts are only ever used at paint time (controls get private copies).
            // Self-heal here in case any GDI+ font was released by a disposed window; this
            // keeps every custom-painted control and the taskbar from crashing on DrawString.
            EnsureFontsAlive();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static Color Mix(Color a, Color b, float amount)
        {
            amount = Math.Max(0f, Math.Min(1f, amount));
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * amount),
                (int)(a.R + (b.R - a.R) * amount),
                (int)(a.G + (b.G - a.G) * amount),
                (int)(a.B + (b.B - a.B) * amount));
        }

        public static Color Alpha(Color c, int alpha)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), c.R, c.G, c.B);
        }

        // Common XP window button painter. type: 0=min, 1=max/restore, 2=close; maxed means draw restore glyph.
        public static void DrawCaptionButton(Graphics g, Rectangle r, int type, bool hot, bool pressed, bool active, bool maxed)
        {
            Color top, mid, bottom, border;
            if (type == 2)
            {
                top = active ? Color.FromArgb(255, 156, 132) : Color.FromArgb(229, 174, 160);
                mid = active ? Color.FromArgb(239, 96, 66) : Color.FromArgb(204, 141, 128);
                bottom = active ? Color.FromArgb(199, 55, 28) : Color.FromArgb(173, 111, 100);
                border = active ? Color.FromArgb(255, 213, 201) : Color.FromArgb(227, 201, 194);
            }
            else
            {
                top = active ? Color.FromArgb(113, 179, 255) : Color.FromArgb(185, 206, 242);
                mid = active ? Color.FromArgb(41, 119, 242) : Color.FromArgb(140, 172, 226);
                bottom = active ? Color.FromArgb(10, 75, 205) : Color.FromArgb(108, 143, 204);
                border = active ? Color.FromArgb(188, 220, 255) : Color.FromArgb(223, 233, 249);
            }
            if (hot)
            {
                top = Mix(top, Color.White, 0.30f);
                mid = Mix(mid, Color.White, 0.22f);
                bottom = Mix(bottom, Color.White, 0.10f);
            }
            if (pressed)
            {
                top = Mix(top, Color.Black, 0.25f);
                mid = Mix(mid, Color.Black, 0.25f);
                bottom = Mix(bottom, Color.Black, 0.20f);
            }
            using (GraphicsPath path = RoundRect(new RectangleF(r.X, r.Y, r.Width - 0.5f, r.Height - 0.5f), 2.6f))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, r.Height + 1), top, bottom, LinearGradientMode.Vertical))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { top, mid, bottom };
                    cb.Positions = new float[] { 0f, 0.48f, 1f };
                    b.InterpolationColors = cb;
                    g.FillPath(b, path);
                }
                using (Pen p = new Pen(border, 1f)) g.DrawPath(p, path);
                // glossy highlight across the upper half
                using (GraphicsPath gloss = RoundRect(new RectangleF(r.X + 1.5f, r.Y + 1f, r.Width - 4f, r.Height * 0.42f), 1.3f))
                using (SolidBrush gb = new SolidBrush(Color.FromArgb(48, Color.White))) g.FillPath(gb, gloss);
            }

            Color glyph = active ? Color.White : Color.FromArgb(235, 241, 252);
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            using (Pen pen = new Pen(glyph, 2.0f))
            {
                pen.StartCap = LineCap.Square;
                pen.EndCap = LineCap.Square;
                if (type == 0)
                {
                    g.DrawLine(pen, cx - 4.5f, cy + 3f, cx + 3.5f, cy + 3f);
                }
                else if (type == 1)
                {
                    if (maxed)
                    {
                        g.DrawRectangle(pen, cx - 5f, cy - 3f, 8f, 7f);
                        using (Pen pen2 = new Pen(glyph, 1.6f))
                        {
                            g.DrawLine(pen2, cx - 3f, cy - 4f, cx + 5f, cy - 4f);
                            g.DrawLine(pen2, cx + 5f, cy - 4f, cx + 5f, cy + 3f);
                        }
                    }
                    else
                    {
                        g.DrawRectangle(pen, cx - 4.5f, cy - 4.5f, 9f, 9f);
                        using (Pen thick = new Pen(glyph, 2.8f)) g.DrawLine(thick, cx - 4.5f, cy - 4.5f, cx + 4.5f, cy - 4.5f);
                    }
                }
                else
                {
                    g.DrawLine(pen, cx - 4.5f, cy - 4.5f, cx + 4.5f, cy + 4.5f);
                    g.DrawLine(pen, cx + 4.5f, cy - 4.5f, cx - 4.5f, cy + 4.5f);
                }
            }
        }
    }
}
