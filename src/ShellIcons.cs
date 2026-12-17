using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace LunaShell
{
    internal static class ShellIcons
    {
        private static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>();
        private static readonly Dictionary<string, Bitmap> WindowCache = new Dictionary<string, Bitmap>();

        public static Bitmap GetFileIcon(string path, bool small, bool isDirectory)
        {
            int size = small ? 16 : 32;
            if (isDirectory) return XpIcons.Get(IconKind.Folder, size);
            string ext = (Path.GetExtension(path) ?? string.Empty).ToLowerInvariant();
            IconKind known = KnownExtensionIcon(ext);
            if (known != IconKind.None) return XpIcons.Get(known, size);
            string key = "file|" + (small ? "s" : "l") + "|" + path.ToLowerInvariant();
            lock (Cache)
            {
                Bitmap cached;
                if (Cache.TryGetValue(key, out cached)) return cached;
            }
            Bitmap bmp = ExtractShellIcon(path, small, false);
            if (bmp == null) bmp = XpIcons.Get(IconKind.GenericFile, size);
            lock (Cache) { Cache[key] = bmp; }
            return bmp;
        }

        public static IconKind KnownExtensionIcon(string ext)
        {
            ext = (ext ?? string.Empty).ToLowerInvariant();
            if (ext == ".txt" || ext == ".ini" || ext == ".log" || ext == ".md" || ext == ".csv" || ext == ".xml" || ext == ".json" || ext == ".yaml" || ext == ".yml") return IconKind.TextFile;
            if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp" || ext == ".gif" || ext == ".webp" || ext == ".tif" || ext == ".tiff") return IconKind.ImageFile;
            if (ext == ".lnk" || ext == ".url") return IconKind.None;
            return IconKind.None;
        }

        public static bool IsImageExtension(string ext)
        {
            ext = (ext ?? string.Empty).ToLowerInvariant();
            return ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp" || ext == ".gif" || ext == ".webp" || ext == ".tif" || ext == ".tiff";
        }

        public static bool IsTextExtension(string ext)
        {
            ext = (ext ?? string.Empty).ToLowerInvariant();
            return ext == ".txt" || ext == ".ini" || ext == ".log" || ext == ".md" || ext == ".csv" || ext == ".xml" || ext == ".json" || ext == ".yaml" || ext == ".yml" || ext == ".cfg" || ext == ".conf";
        }

        private static Bitmap ExtractShellIcon(string path, bool small, bool useAttributes)
        {
            try
            {
                Native.SHFILEINFO info = new Native.SHFILEINFO();
                uint flags = Native.SHGFI_ICON | (small ? Native.SHGFI_SMALLICON : Native.SHGFI_LARGEICON);
                if (useAttributes) flags |= Native.SHGFI_USEFILEATTRIBUTES;
                IntPtr result = Native.SHGetFileInfo(path, useAttributes ? Native.FILE_ATTRIBUTE_NORMAL : 0, ref info, (uint)Marshal.SizeOf(typeof(Native.SHFILEINFO)), flags);
                if (result == IntPtr.Zero || info.hIcon == IntPtr.Zero) return null;
                Bitmap bmp;
                using (Icon icon = Icon.FromHandle(info.hIcon)) bmp = icon.ToBitmap();
                Native.DestroyIcon(info.hIcon);
                return bmp;
            }
            catch { return null; }
        }

        public static Bitmap ExtractExecutableIcon(string exePath, int size)
        {
            if (string.IsNullOrEmpty(exePath)) return XpIcons.Get(IconKind.Window, size);
            string key = "exe|" + size + "|" + exePath.ToLowerInvariant();
            lock (Cache)
            {
                Bitmap cached;
                if (Cache.TryGetValue(key, out cached)) return cached;
            }
            Bitmap bmp = null;
            try
            {
                using (Icon icon = Icon.ExtractAssociatedIcon(exePath))
                {
                    if (icon != null)
                    {
                        using (Bitmap raw = icon.ToBitmap())
                        {
                            if (raw.Width == size && raw.Height == size) bmp = new Bitmap(raw);
                            else
                            {
                                bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                                using (Graphics g = Graphics.FromImage(bmp))
                                {
                                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                                    g.DrawImage(raw, 0, 0, size, size);
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            if (bmp == null) bmp = XpIcons.Get(IconKind.Window, size);
            lock (Cache) { Cache[key] = bmp; }
            return bmp;
        }

        public static Bitmap GetWindowIcon(IntPtr hwnd, int size)
        {
            string key = hwnd.ToInt64().ToString() + "|" + size;
            lock (WindowCache)
            {
                Bitmap cached;
                if (WindowCache.TryGetValue(key, out cached)) return cached;
            }
            Bitmap bmp = null;
            try
            {
                IntPtr hIcon = Native.SendMessage(hwnd, Native.WM_GETICON, (IntPtr)Native.ICON_SMALL2, IntPtr.Zero);
                if (hIcon == IntPtr.Zero) hIcon = Native.SendMessage(hwnd, Native.WM_GETICON, (IntPtr)Native.ICON_SMALL, IntPtr.Zero);
                if (hIcon == IntPtr.Zero) hIcon = Native.GetClassLongPtr(hwnd, Native.GCLP_HICONSM);
                if (hIcon != IntPtr.Zero)
                {
                    using (Icon ic = Icon.FromHandle(hIcon))
                    using (Bitmap raw = ic.ToBitmap())
                    {
                        bmp = ResizeBitmap(raw, size, size);
                    }
                }
            }
            catch { }
            if (bmp == null)
            {
                try
                {
                    uint pid;
                    Native.GetWindowThreadProcessId(hwnd, out pid);
                    if (pid != 0)
                    {
                        using (System.Diagnostics.Process p = System.Diagnostics.Process.GetProcessById((int)pid))
                        {
                            string exe = p.MainModule.FileName;
                            if (!string.IsNullOrEmpty(exe)) bmp = ExtractExecutableIcon(exe, size);
                        }
                    }
                }
                catch { }
            }
            if (bmp == null) bmp = XpIcons.Get(IconKind.Window, size);
            lock (WindowCache) { WindowCache[key] = bmp; }
            return bmp;
        }

        public static Bitmap ResizeBitmap(Image src, int width, int height)
        {
            Bitmap bmp = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.DrawImage(src, 0, 0, width, height);
            }
            return bmp;
        }

        public static void DrawFileIcon(Graphics g, string path, string fallbackIconKind, Rectangle dest)
        {
            bool isDir = Directory.Exists(path);
            bool isShortcut = path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".url", StringComparison.OrdinalIgnoreCase);
            Bitmap bmp = GetFileIcon(path, dest.Width <= 20, isDir);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(bmp, dest);
            if (isShortcut) XpIcons.DrawShortcutOverlay(g, dest);
        }
    }
}
