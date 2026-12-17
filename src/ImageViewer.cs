using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace LunaShell
{
    internal class ImageViewerCanvas : Control
    {
        private readonly XpImageViewerForm owner;

        public ImageViewerCanvas(XpImageViewerForm parent)
        {
            owner = parent;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(22, 22, 22);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Color.FromArgb(22, 22, 22));
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)), Color.FromArgb(47, 48, 52), Color.FromArgb(11, 12, 14), LinearGradientMode.Vertical))
                g.FillRectangle(bg, ClientRectangle);
            Image img = owner.DisplayImage;
            if (img == null)
            {
                DialogPaint.Text(g, "无法显示图片", Theme.FontHeading, Color.FromArgb(205, 208, 214), 0, Height / 2 - 18, Width, 24, StringAlignment.Center, StringAlignment.Center);
                return;
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float scale = owner.GetRenderScale(img.Size, ClientSize);
            float dw = img.Width * scale, dh = img.Height * scale;
            float x = (Width - dw) / 2f, y = (Height - dh) / 2f;
            // soft shadow
            for (int i = 4; i >= 1; i--)
            {
                RectangleF sr = new RectangleF(x - i, y - i + 2, dw + i * 2, dh + i * 2);
                if (sr.Width < 2 || sr.Height < 2) continue;
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(10, 0, 0, 0))) g.FillRectangle(sb, sr);
            }
            // draw only the visible part when zoomed in
            RectangleF dest = new RectangleF(x, y, dw, dh);
            g.DrawImage(img, dest);
            using (Pen border = new Pen(Color.FromArgb(160, 238, 240, 243), 1f)) g.DrawRectangle(border, x - 0.5f, y - 0.5f, dw + 1, dh + 1);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (e.Delta > 0) owner.ZoomStep(true); else owner.ZoomStep(false);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left) owner.ToggleFitActual();
        }
    }

    internal class XpImageViewerForm : XpWindowForm
    {
        private enum ToolAction { Prev, Next, ZoomIn, ZoomOut, Fit, Actual, RotateLeft, RotateRight, Delete, SaveAs }

        private class ToolDef { public ToolAction Action; public string Text; public Rectangle Rect; public bool Enabled; }
        private readonly List<ToolDef> tools = new List<ToolDef>();
        private readonly List<string> files = new List<string>();
        private Image image;
        private string currentPath = string.Empty;
        private int currentIndex = -1;
        private float zoom = 1f;
        private bool fitMode = true;
        private int hoverIndex = -1;
        private int pressedIndex = -1;
        private ImageViewerCanvas canvas;

        public Image DisplayImage { get { return image; } }
        public float ZoomFactor { get { return zoom; } }

        public XpImageViewerForm(string path)
        {
            IsDialogWindow = false;
            WindowIconKind = IconKind.ImageFile;
            CanResize = true; CanMaximize = true; CanMinimize = true;
            MinimumSize = new Size(560, 400);
            ClientSize = new Size(880, 650);
            Body.BackColor = Theme.WindowBg;
            canvas = new ImageViewerCanvas(this);
            Body.Controls.Add(canvas);
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintChrome(e.Graphics); };
            Body.MouseMove += Body_MouseMove;
            Body.MouseLeave += delegate { if (hoverIndex != -1) { hoverIndex = -1; Body.Invalidate(); } };
            Body.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressedIndex = HitTool(e.Location); Body.Invalidate(); } };
            Body.MouseUp += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                int p = pressedIndex; pressedIndex = -1; Body.Invalidate();
                if (p >= 0 && p == HitTool(e.Location) && p < tools.Count && tools[p].Enabled) ExecuteTool(tools[p].Action);
            };
            Body.Resize += delegate { LayoutCanvas(); };
            LayoutCanvas();
            LoadInitial(path);
        }

        public float GetRenderScale(Size imageSize, Size viewSize)
        {
            if (imageSize.Width <= 0 || imageSize.Height <= 0) return 1f;
            if (fitMode)
            {
                float s = Math.Min((viewSize.Width - 28f) / imageSize.Width, (viewSize.Height - 28f) / imageSize.Height);
                if (s > 1f) s = 1f;
                if (s <= 0f) s = 0.01f;
                return s;
            }
            return zoom;
        }

        private void LayoutCanvas()
        {
            if (canvas == null) return;
            canvas.SetBounds(0, 48, Body.ClientSize.Width, Math.Max(10, Body.ClientSize.Height - 48 - 24));
            UpdateTitle();
            Body.Invalidate();
        }

        private void UpdateTitle()
        {
            if (image == null || string.IsNullOrEmpty(currentPath)) return;
            string t = Path.GetFileName(currentPath) + " - Windows 图片和传真查看器";
            if (Text != t) Text = t;
        }

        private void LoadInitial(string path)
        {
            try
            {
                string dir = Path.GetDirectoryName(Path.GetFullPath(path));
                if (Directory.Exists(dir))
                {
                    foreach (string f in Directory.GetFiles(dir))
                    {
                        string ext = (Path.GetExtension(f) ?? string.Empty).ToLowerInvariant();
                        if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp" || ext == ".gif" || ext == ".webp" || ext == ".tif" || ext == ".tiff") files.Add(f);
                    }
                    files.Sort(FileOps.Natural);
                }
            }
            catch { }
            if (!files.Contains(path)) files.Insert(0, path);
            LoadAt(files.FindIndex(delegate(string p) { return string.Equals(p, path, StringComparison.OrdinalIgnoreCase); }));
        }

        private void LoadAt(int index)
        {
            if (index < 0 || index >= files.Count) return;
            try
            {
                Image loaded;
                using (FileStream fs = new FileStream(files[index], FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image tmp = Image.FromStream(fs))
                    loaded = new Bitmap(tmp);
                if (image != null) image.Dispose();
                image = loaded;
                currentIndex = index;
                currentPath = files[index];
                fitMode = true; zoom = 1f;
                Text = Path.GetFileName(currentPath) + " - Windows 图片和传真查看器";
                hoverIndex = -1; pressedIndex = -1;
                canvas.Invalidate();
                Body.Invalidate();
            }
            catch (Exception ex)
            {
                XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "无法打开图片“" + Path.GetFileName(files[index]) + "”。\r\n" + ex.Message, "Windows 图片和传真查看器");
            }
        }

        private void ExecuteTool(ToolAction action)
        {
            if (action == ToolAction.Prev) { if (currentIndex > 0) LoadAt(currentIndex - 1); return; }
            if (action == ToolAction.Next) { if (currentIndex < files.Count - 1) LoadAt(currentIndex + 1); return; }
            if (action == ToolAction.ZoomIn) { ZoomStep(true); return; }
            if (action == ToolAction.ZoomOut) { ZoomStep(false); return; }
            if (action == ToolAction.Fit) { fitMode = true; zoom = 1f; canvas.Invalidate(); Body.Invalidate(); return; }
            if (action == ToolAction.Actual) { fitMode = false; zoom = 1f; canvas.Invalidate(); Body.Invalidate(); return; }
            if (action == ToolAction.RotateLeft) { Rotate(-90); return; }
            if (action == ToolAction.RotateRight) { Rotate(90); return; }
            if (action == ToolAction.Delete) { DeleteCurrent(); return; }
            if (action == ToolAction.SaveAs) { SaveAs(); return; }
        }

        public void ZoomStep(bool zoomIn)
        {
            if (image == null) return;
            float current = fitMode ? GetRenderScale(image.Size, canvas.ClientSize) : zoom;
            current = zoomIn ? current * 1.25f : current / 1.25f;
            current = Math.Max(0.05f, Math.Min(8f, current));
            fitMode = false; zoom = current;
            canvas.Invalidate();
            Body.Invalidate();
        }

        public void ToggleFitActual()
        {
            if (image == null) return;
            if (fitMode) { fitMode = false; zoom = 1f; } else { fitMode = true; zoom = 1f; }
            canvas.Invalidate(); Body.Invalidate();
        }

        private void Rotate(float angle)
        {
            if (image == null) return;
            try
            {
                Bitmap old = (Bitmap)image;
                Bitmap rotated = angle < 0 ? new Bitmap(old.Height, old.Width, PixelFormat.Format32bppArgb) : new Bitmap(old.Height, old.Width, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(rotated))
                {
                    g.Clear(angle < 0 ? Color.Transparent : Color.Transparent);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    if (angle > 0)
                    {
                        g.TranslateTransform(rotated.Width, 0);
                        g.RotateTransform(90);
                    }
                    else
                    {
                        g.TranslateTransform(0, rotated.Height);
                        g.RotateTransform(-90);
                    }
                    g.DrawImage(old, new Rectangle(0, 0, old.Width, old.Height));
                }
                image = rotated;
                old.Dispose();
                canvas.Invalidate();
                Body.Invalidate();
            }
            catch (Exception ex) { XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "无法旋转图片：\r\n" + ex.Message, "Windows 图片和传真查看器"); }
        }

        private void DeleteCurrent()
        {
            if (image == null || currentIndex < 0) return;
            string name = Path.GetFileName(currentPath);
            if (XpMessageBox.Show(Core.Shell.GetDialogOwner(this), "确实要将“" + name + "”放入回收站吗？", "确认删除", XpMessageButtons.YesNo, XpMessageIcon.Question) != DialogResult.Yes) return;
            List<string> one = new List<string>(); one.Add(currentPath);
            if (!FileOps.RecyclePaths(Core.Shell.GetDialogOwner(this), one)) return;
            files.RemoveAt(currentIndex);
            if (files.Count == 0)
            {
                if (image != null) { image.Dispose(); image = null; }
                Close();
                return;
            }
            int next = Math.Min(currentIndex, files.Count - 1);
            LoadAt(next);
        }

        private void SaveAs()
        {
            if (image == null) return;
            string dir = Path.GetDirectoryName(currentPath);
            string name = Path.GetFileNameWithoutExtension(currentPath) + " - 副本.png";
            string path = XpFileDialog.ShowSave(Core.Shell.GetDialogOwner(this), "图片另存为", dir, name, "PNG 图像 (*.png)", ".png");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                string ext = (Path.GetExtension(path) ?? string.Empty).ToLowerInvariant();
                ImageFormat fmt = ImageFormat.Png;
                if (ext == ".jpg" || ext == ".jpeg") fmt = ImageFormat.Jpeg;
                else if (ext == ".bmp") fmt = ImageFormat.Bmp;
                else if (ext == ".gif") fmt = ImageFormat.Gif;
                else if (ext == ".tif" || ext == ".tiff") fmt = ImageFormat.Tiff;
                image.Save(path, fmt);
                XpMessageBox.Info(Core.Shell.GetDialogOwner(this), "图片已保存为：\r\n" + path, "图片另存为");
            }
            catch (Exception ex) { XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "保存图片时出错：\r\n" + ex.Message, "图片另存为"); }
        }

        private void BuildTools()
        {
            if (tools.Count > 0) return;
            ToolDef[] defs = new ToolDef[] {
                new ToolDef { Action = ToolAction.Prev, Text = "上一个" }, new ToolDef { Action = ToolAction.Next, Text = "下一个" }, new ToolDef { Action = ToolAction.ZoomIn, Text = "放大" },
                new ToolDef { Action = ToolAction.ZoomOut, Text = "缩小" }, new ToolDef { Action = ToolAction.Fit, Text = "最佳匹配" }, new ToolDef { Action = ToolAction.Actual, Text = "实际大小" },
                new ToolDef { Action = ToolAction.RotateLeft, Text = "向左旋转" }, new ToolDef { Action = ToolAction.RotateRight, Text = "向右旋转" }, new ToolDef { Action = ToolAction.Delete, Text = "删除" }, new ToolDef { Action = ToolAction.SaveAs, Text = "另存为" }
            };
            int x = 10;
            foreach (ToolDef d in defs)
            {
                int w = Math.Max(58, TextRenderer.MeasureText(d.Text, Theme.FontUi).Width + 16);
                d.Rect = new Rectangle(x, 2, w, 44);
                tools.Add(d); x += w + 2;
            }
        }

        private int HitTool(Point p)
        {
            BuildTools();
            for (int i = 0; i < tools.Count; i++) if (tools[i].Rect.Contains(p)) return i;
            return -1;
        }

        private void UpdateToolStates()
        {
            BuildTools();
            foreach (ToolDef d in tools)
            {
                if (d.Action == ToolAction.Prev) d.Enabled = image != null && currentIndex > 0;
                else if (d.Action == ToolAction.Next) d.Enabled = image != null && currentIndex < files.Count - 1;
                else d.Enabled = image != null;
            }
        }

        private void Body_MouseMove(object sender, MouseEventArgs e)
        {
            int h = HitTool(e.Location);
            UpdateToolStates();
            bool enabled = h >= 0 && tools[h].Enabled;
            if (h != hoverIndex) { hoverIndex = h; Body.Cursor = enabled ? Cursors.Hand : Cursors.Default; Body.Invalidate(); }
        }

        private void PaintChrome(Graphics g)
        {
            g.Clear(Theme.WindowBg);
            Theme.ConfigureGraphics(g);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            BuildTools();
            UpdateToolStates();
            int w = Body.Width, h = Body.Height;
            // toolbar
            Rectangle bar = new Rectangle(0, 0, w, 48);
            Theme.FillVGrad(g, bar, Color.FromArgb(248, 246, 239), Color.FromArgb(227, 224, 211));
            using (Pen bottom = new Pen(Color.FromArgb(186, 182, 168))) g.DrawLine(bottom, 0, 47, w, 47);
            using (Pen hi = new Pen(Color.FromArgb(255, 255, 252))) g.DrawLine(hi, 0, 0, w, 0);
            using (Pen sep = new Pen(Color.FromArgb(197, 193, 180))) g.DrawLine(sep, 6, 7, w - 6, 7);
            for (int i = 0; i < tools.Count; i++)
            {
                ToolDef d = tools[i];
                bool hot = i == hoverIndex && d.Enabled;
                bool pressed = i == pressedIndex && d.Enabled;
                if (hot)
                {
                    using (GraphicsPath p = Theme.RoundRect(new RectangleF(d.Rect.X, d.Rect.Y, d.Rect.Width, d.Rect.Height), 3f))
                    using (LinearGradientBrush hb = new LinearGradientBrush(new Rectangle(d.Rect.X, d.Rect.Y, d.Rect.Width, d.Rect.Height + 1), pressed ? Color.FromArgb(255, 224, 150) : Color.FromArgb(255, 255, 250), pressed ? Color.FromArgb(245, 187, 74) : Color.FromArgb(255, 235, 177), LinearGradientMode.Vertical)) g.FillPath(hb, p);
                    using (GraphicsPath p = Theme.RoundRect(new RectangleF(d.Rect.X, d.Rect.Y, d.Rect.Width, d.Rect.Height), 3f))
                    using (Pen pen = new Pen(Color.FromArgb(230, 164, 60))) g.DrawPath(pen, p);
                }
                DrawToolGlyph(g, d.Action, new Rectangle(d.Rect.X + (d.Rect.Width - 24) / 2, d.Rect.Y + 1, 24, 24), d.Enabled);
                TextRenderer.DrawText(g, d.Text, Theme.FontUi, new Rectangle(d.Rect.X, d.Rect.Y + 27, d.Rect.Width, 15), d.Enabled ? Theme.ControlText : Color.FromArgb(151, 148, 141), TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                if (i == 1 || i == 5 || i == 7) using (Pen vs = new Pen(Color.FromArgb(201, 197, 184))) g.DrawLine(vs, d.Rect.Right + 4, 10, d.Rect.Right + 4, 38);
            }
            // info strip
            Rectangle info = new Rectangle(0, h - 24, w, 24);
            Theme.FillVGrad(g, info, Color.FromArgb(244, 242, 234), Color.FromArgb(225, 222, 209));
            using (Pen top = new Pen(Color.FromArgb(186, 182, 168))) g.DrawLine(top, 0, info.Y, w, info.Y);
            if (image != null)
            {
                float scale = fitMode ? GetRenderScale(image.Size, canvas.ClientSize) : zoom;
                int pct = (int)Math.Round(scale * 100f);
                string left = Path.GetFileName(currentPath) + "    " + image.Width + " × " + image.Height + " 像素    " + pct.ToString() + "%";
                string right = "第 " + (currentIndex + 1).ToString() + " 张，共 " + files.Count.ToString() + " 张";
                DialogPaint.Text(g, left, Theme.FontUi, Theme.ControlText, 10, info.Y, w - 190, 24, StringAlignment.Near, StringAlignment.Center);
                DialogPaint.Text(g, right, Theme.FontUi, Theme.ControlText, w - 190, info.Y, 180, 24, StringAlignment.Far, StringAlignment.Center);
            }
        }

        private void DrawToolGlyph(Graphics g, ToolAction action, Rectangle r, bool enabled)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            if (action == ToolAction.Prev) { DrawIconWithFade(g, IconKind.Back, r, enabled); return; }
            if (action == ToolAction.Next) { DrawIconWithFade(g, IconKind.Forward, r, enabled); return; }
            if (action == ToolAction.Fit) { DrawIconWithFade(g, IconKind.View, r, enabled); return; }
            if (action == ToolAction.Actual) { DrawIconWithFade(g, IconKind.Window, r, enabled); return; }
            if (action == ToolAction.Delete) { DrawIconWithFade(g, IconKind.Delete, r, enabled); return; }
            if (action == ToolAction.SaveAs) { DrawIconWithFade(g, IconKind.Notepad, r, enabled); return; }
            if (action == ToolAction.RotateLeft || action == ToolAction.RotateRight)
            {
                Color c = enabled ? Color.FromArgb(38, 101, 207) : Color.FromArgb(157, 164, 176);
                using (Pen pen = new Pen(c, 3.2f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    RectangleF arc = new RectangleF(r.X + 4, r.Y + 5, 16, 15);
                    if (action == ToolAction.RotateLeft)
                    {
                        g.DrawArc(pen, arc, -40, 265);
                        using (SolidBrush b = new SolidBrush(c)) g.FillPolygon(b, new PointF[] { new PointF(r.X + 3, r.Y + 11), new PointF(r.X + 11, r.Y + 5), new PointF(r.X + 12, r.Y + 15) });
                    }
                    else
                    {
                        g.DrawArc(pen, arc, 140, -265);
                        using (SolidBrush b = new SolidBrush(c)) g.FillPolygon(b, new PointF[] { new PointF(r.X + 21, r.Y + 11), new PointF(r.X + 13, r.Y + 5), new PointF(r.X + 12, r.Y + 15) });
                    }
                }
                using (SolidBrush inner = new SolidBrush(enabled ? Color.FromArgb(235, 244, 255) : Color.FromArgb(217, 220, 226))) g.FillPolygon(inner, new PointF[] { new PointF(r.X + 9, r.Y + 10), new PointF(r.X + 15, r.Y + 8), new PointF(r.X + 15, r.Y + 14) });
                return;
            }
            // magnifier with + / -
            DrawIconWithFade(g, IconKind.Search, r, enabled);
            Color badge = enabled ? Color.FromArgb(38, 142, 48) : Color.FromArgb(160, 164, 170);
            using (Pen bp = new Pen(badge, 2.4f))
            {
                bp.StartCap = LineCap.Round; bp.EndCap = LineCap.Round;
                g.DrawLine(bp, r.Right - 8, r.Bottom - 7, r.Right - 1, r.Bottom - 7);
                if (action == ToolAction.ZoomIn) g.DrawLine(bp, r.Right - 4.5f, r.Bottom - 10.5f, r.Right - 4.5f, r.Bottom - 3.5f);
            }
        }

        private void DrawIconWithFade(Graphics g, IconKind icon, Rectangle r, bool enabled)
        {
            Image img = XpIcons.Get(icon, 24);
            if (enabled) { g.DrawImage(img, r); return; }
            using (ImageAttributes ia = new ImageAttributes())
            {
                ColorMatrix cm = new ColorMatrix(new float[][] {
                    new float[] { 0.48f, 0, 0, 0, 0 }, new float[] { 0, 0.48f, 0, 0, 0 }, new float[] { 0, 0, 0.48f, 0, 0 },
                    new float[] { 0, 0, 0, 0.46f, 0 }, new float[] { 0.50f, 0.50f, 0.50f, 0, 1 } });
                ia.SetColorMatrix(cm);
                g.DrawImage(img, new Rectangle(r.X, r.Y, r.Width, r.Height), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Left) { ExecuteTool(ToolAction.Prev); return true; }
            if (keyData == Keys.Right) { ExecuteTool(ToolAction.Next); return true; }
            if (keyData == Keys.Add || keyData == Keys.Oemplus) { ZoomStep(true); return true; }
            if (keyData == Keys.Subtract || keyData == Keys.OemMinus) { ZoomStep(false); return true; }
            if (keyData == (Keys.Control | Keys.D0) || keyData == (Keys.Control | Keys.NumPad0)) { ExecuteTool(ToolAction.Fit); return true; }
            if (keyData == (Keys.Control | Keys.S)) { SaveAs(); return true; }
            if (keyData == Keys.Delete) { DeleteCurrent(); return true; }
            if (keyData == Keys.F1) { Core.Shell.ShowHelp(Core.Shell.GetDialogOwner(this)); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (image != null) { image.Dispose(); image = null; }
            base.OnFormClosed(e);
        }
    }
}
