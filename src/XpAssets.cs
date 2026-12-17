using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace LunaShell
{
    /// <summary>
    /// Loads original Windows XP reference artwork embedded from assets/xp.
    /// The artwork remains Microsoft's copyrighted material; see README for provenance.
    /// </summary>
    internal static class XpAssets
    {
        private static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>();
        private static readonly object Sync = new object();

        public static Bitmap Get(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;
            string key = "raw|" + relativePath;
            lock (Sync) { Bitmap b; if (Cache.TryGetValue(key, out b)) return b; }
            try
            {
                string res = "LunaShell.xp." + relativePath.Replace('/', '.').Replace('\\', '.');
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(res))
                {
                    if (s == null) return null;
                    using (Image img = Image.FromStream(s))
                    {
                        Bitmap copy = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppPArgb);
                        using (Graphics g = Graphics.FromImage(copy)) { g.DrawImage(img, 0, 0, img.Width, img.Height); }
                        lock (Sync) { Cache[key] = copy; }
                        return copy;
                    }
                }
            }
            catch (Exception ex) { Log.Write("加载资源失败 " + relativePath + ": " + ex.Message); return null; }
        }

        public static Bitmap GetSized(string relativePath, int width, int height)
        {
            string key = "sized|" + relativePath + "|" + width + "x" + height;
            lock (Sync) { Bitmap b; if (Cache.TryGetValue(key, out b)) return b; }
            Bitmap raw = Get(relativePath);
            if (raw == null) return null;
            Bitmap resized = new Bitmap(Math.Max(1, width), Math.Max(1, height), PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(resized))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(raw, new Rectangle(0, 0, resized.Width, resized.Height));
            }
            lock (Sync) { Cache[key] = resized; }
            return resized;
        }
    }
}
