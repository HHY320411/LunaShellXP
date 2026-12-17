using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace LunaShell
{
    public class WallpaperInfo
    {
        public string Key;
        public string DisplayName;
        public WallpaperInfo(string key, string name) { Key = key; DisplayName = name; }
    }

    public static class Wallpapers
    {
        public static readonly WallpaperInfo[] All = new WallpaperInfo[]
        {
            new WallpaperInfo("bliss", "蓝天绿草 (Bliss)"),
            new WallpaperInfo("green-hill", "绿丘晴空"),
            new WallpaperInfo("azure-coast", "碧海银沙"),
            new WallpaperInfo("autumn-lake", "枫林晚照"),
            new WallpaperInfo("starry-night", "星夜山岚"),
            new WallpaperInfo("classic-teal", "经典青绿")
        };

        public static string DisplayName(string key)
        {
            if (key == "custom") return "自定义图片";
            foreach (WallpaperInfo w in All) if (w.Key == key) return w.DisplayName;
            return "绿丘晴空";
        }
    }

    internal static class WallpaperPainter
    {
        private static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>();
        private static readonly object Sync = new object();

        public static void Invalidate()
        {
            lock (Sync)
            {
                foreach (Bitmap b in Cache.Values) { try { b.Dispose(); } catch { } }
                Cache.Clear();
            }
        }

        public static Bitmap GetProcedural(string key, Size size)
        {
            if (size.Width < 8 || size.Height < 8) size = new Size(8, 8);
            string cacheKey = key + "|" + size.Width + "x" + size.Height;
            lock (Sync)
            {
                Bitmap existing;
                if (Cache.TryGetValue(cacheKey, out existing)) return existing;
                Bitmap bmp = new Bitmap(size.Width, size.Height, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    if (key == "bliss") DrawBliss(g, size);
                    else if (key == "azure-coast") DrawAzureCoast(g, size);
                    else if (key == "autumn-lake") DrawAutumnLake(g, size);
                    else if (key == "starry-night") DrawStarryNight(g, size);
                    else if (key == "classic-teal") DrawClassicTeal(g, size);
                    else DrawGreenHill(g, size);
                }
                Cache[cacheKey] = bmp;
                return bmp;
            }
        }

        public static void PaintDesktop(Graphics g, Rectangle bounds, ShellSettings s)
        {
            if (s.Wallpaper == "custom" && !string.IsNullOrEmpty(s.CustomWallpaperPath) && File.Exists(s.CustomWallpaperPath))
            {
                try
                {
                    string cacheKey = "custom|" + s.CustomWallpaperPath + "|" + File.GetLastWriteTimeUtc(s.CustomWallpaperPath).Ticks + "|" + bounds.Width + "x" + bounds.Height;
                    Bitmap img;
                    lock (Sync) { Cache.TryGetValue(cacheKey, out img); }
                    if (img == null)
                    {
                        Image src = LoadUnlocked(s.CustomWallpaperPath);
                        img = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
                        using (Graphics cg = Graphics.FromImage(img))
                        {
                            cg.Clear(Color.Black);
                            cg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            cg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            cg.SmoothingMode = SmoothingMode.HighQuality;
                            if (s.WallpaperStyle == 1)
                            {
                                using (TextureBrush tb = new TextureBrush(src, WrapMode.Tile)) cg.FillRectangle(tb, 0, 0, bounds.Width, bounds.Height);
                            }
                            else if (s.WallpaperStyle == 2)
                            {
                                int x = (bounds.Width - src.Width) / 2, y = (bounds.Height - src.Height) / 2;
                                cg.DrawImage(src, x, y, src.Width, src.Height);
                            }
                            else cg.DrawImage(src, 0, 0, bounds.Width, bounds.Height);
                        }
                        src.Dispose();
                        lock (Sync) { Bitmap old; if (Cache.TryGetValue(cacheKey, out old)) Cache.Remove(cacheKey); Cache[cacheKey] = img; }
                    }
                    g.DrawImageUnscaled(img, bounds.Location);
                    return;
                }
                catch { }
            }
            Bitmap bg = GetProcedural(s.Wallpaper == "custom" ? "bliss" : s.Wallpaper, bounds.Size);
            g.DrawImageUnscaled(bg, bounds.Location);
        }

        private static void DrawBliss(Graphics g, Size s)
        {
            Bitmap src = XpAssets.Get("bliss.jpg");
            if (src == null) { DrawGreenHill(g, s); return; }
            float targetAspect = s.Width / (float)s.Height;
            float srcAspect = src.Width / (float)src.Height;
            RectangleF srcRect;
            if (srcAspect > targetAspect)
            {
                float nw = src.Height * targetAspect;
                srcRect = new RectangleF((src.Width - nw) / 2f, 0, nw, src.Height);
            }
            else
            {
                // Original high-resolution Bliss scan: crop slightly more sky than foreground
                // grass, keeping the iconic hill silhouette and cloud field.
                float nh = src.Width / targetAspect;
                srcRect = new RectangleF(0, (src.Height - nh) * 0.44f, src.Width, nh);
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.DrawImage(src, new Rectangle(0, 0, s.Width, s.Height), srcRect.X, srcRect.Y, srcRect.Width, srcRect.Height, GraphicsUnit.Pixel);
        }

        private static Image LoadUnlocked(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (Image tmp = Image.FromStream(fs))
                return new Bitmap(tmp);
        }

        private static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
        private static Color CA(int a, int r, int g, int b) { return Color.FromArgb(a, r, g, b); }

        private static LinearGradientBrush VBrush(RectangleF r, Color[] colors, float[] positions)
        {
            LinearGradientBrush b = new LinearGradientBrush(new RectangleF(r.X, r.Y, Math.Max(1f, r.Width), Math.Max(1f, r.Height + 1f)), colors[0], colors[colors.Length - 1], LinearGradientMode.Vertical);
            // ColorBlend requires positions to span exactly 0..1. When a gradient ends before 1.0,
            // repeat the final colour at 1.0 to keep it constant for the remainder of the shape.
            int n = colors.Length;
            Color[] cs = colors;
            float[] ps = positions;
            if (ps[ps.Length - 1] < 0.9999f)
            {
                cs = new Color[n + 1];
                ps = new float[n + 1];
                Array.Copy(colors, cs, n);
                Array.Copy(positions, ps, n);
                cs[n] = colors[n - 1];
                ps[n] = 1f;
            }
            if (ps[0] > 0.0001f)
            {
                Color[] cs2 = new Color[cs.Length + 1];
                float[] ps2 = new float[ps.Length + 1];
                cs2[0] = cs[0]; ps2[0] = 0f;
                Array.Copy(cs, 0, cs2, 1, cs.Length);
                Array.Copy(ps, 0, ps2, 1, ps.Length);
                cs = cs2; ps = ps2;
            }
            ColorBlend cb = new ColorBlend(cs.Length);
            cb.Colors = cs;
            cb.Positions = ps;
            b.InterpolationColors = cb;
            return b;
        }

        private static void RadialGlow(Graphics g, RectangleF rect, Color center, Color edge)
        {
            if (rect.Width < 1 || rect.Height < 1) return;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(rect);
                using (PathGradientBrush pb = new PathGradientBrush(p))
                {
                    pb.CenterPoint = new PointF(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f);
                    pb.CenterColor = center;
                    pb.SurroundColors = new Color[] { edge };
                    g.FillPath(pb, p);
                }
            }
        }

        private static void Cloud(Graphics g, float cx, float cy, float scale, int alpha)
        {
            float[][] puffs = new float[][]
            {
                new float[] { -85, 10, 42, 27 }, new float[] { -50, -6, 48, 36 }, new float[] { -8, -22, 52, 42 },
                new float[] { 36, -8, 50, 36 }, new float[] { 78, 5, 44, 29 }, new float[] { 116, 14, 34, 20 },
                new float[] { 0, 12, 72, 25 }, new float[] { -28, 18, 50, 18 }
            };
            foreach (float[] pf in puffs)
            {
                float x = cx + pf[0] * scale, y = cy + pf[1] * scale, w = pf[2] * scale, h = pf[3] * scale;
                RadialGlow(g, new RectangleF(x - w / 2f, y - h / 2f, w, h), CA(alpha, 255, 255, 255), CA(0, 255, 255, 255));
            }
            // a slightly brighter core
            foreach (float[] pf in puffs)
            {
                if (pf[2] < 44) continue;
                float x = cx + pf[0] * scale, y = cy + pf[1] * scale - 4 * scale, w = pf[2] * scale * 0.72f, h = pf[3] * scale * 0.6f;
                RadialGlow(g, new RectangleF(x - w / 2f, y - h / 2f, w, h), CA(alpha / 2, 255, 255, 255), CA(0, 255, 255, 255));
            }
        }

        private static void DrawGreenHill(Graphics g, Size s)
        {
            float w = s.Width, h = s.Height;
            RectangleF all = new RectangleF(0, 0, w, h);
            using (LinearGradientBrush sky = VBrush(all, new Color[] {
                C(8, 75, 197), C(23, 112, 230), C(75, 166, 246), C(158, 220, 255), C(224, 245, 255) },
                new float[] { 0f, 0.28f, 0.54f, 0.69f, 0.80f }))
                g.FillRectangle(sky, all);
            // solar glow in the upper-right
            RadialGlow(g, new RectangleF(w * 0.66f, -h * 0.12f, w * 0.50f, h * 0.62f), CA(135, 255, 246, 203), CA(0, 255, 246, 203));
            RadialGlow(g, new RectangleF(w * 0.76f, 0.00f, w * 0.28f, h * 0.36f), CA(120, 255, 255, 236), CA(0, 255, 255, 236));

            // sweeping clouds
            Cloud(g, w * 0.16f, h * 0.20f, w / 1463f * 1.25f, 135);
            Cloud(g, w * 0.57f, h * 0.28f, w / 1463f * 0.62f, 80);
            Cloud(g, w * 0.86f, h * 0.16f, w / 1463f * 0.72f, 105);
            Cloud(g, w * 0.31f, h * 0.07f, w / 1463f * 0.42f, 70);
            // thin horizon haze
            using (LinearGradientBrush haze = new LinearGradientBrush(new RectangleF(0, h * 0.54f, w, h * 0.18f), CA(0, 255, 255, 255), CA(120, 238, 249, 255), LinearGradientMode.Vertical))
                g.FillRectangle(haze, 0, h * 0.54f, w, h * 0.18f);

            // hazy far ridge
            using (GraphicsPath far = new GraphicsPath())
            {
                far.StartFigure();
                far.AddBezier(-w * 0.05f, h * 0.705f, w * 0.10f, h * 0.655f, w * 0.22f, h * 0.715f, w * 0.36f, h * 0.675f);
                far.AddBezier(w * 0.36f, h * 0.675f, w * 0.50f, h * 0.640f, w * 0.60f, h * 0.696f, w * 0.76f, h * 0.672f);
                far.AddBezier(w * 0.76f, h * 0.672f, w * 0.88f, h * 0.640f, w * 0.95f, h * 0.676f, w * 1.05f, h * 0.660f);
                far.AddLine(w * 1.05f, h * 0.70f, w * 1.05f, h * 0.93f);
                far.AddLine(w * 1.05f, h * 0.93f, -w * 0.05f, h * 0.93f);
                far.CloseFigure();
                using (LinearGradientBrush fb = VBrush(new RectangleF(0, h * 0.63f, w, h * 0.30f), new Color[] { CA(170, 109, 172, 214), CA(215, 88, 164, 122), CA(245, 57, 137, 63) }, new float[] { 0f, 0.45f, 1f }))
                    g.FillPath(fb, far);
            }

            // main rolling hill
            using (GraphicsPath hill = new GraphicsPath())
            {
                hill.StartFigure();
                hill.AddBezier(-w * 0.05f, h * 0.975f, w * 0.12f, h * 0.83f, w * 0.35f, h * 0.66f, w * 0.555f, h * 0.605f);
                hill.AddBezier(w * 0.555f, h * 0.605f, w * 0.70f, h * 0.568f, w * 0.83f, h * 0.62f, w * 1.05f, h * 0.727f);
                hill.AddLine(w * 1.05f, h * 1.05f, -w * 0.05f, h * 1.05f);
                hill.CloseFigure();
                using (LinearGradientBrush hb = VBrush(new RectangleF(0, h * 0.56f, w, h * 0.45f), new Color[] {
                    C(168, 216, 74), C(112, 188, 54), C(63, 148, 39), C(28, 101, 29), C(14, 70, 22) },
                    new float[] { 0f, 0.19f, 0.44f, 0.74f, 1f }))
                    g.FillPath(hb, hill);

                // light catching the crest
                GraphicsState hs = g.Save();
                g.SetClip(hill);
                using (Pen sun = new Pen(CA(95, 224, 246, 131), Math.Max(2f, h * 0.028f)))
                {
                    sun.StartCap = LineCap.Round; sun.EndCap = LineCap.Round;
                    g.DrawBezier(sun, w * 0.20f, h * 0.805f, w * 0.35f, h * 0.675f, w * 0.48f, h * 0.606f, w * 0.61f, h * 0.602f);
                }
                using (Pen sun2 = new Pen(CA(80, 239, 250, 160), Math.Max(1f, h * 0.012f)))
                {
                    sun2.StartCap = LineCap.Round; sun2.EndCap = LineCap.Round;
                    g.DrawBezier(sun2, w * 0.27f, h * 0.77f, w * 0.40f, h * 0.67f, w * 0.50f, h * 0.618f, w * 0.62f, h * 0.614f);
                    g.DrawBezier(sun2, w * 0.60f, h * 0.612f, w * 0.72f, h * 0.595f, w * 0.85f, h * 0.645f, w * 0.98f, h * 0.70f);
                }
                // darker hollows
                using (Pen dark = new Pen(CA(45, 22, 85, 20), Math.Max(2f, h * 0.02f)))
                {
                    dark.StartCap = LineCap.Round; dark.EndCap = LineCap.Round;
                    g.DrawBezier(dark, w * 0.05f, h * 0.94f, w * 0.24f, h * 0.83f, w * 0.43f, h * 0.74f, w * 0.60f, h * 0.70f);
                    g.DrawBezier(dark, w * 0.50f, h * 0.83f, w * 0.68f, h * 0.76f, w * 0.86f, h * 0.76f, w * 1.0f, h * 0.82f);
                }
                // grass texture
                Random rnd = new Random(1077);
                int blades = (int)(1600 * (w * h) / (1463f * 914f));
                for (int i = 0; i < blades; i++)
                {
                    float x = (float)rnd.NextDouble() * w;
                    float y = h * (0.60f + (float)rnd.NextDouble() * 0.46f);
                    float len = h * (0.006f + (float)rnd.NextDouble() * 0.018f);
                    float tilt = ((float)rnd.NextDouble() - 0.35f) * 0.55f;
                    float depth = (y - h * 0.58f) / (h * 0.46f);
                    int alpha = (int)(22 + 42 * rnd.NextDouble());
                    Color col = rnd.NextDouble() < 0.5 ? Color.FromArgb(alpha, 214, 240, 103) : Color.FromArgb(alpha, 12, 61, 20);
                    using (Pen gp = new Pen(col, 1f + (float)rnd.NextDouble() * 1.6f))
                    {
                        gp.StartCap = LineCap.Round; gp.EndCap = LineCap.Round;
                        g.DrawBezier(gp, x, y, x + tilt * len * 0.3f, y - len * 0.4f, x + tilt * len * 0.7f, y - len * 0.75f, x + tilt * len, y - len * (0.75f + depth * 0.4f));
                    }
                }
                // broad silky highlights following the slope
                using (Pen silky = new Pen(CA(26, 238, 250, 139), h * 0.048f))
                {
                    silky.StartCap = LineCap.Round; silky.EndCap = LineCap.Round;
                    g.DrawBezier(silky, w * 0.10f, h * 0.91f, w * 0.28f, h * 0.78f, w * 0.45f, h * 0.68f, w * 0.60f, h * 0.66f);
                    g.DrawBezier(silky, w * 0.38f, h * 0.92f, w * 0.56f, h * 0.78f, w * 0.76f, h * 0.73f, w * 0.97f, h * 0.79f);
                }
                g.Restore(hs);
            }

            // lower-left foreground mound
            using (GraphicsPath fg = new GraphicsPath())
            {
                fg.StartFigure();
                fg.AddBezier(-w * 0.06f, h * 1.04f, w * 0.02f, h * 0.88f, w * 0.12f, h * 0.80f, w * 0.23f, h * 0.815f);
                fg.AddBezier(w * 0.23f, h * 0.815f, w * 0.34f, h * 0.83f, w * 0.40f, h * 0.94f, w * 0.44f, h * 1.06f);
                fg.CloseFigure();
                using (LinearGradientBrush fb = VBrush(new RectangleF(0, h * 0.80f, w * 0.45f, h * 0.25f), new Color[] { C(63, 137, 35), C(31, 95, 24), C(13, 58, 17) }, new float[] { 0f, 0.45f, 1f }))
                    g.FillPath(fb, fg);
                GraphicsState fs = g.Save();
                g.SetClip(fg);
                Random rnd2 = new Random(441);
                for (int i = 0; i < 220; i++)
                {
                    float x = (float)rnd2.NextDouble() * w * 0.38f;
                    float y = h * (0.81f + (float)rnd2.NextDouble() * 0.20f);
                    float len = h * (0.02f + (float)rnd2.NextDouble() * 0.05f);
                    using (Pen gp = new Pen(rnd2.NextDouble() < 0.45 ? Color.FromArgb(45, 184, 225, 94) : Color.FromArgb(55, 9, 43, 15), 1.2f + (float)rnd2.NextDouble() * 1.4f))
                    {
                        gp.StartCap = LineCap.Round; gp.EndCap = LineCap.Round;
                        g.DrawBezier(gp, x, y + len, x - len * 0.05f, y + len * 0.5f, x - len * 0.12f, y + len * 0.15f, x - len * 0.25f, y);
                    }
                }
                g.Restore(fs);
            }

            // fine bottom grass silhouettes
            Random rnd3 = new Random(922);
            for (int i = 0; i < 180; i++)
            {
                float x = (float)rnd3.NextDouble() * w;
                float len = h * (0.012f + (float)rnd3.NextDouble() * 0.03f);
                float tilt = ((float)rnd3.NextDouble() - 0.5f) * len * 0.7f;
                using (Pen gp = new Pen(Color.FromArgb(110, 9, 41, 17), 1.4f + (float)rnd3.NextDouble() * 1.2f))
                {
                    gp.StartCap = LineCap.Round; gp.EndCap = LineCap.Round;
                    g.DrawBezier(gp, x, h + 2, x + tilt * 0.2f, h - len * 0.4f, x + tilt * 0.6f, h - len * 0.8f, x + tilt, h - len);
                }
            }
        }

        private static void DrawAzureCoast(Graphics g, Size s)
        {
            float w = s.Width, h = s.Height;
            float horizon = h * 0.585f;
            RectangleF all = new RectangleF(0, 0, w, h);
            using (LinearGradientBrush sky = VBrush(new RectangleF(0, 0, w, horizon + 2), new Color[] { C(19, 89, 199), C(59, 148, 238), C(139, 207, 248), C(230, 247, 253) }, new float[] { 0f, 0.35f, 0.75f, 1f }))
                g.FillRectangle(sky, 0, 0, w, horizon + 2);
            RadialGlow(g, new RectangleF(w * 0.58f, h * 0.02f, w * 0.36f, h * 0.55f), CA(185, 255, 249, 207), CA(0, 255, 249, 207));
            RadialGlow(g, new RectangleF(w * 0.705f, h * 0.20f, w * 0.09f, h * 0.15f), CA(235, 255, 252, 224), CA(0, 255, 252, 224));
            Cloud(g, w * 0.14f, h * 0.21f, w / 1463f * 1.35f, 180);
            Cloud(g, w * 0.48f, h * 0.13f, w / 1463f * 0.65f, 145);
            Cloud(g, w * 0.89f, h * 0.25f, w / 1463f * 0.82f, 180);
            Cloud(g, w * 0.65f, h * 0.40f, w / 1463f * 1.1f, 105);
            // horizon haze
            using (LinearGradientBrush hz = new LinearGradientBrush(new RectangleF(0, horizon - h * 0.10f, w, h * 0.10f), CA(0, 255, 255, 255), CA(140, 243, 253, 255), LinearGradientMode.Vertical))
                g.FillRectangle(hz, 0, horizon - h * 0.10f, w, h * 0.10f);

            // little distant islands
            using (GraphicsPath island = new GraphicsPath())
            {
                island.StartFigure();
                island.AddBezier(w * 0.02f, horizon + 1, w * 0.06f, horizon - h * 0.036f, w * 0.10f, horizon - h * 0.024f, w * 0.135f, horizon - h * 0.048f);
                island.AddBezier(w * 0.135f, horizon - h * 0.048f, w * 0.17f, horizon - h * 0.036f, w * 0.22f, horizon - h * 0.022f, w * 0.27f, horizon + 1);
                island.CloseFigure();
                using (LinearGradientBrush ib = VBrush(new RectangleF(w * 0.02f, horizon - h * 0.05f, w * 0.25f, h * 0.05f), new Color[] { CA(215, 91, 138, 160), CA(220, 36, 104, 114) }, new float[] { 0f, 1f }))
                    g.FillPath(ib, island);
            }

            // sea
            using (LinearGradientBrush sea = VBrush(new RectangleF(0, horizon, w, h * 0.36f), new Color[] { C(26, 135, 196), C(12, 149, 200), C(63, 200, 213), C(136, 231, 224), C(84, 204, 200) }, new float[] { 0f, 0.14f, 0.45f, 0.8f, 1f }))
                g.FillRectangle(sea, 0, horizon, w, h * 0.42f);
            // sun glitter path on the water
            using (GraphicsPath glit = new GraphicsPath())
            {
                glit.AddPolygon(new PointF[] { new PointF(w * 0.62f, horizon + 2), new PointF(w * 0.86f, horizon + 2), new PointF(w * 0.98f, h * 0.82f), new PointF(w * 0.52f, h * 0.82f) });
                using (LinearGradientBrush gb = new LinearGradientBrush(new RectangleF(w * 0.5f, horizon, w * 0.5f, h * 0.3f), CA(90, 255, 251, 218), CA(5, 255, 251, 218), LinearGradientMode.Vertical))
                    g.FillPath(gb, glit);
            }
            Random rnd = new Random(883);
            for (int i = 0; i < 190; i++)
            {
                float t = (float)rnd.NextDouble();
                float y = horizon + 3 + t * h * 0.25f;
                float spread = w * (0.035f + t * 0.10f);
                float cx = w * 0.735f + ((float)rnd.NextDouble() - 0.5f) * spread * 2f;
                float len = w * (0.004f + (float)rnd.NextDouble() * 0.018f) * (0.5f + t);
                int alpha = (int)(35 + (1 - t) * 90 * rnd.NextDouble());
                using (Pen p = new Pen(Color.FromArgb(alpha, 255, 255, 255), 1f + (float)rnd.NextDouble() * 1.8f))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLine(p, cx - len, y, cx + len, y + ((float)rnd.NextDouble() - 0.5f) * 1.5f);
                }
            }
            // general horizontal wave lines
            for (int i = 0; i < 80; i++)
            {
                float t = (float)rnd.NextDouble();
                float y = horizon + 8 + t * h * 0.27f;
                float x = (float)rnd.NextDouble() * w;
                float len = w * (0.02f + (float)rnd.NextDouble() * 0.08f) * (0.4f + t);
                using (Pen p = new Pen(t < 0.5f ? Color.FromArgb(28, 255, 255, 255) : Color.FromArgb(24, 3, 93, 147), 1f + (float)rnd.NextDouble() * 1.5f))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLine(p, x, y, x + len, y);
                }
            }

            // beach: wet edge + dry sand
            using (GraphicsPath beach = new GraphicsPath())
            {
                beach.StartFigure();
                beach.AddBezier(-w * 0.05f, h * 0.925f, w * 0.23f, h * 0.85f, w * 0.40f, h * 0.885f, w * 0.60f, h * 0.845f);
                beach.AddBezier(w * 0.60f, h * 0.845f, w * 0.78f, h * 0.805f, w * 0.92f, h * 0.79f, w * 1.05f, h * 0.775f);
                beach.AddLine(w * 1.05f, h * 1.05f, -w * 0.05f, h * 1.05f);
                beach.CloseFigure();
                using (LinearGradientBrush bb = VBrush(new RectangleF(0, h * 0.78f, w, h * 0.25f), new Color[] { C(255, 239, 200), C(246, 221, 170), C(213, 172, 113), C(172, 129, 79) }, new float[] { 0f, 0.25f, 0.62f, 1f }))
                    g.FillPath(bb, beach);
                GraphicsState bs = g.Save();
                g.SetClip(beach);
                // wet sand sheen
                using (Pen wet = new Pen(CA(120, 238, 251, 246), h * 0.042f)) { wet.StartCap = LineCap.Round; wet.EndCap = LineCap.Round; g.DrawBezier(wet, -w * 0.03f, h * 0.93f, w * 0.25f, h * 0.858f, w * 0.43f, h * 0.892f, w * 0.62f, h * 0.852f); g.DrawBezier(wet, w * 0.62f, h * 0.852f, w * 0.80f, h * 0.81f, w * 0.93f, h * 0.795f, w * 1.04f, h * 0.783f); }
                using (Pen sheen = new Pen(CA(100, 255, 255, 255), h * 0.008f)) { sheen.StartCap = LineCap.Round; sheen.EndCap = LineCap.Round; g.DrawBezier(sheen, w * 0.05f, h * 0.912f, w * 0.28f, h * 0.862f, w * 0.43f, h * 0.889f, w * 0.62f, h * 0.851f); g.DrawBezier(sheen, w * 0.62f, h * 0.851f, w * 0.80f, h * 0.811f, w * 0.93f, h * 0.795f, w * 1.02f, h * 0.783f); }
                // sand speckles and ripples
                for (int i = 0; i < 2400; i++)
                {
                    float x = (float)rnd.NextDouble() * w;
                    float y = h * (0.78f + (float)rnd.NextDouble() * 0.24f);
                    float r = 0.6f + (float)rnd.NextDouble() * 1.6f;
                    bool dark = rnd.NextDouble() < 0.55;
                    using (SolidBrush sb = new SolidBrush(dark ? Color.FromArgb((int)(32 + 45 * rnd.NextDouble()), 102, 74, 41) : Color.FromArgb((int)(38 + 50 * rnd.NextDouble()), 255, 246, 218)))
                        g.FillEllipse(sb, x, y, r, r * 0.65f);
                }
                using (Pen ripple = new Pen(CA(35, 131, 96, 54), 2f)) { ripple.StartCap = LineCap.Round; ripple.EndCap = LineCap.Round; for (int i = 0; i < 9; i++) { float yy = h * (0.86f + i * 0.015f); g.DrawBezier(ripple, w * (0.03f + i * 0.06f), yy, w * (0.13f + i * 0.06f), yy - h * 0.012f, w * (0.24f + i * 0.055f), yy + h * 0.011f, w * (0.42f + i * 0.06f), yy - h * 0.004f); } }
                g.Restore(bs);
            }
            // foam edge
            using (Pen foam = new Pen(CA(185, 255, 255, 255), Math.Max(2f, h * 0.010f))) { foam.StartCap = LineCap.Round; foam.EndCap = LineCap.Round; g.DrawBezier(foam, -w * 0.05f, h * 0.918f, w * 0.23f, h * 0.845f, w * 0.40f, h * 0.879f, w * 0.60f, h * 0.841f); g.DrawBezier(foam, w * 0.60f, h * 0.841f, w * 0.78f, h * 0.801f, w * 0.92f, h * 0.786f, w * 1.06f, h * 0.771f); }

            // palm tree on the right
            DrawPalm(g, w * 0.885f, h * 0.865f, h * 0.44f, -0.18f, w / 1463f);
        }

        private static void DrawPalm(Graphics g, float baseX, float baseY, float height, float lean, float scale)
        {
            float topX = baseX + lean * height;
            float topY = baseY - height;
            // trunk
            using (GraphicsPath trunk = new GraphicsPath())
            {
                trunk.StartFigure();
                trunk.AddBezier(baseX - 9 * scale, baseY, baseX - 1 * scale, baseY - height * 0.35f, topX - 18 * scale, baseY - height * 0.72f, topX - 4 * scale, topY);
                trunk.AddLine(topX + 4 * scale, topY, topX + 10 * scale, topY + 4 * scale);
                trunk.AddBezier(topX + 10 * scale, topY + 4 * scale, topX - 4 * scale, baseY - height * 0.7f, baseX + 17 * scale, baseY - height * 0.3f, baseX + 10 * scale, baseY);
                trunk.CloseFigure();
                using (LinearGradientBrush tb = new LinearGradientBrush(new RectangleF(baseX - 20 * scale, topY, 60 * scale, height), C(135, 98, 55), C(61, 40, 25), LinearGradientMode.Horizontal))
                    g.FillPath(tb, trunk);
                GraphicsState ts = g.Save();
                g.SetClip(trunk);
                using (Pen ring = new Pen(CA(95, 35, 24, 17), 2f))
                    for (int i = 0; i < 18; i++)
                    {
                        float t = i / 18f;
                        float y = baseY - height * (0.06f + t * 0.88f);
                        float cx = baseX + (topX - baseX) * t;
                        g.DrawArc(ring, cx - 17 * scale, y - 4 * scale, 34 * scale, 12 * scale, 190, 160);
                    }
                using (Pen hl = new Pen(CA(75, 224, 186, 112), 3f * scale)) { hl.StartCap = LineCap.Round; g.DrawBezier(hl, baseX + 2 * scale, baseY, baseX + 7 * scale, baseY - height * 0.35f, topX - 8 * scale, baseY - height * 0.72f, topX + 2 * scale, topY + 8 * scale); }
                g.Restore(ts);
            }
            // fronds
            float[][] fronds = new float[][]
            {
                new float[] { -0.95f, -0.28f, -0.30f, 0.12f }, new float[] { -0.72f, -0.70f, -0.25f, -0.15f },
                new float[] { -0.25f, -0.88f, 0.03f, -0.30f }, new float[] { 0.28f, -0.76f, 0.22f, -0.20f },
                new float[] { 0.78f, -0.40f, 0.36f, -0.05f }, new float[] { 0.98f, 0.05f, 0.40f, 0.20f },
                new float[] { -0.80f, 0.22f, -0.32f, 0.32f }, new float[] { 0.45f, 0.38f, 0.28f, 0.34f }
            };
            float fscale = height * 0.78f;
            for (int i = 0; i < fronds.Length; i++)
            {
                float dx = fronds[i][0], dy = fronds[i][1], droop = fronds[i][2], sweep = fronds[i][3];
                PointF tip = new PointF(topX + dx * fscale, topY + dy * fscale + Math.Abs(dx) * height * 0.22f);
                PointF c1 = new PointF(topX + dx * fscale * 0.35f, topY - height * 0.16f + dy * fscale * 0.25f);
                PointF c2 = new PointF(topX + dx * fscale * 0.78f + droop * fscale * 0.15f, topY + dy * fscale * 0.55f + sweep * fscale * 0.3f);
                using (GraphicsPath leaf = new GraphicsPath())
                {
                    leaf.StartFigure();
                    leaf.AddBezier(topX, topY, c1.X, c1.Y - height * 0.055f, c2.X, c2.Y - height * 0.04f, tip.X, tip.Y);
                    leaf.AddBezier(tip.X, tip.Y, c2.X + sweep * fscale * 0.14f, c2.Y + height * 0.08f, c1.X + fscale * 0.04f, c1.Y + height * 0.085f, topX, topY + height * 0.03f);
                    leaf.CloseFigure();
                    bool lightLeaf = i % 2 == 0;
                    using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(Math.Min(topX, tip.X) - 20, Math.Min(topY, tip.Y) - 20, Math.Abs(tip.X - topX) + 50, Math.Abs(tip.Y - topY) + 60), lightLeaf ? C(95, 169, 54) : C(37, 118, 44), lightLeaf ? C(24, 92, 35) : C(13, 68, 30), LinearGradientMode.Vertical))
                        g.FillPath(lb, leaf);
                    using (Pen rib = new Pen(CA(110, 154, 210, 98), Math.Max(1f, 2f * scale)))
                    {
                        rib.StartCap = LineCap.Round;
                        g.DrawBezier(rib, topX, topY + height * 0.015f, c1.X, c1.Y + height * 0.022f, c2.X, c2.Y + height * 0.025f, tip.X, tip.Y);
                    }
                    // leaflets
                    using (Pen lf = new Pen(lightLeaf ? Color.FromArgb(75, 12, 54, 23) : Color.FromArgb(65, 6, 37, 20), Math.Max(1f, 1.25f * scale)))
                    {
                        for (int k = 1; k <= 10; k++)
                        {
                            float t = k / 11f;
                            // approximate along the rib with cubic Bezier
                            float omt = 1 - t;
                            float rx = omt * omt * omt * topX + 3 * omt * omt * t * c1.X + 3 * omt * t * t * c2.X + t * t * t * tip.X;
                            float ry = omt * omt * omt * topY + 3 * omt * omt * t * c1.Y + 3 * omt * t * t * c2.Y + t * t * t * tip.Y;
                            g.DrawLine(lf, rx, ry, rx + 11 * scale * (dx < 0 ? -1 : 1), ry + 20 * scale * (0.4f + (float)Math.Abs(dy)));
                            g.DrawLine(lf, rx, ry, rx + 5 * scale * (dx < 0 ? -1 : 1), ry - 14 * scale * (0.3f + (float)Math.Abs(dy)));
                        }
                    }
                }
            }
            // coconut cluster
            using (SolidBrush coco = new SolidBrush(C(86, 57, 31)))
            {
                g.FillEllipse(coco, topX - 11 * scale, topY - 3 * scale, 13 * scale, 13 * scale);
                g.FillEllipse(coco, topX + 1 * scale, topY + 1 * scale, 12 * scale, 12 * scale);
            }
        }

        private static void DrawAutumnLake(Graphics g, Size s)
        {
            float w = s.Width, h = s.Height;
            float horizon = h * 0.60f;
            RectangleF all = new RectangleF(0, 0, w, h);
            using (LinearGradientBrush sky = VBrush(new RectangleF(0, 0, w, horizon + 2), new Color[] { C(22, 34, 86), C(55, 68, 132), C(141, 101, 142), C(240, 148, 114), C(255, 205, 127) }, new float[] { 0f, 0.28f, 0.55f, 0.80f, 1f }))
                g.FillRectangle(sky, 0, 0, w, horizon + 2);
            // sun
            float sx = w * 0.655f, sy = horizon - h * 0.105f;
            RadialGlow(g, new RectangleF(sx - w * 0.20f, sy - h * 0.24f, w * 0.40f, h * 0.48f), CA(190, 255, 214, 143), CA(0, 255, 214, 143));
            RadialGlow(g, new RectangleF(sx - w * 0.065f, sy - h * 0.09f, w * 0.13f, h * 0.18f), CA(255, 255, 243, 205), CA(60, 255, 230, 150));
            using (SolidBrush sun = new SolidBrush(C(255, 241, 191))) g.FillEllipse(sun, sx - w * 0.027f, sy - w * 0.027f, w * 0.054f, w * 0.054f);
            // warm clouds
            Cloud(g, w * 0.18f, h * 0.20f, w / 1463f * 1.25f, 70);
            Cloud(g, w * 0.46f, h * 0.31f, w / 1463f * 0.80f, 80);
            Cloud(g, w * 0.86f, h * 0.17f, w / 1463f * 0.66f, 75);
            using (Pen streak = new Pen(CA(90, 255, 188, 142), 3f))
            {
                streak.StartCap = LineCap.Round; streak.EndCap = LineCap.Round;
                g.DrawBezier(streak, w * 0.06f, h * 0.35f, w * 0.22f, h * 0.30f, w * 0.35f, h * 0.34f, w * 0.50f, h * 0.32f);
                g.DrawBezier(streak, w * 0.56f, h * 0.24f, w * 0.68f, h * 0.20f, w * 0.82f, h * 0.23f, w * 0.95f, h * 0.19f);
            }

            // far mountain range
            DrawMountainRange(g, w, h, horizon, 0.0f, new float[] { -0.04f, -0.10f, -0.05f, -0.15f, -0.07f, -0.12f, -0.18f, -0.08f, -0.13f, -0.055f, -0.09f, -0.03f, -0.06f, 0.02f }, C(123, 104, 148), 178, 0.20f);
            // mid mountain range
            DrawMountainRange(g, w, h, horizon, 0.02f, new float[] { -0.05f, -0.08f, -0.12f, -0.07f, -0.11f, -0.17f, -0.08f, -0.14f, -0.09f, -0.12f, -0.06f, -0.09f, -0.04f, 0.00f }, C(76, 67, 111), 232, 0.24f);
            // near dark ridge, left and right
            using (GraphicsPath ridge = new GraphicsPath())
            {
                ridge.StartFigure();
                ridge.AddBezier(-w * 0.05f, horizon + 4, w * 0.05f, horizon - h * 0.16f, w * 0.10f, horizon - h * 0.19f, w * 0.17f, horizon - h * 0.14f);
                ridge.AddBezier(w * 0.17f, horizon - h * 0.14f, w * 0.25f, horizon - h * 0.10f, w * 0.31f, horizon - h * 0.045f, w * 0.39f, horizon + 3);
                ridge.CloseFigure();
                using (LinearGradientBrush rb = VBrush(new RectangleF(0, horizon - h * 0.21f, w * 0.42f, h * 0.22f), new Color[] { C(54, 48, 88), C(32, 31, 64) }, new float[] { 0f, 1f })) g.FillPath(rb, ridge);
            }
            using (GraphicsPath ridgeR = new GraphicsPath())
            {
                ridgeR.StartFigure();
                ridgeR.AddBezier(w * 0.63f, horizon + 3, w * 0.73f, horizon - h * 0.055f, w * 0.82f, horizon - h * 0.15f, w * 0.89f, horizon - h * 0.12f);
                ridgeR.AddBezier(w * 0.89f, horizon - h * 0.12f, w * 0.96f, horizon - h * 0.16f, w * 1.0f, horizon - h * 0.19f, w * 1.05f, horizon - h * 0.16f);
                ridgeR.AddLine(w * 1.05f, horizon + 4, w * 0.63f, horizon + 4);
                ridgeR.CloseFigure();
                using (LinearGradientBrush rb = VBrush(new RectangleF(w * 0.62f, horizon - h * 0.2f, w * 0.45f, h * 0.21f), new Color[] { C(54, 48, 88), C(29, 28, 60) }, new float[] { 0f, 1f })) g.FillPath(rb, ridgeR);
            }
            // thin golden rim light on ridges
            using (Pen rim = new Pen(CA(150, 255, 198, 130), 2.4f))
            {
                rim.StartCap = LineCap.Round; rim.EndCap = LineCap.Round;
                g.DrawBezier(rim, w * 0.69f, horizon - h * 0.02f, w * 0.76f, horizon - h * 0.085f, w * 0.83f, horizon - h * 0.15f, w * 0.885f, horizon - h * 0.122f);
                g.DrawBezier(rim, w * 0.055f, horizon - h * 0.05f, w * 0.10f, horizon - h * 0.155f, w * 0.12f, horizon - h * 0.18f, w * 0.165f, horizon - h * 0.145f);
            }

            // lake
            using (LinearGradientBrush lake = VBrush(new RectangleF(0, horizon, w, h - horizon + 1), new Color[] { C(248, 184, 132), C(170, 126, 144), C(77, 88, 144), C(34, 50, 103), C(15, 28, 68) }, new float[] { 0f, 0.10f, 0.34f, 0.65f, 1f }))
                g.FillRectangle(lake, 0, horizon, w, h - horizon);
            // mountain reflections faint
            using (SolidBrush refl = new SolidBrush(CA(80, 31, 35, 78))) g.FillEllipse(refl, w * 0.04f, horizon, w * 0.30f, h * 0.19f);
            using (SolidBrush reflR = new SolidBrush(CA(75, 26, 29, 69))) g.FillEllipse(reflR, w * 0.66f, horizon, w * 0.36f, h * 0.16f);
            // sun reflection column
            for (int i = 0; i < 46; i++)
            {
                float t = i / 46f;
                float y = horizon + 3 + t * (h - horizon) * 0.86f;
                float spread = w * (0.012f + t * 0.085f);
                float cx = sx + ((float)Math.Sin(i * 2.3f)) * w * 0.010f * (1 + t * 3f);
                float len = spread * (0.35f + (float)Math.Abs(Math.Sin(i * 1.7f)) * 0.75f);
                int alpha = (int)((1 - t) * 150 + 20);
                using (Pen p = new Pen(Color.FromArgb(alpha, 255, 224, 161), 1.5f + (1 - t) * 3.2f))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLine(p, cx - len, y, cx + len, y + ((i % 3) - 1) * 0.8f);
                }
            }
            // ripples
            Random rr = new Random(3201);
            for (int i = 0; i < 140; i++)
            {
                float t = (float)rr.NextDouble();
                float y = horizon + 4 + t * (h - horizon - 6);
                float x = (float)rr.NextDouble() * w;
                float len = w * (0.015f + (float)rr.NextDouble() * 0.085f) * (0.25f + t);
                using (Pen p = new Pen(rr.NextDouble() < 0.5 ? Color.FromArgb((int)(18 + 45 * rr.NextDouble()), 255, 211, 159) : Color.FromArgb((int)(18 + 35 * rr.NextDouble()), 8, 18, 54), 1f + (float)rr.NextDouble() * 1.6f))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLine(p, x, y, x + len, y);
                }
            }
            // warm mist at shoreline
            using (LinearGradientBrush mist = new LinearGradientBrush(new RectangleF(0, horizon - h * 0.025f, w, h * 0.055f), CA(0, 255, 223, 180), CA(70, 255, 223, 180), LinearGradientMode.Vertical))
                g.FillRectangle(mist, 0, horizon - h * 0.025f, w, h * 0.055f);
            using (Pen shore = new Pen(CA(120, 255, 235, 193), 1.6f)) g.DrawLine(shore, 0, horizon, w, horizon);

            // foreground silhouettes: pines on both sides, autumn trees
            DrawPine(g, w * 0.065f, h * 1.01f, h * 0.58f, 1.0f, 0);
            DrawPine(g, w * 0.135f, h * 1.02f, h * 0.43f, 0.88f, 1);
            DrawPine(g, w * 0.025f, h * 1.03f, h * 0.36f, 0.78f, 2);
            DrawPine(g, w * 0.93f, h * 1.02f, h * 0.53f, 0.95f, 3);
            DrawPine(g, w * 0.985f, h * 1.03f, h * 0.66f, 1.05f, 4);
            DrawAutumnTree(g, w * 0.845f, h * 0.985f, h * 0.245f, w / 1463f);
            // dark shore strip
            using (GraphicsPath shoreDark = new GraphicsPath())
            {
                shoreDark.StartFigure();
                shoreDark.AddBezier(-w * 0.03f, h * 0.985f, w * 0.18f, h * 0.94f, w * 0.34f, h * 0.975f, w * 0.49f, h * 0.985f);
                shoreDark.AddBezier(w * 0.49f, h * 0.985f, w * 0.68f, h * 1.0f, w * 0.84f, h * 0.94f, w * 1.04f, h * 0.975f);
                shoreDark.AddLine(w * 1.04f, h * 1.04f, -w * 0.03f, h * 1.04f);
                shoreDark.CloseFigure();
                using (LinearGradientBrush sb = VBrush(new RectangleF(0, h * 0.93f, w, h * 0.08f), new Color[] { C(20, 22, 42), C(9, 12, 26) }, new float[] { 0f, 1f })) g.FillPath(sb, shoreDark);
            }
            // bright fallen leaves at the bottom edge
            Random leafRnd = new Random(73);
            for (int i = 0; i < 70; i++)
            {
                float x = (float)leafRnd.NextDouble() * w;
                float y = h * (0.945f + (float)leafRnd.NextDouble() * 0.048f);
                int col = leafRnd.Next(3);
                Color c = col == 0 ? C(245, 157, 46) : (col == 1 ? C(214, 85, 35) : C(246, 202, 75));
                float sz = 2.5f + (float)leafRnd.NextDouble() * 4f;
                g.FillEllipse(new SolidBrush(Color.FromArgb(160, c)), x, y, sz, sz * 0.55f);
            }
        }

        private static void DrawMountainRange(Graphics g, float w, float h, float horizon, float offset, float[] heights, Color c1, int alpha, float freq)
        {
            int n = heights.Length;
            using (GraphicsPath p = new GraphicsPath())
            {
                for (int i = 0; i < n; i++)
                {
                    float x = -w * 0.05f + (w * 1.1f) * i / (float)(n - 1);
                    float y = horizon - h * (heights[i] + offset);
                    if (i == 0) p.AddLine(x, y, x, y); else p.AddLine(p.GetLastPoint(), new PointF(x, y));
                }
                p.AddLine(w * 1.05f, horizon + 4, -w * 0.05f, horizon + 4);
                p.CloseFigure();
                using (LinearGradientBrush b = VBrush(new RectangleF(0, horizon - h * 0.22f, w, h * 0.23f), new Color[] { Color.FromArgb(alpha, c1), Color.FromArgb((int)(alpha * 0.82f), Theme.Mix(c1, Color.Black, 0.25f)) }, new float[] { 0f, 1f }))
                    g.FillPath(b, p);
            }
        }

        private static void DrawPine(Graphics g, float baseX, float baseY, float height, float widthFactor, int seed)
        {
            float width = height * 0.32f * widthFactor;
            using (SolidBrush trunk = new SolidBrush(C(20, 20, 36))) g.FillRectangle(trunk, baseX - width * 0.045f, baseY - height * 0.30f, width * 0.09f, height * 0.32f);
            int tiers = 7;
            for (int i = 0; i < tiers; i++)
            {
                float t = i / (float)(tiers - 1);
                float y = baseY - height * (0.20f + t * 0.74f);
                float halfW = width * (0.55f + (float)Math.Sin((1 - t) * 1.45f + 0.15f) * 0.52f) * (1 - t * 0.20f);
                float tierH = height * (0.24f - t * 0.07f);
                using (GraphicsPath p = new GraphicsPath())
                {
                    p.StartFigure();
                    p.AddBezier(baseX, y - tierH * 0.62f, baseX - halfW * 0.25f, y - tierH * 0.30f, baseX - halfW * 0.52f, y - tierH * 0.08f, baseX - halfW, y + tierH * 0.15f);
                    p.AddBezier(baseX - halfW, y + tierH * 0.15f, baseX - halfW * 0.55f, y + tierH * 0.05f, baseX - halfW * 0.24f, y + tierH * 0.21f, baseX - halfW * 0.06f, y + tierH * 0.18f);
                    p.AddLine(baseX + halfW * 0.06f, y + tierH * 0.18f, baseX + halfW * 0.26f, y + tierH * 0.21f);
                    p.AddBezier(baseX + halfW * 0.26f, y + tierH * 0.21f, baseX + halfW * 0.55f, y + tierH * 0.05f, baseX + halfW * 0.80f, y + tierH * 0.12f, baseX + halfW, y + tierH * 0.15f);
                    p.AddBezier(baseX + halfW, y + tierH * 0.15f, baseX + halfW * 0.52f, y - tierH * 0.08f, baseX + halfW * 0.25f, y - tierH * 0.30f, baseX, y - tierH * 0.62f);
                    p.CloseFigure();
                    Color top = Color.FromArgb(110 + seed * 8, 19, 35, 52);
                    Color bot = Color.FromArgb(120 + seed * 6, 7, 15, 27);
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(baseX - halfW, y - tierH, halfW * 2, tierH * 1.6f), top, bot, LinearGradientMode.Vertical))
                        g.FillPath(b, p);
                }
                // warm rim light on the right edges
                using (Pen rim = new Pen(Color.FromArgb(62 + seed * 6, 255, 172, 99), 1.5f))
                {
                    g.DrawBezier(rim, baseX, y - tierH * 0.62f, baseX + halfW * 0.25f, y - tierH * 0.30f, baseX + halfW * 0.52f, y - tierH * 0.08f, baseX + halfW, y + tierH * 0.15f);
                }
            }
        }

        private static void DrawAutumnTree(Graphics g, float baseX, float baseY, float height, float scale)
        {
            using (Pen trunk = new Pen(C(27, 21, 31), Math.Max(4f, height * 0.065f)))
            {
                trunk.StartCap = LineCap.Round; trunk.EndCap = LineCap.Round;
                g.DrawBezier(trunk, baseX, baseY, baseX - height * 0.04f, baseY - height * 0.30f, baseX + height * 0.11f, baseY - height * 0.46f, baseX + height * 0.03f, baseY - height * 0.82f);
                g.DrawBezier(trunk, baseX + height * 0.02f, baseY - height * 0.34f, baseX - height * 0.08f, baseY - height * 0.56f, baseX - height * 0.20f, baseY - height * 0.66f, baseX - height * 0.26f, baseY - height * 0.87f);
                g.DrawBezier(trunk, baseX + height * 0.04f, baseY - height * 0.44f, baseX + height * 0.16f, baseY - height * 0.60f, baseX + height * 0.28f, baseY - height * 0.68f, baseX + height * 0.32f, baseY - height * 0.85f);
                using (Pen twig = new Pen(C(29, 22, 31), Math.Max(1.6f, height * 0.018f))) { twig.StartCap = LineCap.Round; twig.EndCap = LineCap.Round; g.DrawBezier(twig, baseX - height * 0.14f, baseY - height * 0.64f, baseX - height * 0.21f, baseY - height * 0.76f, baseX - height * 0.22f, baseY - height * 0.9f, baseX - height * 0.15f, baseY - height * 1.02f); g.DrawBezier(twig, baseX + height * 0.18f, baseY - height * 0.64f, baseX + height * 0.26f, baseY - height * 0.78f, baseX + height * 0.29f, baseY - height * 0.9f, baseX + height * 0.21f, baseY - height * 1.02f); }
            }
            // foliage blobs (autumn palette)
            Random rnd = new Random(190);
            Color[] palette = new Color[] { C(211, 82, 30), C(242, 144, 37), C(247, 190, 62), C(167, 52, 24), C(229, 111, 31) };
            for (int i = 0; i < 46; i++)
            {
                double ang = rnd.NextDouble() * Math.PI * 2;
                double rad = Math.Sqrt(rnd.NextDouble());
                float cx = baseX + (float)(Math.Cos(ang) * rad * height * 0.50f) + height * 0.03f;
                float cy = baseY - height * 0.84f + (float)(Math.Sin(ang) * rad * height * 0.33f);
                float r = height * (0.045f + (float)rnd.NextDouble() * 0.075f);
                Color col = palette[rnd.Next(palette.Length)];
                for (int layer = 0; layer < 2; layer++)
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(layer == 0 ? 95 : 195, Theme.Mix(col, layer == 0 ? Color.Black : Color.White, layer == 0 ? 0.22f : 0.08f))))
                        g.FillEllipse(b, cx - r, cy - r * 0.72f, r * 2f, r * 1.44f);
                }
            }
            // highlight leaf clusters
            for (int i = 0; i < 25; i++)
            {
                float cx = baseX + ((float)rnd.NextDouble() - 0.32f) * height * 0.9f;
                float cy = baseY - height * (0.72f + (float)rnd.NextDouble() * 0.31f);
                float r = height * (0.012f + (float)rnd.NextDouble() * 0.022f);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(180, 255, 201, 80))) g.FillEllipse(b, cx, cy, r * 1.6f, r);
            }
        }

        private static void DrawStarryNight(Graphics g, Size s)
        {
            float w = s.Width, h = s.Height;
            float horizon = h * 0.64f;
            using (LinearGradientBrush sky = VBrush(new RectangleF(0, 0, w, horizon + 2), new Color[] { C(3, 8, 31), C(10, 26, 62), C(24, 53, 101), C(62, 92, 136), C(112, 131, 163) }, new float[] { 0f, 0.35f, 0.65f, 0.88f, 1f }))
                g.FillRectangle(sky, 0, 0, w, horizon + 2);
            // milky way soft glow
            using (GraphicsPath mw = new GraphicsPath())
            {
                mw.AddBezier(w * 0.06f, -h * 0.06f, w * 0.20f, h * 0.12f, w * 0.42f, h * 0.26f, w * 0.72f, h * 0.45f);
                mw.AddBezier(w * 0.72f, h * 0.45f, w * 0.84f, h * 0.52f, w * 0.96f, h * 0.51f, w * 1.08f, h * 0.55f);
                mw.AddLine(w * 1.05f, h * 0.62f, w * 0.03f, h * 0.08f);
                mw.CloseFigure();
                RadialGlow(g, new RectangleF(w * 0.02f, -h * 0.05f, w * 0.58f, h * 0.36f), CA(78, 120, 159, 255), CA(0, 120, 159, 255));
                RadialGlow(g, new RectangleF(w * 0.28f, h * 0.05f, w * 0.50f, h * 0.38f), CA(66, 158, 128, 225), CA(0, 158, 128, 225));
                g.TranslateTransform(w * 0.02f, h * 0.03f);
                RadialGlow(g, new RectangleF(w * 0.42f, h * 0.14f, w * 0.56f, h * 0.38f), CA(64, 161, 166, 255), CA(0, 161, 166, 255));
                g.ResetTransform();
                g.FillPath(new SolidBrush(Color.Transparent), mw);
            }
            // stars
            Random rnd = new Random(2048);
            int starCount = (int)(760 * (w * h) / (1463f * 914f));
            for (int i = 0; i < starCount; i++)
            {
                float x = (float)rnd.NextDouble() * w;
                float y = (float)rnd.NextDouble() * horizon * 0.94f;
                float depth = (float)rnd.NextDouble();
                float r = 0.45f + depth * depth * 1.8f;
                int a = (int)(65 + rnd.NextDouble() * 175 * (0.35f + y / horizon));
                Color col = rnd.NextDouble() < 0.18 ? Color.FromArgb(a, 181, 221, 255) : (rnd.NextDouble() < 0.15 ? Color.FromArgb(a, 255, 233, 189) : Color.FromArgb(a, 245, 248, 255));
                g.FillEllipse(new SolidBrush(col), x, y, r, r);
                if (rnd.NextDouble() < 0.045 && y < horizon * 0.75f)
                {
                    using (Pen sp = new Pen(Color.FromArgb(a / 2, 220, 235, 255), 1f))
                    {
                        g.DrawLine(sp, x - r * 4.2f, y + r / 2, x + r * 5.2f, y + r / 2);
                        g.DrawLine(sp, x + r / 2, y - r * 4.2f, x + r / 2, y + r * 5.2f);
                    }
                }
            }
            // crescent moon
            float mx = w * 0.78f, my = h * 0.21f, mr = w * 0.044f;
            RadialGlow(g, new RectangleF(mx - mr * 4.4f, my - mr * 4.4f, mr * 8.8f, mr * 8.8f), CA(110, 213, 231, 255), CA(0, 213, 231, 255));
            using (GraphicsPath moon = new GraphicsPath())
            {
                moon.AddEllipse(mx - mr, my - mr, mr * 2, mr * 2);
                using (LinearGradientBrush mb = new LinearGradientBrush(new RectangleF(mx - mr, my - mr, mr * 2, mr * 2), C(255, 252, 222), C(244, 213, 139), 65f)) g.FillPath(mb, moon);
                using (SolidBrush cut = new SolidBrush(Color.FromArgb(235, 15, 33, 74))) g.FillEllipse(cut, mx - mr * 0.55f, my - mr * 1.22f, mr * 2.08f, mr * 2.08f);
                using (Pen ring = new Pen(CA(140, 255, 241, 189), 1.3f)) g.DrawArc(ring, mx - mr, my - mr, mr * 2, mr * 2, 65, 240);
            }

            // distant clouds/mist at horizon
            using (LinearGradientBrush haze = new LinearGradientBrush(new RectangleF(0, horizon - h * 0.13f, w, h * 0.13f), CA(0, 170, 194, 231), CA(110, 152, 178, 214), LinearGradientMode.Vertical))
                g.FillRectangle(haze, 0, horizon - h * 0.13f, w, h * 0.13f);

            // mountains: far
            DrawMountainRange(g, w, h, horizon, 0.015f, new float[] { -0.03f, -0.11f, -0.065f, -0.17f, -0.09f, -0.13f, -0.21f, -0.10f, -0.16f, -0.07f, -0.12f, -0.06f, -0.09f, -0.035f, -0.02f }, C(34, 62, 104), 225, 0.2f);
            DrawMountainRange(g, w, h, horizon, 0.02f, new float[] { -0.03f, -0.075f, -0.12f, -0.06f, -0.095f, -0.14f, -0.075f, -0.105f, -0.16f, -0.08f, -0.11f, -0.065f, -0.10f, -0.04f, -0.015f }, C(21, 41, 76), 245, 0.25f);
            // moonlit snow caps on far ridges
            using (Pen snow = new Pen(CA(165, 185, 221, 255), 2.1f))
            {
                snow.StartCap = LineCap.Round; snow.LineJoin = LineJoin.Round;
                g.DrawLines(snow, new PointF[] { new PointF(w * 0.245f, horizon - h * 0.155f), new PointF(w * 0.27f, horizon - h * 0.18f), new PointF(w * 0.29f, horizon - h * 0.16f), new PointF(w * 0.315f, horizon - h * 0.205f), new PointF(w * 0.345f, horizon - h * 0.16f) });
                g.DrawLines(snow, new PointF[] { new PointF(w * 0.68f, horizon - h * 0.10f), new PointF(w * 0.705f, horizon - h * 0.135f), new PointF(w * 0.73f, horizon - h * 0.11f), new PointF(w * 0.76f, horizon - h * 0.16f), new PointF(w * 0.79f, horizon - h * 0.115f) });
            }

            // lake reflection
            using (LinearGradientBrush lake = VBrush(new RectangleF(0, horizon, w, h - horizon + 1), new Color[] { C(46, 75, 117), C(27, 53, 94), C(13, 33, 67), C(5, 16, 40) }, new float[] { 0f, 0.25f, 0.62f, 1f }))
                g.FillRectangle(lake, 0, horizon, w, h - horizon);
            // reflected mountain silhouettes
            using (SolidBrush refl = new SolidBrush(CA(115, 9, 24, 52))) g.FillEllipse(refl, w * 0.05f, horizon, w * 0.38f, h * 0.22f);
            using (SolidBrush refl2 = new SolidBrush(CA(95, 9, 24, 52))) g.FillEllipse(refl2, w * 0.58f, horizon, w * 0.38f, h * 0.18f);
            // moon reflection column
            for (int i = 0; i < 40; i++)
            {
                float t = i / 40f;
                float y = horizon + 3 + t * (h - horizon) * 0.80f;
                float cx = w * 0.775f + (float)Math.Sin(i * 2.6f) * w * 0.010f * (1 + t * 2.5f);
                float len = w * (0.010f + t * 0.065f) * (0.4f + (float)Math.Abs(Math.Sin(i * 1.4f)) * 0.65f);
                int alpha = (int)((1 - t) * 155 + 22);
                using (Pen p = new Pen(Color.FromArgb(alpha, 222, 238, 255), 1.2f + (1 - t) * 2.8f))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLine(p, cx - len, y, cx + len, y);
                }
            }
            Random rr = new Random(713);
            for (int i = 0; i < 100; i++)
            {
                float t = (float)rr.NextDouble();
                float y = horizon + 5 + t * (h - horizon - 8);
                float x = (float)rr.NextDouble() * w;
                float len = w * (0.015f + (float)rr.NextDouble() * 0.065f) * (0.3f + t);
                using (Pen p = new Pen(Color.FromArgb((int)(18 + 28 * rr.NextDouble()), 155, 191, 236), 1f + (float)rr.NextDouble()))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLine(p, x, y, x + len, y);
                }
            }
            using (Pen shoreline = new Pen(CA(155, 159, 193, 239), 1.6f)) g.DrawLine(shoreline, 0, horizon, w, horizon);

            // foreground banks & pines
            using (GraphicsPath bank = new GraphicsPath())
            {
                bank.StartFigure();
                bank.AddBezier(-w * 0.03f, h * 0.92f, w * 0.08f, h * 0.84f, w * 0.18f, h * 0.90f, w * 0.33f, h * 1.03f);
                bank.AddLine(-w * 0.03f, h * 1.03f, -w * 0.03f, h * 0.92f);
                bank.CloseFigure();
                using (LinearGradientBrush bb = VBrush(new RectangleF(0, h * 0.84f, w * 0.36f, h * 0.20f), new Color[] { C(9, 23, 44), C(3, 10, 24) }, new float[] { 0f, 1f })) g.FillPath(bb, bank);
            }
            using (GraphicsPath bankR = new GraphicsPath())
            {
                bankR.StartFigure();
                bankR.AddBezier(w * 1.03f, h * 0.93f, w * 0.92f, h * 0.86f, w * 0.82f, h * 0.92f, w * 0.70f, h * 1.03f);
                bankR.AddLine(w * 1.03f, h * 1.03f, w * 1.03f, h * 0.93f);
                bankR.CloseFigure();
                using (LinearGradientBrush bb = VBrush(new RectangleF(w * 0.70f, h * 0.86f, w * 0.34f, h * 0.18f), new Color[] { C(9, 23, 44), C(3, 10, 24) }, new float[] { 0f, 1f })) g.FillPath(bb, bankR);
            }
            DrawPine(g, w * 0.07f, h * 0.985f, h * 0.54f, 0.95f, 2);
            DrawPine(g, w * 0.15f, h * 1.0f, h * 0.39f, 0.86f, 5);
            DrawPine(g, w * 0.015f, h * 1.01f, h * 0.34f, 0.76f, 1);
            DrawPine(g, w * 0.945f, h * 0.99f, h * 0.55f, 0.98f, 3);
            DrawPine(g, w * 0.875f, h * 1.0f, h * 0.37f, 0.82f, 5);
            DrawPine(g, w * 0.99f, h * 1.01f, h * 0.36f, 0.76f, 2);
            // tiny warm cabin window on the left bank
            float cabinX = w * 0.255f, cabinY = h * 0.885f;
            using (SolidBrush cabin = new SolidBrush(C(7, 16, 32))) g.FillRectangle(cabin, cabinX, cabinY - h * 0.022f, w * 0.033f, h * 0.034f);
            using (SolidBrush roof = new SolidBrush(C(5, 11, 24))) g.FillPolygon(roof, new PointF[] { new PointF(cabinX - w * 0.006f, cabinY - h * 0.022f), new PointF(cabinX + w * 0.014f, cabinY - h * 0.042f), new PointF(cabinX + w * 0.036f, cabinY - h * 0.022f) });
            RadialGlow(g, new RectangleF(cabinX + w * 0.010f, cabinY - h * 0.016f, w * 0.032f, h * 0.052f), CA(135, 255, 196, 86), CA(0, 255, 196, 86));
            using (SolidBrush win = new SolidBrush(C(255, 208, 103))) g.FillRectangle(win, cabinX + w * 0.013f, cabinY - h * 0.012f, w * 0.008f, h * 0.012f);
            using (Pen glow = new Pen(CA(90, 255, 207, 116), 2.2f)) g.DrawLine(glow, cabinX + w * 0.017f, cabinY, cabinX + w * 0.017f, cabinY + h * 0.065f);
        }

        private static void DrawClassicTeal(Graphics g, Size s)
        {
            float w = s.Width, h = s.Height;
            using (LinearGradientBrush bg = VBrush(new RectangleF(0, 0, w, h), new Color[] { C(0, 132, 132), C(0, 124, 128), C(0, 112, 122) }, new float[] { 0f, 0.55f, 1f }))
                g.FillRectangle(bg, 0, 0, w, h);
            // subtle woven texture
            using (Pen p = new Pen(Color.FromArgb(12, 255, 255, 255), 1f))
            {
                for (int x = 0; x < w; x += 4) g.DrawLine(p, x, 0, x, h);
                for (int y = 0; y < h; y += 4) g.DrawLine(p, 0, y, w, y);
            }
            // gentle vignette
            RadialGlow(g, new RectangleF(-w * 0.2f, -h * 0.4f, w * 1.4f, h * 1.8f), Color.Transparent, CA(80, 0, 35, 54));
            using (Font f = new Font("Tahoma", Math.Max(28f, h * 0.075f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(24, 255, 255, 255)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                g.DrawString("Windows XP", f, b, new RectangleF(0, h * 0.36f, w, h * 0.16f), sf);
            }
        }
    }
}
