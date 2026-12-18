using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace LunaShell
{
    /// <summary>
    /// Off-screen UI renderer used for visual regression checks and documentation
    /// screenshots (LunaShellXP.exe --render-preview &lt;dir&gt;). All windows are rendered with
    /// their real paint code into PNG images without moving the user's mouse or taskbar.
    /// </summary>
    internal static class UiPreview
    {
        private static readonly int W = 1463, H = 914, TaskbarH = 30, TaskbarY = 884;

        public static void Run(string outputDir)
        {
            Directory.CreateDirectory(outputDir);
            Core.Settings = new ShellSettings();
            Core.Settings.ShowDesktopFiles = false;
            Core.Settings.Wallpaper = "bliss";
            Core.Shell = new ShellController(Core.Settings);
            Core.Shell.Desktop.ReloadItems();
            ShellController shell = Core.Shell;

            using (Bitmap desktop = PaintDesktopOnly())
            {
                Save(desktop, Path.Combine(outputDir, "00-desktop.png"));
                using (Bitmap withTaskbar = CompositeTaskbar(desktop))
                {
                    Save(withTaskbar, Path.Combine(outputDir, "01-desktop-taskbar.png"));
                    using (Bitmap hero = new Bitmap(withTaskbar))
                    {
                        using (Graphics g = Graphics.FromImage(hero))
                        {
                            int smY = shell.WorkArea.Bottom - shell.StartMenu.Height;
                            GraphicsState state = g.Save();
                            g.SetClip(new Rectangle(0, smY, shell.StartMenu.Width, shell.StartMenu.Height));
                            g.TranslateTransform(0, smY);
                            PaintDirect(shell.StartMenu, g, new Rectangle(0, 0, shell.StartMenu.Width, shell.StartMenu.Height));
                            g.Restore(state);
                        }
                        Save(hero, Path.Combine(outputDir, "02-desktop-startmenu.png"));
                    }
                }
            }

            // Explorer views
            using (XpExplorerForm exp = new XpExplorerForm(SpecialLocation.MyComputer))
            {
                using (Bitmap bmp = RenderForm(exp))
                {
                    Save(bmp, Path.Combine(outputDir, "03-explorer-mycomputer.png"));
                    using (Bitmap comp = ComposeOnDesktop(bmp, 170, 74, true)) Save(comp, Path.Combine(outputDir, "03b-explorer-on-desktop.png"));
                }
            }
            using (XpExplorerForm exp = new XpExplorerForm(@"C:\"))
            {
                using (Bitmap bmp = RenderForm(exp)) Save(bmp, Path.Combine(outputDir, "04-explorer-files.png"));
            }
            using (XpExplorerForm exp = new XpExplorerForm(SpecialLocation.ControlPanel))
            {
                using (Bitmap bmp = RenderForm(exp)) Save(bmp, Path.Combine(outputDir, "03c-explorer-controlpanel.png"));
            }

            // Notepad with a loaded UTF-8 sample
            string sample = Path.Combine(outputDir, "_sample-note.txt");
            FileOps.WriteTextFileSmart(sample, "你好，Windows XP！\r\n这是 LunaShell XP 记事本。\r\n\r\n愿你在这里写下新的回忆。\r\n\r\nThe quick brown fox jumps over the lazy dog.\r\n0123456789  !@#$%^&*()");
            using (XpNotepadForm note = new XpNotepadForm(sample))
            {
                using (Bitmap bmp = RenderForm(note))
                {
                    Save(bmp, Path.Combine(outputDir, "05-notepad.png"));
                    using (Bitmap comp = ComposeOnDesktop(bmp, 250, 112, true)) Save(comp, Path.Combine(outputDir, "05b-notepad-on-desktop.png"));
                }
            }
            try { File.Delete(sample); } catch { }

            // Calculator (simulate 7 * 8 =)
            using (XpCalculatorForm calc = new XpCalculatorForm())
            {
                MethodInfo press = typeof(XpCalculatorForm).GetMethod("Press", BindingFlags.Instance | BindingFlags.NonPublic);
                foreach (string k in new string[] { "7", "*", "8", "=" }) press.Invoke(calc, new object[] { k });
                using (Bitmap bmp = RenderForm(calc)) Save(bmp, Path.Combine(outputDir, "06-calculator.png"));
            }

            // Viewer
            string image = Path.Combine(outputDir, "_sample-photo.png");
            Bitmap samplePhoto = XpAssets.Get("bliss.png");
            if (samplePhoto != null) samplePhoto.Save(image, ImageFormat.Png);
            if (samplePhoto != null)
            {
                using (XpImageViewerForm viewer = new XpImageViewerForm(image))
                using (Bitmap bmp = RenderForm(viewer)) Save(bmp, Path.Combine(outputDir, "07-image-viewer.png"));
            }
            try { File.Delete(image); } catch { }

            // Dialogs
            RenderDialog(new XpRunDialog(), outputDir, "08-run.png");
            RenderDialog(new XpDisplayPropertiesDialog(), outputDir, "09-display-properties.png");
            RenderDialog(new XpHelpDialog(), outputDir, "10-help.png");
            RenderDialog(new XpAboutDialog(), outputDir, "11-about.png");
            RenderDialog(new XpSystemPropertiesDialog(), outputDir, "12-system-properties.png");
            RenderDialog(new XpDateTimeDialog(), outputDir, "13-date-time.png");
            RenderDialog(new XpSearchForm(@"C:\Users\hhy38\Documents"), outputDir, "14-search.png");
            RenderDialog(new XpPowerDialog(shell), outputDir, "15-power.png");
            string propSample = Path.Combine(outputDir, "_sample-properties.txt");
            File.WriteAllText(propSample, "LunaShell XP 属性示例文件\r\n用于内置预览。", System.Text.Encoding.UTF8);
            RenderDialog(new XpPropertiesDialog(propSample), outputDir, "16-properties.png");
            using (XpFileDialog fd = new XpFileDialog("另存为", true))
            {
                fd.Prepare(outputDir, "output-note.txt", "文本文档 (*.txt)", ".txt");
                using (Bitmap bmp = RenderForm(fd)) Save(bmp, Path.Combine(outputDir, "17-save-dialog.png"));
            }
            using (XpMessageBoxForm mb = new XpMessageBoxForm("是否保存对“无标题”所做的更改？", "记事本", XpMessageButtons.YesNoCancel, XpMessageIcon.Warning))
            {
                using (Bitmap bmp = RenderForm(mb)) Save(bmp, Path.Combine(outputDir, "18-message-box.png"));
            }
            RenderDialog(new XpSecurityCenterDialog(shell), outputDir, "19-security-center.png");
            using (XpSoundPropertiesDialog sd = new XpSoundPropertiesDialog())
            {
                string[] soundNames = new string[] { "volume", "sounds", "audio", "voice", "hardware" };
                for (int i = 0; i < soundNames.Length; i++)
                {
                    sd.PreviewTab(i);
                    using (Bitmap bmp = RenderForm(sd)) Save(bmp, Path.Combine(outputDir, "20-sound-" + soundNames[i] + ".png"));
                }
            }
            RenderDialog(new XpLogoffDialog(shell), outputDir, "25-logoff.png");
            using (XpLogoffScreenForm screen = new XpLogoffScreenForm(shell))
            using (Bitmap bmp = RenderForm(screen)) Save(bmp, Path.Combine(outputDir, "26-logoff-screen.png"));
            try { File.Delete(propSample); } catch { }
            Console.WriteLine("Preview images written to " + outputDir);
            Environment.Exit(0);
        }

        private static void RenderDialog(Form f, string dir, string name)
        {
            using (f)
            using (Bitmap bmp = RenderForm(f)) Save(bmp, Path.Combine(dir, name));
        }

        private static Bitmap PaintDesktopOnly()
        {
            Bitmap bmp = new Bitmap(W, H, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(0, 80, 200));
                PaintDirect(Core.Shell.Desktop, g, new Rectangle(0, 0, W, H));
            }
            return bmp;
        }

        private static Bitmap CompositeTaskbar(Bitmap desktop)
        {
            Bitmap bmp = new Bitmap(desktop);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.TranslateTransform(0, TaskbarY);
                Core.Shell.Taskbar.PaintBarForPreview(g);
            }
            return bmp;
        }

        private static Bitmap ComposeOnDesktop(Bitmap window, int x, int y, bool withTaskbar)
        {
            Bitmap canvas = withTaskbar ? new Bitmap(W, H) : new Bitmap(W, H);
            using (Graphics g = Graphics.FromImage(canvas))
            {
                using (Bitmap desktop = PaintDesktopOnly())
                {
                    g.DrawImageUnscaled(desktop, 0, 0);
                    if (withTaskbar)
                    {
                        GraphicsState s = g.Save();
                        g.TranslateTransform(0, TaskbarY);
                        Core.Shell.Taskbar.PaintBarForPreview(g);
                        g.Restore(s);
                    }
                }
                g.DrawImageUnscaled(window, x, y);
            }
            return canvas;
        }

        private static void CreateChildHandles(Control c)
        {
            MethodInfo create = typeof(Control).GetMethod("CreateControl", BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[] { typeof(bool) }, null);
            foreach (Control child in c.Controls)
            {
                try { if (create != null) create.Invoke(child, new object[] { true }); } catch { }
                CreateChildHandles(child);
            }
        }

        private static Bitmap RenderForm(Form form)
        {
            form.CreateControl();
            form.PerformLayout();
            CreateChildHandles(form);
            try
            {
                MethodInfo onLoad = typeof(Form).GetMethod("OnLoad", BindingFlags.Instance | BindingFlags.NonPublic);
                if (onLoad != null) onLoad.Invoke(form, new object[] { EventArgs.Empty });
            }
            catch { }
            form.PerformLayout();
            foreach (Control child in form.Controls) child.PerformLayout();
            Core.PreviewActiveHandle = form.Handle;
            Bitmap bmp = RenderControlToBitmap(form, true);
            Core.PreviewActiveHandle = IntPtr.Zero;
            return bmp;
        }

        /// <summary>
        /// Renders one control (and its children) into its own bitmap in control-local
        /// coordinates. This matters because TextRenderer/GDI text ignores Graphics world
        /// transforms; a real window also paints each child at its own origin.
        /// </summary>
        private static Bitmap RenderControlToBitmap(Control c, bool isRoot)
        {
            int w = Math.Max(1, c.Width), h = Math.Max(1, c.Height);
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                bool nativeLeaf = c.GetType().Assembly == typeof(Control).Assembly && c.Controls.Count == 0;
                if (nativeLeaf || c is TextBoxBase)
                {
                    c.DrawToBitmap(bmp, new Rectangle(0, 0, w, h));
                    return bmp;
                }
                try { InvokePaint(c, "OnPaintBackground", g, new Rectangle(0, 0, w, h)); } catch { }
                try { InvokePaint(c, "OnPaint", g, new Rectangle(0, 0, w, h)); } catch { }
            }
            int scrollX = 0, scrollY = 0;
            ScrollableControl sc = c as ScrollableControl;
            if (sc != null) { scrollX = sc.AutoScrollPosition.X; scrollY = sc.AutoScrollPosition.Y; }
            foreach (Control child in c.Controls)
            {
                if (!OwnVisible(child)) continue;
                using (Bitmap cb = RenderControlToBitmap(child, false))
                    using (Graphics cg = Graphics.FromImage(bmp))
                        cg.DrawImageUnscaled(cb, child.Left - scrollX, child.Top - scrollY);
            }
            return bmp;
        }

        private static void InvokePaint(Control c, string methodName, Graphics g, Rectangle bounds)
        {
            MethodInfo mi = typeof(Control).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[] { typeof(PaintEventArgs) }, null);
            if (mi == null) return;
            mi.Invoke(c, new object[] { new PaintEventArgs(g, bounds) });
        }

        private static bool OwnVisible(Control c)
        {
            try
            {
                MethodInfo getState = typeof(Control).GetMethod("GetState", BindingFlags.Instance | BindingFlags.NonPublic);
                if (getState != null) return (bool)getState.Invoke(c, new object[] { 2 });
            }
            catch { }
            return c.Visible;
        }

        private static void RenderControlTree(Graphics g, Control c, int parentX, int parentY, bool isFormRoot)
        {
            if (!OwnVisible(c) && !isFormRoot) return;
            int x = parentX + (isFormRoot ? 0 : c.Left);
            int y = parentY + (isFormRoot ? 0 : c.Top);
            if (c.Width <= 0 || c.Height <= 0) return;
            // Leaf Windows common controls (TextBox, ListBox, etc.) render themselves via WM_PRINT.
            bool nativeLeaf = c.GetType().Assembly == typeof(Control).Assembly && c.Controls.Count == 0;
            GraphicsState st = g.Save();
            try
            {
                g.SetClip(new Rectangle(x, y, c.Width, c.Height), CombineMode.Intersect);
                g.TranslateTransform(x, y);
                if (nativeLeaf || c is TextBoxBase)
                {
                    using (Bitmap cb = new Bitmap(c.Width, c.Height, PixelFormat.Format32bppPArgb))
                    {
                        c.DrawToBitmap(cb, new Rectangle(0, 0, c.Width, c.Height));
                        g.DrawImageUnscaled(cb, 0, 0);
                    }
                }
                else
                {
                    InvokePaint(c, "OnPaintBackground", g, new Rectangle(0, 0, c.Width, c.Height));
                    InvokePaint(c, "OnPaint", g, new Rectangle(0, 0, c.Width, c.Height));
                }
            }
            catch { }
            g.Restore(st);
            // children are positioned relative to this control's client origin (minus auto-scroll offset)
            int scrollX = 0, scrollY = 0;
            ScrollableControl sc = c as ScrollableControl;
            if (sc != null) { scrollX = sc.AutoScrollPosition.X; scrollY = sc.AutoScrollPosition.Y; }
            foreach (Control child in c.Controls)
                RenderControlTree(g, child, x - scrollX, y - scrollY, false);
        }

        private static void PaintDirect(object target, Graphics g, Rectangle rect)
        {
            MethodInfo mi = target.GetType().GetMethod("OnPaint", BindingFlags.Instance | BindingFlags.NonPublic);
            if (mi == null) return;
            PaintEventArgs pe = new PaintEventArgs(g, rect);
            mi.Invoke(target, new object[] { pe });
        }

        private static void Save(Bitmap bmp, string path)
        {
            // Render at the host's native pixel count: the DPI-unaware shell is displayed
            // through Windows GDI scaling (1.75x on the current 2560x1600 @ 168 DPI screen).
            float scale = 1f;
            try
            {
                // A DPI-unaware GDI-scaled process sees virtual pixels; query the physical
                // desktop once under a temporarily per-monitor-aware thread context.
                Rectangle logical = Screen.PrimaryScreen.Bounds;
                IntPtr previous = Native.SetThreadDpiAwarenessContext(new IntPtr(-4));
                int physicalWidth = Native.GetSystemMetrics(0);
                int physicalHeight = Native.GetSystemMetrics(1);
                Native.SetThreadDpiAwarenessContext(previous);
                if (logical.Width > 0 && physicalWidth > logical.Width) scale = physicalWidth / (float)logical.Width;
                bool fullDesktop = bmp.Width == logical.Width && bmp.Height == logical.Height;
                if (fullDesktop && physicalWidth > 0 && physicalHeight > 0)
                {
                    using (Bitmap output = new Bitmap(physicalWidth, physicalHeight, PixelFormat.Format32bppArgb))
                    {
                        using (Graphics g = Graphics.FromImage(output))
                        {
                            g.Clear(Color.Transparent);
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.SmoothingMode = SmoothingMode.HighQuality;
                            g.CompositingQuality = CompositingQuality.HighQuality;
                            g.DrawImage(bmp, new Rectangle(0, 0, physicalWidth, physicalHeight));
                        }
                        output.Save(path, ImageFormat.Png);
                    }
                    return;
                }
            }
            catch { scale = 1f; }
            if (scale > 1.01f)
            {
                int w = (int)Math.Round(bmp.Width * scale), h = (int)Math.Round(bmp.Height * scale);
                using (Bitmap output = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(output))
                    {
                        g.Clear(Color.Transparent);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.CompositingQuality = CompositingQuality.HighQuality;
                        g.DrawImage(bmp, new Rectangle(0, 0, w, h));
                    }
                    output.Save(path, ImageFormat.Png);
                }
            }
            else bmp.Save(path, ImageFormat.Png);
        }
    }
}
