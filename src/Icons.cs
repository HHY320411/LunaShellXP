using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace LunaShell
{
    public enum IconKind
    {
        None, WindowsFlag, Computer, Folder, FolderOpen, FolderUp, MyDocuments, MyPictures, MyMusic,
        Network, RecycleBin, RecycleBinFull, InternetExplorer, Notepad, Paint, Calculator, MediaPlayer,
        Help, Search, Run, ControlPanel, Display, User, Power, Logoff, Drive, CdDrive, NetworkDrive,
        TextFile, ImageFile, GenericFile, ExeFile, Shortcut, Volume, Window, Shield, Desktop, Clock,
        Font, Back, Forward, Up, Folders, View, Delete, Undo, Properties, NetworkPlaces, Copy, Cut, Paste, Printer,
        SearchFolder, RecentDocuments, UserAccounts, AddRemove, NetworkConnections,
        SecurityCenter, SecurityFirewall, SecurityUpdate, SecurityAntivirus, AudioDevices, Restart
    }

    internal static class XpIcons
    {
        private static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>();
        private static readonly object Sync = new object();

        public static Bitmap Get(IconKind kind, int size)
        {
            string key = ((int)kind).ToString() + "_" + size.ToString();
            lock (Sync)
            {
                Bitmap existing;
                if (Cache.TryGetValue(key, out existing)) return existing;
                Bitmap artwork = TryGetOriginalArtwork(kind, size);
                if (artwork != null) { Cache[key] = artwork; return artwork; }
                Bitmap bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                using (Bitmap source = Render(kind, 64))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    if (size <= 24)
                    {
                        // Supersample small icons for crisper edges.
                        using (Bitmap big = Render(kind, 256))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.DrawImage(big, new Rectangle(0, 0, size, size));
                        }
                    }
                    else
                    {
                        g.DrawImage(source, new Rectangle(0, 0, size, size));
                    }
                }
                Cache[key] = bmp;
                return bmp;
            }
        }

        private static Bitmap TryGetOriginalArtwork(IconKind kind, int size)
        {
            // Original Windows XP artwork embedded from assets/xp/icons.
            string app = null;
            string shell = null;
            switch (kind)
            {
                case IconKind.Computer: shell = "my-computer"; break;
                case IconKind.Folder: shell = "folder"; break;
                case IconKind.FolderOpen: shell = "folder-open"; break;
                case IconKind.MyDocuments: shell = "my-documents"; break;
                case IconKind.Drive: shell = "hard-drive"; break;
                case IconKind.CdDrive: shell = "cd-drive"; break;
                case IconKind.NetworkDrive: shell = "network-drive"; break;
                case IconKind.ControlPanel: shell = "control-panel"; break;
                case IconKind.RecycleBin: shell = "recycle-bin-empty"; break;
                case IconKind.RecycleBinFull: shell = "recycle-bin-full"; break;
                case IconKind.MyPictures: shell = "my-pictures"; break;
                case IconKind.MyMusic: shell = "my-music"; break;
                case IconKind.Help: shell = "help"; break;
                case IconKind.Search: shell = "search"; break;
                case IconKind.SearchFolder: shell = "search-folder"; break;
                case IconKind.RecentDocuments: shell = "recent-documents"; break;
                case IconKind.Run: shell = "run"; break;
                case IconKind.Printer: shell = "printer"; break;
                case IconKind.Display: shell = "display"; break;
                case IconKind.UserAccounts: shell = "user"; break;
                case IconKind.Power: shell = "power"; break;
                case IconKind.Volume: shell = "volume"; break;
                case IconKind.Clock: shell = "clock"; break;
                case IconKind.Font: shell = "font"; break;
                case IconKind.FolderUp: shell = "folder-up"; break;
                case IconKind.Folders: shell = "folders"; break;
                case IconKind.View: shell = "view"; break;
                case IconKind.Network:
                case IconKind.NetworkPlaces: shell = "network-places"; break;
                case IconKind.NetworkConnections: shell = "network"; break;
                case IconKind.AddRemove: shell = "add-remove"; break;
                case IconKind.Properties: shell = "properties"; break;
                case IconKind.Delete: shell = "delete"; break;
                case IconKind.WindowsFlag: app = "windows-flag.png"; break;
                case IconKind.InternetExplorer: shell = "internet-explorer"; break;
                case IconKind.Logoff: app = "logout.png"; break;
                case IconKind.Restart: app = "restart.png"; break;
                case IconKind.AudioDevices: app = "audio-devices.png"; break;
                case IconKind.SecurityCenter: app = "security-center.png"; break;
                case IconKind.SecurityFirewall: app = "security-firewall.png"; break;
                case IconKind.SecurityUpdate: app = "security-update.png"; break;
                case IconKind.SecurityAntivirus: app = "security-antivirus.png"; break;
                case IconKind.Notepad: app = "notepad.png"; break;
                case IconKind.Paint: app = "paint.png"; break;
                case IconKind.Calculator: app = "calculator.png"; break;
                case IconKind.MediaPlayer: app = "media-player.png"; break;
            }
            if (app != null) return XpAssets.GetSized("icons/" + app, size, size);
            if (shell == null) return null;
            int native = size <= 16 ? 16 : (size <= 32 ? 32 : 48);
            string path = "icons/xp-" + shell + "-" + native + ".png";
            Bitmap raw = XpAssets.Get(path);
            if (raw == null) return null;
            if (raw.Width == size && raw.Height == size) return raw;
            return XpAssets.GetSized(path, size, size);
        }

        private static Bitmap Render(IconKind kind, int size)
        {
            Bitmap bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.CompositingQuality = CompositingQuality.HighQuality;
                float k = size / 64f;
                g.ScaleTransform(k, k);
                Draw(g, kind, size);
            }
            return bmp;
        }

        private static Color C(int r, int gr, int b) { return Color.FromArgb(r, gr, b); }
        private static Color A(int a, Color c) { return Color.FromArgb(a, c); }

        private static GraphicsPath RR(float x, float y, float w, float h, float r)
        {
            return Theme.RoundRect(new RectangleF(x, y, w, h), r);
        }

        private static void FillRR(Graphics g, float x, float y, float w, float h, float r, Color top, Color bottom)
        {
            using (GraphicsPath p = RR(x, y, w, h, r))
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(x, y, w, h + 1f), top, bottom, LinearGradientMode.Vertical))
                g.FillPath(b, p);
        }

        private static void FillRR(Graphics g, float x, float y, float w, float h, float r, Color top, Color mid, Color bottom, float midPos, Color border, float bw)
        {
            using (GraphicsPath p = RR(x, y, w, h, r))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(x, y, w, h + 1f), top, bottom, LinearGradientMode.Vertical))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { top, mid, bottom };
                    cb.Positions = new float[] { 0f, midPos, 1f };
                    b.InterpolationColors = cb;
                    g.FillPath(b, p);
                }
                if (bw > 0f) using (Pen pen = new Pen(border, bw)) g.DrawPath(pen, p);
            }
        }

        private static void StrokeRR(Graphics g, float x, float y, float w, float h, float r, Color c, float width)
        {
            using (GraphicsPath p = RR(x, y, w, h, r))
            using (Pen pen = new Pen(c, width)) g.DrawPath(pen, p);
        }

        private static void Gloss(Graphics g, float x, float y, float w, float h, float r, int alpha)
        {
            using (GraphicsPath p = RR(x, y, w, h, r))
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(x, y, w, h + 1f), Color.FromArgb(alpha, 255, 255, 255), Color.FromArgb(4, 255, 255, 255), LinearGradientMode.Vertical))
                g.FillPath(b, p);
        }

        private static void Draw(Graphics g, IconKind kind, int pixelSize)
        {
            switch (kind)
            {
                // WindowsFlag is always served by the embedded authentic XP flag asset;
                // the old hand-drawn approximation must never appear at runtime.
                case IconKind.WindowsFlag: break;
                case IconKind.Computer: DrawComputer(g); break;
                case IconKind.Folder: DrawFolder(g, false); break;
                case IconKind.FolderOpen: DrawFolder(g, true); break;
                case IconKind.FolderUp: DrawFolder(g, false); DrawUpArrow(g, 19, 2, 26, 28); break;
                case IconKind.MyDocuments: DrawSpecialFolder(g, 0); break;
                case IconKind.MyPictures: DrawSpecialFolder(g, 1); break;
                case IconKind.MyMusic: DrawSpecialFolder(g, 2); break;
                case IconKind.Network: DrawNetwork(g, false); break;
                case IconKind.NetworkPlaces: DrawNetwork(g, true); break;
                case IconKind.RecycleBin: DrawRecycleBin(g, false); break;
                case IconKind.RecycleBinFull: DrawRecycleBin(g, true); break;
                case IconKind.InternetExplorer: DrawIE(g); break;
                case IconKind.Notepad: DrawNotepad(g); break;
                case IconKind.Paint: DrawPaint(g); break;
                case IconKind.Calculator: DrawCalculator(g); break;
                case IconKind.MediaPlayer: DrawMediaPlayer(g); break;
                case IconKind.Help: DrawHelp(g); break;
                case IconKind.Search: DrawSearch(g); break;
                case IconKind.Run: DrawRun(g); break;
                case IconKind.ControlPanel: DrawControlPanel(g); break;
                case IconKind.Display: DrawDisplay(g); break;
                case IconKind.User: DrawUser(g); break;
                case IconKind.Power: DrawPower(g); break;
                case IconKind.Logoff: DrawLogoff(g); break;
                case IconKind.Drive: DrawDrive(g, 0); break;
                case IconKind.CdDrive: DrawDrive(g, 1); break;
                case IconKind.NetworkDrive: DrawDrive(g, 2); break;
                case IconKind.TextFile: DrawFileIcon(g, 0); break;
                case IconKind.ImageFile: DrawFileIcon(g, 1); break;
                case IconKind.GenericFile: DrawFileIcon(g, 2); break;
                case IconKind.ExeFile: DrawFileIcon(g, 3); break;
                case IconKind.Shortcut: DrawShortcutIcon(g); break;
                case IconKind.Volume: DrawVolume(g); break;
                case IconKind.Window: DrawRun(g); break;
                case IconKind.Shield: DrawShield(g); break;
                case IconKind.Desktop: DrawDesktopIcon(g); break;
                case IconKind.Clock: DrawClock(g); break;
                case IconKind.Font: DrawFontIcon(g); break;
                case IconKind.Back: DrawNavArrow(g, true); break;
                case IconKind.Forward: DrawNavArrow(g, false); break;
                case IconKind.Up: DrawUpArrow(g, 10, 8, 44, 48); break;
                case IconKind.Folders: DrawFoldersIcon(g); break;
                case IconKind.View: DrawViewIcon(g); break;
                case IconKind.Delete: DrawRecycleBin(g, false); break;
                case IconKind.Undo: DrawUndo(g); break;
                case IconKind.Properties: DrawProperties(g); break;
                case IconKind.Copy: DrawCopyCut(g, false); break;
                case IconKind.Cut: DrawCopyCut(g, true); break;
                case IconKind.Paste: DrawClipboard(g); break;
                case IconKind.Printer: DrawPrinter(g); break;
                default: DrawFileIcon(g, 2); break;
            }
        }

        private static void DrawFlag(Graphics g, float ox, float oy, float scale)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(ox, oy);
            g.ScaleTransform(scale, scale);
            // soft shadow
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(45, 0, 0, 0)))
            {
                g.FillClosedCurve(sh, new PointF[] { new PointF(12, 20), new PointF(30, 19), new PointF(55, 17), new PointF(55, 48), new PointF(33, 52), new PointF(12, 54) }, FillMode.Winding, 0.55f);
            }
            // top-left red pane
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddBezier(9, 15, 15, 11, 22, 12, 29, 15);
                p.AddLine(29, 15, 29, 30);
                p.AddBezier(29, 30, 22, 27, 16, 28, 9, 32);
                p.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(8, 10, 22, 24), C(255, 160, 37), C(238, 52, 22), LinearGradientMode.Vertical))
                    g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(120, 255, 255, 255), 0.8f)) g.DrawPath(pen, p);
            }
            // top-right green pane
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddBezier(32, 15, 38, 17, 45, 12, 55, 14);
                p.AddLine(55, 14, 55, 29);
                p.AddBezier(55, 29, 47, 27, 40, 31, 32, 30);
                p.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(30, 11, 27, 22), C(131, 224, 61), C(35, 150, 28), LinearGradientMode.Vertical))
                    g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(120, 255, 255, 255), 0.8f)) g.DrawPath(pen, p);
            }
            // bottom-left blue pane
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddBezier(9, 35, 16, 31, 22, 30, 29, 33);
                p.AddLine(29, 33, 29, 49);
                p.AddBezier(29, 49, 22, 46, 16, 47, 9, 52);
                p.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(8, 29, 22, 25), C(97, 200, 255), C(16, 93, 216), LinearGradientMode.Vertical))
                    g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(110, 255, 255, 255), 0.8f)) g.DrawPath(pen, p);
            }
            // bottom-right yellow pane
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddBezier(32, 33, 39, 30, 47, 32, 55, 28);
                p.AddLine(55, 28, 55, 44);
                p.AddBezier(55, 44, 47, 48, 40, 47, 32, 49);
                p.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(30, 27, 27, 24), C(255, 235, 91), C(246, 163, 10), LinearGradientMode.Vertical))
                    g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(130, 255, 255, 255), 0.8f)) g.DrawPath(pen, p);
            }
            // highlight streaks
            using (Pen p = new Pen(Color.FromArgb(105, 255, 255, 255), 1.2f))
            {
                g.DrawBezier(p, 12, 17, 18, 14, 22, 15, 26, 17);
                g.DrawBezier(p, 35, 17, 41, 18, 46, 15, 52, 15);
            }
            g.Restore(state);
        }

        private static void DrawComputer(Graphics g)
        {
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
                g.FillEllipse(shadow, 12, 52, 40, 7);
            // stand
            using (GraphicsPath p = RR(26, 41, 12, 10, 2))
            using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(24, 40, 16, 12), C(226, 230, 238), C(107, 117, 137), LinearGradientMode.Horizontal))
                g.FillPath(b, p);
            FillRR(g, 16, 48, 32, 6, 3, C(240, 243, 248), C(137, 147, 165));
            StrokeRR(g, 16, 48, 32, 6, 3, C(82, 92, 112), 1.2f);
            // casing
            FillRR(g, 4, 6, 56, 38, 5, C(251, 252, 254), C(213, 219, 230), C(137, 149, 170), 0.55f, C(73, 84, 105), 1.8f);
            // screen frame
            FillRR(g, 9, 10, 46, 28, 2.2f, C(34, 42, 56), C(12, 18, 30));
            // screen
            using (GraphicsPath sp = RR(11.5f, 12.5f, 41f, 23f, 1.2f))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(11, 12, 42, 24), C(42, 145, 255), C(5, 53, 185), 35f))
                    g.FillPath(b, sp);
                // desktop sky band and little flag glow
                GraphicsState s = g.Save();
                g.SetClip(sp);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(11, 12, 42, 16), Color.FromArgb(135, 250, 156, 52), Color.FromArgb(35, 250, 156, 52), LinearGradientMode.Vertical))
                    g.FillRectangle(b, 11, 12, 42, 16);
                using (SolidBrush wb = new SolidBrush(Color.FromArgb(45, 255, 255, 255)))
                {
                    g.FillPolygon(wb, new PointF[] { new PointF(13, 12), new PointF(30, 12), new PointF(15, 36), new PointF(11, 36), new PointF(11, 21) });
                }
                g.Restore(s);
                using (Pen p = new Pen(Color.FromArgb(165, 114, 177, 255), 1f)) g.DrawPath(p, sp);
            }
            // little power LED
            using (SolidBrush led = new SolidBrush(C(89, 232, 95))) g.FillEllipse(led, 51.5f, 39.1f, 2.6f, 1.8f);
            // glossy casing edge
            using (Pen p = new Pen(Color.FromArgb(170, 255, 255, 255), 1.2f)) g.DrawArc(p, 7, 8.5f, 50, 34, 200, 80);
            // keyboard hint
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddPolygon(new PointF[] { new PointF(14, 56), new PointF(50, 56), new PointF(56, 62), new PointF(10, 62) });
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(10, 56, 46, 8), C(245, 246, 249), C(155, 164, 181), LinearGradientMode.Vertical)) g.FillPath(b, p);
                using (Pen pen = new Pen(C(97, 107, 126), 1f)) g.DrawPath(pen, p);
            }
            using (Pen k = new Pen(Color.FromArgb(130, 80, 90, 110), 0.9f))
            {
                for (int i = 0; i < 7; i++) g.DrawLine(k, 19 + i * 4.3f, 58.5f, 20 + i * 4.3f, 58.5f);
                g.DrawLine(k, 23, 60.5f, 42, 60.5f);
            }
        }

        private static GraphicsPath FolderFrontPath(float y, float h)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddArc(4, y, 9, 9, 180, 90);
            p.AddLine(8.5f, y, 59.5f, y);
            p.AddArc(51, y, 9, 9, 270, 90);
            p.AddLine(60, y + 4.5f, 60, y + h - 4.5f);
            p.AddArc(51, y + h - 9, 9, 9, 0, 90);
            p.AddLine(55.5f, y + h, 8.5f, y + h);
            p.AddArc(4, y + h - 9, 9, 9, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static void DrawFolderBack(Graphics g)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddLine(5, 14, 23, 14);
                p.AddLine(23, 14, 28, 20);
                p.AddLine(28, 20, 59, 20);
                p.AddLine(59, 20, 59, 54);
                p.AddLine(59, 54, 5, 54);
                p.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(5, 14, 55, 42), C(238, 175, 42), C(176, 107, 7), LinearGradientMode.Vertical)) g.FillPath(b, p);
                using (Pen pen = new Pen(C(132, 81, 7), 1.5f)) g.DrawPath(pen, p);
            }
        }

        private static void DrawFolderFront(Graphics g, float y, float h)
        {
            using (GraphicsPath p = FolderFrontPath(y, h))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(4, y, 56, h + 1), C(255, 234, 125), C(221, 146, 10), LinearGradientMode.Vertical))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { C(255, 234, 125), C(249, 196, 44), C(221, 146, 10) };
                    cb.Positions = new float[] { 0f, 0.52f, 1f };
                    b.InterpolationColors = cb;
                    g.FillPath(b, p);
                    using (Pen pen = new Pen(C(168, 107, 10), 1.6f)) g.DrawPath(pen, p);
                }
                GraphicsState s = g.Save();
                g.SetClip(p);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(4, y, 56, h * 0.55f), Color.FromArgb(130, 255, 255, 239), Color.FromArgb(0, 255, 255, 239), LinearGradientMode.Vertical))
                    g.FillRectangle(b, 4, y + 1, 56, h * 0.55f);
                using (Pen hl = new Pen(Color.FromArgb(130, 255, 248, 198), 1.3f)) g.DrawLine(hl, 10, y + 2.2f, 54, y + 2.2f);
                g.Restore(s);
            }
        }

        private static void DrawFolder(Graphics g, bool open)
        {
            DrawFolderBack(g);
            if (open)
            {
                // open folder: tilted front panel
                using (GraphicsPath p = new GraphicsPath())
                {
                    p.AddPolygon(new PointF[] { new PointF(8, 26), new PointF(64, 22), new PointF(54, 58), new PointF(2, 58) });
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(2, 22, 62, 37), C(255, 233, 124), C(229, 157, 18), LinearGradientMode.Vertical))
                        g.FillPath(b, p);
                    using (Pen pen = new Pen(C(164, 104, 7), 1.8f)) g.DrawPath(pen, p);
                    using (Pen hl = new Pen(Color.FromArgb(120, 255, 250, 202), 1.2f)) g.DrawLine(hl, 12, 28, 60, 25);
                }
            }
            else
            {
                DrawFolderFront(g, 23, 34);
            }
        }

        private static void DrawUpArrow(Graphics g, float x, float y, float w, float h)
        {
            // green glossy up arrow with white rim
            float cx = x + w / 2f;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddPolygon(new PointF[] {
                    new PointF(cx, y + 2), new PointF(x + w - 3, y + h * 0.52f), new PointF(x + w * 0.67f, y + h * 0.52f),
                    new PointF(x + w * 0.67f, y + h - 2), new PointF(x + w * 0.33f, y + h - 2), new PointF(x + w * 0.33f, y + h * 0.52f),
                    new PointF(x + 3, y + h * 0.52f) });
                p.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(x, y, w, h), C(145, 249, 125), C(21, 144, 33), LinearGradientMode.Vertical)) g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(230, 245, 255, 236), 2.4f)) g.DrawPath(pen, p);
                using (Pen pen = new Pen(C(19, 112, 26), 1.1f)) g.DrawPath(pen, p);
            }
        }

        private static void DrawSpecialFolder(Graphics g, int type)
        {
            DrawFolderBack(g);
            if (type == 0)
            {
                // sheets of paper
                using (GraphicsPath p = RR(29, 5, 25, 35, 1.2f))
                {
                    g.FillPath(Brushes.White, p);
                    using (Pen pen = new Pen(C(125, 141, 165), 1.4f)) g.DrawPath(pen, p);
                    using (Pen line = new Pen(C(101, 142, 210), 1.6f))
                    {
                        g.DrawLine(line, 34, 14, 48, 14);
                        g.DrawLine(line, 34, 19, 48, 19);
                        g.DrawLine(line, 34, 24, 45, 24);
                    }
                    using (GraphicsPath fold = new GraphicsPath())
                    {
                        fold.AddPolygon(new PointF[] { new PointF(46, 5), new PointF(54, 13), new PointF(46, 13) });
                        using (SolidBrush fb = new SolidBrush(C(188, 204, 225))) g.FillPath(fb, fold);
                        using (Pen fp = new Pen(C(117, 137, 165), 1.1f)) g.DrawPath(fp, fold);
                    }
                }
            }
            else if (type == 1)
            {
                // photo
                FillRR(g, 29, 6, 28, 29, 1.5f, C(255, 255, 255), C(211, 220, 231));
                StrokeRR(g, 29, 6, 28, 29, 1.5f, C(104, 119, 142), 1.4f);
                using (GraphicsPath p = RR(32, 9, 22, 23, 0.8f))
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(32, 9, 22, 15), C(97, 192, 255), C(222, 244, 255), LinearGradientMode.Vertical)) g.FillPath(b, p);
                    GraphicsState s = g.Save();
                    g.SetClip(p);
                    using (SolidBrush sun = new SolidBrush(C(255, 224, 99))) g.FillEllipse(sun, 45, 12, 5, 5);
                    using (GraphicsPath hill = new GraphicsPath())
                    {
                        hill.AddBezier(31, 28, 36, 19, 43, 23, 55, 28);
                        hill.AddLine(55, 33, 31, 33);
                        hill.CloseFigure();
                        using (LinearGradientBrush hb = new LinearGradientBrush(new RectangleF(31, 21, 24, 12), C(146, 219, 71), C(38, 143, 34), LinearGradientMode.Vertical)) g.FillPath(hb, hill);
                    }
                    g.Restore(s);
                    using (Pen pen = new Pen(C(76, 104, 139), 1.1f)) g.DrawPath(pen, p);
                }
            }
            else
            {
                // music notes
                using (Pen stem = new Pen(C(99, 65, 15), 2.3f))
                using (SolidBrush nb = new SolidBrush(C(243, 166, 24)))
                {
                    g.FillEllipse(nb, 35, 27, 9, 6.5f);
                    g.FillEllipse(nb, 48, 23, 9, 6.5f);
                    g.DrawLine(stem, 42.5f, 30, 42.5f, 10);
                    g.DrawLine(stem, 55, 26, 55, 7);
                    using (Pen beam = new Pen(C(99, 65, 15), 4f)) g.DrawLine(beam, 42.5f, 10, 55, 7);
                    using (Pen beam2 = new Pen(C(252, 192, 52), 2.2f)) g.DrawLine(beam2, 42.5f, 10, 55, 7);
                }
            }
            DrawFolderFront(g, 26, 31);
        }

        private static void DrawNetwork(Graphics g, bool bigGlobe)
        {
            float cy = bigGlobe ? 30 : 26;
            float cr = bigGlobe ? 23 : 18;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(32 - cr, cy - cr, cr * 2, cr * 2);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(32 - cr, cy - cr, cr * 2, cr * 2), C(116, 224, 255), C(16, 93, 199), LinearGradientMode.Vertical))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { C(116, 224, 255), C(88, 188, 100), C(16, 93, 199) };
                    cb.Positions = new float[] { 0f, 0.48f, 1f };
                    b.InterpolationColors = cb;
                    g.FillPath(b, p);
                }
                GraphicsState s = g.Save();
                g.SetClip(p);
                using (Pen lat = new Pen(Color.FromArgb(135, 255, 255, 255), 1.4f))
                {
                    g.DrawEllipse(lat, 32 - cr * 0.5f, cy - cr, cr, cr * 2);
                    g.DrawLine(lat, 32 - cr, cy - cr * 0.32f, 32 + cr, cy - cr * 0.32f);
                    g.DrawLine(lat, 32 - cr, cy + cr * 0.32f, 32 + cr, cy + cr * 0.32f);
                    g.DrawEllipse(lat, 32 - cr, cy - cr * 0.35f, cr * 2, cr * 0.7f);
                }
                using (LinearGradientBrush gl = new LinearGradientBrush(new RectangleF(32 - cr, cy - cr, cr * 2, cr * 2), Color.FromArgb(100, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 45f))
                    g.FillEllipse(gl, 32 - cr * 0.8f, cy - cr * 0.92f, cr * 1.1f, cr * 0.9f);
                g.Restore(s);
            }
            if (!bigGlobe)
            {
                // small monitor linked to the globe
                DrawMiniComputer(g, 33, 35, 28, 22);
                using (Pen link = new Pen(C(218, 230, 243), 1.4f)) g.DrawLine(link, 17, 43, 33, 47);
            }
            else
            {
                using (SolidBrush b = new SolidBrush(C(255, 255, 255))) g.FillEllipse(b, 45, 11, 5, 5);
            }
        }

        private static void DrawMiniComputer(Graphics g, float x, float y, float w, float h)
        {
            FillRR(g, x, y, w, h * 0.72f, 2.2f, C(246, 249, 253), C(101, 128, 160));
            StrokeRR(g, x, y, w, h * 0.72f, 2.2f, C(36, 56, 84), 1.2f);
            FillRR(g, x + 2, y + 2, w - 4, h * 0.72f - 4, 1f, C(78, 172, 255), C(13, 67, 183));
            using (SolidBrush sh = new SolidBrush(C(93, 108, 130))) g.FillRectangle(sh, x + w * 0.5f - 3, y + h * 0.72f, 6, h * 0.14f);
            using (SolidBrush sh = new SolidBrush(C(187, 199, 219))) g.FillRectangle(sh, x + 3, y + h * 0.86f, w - 6, h * 0.1f);
        }

        private static void DrawRecycleBin(Graphics g, bool full)
        {
            if (full)
            {
                // crumpled paper peeking above the rim
                using (GraphicsPath p1 = new GraphicsPath())
                {
                    p1.AddPolygon(new PointF[] { new PointF(23, 18), new PointF(27, 8), new PointF(34, 11), new PointF(39, 5), new PointF(44, 13), new PointF(40, 20) });
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(21, 5, 24, 18), Color.White, C(176, 192, 210), LinearGradientMode.Vertical)) g.FillPath(b, p1);
                    using (Pen pen = new Pen(C(96, 117, 140), 1.2f)) g.DrawPath(pen, p1);
                }
            }
            // back wall / mouth
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(15, 15, 34, 9), C(103, 135, 162), C(190, 212, 231), LinearGradientMode.Vertical))
                g.FillEllipse(b, 15, 14, 34, 9);
            // body
            using (GraphicsPath body = new GraphicsPath())
            {
                body.AddLine(14, 17, 50, 17);
                body.AddLine(50, 17, 46, 55);
                body.AddBezier(46, 55, 42, 59, 22, 59, 18, 55);
                body.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(14, 17, 36, 41), Color.FromArgb(225, 246, 255, 255), Color.FromArgb(180, 134, 183, 222), 30f)) g.FillPath(b, body);
                using (Pen pen = new Pen(C(74, 104, 139), 1.7f)) g.DrawPath(pen, body);
                GraphicsState s = g.Save();
                g.SetClip(body);
                using (LinearGradientBrush gl = new LinearGradientBrush(new RectangleF(14, 17, 36, 41), Color.FromArgb(145, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 110f)) g.FillRectangle(gl, 14, 17, 36, 41);
                using (Pen rib = new Pen(Color.FromArgb(115, 78, 125, 168), 1.4f))
                {
                    g.DrawLine(rib, 21, 24, 23, 52);
                    g.DrawLine(rib, 28, 24, 29, 54);
                    g.DrawLine(rib, 36, 24, 36, 55);
                    g.DrawLine(rib, 44, 24, 42, 52);
                }
                g.Restore(s);
            }
            // recycle arrows
            DrawRecycleSymbol(g, 32, 38, 12.5f);
            // rim
            FillRR(g, 11, 11, 42, 8, 3.6f, C(247, 252, 255), C(139, 176, 211), C(80, 115, 153), 0.5f, C(60, 91, 126), 1.5f);
            using (Pen hl = new Pen(Color.FromArgb(190, 255, 255, 255), 1.2f)) g.DrawLine(hl, 16, 13.5f, 46, 13.5f);
            FillRR(g, 26, 7, 12, 5, 2.2f, C(240, 246, 252), C(127, 154, 186));
            StrokeRR(g, 26, 7, 12, 5, 2.2f, C(81, 109, 141), 1.2f);
        }

        private static void DrawRecycleSymbol(Graphics g, float cx, float cy, float r)
        {
            using (Pen p = new Pen(C(27, 122, 46), 3f))
            using (Pen hl = new Pen(C(86, 207, 90), 1.1f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                hl.StartCap = LineCap.Round; hl.EndCap = LineCap.Round;
                // three curved arrows
                g.DrawArc(p, cx - r, cy - r, r * 2, r * 2, 205, 82);
                g.DrawArc(p, cx - r, cy - r, r * 2, r * 2, 325, 82);
                g.DrawArc(p, cx - r, cy - r, r * 2, r * 2, 85, 82);
                DrawArrowHead(g, cx + 0.54f * r, cy + 0.84f * r, 55, 5.5f, C(40, 144, 48));
                DrawArrowHead(g, cx - 0.55f * r, cy + 0.83f * r, 170, 5.5f, C(40, 144, 48));
                DrawArrowHead(g, cx, cy - r * 1.04f, 285, 5.5f, C(40, 144, 48));
            }
        }

        private static void DrawArrowHead(Graphics g, float x, float y, float angleDeg, float size, Color color)
        {
            GraphicsState s = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(angleDeg);
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddPolygon(new PointF[] { new PointF(size * 0.6f, 0), new PointF(-size * 0.7f, -size * 0.55f), new PointF(-size * 0.35f, 0), new PointF(-size * 0.7f, size * 0.55f) });
                using (SolidBrush b = new SolidBrush(color)) g.FillPath(b, p);
            }
            g.Restore(s);
        }

        private static void AddGlyph(GraphicsPath path, string text, string family, int style, float emSize, float cx, float cy)
        {
            try
            {
                using (FontFamily ff = new FontFamily(family))
                using (StringFormat sf = (StringFormat)StringFormat.GenericTypographic.Clone())
                {
                    sf.FormatFlags |= StringFormatFlags.NoClip;
                    path.AddString(text, ff, style, emSize, new PointF(0, 0), sf);
                    RectangleF b = path.GetBounds();
                    using (Matrix m = new Matrix())
                    {
                        m.Translate(cx - (b.X + b.Width / 2f), cy - (b.Y + b.Height / 2f));
                        path.Transform(m);
                    }
                }
            }
            catch
            {
                using (Font f = new Font("Tahoma", emSize * 0.75f, FontStyle.Bold))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    path.AddString(text, f.FontFamily, (int)FontStyle.Bold, emSize * 0.75f, new PointF(cx, cy), sf);
                }
            }
        }

        private static void DrawIE(Graphics g)
        {
            // golden orbit (behind)
            GraphicsState s = g.Save();
            g.TranslateTransform(32, 32);
            g.RotateTransform(-24);
            using (Pen back = new Pen(C(181, 127, 13), 5f))
            {
                back.StartCap = LineCap.Round; back.EndCap = LineCap.Round;
                g.DrawArc(back, -27, -11.5f, 54, 23, 0, 360);
            }
            using (Pen ring = new Pen(C(250, 205, 61), 3.1f))
            {
                ring.StartCap = LineCap.Round; ring.EndCap = LineCap.Round;
                g.DrawArc(ring, -27, -11.5f, 54, 23, 0, 360);
            }
            g.Restore(s);

            // blue "e"
            using (GraphicsPath glyph = new GraphicsPath())
            {
                AddGlyph(glyph, "e", "Georgia", (int)(FontStyle.Bold | FontStyle.Italic), 64f, 31f, 32f);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(10, 6, 46, 52), C(107, 208, 255), C(4, 59, 166), LinearGradientMode.Vertical))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { C(107, 208, 255), C(24, 120, 232), C(4, 59, 166) };
                    cb.Positions = new float[] { 0f, 0.55f, 1f };
                    b.InterpolationColors = cb;
                    g.FillPath(b, glyph);
                    using (Pen pen = new Pen(C(4, 48, 139), 2f)) g.DrawPath(pen, glyph);
                }
                GraphicsState gs = g.Save();
                g.SetClip(glyph);
                using (LinearGradientBrush gl = new LinearGradientBrush(new RectangleF(10, 6, 48, 25), Color.FromArgb(150, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                    g.FillRectangle(gl, 10, 6, 48, 25);
                g.Restore(gs);
            }
            // orbit front arc
            s = g.Save();
            g.TranslateTransform(32, 32);
            g.RotateTransform(-24);
            using (Pen front = new Pen(C(251, 211, 77), 3.3f))
            {
                front.StartCap = LineCap.Round; front.EndCap = LineCap.Round;
                g.DrawArc(front, -27, -11.5f, 54, 23, 2, 168);
            }
            using (Pen hi = new Pen(Color.FromArgb(160, 255, 248, 203), 1.1f))
                g.DrawArc(hi, -27, -11.5f, 54, 23, 12, 110);
            g.Restore(s);
        }

        private static void DrawNotepad(Graphics g)
        {
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(36, 0, 0, 0))) g.FillEllipse(shadow, 13, 57, 39, 5);
            FillRR(g, 11, 9, 43, 49, 3, C(64, 131, 235), C(21, 65, 164));
            StrokeRR(g, 11, 9, 43, 49, 3, C(15, 50, 128), 1.5f);
            FillRR(g, 14, 12, 38, 43, 1.5f, C(255, 255, 255), C(231, 237, 245));
            StrokeRR(g, 14, 12, 38, 43, 1.5f, C(90, 106, 132), 1.3f);
            // blue header band
            using (GraphicsPath hp = new GraphicsPath())
            {
                hp.AddArc(14, 12, 6, 6, 180, 90);
                hp.AddLine(17, 12, 49, 12);
                hp.AddArc(46, 12, 6, 6, 270, 90);
                hp.AddLine(52, 15, 52, 23);
                hp.AddLine(52, 23, 14, 23);
                hp.AddLine(14, 23, 14, 15);
                hp.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(14, 12, 38, 12), C(113, 186, 255), C(25, 98, 212), LinearGradientMode.Vertical)) g.FillPath(b, hp);
            }
            // text lines
            using (Pen line = new Pen(C(96, 134, 190), 1.6f))
            {
                g.DrawLine(line, 20, 30, 45, 30);
                g.DrawLine(line, 20, 36, 39, 36);
                g.DrawLine(line, 20, 42, 45, 42);
                g.DrawLine(line, 20, 48, 34, 48);
            }
            // spiral rings
            using (Pen ring = new Pen(C(225, 232, 242), 2.1f))
            using (Pen ringDark = new Pen(C(52, 63, 82), 0.8f))
            {
                for (int i = 0; i < 5; i++)
                {
                    float x = 19 + i * 6.6f;
                    g.DrawLine(ringDark, x, 7, x, 16);
                    g.DrawLine(ring, x, 7, x, 16);
                }
            }
            FillRR(g, 29, 16, 8, 4.5f, 1.2f, C(238, 244, 252), C(129, 151, 180));
        }

        private static void DrawPaint(Graphics g)
        {
            // brush
            GraphicsState s = g.Save();
            g.TranslateTransform(32, 32);
            g.RotateTransform(-42);
            FillRR(g, -3.2f, -32, 6.4f, 34, 3f, C(177, 199, 229), C(55, 90, 143));
            StrokeRR(g, -3.2f, -32, 6.4f, 34, 3f, C(34, 55, 89), 1.2f);
            FillRR(g, -4.6f, 0, 9.2f, 10, 2f, C(250, 211, 115), C(175, 112, 32));
            StrokeRR(g, -4.6f, 0, 9.2f, 10, 2f, C(105, 67, 26), 1.2f);
            using (GraphicsPath tip = new GraphicsPath())
            {
                tip.AddBezier(-4.6f, 10, -1, 13, -2.5f, 19, 0, 21);
                tip.AddBezier(0, 21, 2.2f, 16, 1.4f, 13, 4.6f, 10);
                tip.CloseFigure();
                using (SolidBrush tb = new SolidBrush(C(235, 102, 31))) g.FillPath(tb, tip);
                using (Pen tp = new Pen(C(127, 60, 21), 1.1f)) g.DrawPath(tp, tip);
            }
            g.Restore(s);
            // palette
            using (GraphicsPath palette = new GraphicsPath())
            {
                palette.AddBezier(7, 25, 11, 12, 29, 6, 44, 12);
                palette.AddBezier(44, 12, 59, 18, 60, 35, 49, 43);
                palette.AddBezier(49, 43, 43, 48, 35, 41, 30, 47);
                palette.AddBezier(30, 47, 24, 56, 10, 50, 7, 37);
                palette.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(6, 8, 54, 46), C(255, 250, 214), C(226, 184, 89), 55f)) g.FillPath(b, palette);
                using (Pen pen = new Pen(C(112, 80, 26), 1.8f)) g.DrawPath(pen, palette);
            }
            using (SolidBrush hole = new SolidBrush(C(122, 91, 45))) g.FillEllipse(hole, 38, 32, 10, 8);
            using (SolidBrush holeHi = new SolidBrush(C(189, 155, 88))) g.FillEllipse(holeHi, 40, 33, 6, 4.5f);
            DrawPaintDot(g, 18, 24, C(234, 53, 43));
            DrawPaintDot(g, 28, 17, C(250, 158, 28));
            DrawPaintDot(g, 39, 17, C(255, 221, 61));
            DrawPaintDot(g, 49, 25, C(52, 171, 67));
            DrawPaintDot(g, 22, 38, C(42, 111, 218));
            DrawPaintDot(g, 42, 45, C(128, 75, 194));
        }

        private static void DrawPaintDot(Graphics g, float x, float y, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x, y, 7.2f, 7.2f);
            using (Pen p = new Pen(Theme.Mix(c, Color.Black, 0.35f), 1f)) g.DrawEllipse(p, x, y, 7.2f, 7.2f);
            using (SolidBrush hi = new SolidBrush(Color.FromArgb(130, 255, 255, 255))) g.FillEllipse(hi, x + 1.4f, y + 1.3f, 2.3f, 1.8f);
        }

        private static void DrawCalculator(Graphics g)
        {
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(35, 0, 0, 0))) g.FillEllipse(sh, 10, 56, 45, 5);
            FillRR(g, 8, 5, 48, 53, 5, C(252, 253, 255), C(191, 201, 218), C(124, 137, 160), 0.5f, C(59, 70, 91), 1.8f);
            FillRR(g, 13, 10, 38, 12, 2, C(188, 227, 184), C(113, 166, 125));
            StrokeRR(g, 13, 10, 38, 12, 2, C(60, 81, 68), 1.3f);
            using (Font f = new Font("Tahoma", 11f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush tb = new SolidBrush(C(25, 51, 34)))
                g.DrawString("1234", f, tb, 35, 11, StringFormat.GenericTypographic);
            Color[] keyTop = new Color[] { C(102, 170, 250), C(111, 176, 250), C(255, 248, 226), C(255, 248, 226) };
            int idx = 0;
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    Color top = (c == 3) ? C(255, 185, 116) : ((r == 0) ? C(113, 179, 250) : C(252, 253, 255));
                    Color bot = (c == 3) ? C(229, 116, 48) : ((r == 0) ? C(33, 103, 208) : C(203, 210, 223));
                    float bx = 13 + c * 9.5f;
                    float by = 25 + r * 7.7f;
                    FillRR(g, bx, by, 7.5f, 5.8f, 1.3f, top, bot);
                    StrokeRR(g, bx, by, 7.5f, 5.8f, 1.3f, Color.FromArgb(160, 81, 96, 120), 0.8f);
                    idx++;
                }
            }
        }

        private static void DrawMediaPlayer(Graphics g)
        {
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(38, 0, 0, 0))) g.FillEllipse(shadow, 9, 55, 46, 5);
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(5, 4, 54, 54);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(5, 4, 54, 54), C(126, 232, 255), C(5, 37, 126), LinearGradientMode.Vertical))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { C(126, 232, 255), C(29, 126, 233), C(5, 37, 126) };
                    cb.Positions = new float[] { 0f, 0.5f, 1f };
                    b.InterpolationColors = cb;
                    g.FillPath(b, p);
                }
                // inner rings
                using (Pen ring = new Pen(Color.FromArgb(150, 186, 236, 255), 1.6f)) g.DrawEllipse(ring, 9.5f, 8.5f, 45, 45);
                using (Pen ring2 = new Pen(Color.FromArgb(75, 255, 255, 255), 1.5f)) g.DrawEllipse(ring2, 14, 13, 36, 36);
                // glossy highlight
                GraphicsState s = g.Save();
                g.SetClip(p);
                using (LinearGradientBrush gl = new LinearGradientBrush(new RectangleF(5, 4, 54, 24), Color.FromArgb(155, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                    g.FillEllipse(gl, 9, 4, 46, 27);
                g.Restore(s);
                // play triangle
                using (GraphicsPath tri = new GraphicsPath())
                {
                    tri.AddPolygon(new PointF[] { new PointF(26, 19), new PointF(46, 32), new PointF(26, 45) });
                    tri.CloseFigure();
                    using (LinearGradientBrush tb = new LinearGradientBrush(new RectangleF(24, 18, 23, 28), C(255, 235, 137), C(255, 153, 29), LinearGradientMode.Vertical)) g.FillPath(tb, tri);
                    using (Pen tp = new Pen(C(9, 52, 119), 1.6f)) g.DrawPath(tp, tri);
                }
            }
        }

        private static void DrawHelp(Graphics g)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(5, 5, 54, 54);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(5, 5, 54, 54), C(136, 230, 255), C(4, 44, 150), LinearGradientMode.Vertical))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { C(136, 230, 255), C(27, 124, 231), C(4, 44, 150) };
                    cb.Positions = new float[] { 0f, 0.5f, 1f };
                    b.InterpolationColors = cb;
                    g.FillPath(b, p);
                }
                g.SetClip(p);
                using (LinearGradientBrush gl = new LinearGradientBrush(new RectangleF(5, 5, 54, 28), Color.FromArgb(160, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                    g.FillEllipse(gl, 9, 4, 46, 28);
                using (GraphicsPath glyph = new GraphicsPath())
                {
                    AddGlyph(glyph, "?", "Trebuchet MS", (int)FontStyle.Bold, 54f, 32.5f, 32.5f);
                    using (SolidBrush sh = new SolidBrush(Color.FromArgb(75, 0, 24, 80))) g.FillPath(sh, glyph);
                    using (Matrix m = new Matrix()) { m.Translate(-0.8f, -1.2f); glyph.Transform(m); }
                    g.FillPath(Brushes.White, glyph);
                }
                g.ResetClip();
                using (Pen pen = new Pen(C(9, 53, 156), 1.8f)) g.DrawEllipse(pen, 5, 5, 54, 54);
            }
        }

        private static void DrawSearch(Graphics g)
        {
            // handle
            GraphicsState s = g.Save();
            g.TranslateTransform(44, 44);
            g.RotateTransform(45);
            FillRR(g, -4, -2, 8, 29, 4, C(233, 240, 252), C(82, 111, 152));
            StrokeRR(g, -4, -2, 8, 29, 4, C(29, 46, 76), 1.6f);
            using (Pen hl = new Pen(Color.FromArgb(130, 255, 255, 255), 1.3f)) g.DrawLine(hl, -1.5f, 2, -1.5f, 20);
            g.Restore(s);
            // outer ring
            using (GraphicsPath outer = new GraphicsPath())
            {
                outer.AddEllipse(5, 4, 42, 42);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(5, 4, 42, 42), C(236, 244, 255), C(98, 133, 180), 55f)) g.FillPath(b, outer);
                using (Pen op = new Pen(C(43, 65, 98), 1.8f)) g.DrawPath(op, outer);
            }
            // glass
            using (GraphicsPath lens = new GraphicsPath())
            {
                lens.AddEllipse(10, 9, 32, 32);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(10, 9, 32, 32), C(228, 249, 255), C(21, 83, 172), LinearGradientMode.Vertical))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { C(228, 249, 255), C(88, 182, 240), C(21, 83, 172) };
                    cb.Positions = new float[] { 0f, 0.55f, 1f };
                    b.InterpolationColors = cb;
                    g.FillPath(b, lens);
                }
                using (Pen h1 = new Pen(Color.FromArgb(180, 255, 255, 255), 2.6f))
                {
                    h1.StartCap = LineCap.Round; h1.EndCap = LineCap.Round;
                    g.DrawArc(h1, 15, 12, 24, 24, 198, 58);
                }
                using (Pen h2 = new Pen(Color.FromArgb(120, 255, 255, 255), 1.4f)) g.DrawArc(h2, 16, 14, 19, 19, 208, 40);
            }
        }

        private static void DrawRun(Graphics g)
        {
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(35, 0, 0, 0))) g.FillEllipse(sh, 12, 55, 42, 5);
            FillRR(g, 6, 9, 47, 40, 4, C(246, 248, 252), C(150, 164, 187));
            StrokeRR(g, 6, 9, 47, 40, 4, C(52, 67, 92), 1.8f);
            // title bar
            using (GraphicsPath tp = new GraphicsPath())
            {
                tp.AddArc(6, 9, 8, 8, 180, 90);
                tp.AddLine(10, 9, 49, 9);
                tp.AddArc(45, 9, 8, 8, 270, 90);
                tp.AddLine(53, 13, 53, 20);
                tp.AddLine(53, 20, 6, 20);
                tp.AddLine(6, 20, 6, 13);
                tp.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(6, 9, 47, 11), C(105, 187, 255), C(17, 87, 211), LinearGradientMode.Vertical)) g.FillPath(b, tp);
            }
            g.FillRectangle(Brushes.White, 9, 23, 41, 22);
            using (Pen pen = new Pen(C(116, 130, 154), 1.1f)) g.DrawLine(pen, 12, 28, 35, 28);
            using (Pen pen = new Pen(C(176, 186, 204), 1.1f)) g.DrawLine(pen, 12, 33, 39, 33);
            using (Pen pen = new Pen(C(176, 186, 204), 1.1f)) g.DrawLine(pen, 12, 38, 30, 38);
            // green go button
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(34, 30, 28, 28);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(34, 30, 28, 28), C(170, 250, 135), C(15, 117, 26), LinearGradientMode.Vertical))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { C(170, 250, 135), C(46, 175, 45), C(15, 117, 26) };
                    cb.Positions = new float[] { 0f, 0.55f, 1f };
                    b.InterpolationColors = cb;
                    g.FillPath(b, gp);
                }
                g.SetClip(gp);
                using (LinearGradientBrush gl = new LinearGradientBrush(new RectangleF(34, 30, 28, 14), Color.FromArgb(140, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical)) g.FillEllipse(gl, 37, 29, 23, 14);
                g.ResetClip();
                using (SolidBrush wb = new SolidBrush(C(248, 255, 244))) g.FillPolygon(wb, new PointF[] { new PointF(43, 39), new PointF(53, 44), new PointF(43, 49) });
            }
        }

        private static void DrawControlPanel(Graphics g)
        {
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(35, 0, 0, 0))) g.FillEllipse(sh, 9, 55, 47, 5);
            FillRR(g, 6, 8, 52, 46, 5, C(117, 206, 255), C(38, 131, 236), C(9, 69, 177), 0.5f, C(6, 47, 125), 1.8f);
            // glossy top
            using (GraphicsPath hp = RR(8, 10, 48, 16, 3)) g.FillPath(new LinearGradientBrush(new RectangleF(8, 10, 48, 17), Color.FromArgb(115, 255, 255, 255), Color.FromArgb(2, 255, 255, 255), LinearGradientMode.Vertical), hp);
            // switches / chart
            using (Pen p = new Pen(C(233, 251, 255), 2.2f)) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; g.DrawLines(p, new PointF[] { new PointF(13, 42), new PointF(22, 35), new PointF(29, 39), new PointF(38, 27), new PointF(46, 31), new PointF(51, 23) }); }
            using (Pen p = new Pen(C(255, 208, 79), 1.5f))
            {
                g.DrawLine(p, 14, 24, 32, 24);
                g.DrawLine(p, 14, 30, 26, 30);
            }
            using (SolidBrush knob = new SolidBrush(C(255, 236, 173))) { g.FillEllipse(knob, 27, 21, 6, 6); g.FillEllipse(knob, 36, 25, 5, 5); g.FillEllipse(knob, 44, 29, 5, 5); }
        }

        private static void DrawDisplay(Graphics g)
        {
            DrawComputer(g);
            // paint swatch overlapping bottom right
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(39, 34, 23, 23);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(39, 34, 23, 23), C(255, 249, 214), C(225, 175, 69), 45f)) g.FillPath(b, p);
                using (Pen pen = new Pen(C(103, 73, 19), 1.4f)) g.DrawPath(pen, p);
            }
            using (SolidBrush b1 = new SolidBrush(C(234, 53, 43))) g.FillEllipse(b1, 43, 39, 4.4f, 4.4f);
            using (SolidBrush b2 = new SolidBrush(C(49, 167, 60))) g.FillEllipse(b2, 49, 38, 4.4f, 4.4f);
            using (SolidBrush b3 = new SolidBrush(C(39, 113, 224))) g.FillEllipse(b3, 44, 44.5f, 4.4f, 4.4f);
            using (SolidBrush b4 = new SolidBrush(C(250, 205, 61))) g.FillEllipse(b4, 51, 44, 4.4f, 4.4f);
        }

        private static void DrawUser(Graphics g)
        {
            FillRR(g, 5, 5, 54, 54, 9, C(255, 202, 97), C(245, 152, 32), C(211, 111, 12), 0.5f, C(166, 86, 8), 1.8f);
            using (GraphicsPath hp = RR(7, 7, 50, 23, 7)) g.FillPath(new LinearGradientBrush(new RectangleF(7, 7, 50, 24), Color.FromArgb(125, 255, 255, 255), Color.FromArgb(3, 255, 255, 255), LinearGradientMode.Vertical), hp);
            using (GraphicsPath body = new GraphicsPath())
            {
                body.AddBezier(12, 55, 12, 40, 22, 36, 32, 36);
                body.AddBezier(32, 36, 42, 36, 52, 40, 52, 55);
                body.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(10, 34, 44, 24), Color.White, C(221, 231, 244), LinearGradientMode.Vertical)) g.FillPath(b, body);
                using (Pen pen = new Pen(C(152, 83, 12), 1.3f)) g.DrawPath(pen, body);
            }
            using (GraphicsPath head = new GraphicsPath())
            {
                head.AddEllipse(21, 15, 22, 22);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(21, 15, 22, 22), Color.White, C(226, 235, 246), LinearGradientMode.Vertical)) g.FillPath(b, head);
                using (Pen pen = new Pen(C(152, 83, 12), 1.3f)) g.DrawPath(pen, head);
            }
        }

        private static void DrawPower(Graphics g)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(5, 5, 54, 54);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(5, 5, 54, 54), C(255, 191, 113), C(160, 34, 14), LinearGradientMode.Vertical))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { C(255, 191, 113), C(232, 91, 45), C(160, 34, 14) };
                    cb.Positions = new float[] { 0f, 0.5f, 1f };
                    b.InterpolationColors = cb;
                    g.FillPath(b, p);
                }
                GraphicsState s = g.Save();
                g.SetClip(p);
                using (LinearGradientBrush gl = new LinearGradientBrush(new RectangleF(5, 5, 54, 24), Color.FromArgb(145, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical)) g.FillEllipse(gl, 8, 3, 48, 27);
                g.Restore(s);
                using (Pen white = new Pen(Color.FromArgb(250, 255, 250, 240), 5f))
                {
                    white.StartCap = LineCap.Round; white.EndCap = LineCap.Round;
                    g.DrawArc(white, 19, 19, 26, 26, -55, 290);
                }
                using (Pen white = new Pen(Color.FromArgb(250, 255, 250, 240), 5f))
                {
                    white.StartCap = LineCap.Round; white.EndCap = LineCap.Round;
                    g.DrawLine(white, 32, 13, 32, 28);
                }
                using (Pen pen = new Pen(C(105, 20, 8), 1.8f)) g.DrawEllipse(pen, 5, 5, 54, 54);
            }
        }

        private static void DrawLogoff(Graphics g)
        {
            // Original Luna "Log Off" icon: a warm golden key badge (golden rounded square,
            // cream key pointing down-right), as opposed to the blue shutdown arrow.
            using (GraphicsPath p = Theme.RoundRect(new RectangleF(4, 4, 56, 56), 7f))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(4, 4, 56, 56), C(255, 231, 139), C(228, 157, 25), LinearGradientMode.Vertical))
                {
                    ColorBlend cb = new ColorBlend(4);
                    cb.Colors = new Color[] { C(255, 235, 148), C(250, 196, 60), C(240, 161, 24), C(215, 126, 9) };
                    cb.Positions = new float[] { 0f, 0.38f, 0.74f, 1f };
                    b.InterpolationColors = cb;
                    g.FillPath(b, p);
                }
                using (Pen bp = new Pen(C(158, 94, 5), 1.8f)) g.DrawPath(bp, p);
                using (Pen hl = new Pen(Color.FromArgb(190, 255, 252, 225), 1.7f)) g.DrawArc(hl, 9, 9, 46, 46, 190, 80);
            }
            using (Pen shadow = new Pen(C(151, 88, 5), 8.1f)) { shadow.StartCap = LineCap.Round; shadow.EndCap = LineCap.Round; g.DrawLine(shadow, 24, 24, 43, 43); g.DrawEllipse(shadow, 11, 11, 23, 23); }
            using (Pen key = new Pen(C(255, 249, 224), 5.1f))
            {
                key.StartCap = LineCap.Round; key.EndCap = LineCap.Round; key.LineJoin = LineJoin.Round;
                g.DrawLine(key, 24, 24, 43, 43);
                g.DrawEllipse(key, 12, 12, 21, 21);
                g.DrawLines(key, new PointF[] { new PointF(38, 39), new PointF(45, 32) });
                g.DrawLines(key, new PointF[] { new PointF(42, 43), new PointF(49, 36) });
            }
            using (SolidBrush hole = new SolidBrush(C(238, 164, 28))) g.FillEllipse(hole, 19, 19, 7, 7);
        }

        private static void DrawDrive(Graphics g, int type)
        {
            if (type == 1)
            {
                using (GraphicsPath disc = new GraphicsPath())
                {
                    disc.AddEllipse(27, 1, 34, 34);
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(27, 1, 34, 34), C(248, 252, 255), C(171, 202, 230), 45f)) g.FillPath(b, disc);
                    using (Pen p = new Pen(C(91, 118, 147), 1.6f)) g.DrawPath(p, disc);
                    using (Pen rainbow = new Pen(Color.FromArgb(160, 122, 196, 250), 2f)) { g.DrawArc(rainbow, 31, 5, 26, 26, 205, 55); g.DrawArc(rainbow, 31, 5, 26, 26, 15, 52); }
                    using (Pen inner = new Pen(C(150, 175, 199), 1.3f)) g.DrawEllipse(inner, 36, 10, 16, 16);
                    using (SolidBrush hole = new SolidBrush(C(71, 95, 122))) g.FillEllipse(hole, 41.5f, 15.5f, 5, 5);
                    using (Pen shine = new Pen(Color.FromArgb(190, 255, 255, 255), 1.8f)) g.DrawArc(shine, 30, 4, 27, 27, 210, 45);
                }
            }
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(36, 0, 0, 0))) g.FillEllipse(shadow, 7, 52, 51, 6);
            FillRR(g, 5, 17, 54, 33, 4, C(251, 253, 255), C(205, 214, 229), C(140, 153, 174), 0.55f, C(67, 80, 102), 1.8f);
            // top face
            using (GraphicsPath top = new GraphicsPath())
            {
                top.AddLine(9, 21, 55, 21);
                top.AddLine(55, 21, 52, 34);
                top.AddLine(52, 34, 12, 34);
                top.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(8, 20, 48, 16), C(255, 255, 255), C(222, 229, 241), 0f)) g.FillPath(b, top);
                using (Pen p = new Pen(Color.FromArgb(160, 112, 128, 152), 1.1f)) g.DrawPath(p, top);
            }
            // label lines
            using (Pen line = new Pen(C(118, 137, 165), 1.3f))
            {
                g.DrawLine(line, 16, 25, 29, 25);
                g.DrawLine(line, 16, 29, 25, 29);
            }
            // blue XP stripe
            using (LinearGradientBrush stripe = new LinearGradientBrush(new RectangleF(35, 24, 14, 5), C(89, 174, 255), C(14, 89, 208), LinearGradientMode.Vertical))
                g.FillRectangle(stripe, 35, 24, 14, 5);
            // front bay
            using (GraphicsPath front = new GraphicsPath())
            {
                front.AddRectangle(new RectangleF(9, 38, 46, 6));
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(9, 38, 46, 7), C(120, 136, 158), C(65, 80, 104), LinearGradientMode.Vertical)) g.FillPath(b, front);
            }
            using (SolidBrush led = new SolidBrush(C(79, 229, 86))) g.FillEllipse(led, 47, 40, 3.2f, 2.6f);
            using (SolidBrush ledOff = new SolidBrush(C(64, 90, 99))) g.FillEllipse(ledOff, 41, 40, 3, 2.2f);
            if (type == 2)
            {
                using (GraphicsPath gp = new GraphicsPath()) { gp.AddEllipse(0, 36, 23, 23); using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, 36, 23, 23), C(121, 224, 255), C(17, 97, 196), LinearGradientMode.Vertical)) g.FillPath(b, gp); using (Pen p = new Pen(C(14, 75, 158), 1.4f)) g.DrawPath(p, gp); using (Pen l = new Pen(Color.FromArgb(150, 255, 255, 255), 1f)) { g.DrawEllipse(l, 6, 37, 11, 21); g.DrawLine(l, 1, 46, 22, 46); g.DrawArc(l, 3, 43, 17, 9, 0, 180); } }
            }
        }

        private static void DrawFilePage(Graphics g)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddLine(13, 4, 38, 4);
                p.AddLine(38, 4, 51, 17);
                p.AddLine(51, 17, 51, 59);
                p.AddLine(51, 59, 13, 59);
                p.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(13, 4, 39, 55), Color.White, C(219, 226, 237), 40f)) g.FillPath(b, p);
                using (Pen pen = new Pen(C(92, 109, 135), 1.7f)) g.DrawPath(pen, p);
            }
            using (GraphicsPath fold = new GraphicsPath())
            {
                fold.AddPolygon(new PointF[] { new PointF(38, 4), new PointF(51, 17), new PointF(38, 17) });
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(37, 4, 15, 14), C(240, 245, 251), C(156, 172, 196), LinearGradientMode.Vertical)) g.FillPath(b, fold);
                using (Pen pen = new Pen(C(92, 109, 135), 1.3f)) g.DrawPath(pen, fold);
            }
        }

        private static void DrawFileIcon(Graphics g, int type)
        {
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(30, 0, 0, 0))) g.FillEllipse(shadow, 12, 57, 41, 5);
            DrawFilePage(g);
            if (type == 0)
            {
                using (Pen ln = new Pen(C(70, 119, 201), 1.6f))
                {
                    g.DrawLine(ln, 19, 25, 45, 25);
                    g.DrawLine(ln, 19, 31, 45, 31);
                    g.DrawLine(ln, 19, 37, 41, 37);
                    g.DrawLine(ln, 19, 43, 45, 43);
                    g.DrawLine(ln, 19, 49, 33, 49);
                }
            }
            else if (type == 1)
            {
                using (GraphicsPath pic = RR(18, 23, 29, 26, 1.5f))
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(18, 23, 29, 26), C(104, 200, 255), C(33, 107, 206), LinearGradientMode.Vertical)) g.FillPath(b, pic);
                    GraphicsState s = g.Save(); g.SetClip(pic);
                    using (SolidBrush sun = new SolidBrush(C(255, 226, 93))) g.FillEllipse(sun, 36, 26, 7, 7);
                    using (GraphicsPath hill = new GraphicsPath()) { hill.AddBezier(16, 47, 23, 32, 31, 43, 49, 31); hill.AddLine(49, 50, 16, 50); hill.CloseFigure(); using (LinearGradientBrush hb = new LinearGradientBrush(new RectangleF(16, 32, 34, 19), C(152, 223, 81), C(24, 131, 44), LinearGradientMode.Vertical)) g.FillPath(hb, hill); }
                    g.Restore(s);
                    using (Pen pen = new Pen(C(64, 93, 131), 1.4f)) g.DrawPath(pen, pic);
                }
            }
            else if (type == 2)
            {
                using (Pen ln = new Pen(C(131, 147, 171), 1.5f))
                {
                    g.DrawLine(ln, 19, 29, 43, 29);
                    g.DrawLine(ln, 19, 35, 43, 35);
                    g.DrawLine(ln, 19, 41, 36, 41);
                }
                using (SolidBrush gear = new SolidBrush(C(118, 139, 172))) g.FillEllipse(gear, 35, 42, 11, 11);
                using (SolidBrush dot = new SolidBrush(C(243, 245, 249))) g.FillEllipse(dot, 38.5f, 45.5f, 4, 4);
            }
            else
            {
                // application window
                FillRR(g, 18, 23, 29, 25, 3, C(246, 249, 253), C(194, 205, 223));
                StrokeRR(g, 18, 23, 29, 25, 3, C(72, 88, 116), 1.3f);
                using (GraphicsPath tp = new GraphicsPath()) { tp.AddArc(18, 23, 6, 6, 180, 90); tp.AddLine(21, 23, 44, 23); tp.AddArc(41, 23, 6, 6, 270, 90); tp.AddLine(47, 27, 47, 31); tp.AddLine(47, 31, 18, 31); tp.AddLine(18, 31, 18, 27); tp.CloseFigure(); using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(18, 23, 29, 9), C(105, 192, 255), C(18, 91, 211), LinearGradientMode.Vertical)) g.FillPath(b, tp); }
                using (SolidBrush blue = new SolidBrush(C(35, 112, 215))) g.FillRectangle(blue, 23, 36, 19, 2.3f);
                using (SolidBrush gray = new SolidBrush(C(143, 158, 181))) g.FillRectangle(gray, 23, 41, 12, 2.3f);
            }
        }

        private static void DrawShortcutArrow(Graphics g)
        {
            FillRR(g, 4, 38, 22, 22, 4, Color.White, C(227, 233, 242));
            StrokeRR(g, 4, 38, 22, 22, 4, C(103, 117, 139), 1.5f);
            using (Pen p = new Pen(C(25, 83, 181), 3f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                g.DrawBezier(p, 10, 52, 11, 45, 16, 43, 21, 43);
                g.DrawLines(p, new PointF[] { new PointF(17, 39), new PointF(22, 43), new PointF(17, 47) });
            }
        }

        private static void DrawShortcutIcon(Graphics g)
        {
            using (GraphicsPath p = RR(11, 8, 42, 50, 4)) { using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(11, 8, 42, 50), C(250, 253, 255), C(172, 190, 214), 45f)) g.FillPath(b, p); using (Pen pen = new Pen(C(81, 101, 130), 1.6f)) g.DrawPath(pen, p); }
            DrawShortcutArrow(g);
        }

        public static void DrawShortcutOverlay(Graphics g, Rectangle iconRect)
        {
            int size = Math.Max(12, (int)(iconRect.Width * 0.44f));
            int x = iconRect.Left;
            int y = iconRect.Bottom - size;
            using (GraphicsPath p = Theme.RoundRect(new RectangleF(x, y, size, size), size * 0.2f))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(245, 250, 252, 254))) g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(96, 111, 133), 1f)) g.DrawPath(pen, p);
            }
            using (Pen p = new Pen(C(24, 83, 183), Math.Max(1.6f, size * 0.14f)))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                float l = x + size * 0.25f, r = x + size * 0.72f, top = y + size * 0.27f, bottom = y + size * 0.74f;
                g.DrawBezier(p, l + 2, bottom - 2, l + 1, top + 8, x + size * 0.42f, top + 1, r, top + 2);
                g.DrawLines(p, new PointF[] { new PointF(r - 0.2f * size, top - 0.12f * size), new PointF(r + 0.05f * size, top + 0.05f * size), new PointF(r - 0.08f * size, top + 0.25f * size) });
            }
        }

        private static void DrawVolume(Graphics g)
        {
            // speaker body
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddPolygon(new PointF[] { new PointF(6, 25), new PointF(16, 25), new PointF(29, 13), new PointF(29, 51), new PointF(16, 39), new PointF(6, 39) });
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(6, 13, 24, 38), C(242, 248, 255), C(131, 151, 180), LinearGradientMode.Vertical)) g.FillPath(b, p);
                using (Pen pen = new Pen(C(65, 82, 107), 1.8f)) g.DrawPath(pen, p);
            }
            using (Pen wave = new Pen(C(225, 243, 255), 3.4f))
            using (Pen waveDark = new Pen(C(39, 103, 182), 1.4f))
            {
                wave.StartCap = LineCap.Round; wave.EndCap = LineCap.Round;
                g.DrawArc(waveDark, 27, 22, 15, 20, -55, 110); g.DrawArc(wave, 27, 22, 15, 20, -55, 110);
                g.DrawArc(waveDark, 29, 14, 25, 36, -55, 110); g.DrawArc(wave, 29, 14, 25, 36, -55, 110);
            }
        }

        private static void DrawShield(Graphics g)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddBezier(32, 4, 20, 11, 12, 11, 8, 12);
                p.AddBezier(8, 12, 8, 34, 14, 48, 32, 60);
                p.AddBezier(32, 60, 50, 48, 56, 34, 56, 12);
                p.AddBezier(56, 12, 52, 11, 44, 11, 32, 4);
                p.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(8, 4, 48, 56), C(250, 252, 255), C(150, 169, 198), 45f)) g.FillPath(b, p);
                g.SetClip(p);
                using (SolidBrush red = new SolidBrush(C(222, 53, 43))) g.FillRectangle(red, 6, 4, 26, 28);
                using (SolidBrush green = new SolidBrush(C(49, 166, 58))) g.FillRectangle(green, 32, 4, 28, 28);
                using (SolidBrush blue = new SolidBrush(C(31, 105, 215))) g.FillRectangle(blue, 6, 32, 26, 30);
                using (SolidBrush yellow = new SolidBrush(C(247, 190, 39))) g.FillRectangle(yellow, 32, 32, 28, 30);
                g.ResetClip();
                using (Pen pen = new Pen(C(68, 86, 116), 2.2f)) g.DrawPath(pen, p);
                using (Pen mid = new Pen(Color.FromArgb(210, 255, 255, 255), 1.8f)) { g.DrawLine(mid, 32, 6, 32, 58); g.DrawLine(mid, 10, 30, 54, 30); }
            }
        }

        private static void DrawDesktopIcon(Graphics g)
        {
            DrawComputer(g);
        }

        private static void DrawClock(Graphics g)
        {
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(30, 0, 0, 0))) g.FillEllipse(shadow, 10, 58, 45, 4);
            using (GraphicsPath rim = new GraphicsPath()) { rim.AddEllipse(6, 5, 52, 52); using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(6, 5, 52, 52), C(244, 249, 255), C(86, 124, 178), 45f)) g.FillPath(b, rim); using (Pen p = new Pen(C(31, 55, 96), 1.8f)) g.DrawPath(p, rim); }
            using (GraphicsPath face = new GraphicsPath()) { face.AddEllipse(11, 10, 42, 42); using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(11, 10, 42, 42), Color.White, C(214, 230, 247), LinearGradientMode.Vertical)) g.FillPath(b, face); using (Pen p = new Pen(C(57, 86, 131), 1.4f)) g.DrawPath(p, face); }
            using (Pen tick = new Pen(C(45, 61, 88), 1.6f))
            {
                for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; float x1 = 32 + (float)Math.Cos(a) * 16, y1 = 31 + (float)Math.Sin(a) * 16; float x2 = 32 + (float)Math.Cos(a) * 18.5f, y2 = 31 + (float)Math.Sin(a) * 18.5f; g.DrawLine(tick, x1, y1, x2, y2); }
            }
            using (Pen hp = new Pen(C(20, 40, 74), 3.2f)) { hp.StartCap = LineCap.Round; hp.EndCap = LineCap.Round; g.DrawLine(hp, 32, 31, 32, 19); g.DrawLine(hp, 32, 31, 42, 35); }
            using (SolidBrush center = new SolidBrush(C(236, 140, 25))) g.FillEllipse(center, 29.8f, 28.8f, 4.4f, 4.4f);
        }

        private static void DrawFontIcon(Graphics g)
        {
            DrawFilePage(g);
            using (GraphicsPath glyph = new GraphicsPath())
            {
                AddGlyph(glyph, "A", "Georgia", (int)FontStyle.Bold, 36f, 31, 39);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(16, 22, 32, 30), C(92, 185, 255), C(11, 66, 177), LinearGradientMode.Vertical)) g.FillPath(b, glyph);
                using (Pen pen = new Pen(C(8, 47, 133), 1f)) g.DrawPath(pen, glyph);
            }
        }

        private static void DrawNavArrow(Graphics g, bool left)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(5, 5, 54, 54);
                bool enabled = !left;
                Color top = left ? C(187, 244, 156) : C(145, 208, 255);
                Color mid = left ? C(65, 173, 50) : C(43, 130, 228);
                Color bot = left ? C(20, 116, 27) : C(11, 64, 170);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(5, 5, 54, 54), top, bot, LinearGradientMode.Vertical)) { ColorBlend cb = new ColorBlend(3); cb.Colors = new Color[] { top, mid, bot }; cb.Positions = new float[] { 0, 0.55f, 1 }; b.InterpolationColors = cb; g.FillPath(b, p); }
                g.SetClip(p);
                using (LinearGradientBrush gl = new LinearGradientBrush(new RectangleF(5, 5, 54, 24), Color.FromArgb(130, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical)) g.FillEllipse(gl, 8, 2, 48, 27);
                g.ResetClip();
                using (Pen pen = new Pen(C(6, 46, 107), 2.2f)) g.DrawEllipse(pen, 5, 5, 54, 54);
                using (Pen white = new Pen(C(252, 255, 248), 7f))
                {
                    white.StartCap = LineCap.Round; white.EndCap = LineCap.Round;
                    if (left) { g.DrawLine(white, 41, 32, 24, 32); g.DrawLines(white, new PointF[] { new PointF(32, 22), new PointF(22, 32), new PointF(32, 42) }); }
                    else { g.DrawLine(white, 23, 32, 40, 32); g.DrawLines(white, new PointF[] { new PointF(32, 22), new PointF(42, 32), new PointF(32, 42) }); }
                }
            }
        }

        private static void DrawFoldersIcon(Graphics g)
        {
            DrawFolder(g, false);
            using (SolidBrush sb = new SolidBrush(C(35, 100, 194))) g.FillRectangle(sb, 39, 9, 18, 32);
            using (Pen p = new Pen(C(230, 244, 255), 2.2f)) { g.DrawLine(p, 42, 14, 54, 14); g.DrawLine(p, 42, 20, 54, 20); g.DrawLine(p, 42, 26, 54, 26); g.DrawLine(p, 42, 32, 50, 32); }
        }

        private static void DrawViewIcon(Graphics g)
        {
            using (SolidBrush white = new SolidBrush(Color.White)) g.FillRectangle(white, 6, 10, 52, 44);
            using (Pen p = new Pen(C(70, 90, 122), 1.8f)) g.DrawRectangle(p, 6, 10, 52, 44);
            FillRR(g, 7, 11, 50, 10, 0, C(103, 185, 255), C(21, 90, 206));
            Color[] cs = new Color[] { C(241, 166, 32), C(88, 177, 71), C(49, 127, 220), C(222, 79, 68) };
            for (int r = 0; r < 2; r++) for (int c = 0; c < 2; c++)
            {
                FillRR(g, 12 + c * 22, 25 + r * 13, 17, 10, 2, cs[r * 2 + c], Theme.Mix(cs[r * 2 + c], Color.Black, 0.25f));
            }
        }

        private static void DrawUndo(Graphics g)
        {
            using (Pen blue = new Pen(C(36, 98, 203), 6f)) { blue.StartCap = LineCap.Round; blue.EndCap = LineCap.Round; g.DrawArc(blue, 15, 17, 36, 32, 180, 170); }
            using (SolidBrush b = new SolidBrush(C(36, 98, 203))) g.FillPolygon(b, new PointF[] { new PointF(7, 25), new PointF(28, 16), new PointF(29, 36) });
            using (Pen white = new Pen(Color.FromArgb(120, 255, 255, 255), 1.6f)) g.DrawArc(white, 18, 20, 30, 26, 195, 110);
        }

        private static void DrawPrinter(Graphics g)
        {
            // sheet feeding in from the top
            FillRR(g, 17, 4, 30, 23, 1.5f, Color.White, C(213, 222, 235));
            StrokeRR(g, 17, 4, 30, 23, 1.5f, C(98, 112, 134), 1.4f);
            using (Pen line = new Pen(C(134, 149, 171), 1.3f)) { g.DrawLine(line, 22, 11, 42, 11); g.DrawLine(line, 22, 16, 38, 16); }
            // printer body
            FillRR(g, 6, 22, 52, 23, 4.5f, C(248, 249, 251), C(203, 209, 220), C(147, 156, 173), 0.55f, C(73, 82, 99), 1.8f);
            using (Pen hl = new Pen(Color.FromArgb(190, 255, 255, 255), 1.3f)) g.DrawLine(hl, 11, 25, 52, 25);
            using (SolidBrush led = new SolidBrush(C(70, 196, 68))) g.FillEllipse(led, 47, 30, 4, 4);
            FillRR(g, 11, 30, 12, 5, 1.7f, C(236, 239, 245), C(155, 165, 182));
            StrokeRR(g, 11, 30, 12, 5, 1.7f, C(98, 109, 128), 1.0f);
            // printed sheet coming out at the bottom
            FillRR(g, 18, 40, 29, 21, 1.5f, Color.White, C(211, 220, 234));
            StrokeRR(g, 18, 40, 29, 21, 1.5f, C(96, 110, 132), 1.4f);
            using (Pen line = new Pen(C(122, 142, 174), 1.3f)) { g.DrawLine(line, 23, 47, 42, 47); g.DrawLine(line, 23, 52, 42, 52); g.DrawLine(line, 23, 56, 36, 56); }
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(25, 0, 0, 0))) g.FillEllipse(sh, 11, 58, 43, 4);
        }

        private static void DrawClipboard(Graphics g)
        {
            // clipboard board with a small sheet of paper
            FillRR(g, 10, 12, 42, 48, 4, C(213, 169, 99), C(142, 95, 42));
            StrokeRR(g, 10, 12, 42, 48, 4, C(86, 55, 25), 1.7f);
            FillRR(g, 15, 18, 32, 36, 2, Color.White, C(224, 232, 242));
            StrokeRR(g, 15, 18, 32, 36, 2, C(107, 123, 147), 1.2f);
            using (Pen line = new Pen(C(81, 133, 205), 1.7f))
            {
                g.DrawLine(line, 21, 28, 41, 28);
                g.DrawLine(line, 21, 34, 41, 34);
                g.DrawLine(line, 21, 40, 36, 40);
            }
            FillRR(g, 23, 8, 16, 10, 2.5f, C(246, 250, 255), C(132, 153, 184));
            StrokeRR(g, 23, 8, 16, 10, 2.5f, C(70, 88, 116), 1.4f);
        }

        private static void DrawCopyCut(Graphics g, bool cut)
        {
            if (!cut)
            {
                DrawFilePage(g);
                using (SolidBrush blue = new SolidBrush(C(50, 112, 208))) g.FillRectangle(blue, 19, 27, 25, 3);
                using (SolidBrush gray = new SolidBrush(C(137, 152, 175))) g.FillRectangle(gray, 19, 34, 20, 3);
                using (SolidBrush gray2 = new SolidBrush(C(137, 152, 175))) g.FillRectangle(gray2, 19, 41, 25, 3);
                using (SolidBrush gold = new SolidBrush(C(236, 167, 39))) g.FillEllipse(gold, 36, 42, 12, 12);
            }
            else
            {
                // scissors
                using (Pen blades = new Pen(C(99, 113, 135), 4.5f))
                {
                    blades.StartCap = LineCap.Round; blades.EndCap = LineCap.Round;
                    g.DrawLine(blades, 15, 11, 43, 42);
                    g.DrawLine(blades, 49, 11, 21, 42);
                }
                using (Pen shine = new Pen(C(235, 241, 249), 1.4f))
                {
                    g.DrawLine(shine, 16, 11, 39, 36);
                    g.DrawLine(shine, 48, 11, 25, 36);
                }
                using (Pen ring = new Pen(C(30, 105, 203), 4f))
                {
                    g.DrawEllipse(ring, 11, 39, 17, 16);
                    g.DrawEllipse(ring, 35, 39, 17, 16);
                }
                using (SolidBrush dot = new SolidBrush(C(207, 225, 249))) { g.FillEllipse(dot, 30, 29, 4, 4); }
            }
        }

        private static void DrawProperties(Graphics g)
        {
            DrawFilePage(g);
            using (Pen p = new Pen(C(96, 113, 140), 2f)) { g.DrawLine(p, 20, 29, 43, 29); g.DrawLine(p, 20, 37, 43, 37); g.DrawLine(p, 20, 45, 36, 45); }
            using (SolidBrush orange = new SolidBrush(C(238, 153, 32))) g.FillEllipse(orange, 37, 40, 11, 11);
        }
    }
}
