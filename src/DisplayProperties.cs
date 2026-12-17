using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace LunaShell
{
    internal class DisplayPreviewBox : Control
    {
        public ShellSettings Pending;

        public DisplayPreviewBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.WindowBg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            g.Clear(Theme.WindowBg);
            int w = Width, h = Height;
            int mw = Math.Min(294, w - 60), mh = Math.Min(180, h - 42);
            Rectangle outer = new Rectangle((w - mw) / 2, 6, mw, mh);
            int cx = outer.X + outer.Width / 2;
            // shadow and stand
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(35, 0, 0, 0))) g.FillEllipse(sh, cx - mw * 0.31f, outer.Bottom + 23, mw * 0.62f, 11);
            using (GraphicsPath stand = new GraphicsPath())
            {
                stand.AddPolygon(new PointF[] { new PointF(cx - mw * 0.11f, outer.Bottom - 2), new PointF(cx + mw * 0.11f, outer.Bottom - 2), new PointF(cx + mw * 0.17f, outer.Bottom + 24), new PointF(cx - mw * 0.17f, outer.Bottom + 24) });
                using (LinearGradientBrush sb = new LinearGradientBrush(new RectangleF(cx - mw * 0.2f, outer.Bottom - 2, mw * 0.4f, 28), Color.FromArgb(242, 239, 227), Color.FromArgb(139, 132, 114), LinearGradientMode.Horizontal)) g.FillPath(sb, stand);
                using (Pen sp = new Pen(Color.FromArgb(103, 98, 84), 1.4f)) g.DrawPath(sp, stand);
            }
            using (GraphicsPath basep = Theme.RoundRect(new RectangleF(cx - mw * 0.25f, outer.Bottom + 22, mw * 0.5f, 10), 4f))
            {
                using (LinearGradientBrush bb = new LinearGradientBrush(new RectangleF(cx - mw * 0.25f, outer.Bottom + 22, mw * 0.5f, 11), Color.FromArgb(243, 240, 229), Color.FromArgb(129, 123, 106), LinearGradientMode.Vertical)) g.FillPath(bb, basep);
                using (Pen bp = new Pen(Color.FromArgb(91, 86, 74), 1.3f)) g.DrawPath(bp, basep);
            }
            // monitor shell
            using (GraphicsPath shell = Theme.RoundRect(new RectangleF(outer.X, outer.Y, outer.Width, outer.Height), 11f))
            {
                using (LinearGradientBrush sb = new LinearGradientBrush(new Rectangle(outer.X, outer.Y, outer.Width, outer.Height + 1), Color.FromArgb(252, 250, 241), Color.FromArgb(151, 145, 125), LinearGradientMode.Vertical))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { Color.FromArgb(252, 250, 241), Color.FromArgb(214, 209, 192), Color.FromArgb(151, 145, 125) };
                    cb.Positions = new float[] { 0f, 0.55f, 1f };
                    sb.InterpolationColors = cb;
                    g.FillPath(sb, shell);
                }
                using (Pen pen = new Pen(Color.FromArgb(86, 81, 67), 2f)) g.DrawPath(pen, shell);
                using (Pen hi = new Pen(Color.FromArgb(190, 255, 255, 249), 1.4f)) g.DrawArc(hi, outer.X + 4, outer.Y + 3, outer.Width - 8, outer.Height - 10, 200, 80);
            }
            // screen
            int inset = Math.Max(13, mw / 18);
            Rectangle screen = new Rectangle(outer.X + inset, outer.Y + 14, outer.Width - inset * 2, outer.Height - 48);
            using (GraphicsPath sp = Theme.RoundRect(new RectangleF(screen.X, screen.Y, screen.Width, screen.Height), 6f))
            {
                GraphicsState st = g.Save();
                g.SetClip(sp);
                if (Pending != null) WallpaperPainter.PaintDesktop(g, screen, Pending);
                else { using (SolidBrush b = new SolidBrush(Color.FromArgb(49, 115, 220))) g.FillRectangle(b, screen); }
                using (LinearGradientBrush gl = new LinearGradientBrush(new Rectangle(screen.X, screen.Y, screen.Width, (int)(screen.Height * 0.45f)), Color.FromArgb(38, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical)) g.FillRectangle(gl, screen.X, screen.Y, screen.Width, (int)(screen.Height * 0.45f));
                g.Restore(st);
                using (Pen frame = new Pen(Color.FromArgb(40, 38, 31), 4f)) g.DrawPath(frame, sp);
                using (Pen inner = new Pen(Color.FromArgb(126, 119, 102), 1.2f)) g.DrawPath(inner, sp);
            }
            // bezel details
            using (SolidBrush led = new SolidBrush(Color.FromArgb(88, 221, 86))) g.FillEllipse(led, outer.Right - 21, outer.Bottom - 20, 5, 5);
            using (Pen ledp = new Pen(Color.FromArgb(23, 91, 32), 1f)) g.DrawEllipse(ledp, outer.Right - 21, outer.Bottom - 20, 5, 5);
            using (Font f = new Font("Tahoma", 7f, FontStyle.Bold))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(125, 119, 100)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                g.DrawString("L U N A", f, tb, new RectangleF(outer.X, outer.Bottom - 27, outer.Width, 16), sf);
            }
        }
    }

    internal class XpDisplayPropertiesDialog : XpWindowForm
    {
        private ShellSettings pending;
        private ShellSettings baseline;
        private readonly string[] tabs = new string[] { "主题", "桌面", "屏幕保护程序", "外观", "设置" };
        private readonly Rectangle[] tabRects = new Rectangle[5];
        private int activeTab = 1;
        private int hoverTab = -1;

        private DisplayPreviewBox preview;
        private ListBox wallpaperList;
        private XpButton browseButton;
        private XpButton posButton;
        private XpButton screenSaverButton;
        private XpButton displaySettingsButton;
        private XpButton okButton;
        private XpButton cancelButton;
        private XpButton applyButton;
        private readonly List<WallpaperInfo> listEntries = new List<WallpaperInfo>();
        private bool blockListEvents;

        public XpDisplayPropertiesDialog()
        {
            IsDialogWindow = true;
            WindowIconKind = IconKind.Display;
            Text = "显示 属性";
            SetFixedSize(504, 604);
            pending = Core.Settings.Clone();
            baseline = Core.Settings.Clone();

            int tx = 14;
            for (int i = 0; i < tabs.Length; i++)
            {
                int tw = TextRenderer.MeasureText(tabs[i], Theme.FontUi).Width + 20;
                tabRects[i] = new Rectangle(tx, 6, tw, 26);
                tx += tw + 2;
            }

            preview = new DisplayPreviewBox();
            preview.Location = new Point(10, 36);
            preview.Size = new Size(Body.Width - 20, 236);
            preview.Pending = pending;
            Body.Controls.Add(preview);

            wallpaperList = new ListBox();
            wallpaperList.Location = new Point(22, 310);
            wallpaperList.Size = new Size(258, 204);
            wallpaperList.IntegralHeight = false;
            wallpaperList.DrawMode = DrawMode.OwnerDrawFixed;
            wallpaperList.ItemHeight = 52;
            wallpaperList.BackColor = Color.White;
            wallpaperList.ForeColor = Theme.ControlText;
            wallpaperList.BorderStyle = BorderStyle.FixedSingle;
            wallpaperList.Font = Theme.CloneFont(Theme.FontUi);
            wallpaperList.DrawItem += WallpaperList_DrawItem;
            wallpaperList.SelectedIndexChanged += WallpaperList_SelectedIndexChanged;
            Body.Controls.Add(wallpaperList);

            browseButton = new XpButton();
            browseButton.Text = "浏览(B)..."; browseButton.Size = new Size(116, 24); browseButton.Location = new Point(294, 316); browseButton.BackColor = Theme.WindowBg;
            browseButton.Click += delegate { BrowseWallpaper(); };
            Body.Controls.Add(browseButton);

            posButton = new XpButton();
            posButton.Size = new Size(116, 24); posButton.Location = new Point(294, 378); posButton.BackColor = Theme.WindowBg;
            posButton.Click += delegate
            {
                pending.WallpaperStyle = pending.WallpaperStyle == 0 ? 2 : (pending.WallpaperStyle == 2 ? 1 : 0);
                UpdatePositionText();
                preview.Invalidate();
                UpdateButtons();
            };
            Body.Controls.Add(posButton);

            screenSaverButton = new XpButton();
            screenSaverButton.Text = "打开屏幕保护程序设置"; screenSaverButton.Size = new Size(190, 24); screenSaverButton.Location = new Point(28, 404); screenSaverButton.BackColor = Theme.WindowBg;
            screenSaverButton.Click += delegate { OpenExternalSettings("control.exe", "desk.cpl,,@screensaver"); };
            screenSaverButton.Visible = false;
            Body.Controls.Add(screenSaverButton);

            displaySettingsButton = new XpButton();
            displaySettingsButton.Text = "打开 Windows 11 显示设置"; displaySettingsButton.Size = new Size(210, 24); displaySettingsButton.Location = new Point(28, 402); displaySettingsButton.BackColor = Theme.WindowBg;
            displaySettingsButton.Click += delegate { OpenExternalSettings("ms-settings:display", null); };
            displaySettingsButton.Visible = false;
            Body.Controls.Add(displaySettingsButton);

            okButton = new XpButton();
            okButton.Text = "确定"; okButton.Size = new Size(82, 24); okButton.Location = new Point(Body.Width - 16 - 82, Body.Height - 36); okButton.BackColor = Theme.WindowBg; okButton.IsDefault = true;
            okButton.Click += delegate { if (HasChanges()) ApplyPending(); DialogResult = DialogResult.OK; Close(); };
            Body.Controls.Add(okButton);

            cancelButton = new XpButton();
            cancelButton.Text = "取消"; cancelButton.Size = new Size(82, 24); cancelButton.Location = new Point(Body.Width - 16 - 82 * 2 - 8, Body.Height - 36); cancelButton.BackColor = Theme.WindowBg; cancelButton.DialogResult = DialogResult.Cancel;
            Body.Controls.Add(cancelButton);

            applyButton = new XpButton();
            applyButton.Text = "应用(A)"; applyButton.Size = new Size(82, 24); applyButton.Location = new Point(Body.Width - 16 - 82 * 3 - 16, Body.Height - 36); applyButton.BackColor = Theme.WindowBg;
            applyButton.Click += delegate { if (HasChanges()) ApplyPending(); };
            Body.Controls.Add(applyButton);

            AcceptButton = okButton;
            CancelButton = cancelButton;
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintBody(e.Graphics); };
            Body.MouseMove += Body_MouseMove;
            Body.MouseLeave += delegate { if (hoverTab != -1) { hoverTab = -1; Body.Invalidate(); } };
            Body.MouseUp += Body_MouseUp;

            LoadWallpapers();
            UpdatePositionText();
            UpdateTabVisibility();
            UpdateButtons();
        }

        private void OpenExternalSettings(string file, string args)
        {
            try
            {
                System.Diagnostics.ProcessStartInfo psi = args == null ? new System.Diagnostics.ProcessStartInfo(file) : new System.Diagnostics.ProcessStartInfo(file, args);
                psi.UseShellExecute = true;
                System.Diagnostics.Process.Start(psi);
            }
            catch (Exception ex) { XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "无法打开系统设置。\r\n" + ex.Message, "显示 属性"); }
        }

        private void LoadWallpapers()
        {
            blockListEvents = true;
            listEntries.Clear();
            wallpaperList.Items.Clear();
            foreach (WallpaperInfo w in Wallpapers.All) { listEntries.Add(w); wallpaperList.Items.Add(w.DisplayName); }
            bool hasCustom = pending.Wallpaper == "custom" || (!string.IsNullOrEmpty(pending.CustomWallpaperPath) && File.Exists(pending.CustomWallpaperPath));
            if (hasCustom)
            {
                string nm = string.IsNullOrEmpty(pending.CustomWallpaperPath) ? "自定义图片" : "自定义图片: " + Path.GetFileName(pending.CustomWallpaperPath);
                WallpaperInfo ci = new WallpaperInfo("custom", nm);
                listEntries.Add(ci); wallpaperList.Items.Add(nm);
            }
            int sel = 0;
            for (int i = 0; i < listEntries.Count; i++) if (listEntries[i].Key == pending.Wallpaper) { sel = i; break; }
            wallpaperList.SelectedIndex = sel;
            blockListEvents = false;
        }

        private void WallpaperList_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= listEntries.Count) return;
            bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Rectangle b = e.Bounds;
            using (SolidBrush bg = new SolidBrush(sel ? Theme.SelectionBlue : Color.White)) e.Graphics.FillRectangle(bg, b);
            string key = listEntries[e.Index].Key;
            gfxDrawThumb(e.Graphics, new Rectangle(b.X + 4, b.Y + 6, 64, 40), key);
            using (Pen pen = new Pen(Color.FromArgb(104, 115, 132))) e.Graphics.DrawRectangle(pen, b.X + 4, b.Y + 6, 63, 39);
            using (Font f = sel ? Theme.FontUiBold : Theme.FontUi)
                TextRenderer.DrawText(e.Graphics, listEntries[e.Index].DisplayName, f, new Rectangle(b.X + 74, b.Y, b.Width - 77, b.Height), sel ? Color.White : Theme.ControlText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            using (Pen sep = new Pen(Color.FromArgb(229, 233, 239))) e.Graphics.DrawLine(sep, b.X + 4, b.Bottom - 1, b.Right - 4, b.Bottom - 1);
        }

        private void gfxDrawThumb(Graphics g, Rectangle dest, string key)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            if (key == "custom")
            {
                ShellSettings tmp = pending.Clone();
                tmp.Wallpaper = "custom";
                try { WallpaperPainter.PaintDesktop(g, dest, tmp); }
                catch { using (SolidBrush b = new SolidBrush(Color.FromArgb(52, 107, 180))) g.FillRectangle(b, dest); }
            }
            else
            {
                Bitmap bmp = WallpaperPainter.GetProcedural(key, dest.Size);
                g.DrawImageUnscaled(bmp, dest.Location);
            }
        }

        private void WallpaperList_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (blockListEvents) return;
            int idx = wallpaperList.SelectedIndex;
            if (idx < 0 || idx >= listEntries.Count) return;
            pending.Wallpaper = listEntries[idx].Key;
            if (pending.Wallpaper == "custom" && string.IsNullOrEmpty(pending.CustomWallpaperPath)) return;
            preview.Invalidate();
            UpdateButtons();
        }

        private void BrowseWallpaper()
        {
            string start = string.IsNullOrEmpty(pending.CustomWallpaperPath) ? Environment.GetFolderPath(Environment.SpecialFolder.MyPictures) : Path.GetDirectoryName(pending.CustomWallpaperPath);
            string path = XpFileDialog.ShowOpen(Core.Shell.GetDialogOwner(this), "浏览", start, "图像文件 (*.bmp;*.jpg;*.jpeg;*.png;*.gif)");
            if (string.IsNullOrEmpty(path)) return;
            pending.CustomWallpaperPath = path;
            pending.Wallpaper = "custom";
            LoadWallpapers();
            preview.Invalidate();
            UpdateButtons();
        }

        private void UpdatePositionText()
        {
            posButton.Text = pending.WallpaperStyle == 1 ? "平铺" : (pending.WallpaperStyle == 2 ? "居中" : "拉伸");
        }

        private void UpdateButtons()
        {
            applyButton.Enabled = HasChanges();
            bool isDesktop = activeTab == 1;
            wallpaperList.Visible = isDesktop;
            browseButton.Visible = isDesktop;
            posButton.Visible = isDesktop;
            // Strong XP takeover: these legacy controls must never re-open Windows 11
            // Settings / control.exe applets. The tabs now explain the XP-side behaviour.
            screenSaverButton.Visible = false;
            displaySettingsButton.Visible = false;
        }

        private void UpdateTabVisibility()
        {
            UpdateButtons();
            Body.Invalidate();
            preview.Invalidate();
        }

        private bool HasChanges()
        {
            return pending.Wallpaper != baseline.Wallpaper || pending.WallpaperStyle != baseline.WallpaperStyle || pending.CustomWallpaperPath != baseline.CustomWallpaperPath;
        }

        private void ApplyPending()
        {
            Core.Settings.Wallpaper = pending.Wallpaper;
            Core.Settings.WallpaperStyle = pending.WallpaperStyle;
            Core.Settings.CustomWallpaperPath = pending.CustomWallpaperPath;
            Core.Shell.ApplySettings();
            baseline = pending.Clone();
            if (pending.Wallpaper == "custom" && !string.IsNullOrEmpty(pending.CustomWallpaperPath)) pending.CustomWallpaperPath = Core.Settings.CustomWallpaperPath;
            WallpaperPainter.Invalidate();
            preview.Invalidate();
            wallpaperList.Invalidate();
            Body.Invalidate();
            UpdateButtons();
        }

        private void Body_MouseMove(object sender, MouseEventArgs e)
        {
            int h = -1;
            for (int i = 0; i < tabRects.Length; i++) if (tabRects[i].Contains(e.Location)) { h = i; break; }
            if (h != hoverTab) { hoverTab = h; Body.Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Body.Invalidate(new Rectangle(0, 0, Body.Width, 34)); }
        }

        private void Body_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < tabRects.Length; i++)
            {
                if (tabRects[i].Contains(e.Location))
                {
                    if (activeTab != i) { activeTab = i; UpdateTabVisibility(); }
                    return;
                }
            }
        }

        private void PaintBody(Graphics g)
        {
            g.Clear(Theme.WindowBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // tab strip
            for (int i = 0; i < tabs.Length; i++)
            {
                Rectangle r = tabRects[i];
                bool sel = i == activeTab;
                bool hot = i == hoverTab;
                int y = sel ? r.Y : r.Y + 3;
                Rectangle tr = new Rectangle(r.X, y, r.Width, 26 + (sel ? 4 : 0));
                using (GraphicsPath p = new GraphicsPath())
                {
                    p.AddArc(tr.X, tr.Y, 6, 6, 180, 90);
                    p.AddArc(tr.Right - 6, tr.Y, 6, 6, 270, 90);
                    p.AddLine(tr.Right, tr.Bottom, tr.X, tr.Bottom);
                    p.CloseFigure();
                    using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(tr.X, tr.Y, tr.Width, tr.Height + 1), sel ? Color.FromArgb(255, 255, 253) : (hot ? Color.FromArgb(255, 248, 226) : Color.FromArgb(242, 240, 232)), sel ? Theme.WindowBg : Color.FromArgb(221, 218, 205), LinearGradientMode.Vertical)) g.FillPath(b, p);
                    using (Pen pen = new Pen(sel ? Color.FromArgb(219, 146, 34) : Color.FromArgb(166, 163, 151))) g.DrawPath(pen, p);
                }
                DialogPaint.Text(g, tabs[i], sel ? Theme.FontUiBold : Theme.FontUi, Theme.ControlText, tr.X, tr.Y + (sel ? 0 : 1), tr.Width, 24, StringAlignment.Center, StringAlignment.Center);
            }
            // tab content
            if (activeTab == 1)
            {
                DialogPaint.Text(g, "背景(B):", Theme.FontUi, Theme.ControlText, 24, 286, 120, 20, StringAlignment.Near, StringAlignment.Center);
                DialogPaint.Text(g, "位置(P):", Theme.FontUi, Theme.ControlText, 294, 352, 120, 20, StringAlignment.Near, StringAlignment.Center);
                DialogPaint.Wrap(g, "选择一幅图片作为桌面背景。\r\n单击“浏览”可以使用自己的图片。", Theme.FontSmall, Color.FromArgb(86, 93, 108), 294, 414, 174, 50);
                using (Pen sep = new Pen(Color.FromArgb(204, 201, 188))) g.DrawLine(sep, 294, 472, Body.Width - 20, 472);
                DialogPaint.Wrap(g, "提示：单击“应用”可立即预览桌面效果。", Theme.FontSmall, Color.FromArgb(120, 126, 139), 294, 480, 172, 38);
            }
            else if (activeTab == 0)
            {
                DialogPaint.Text(g, "主题(T):", Theme.FontUi, Theme.ControlText, 28, 294, 100, 22, StringAlignment.Near, StringAlignment.Center);
                DrawValueBox(g, new Rectangle(112, 292, 280, 26), "Windows XP (Luna 蓝)");
                DialogPaint.Text(g, "主题是桌面背景、图标、字体、颜色和鼠标指针等桌面元素的组合。", Theme.FontUi, Theme.ControlText, 28, 336, 436, 22, StringAlignment.Near, StringAlignment.Center);
                DialogPaint.Wrap(g, "LunaShell XP 当前提供经典的 Windows XP Luna 蓝色主题。任务栏、开始菜单、窗口标题栏、按钮、菜单和所有内置应用都由程序实时自绘，无需安装第三方主题补丁。\r\n\r\n单击“桌面”选项卡可更换壁纸；单击“外观”选项卡可查看当前外观设置。", Theme.FontSmall, Color.FromArgb(72, 80, 96), 28, 370, 434, 120);
            }
            else if (activeTab == 2)
            {
                DialogPaint.Text(g, "屏幕保护程序(S):", Theme.FontUi, Theme.ControlText, 28, 294, 120, 22, StringAlignment.Near, StringAlignment.Center);
                DrawValueBox(g, new Rectangle(158, 292, 286, 26), "由 Windows 11 管理");
            DialogPaint.Wrap(g, "XP 接管模式下，Windows 11 的现代屏幕保护程序设置页面已被屏蔽。\r\n\r\n锁屏、登录界面和电源管理不属于 LunaShell XP；Windows 11 的锁屏超时与显示器关闭时间仍按系统设置正常工作。按 Ctrl+Alt+Q 返回 Windows 11 后可修改这些系统选项。", Theme.FontSmall, Color.FromArgb(72, 80, 96), 28, 338, 434, 76);
            }
            else if (activeTab == 3)
            {
                DialogPaint.Text(g, "窗口和按钮(W):", Theme.FontUi, Theme.ControlText, 28, 294, 110, 22, StringAlignment.Near, StringAlignment.Center);
                DrawValueBox(g, new Rectangle(146, 292, 286, 26), "Windows XP 样式");
                DialogPaint.Text(g, "色彩方案(C):", Theme.FontUi, Theme.ControlText, 28, 334, 110, 22, StringAlignment.Near, StringAlignment.Center);
                DrawValueBox(g, new Rectangle(146, 332, 286, 26), "默认(蓝)");
                DialogPaint.Text(g, "字体大小(F):", Theme.FontUi, Theme.ControlText, 28, 374, 110, 22, StringAlignment.Near, StringAlignment.Center);
                DrawValueBox(g, new Rectangle(146, 372, 286, 26), "正常");
                DialogPaint.Wrap(g, "LunaShell XP 的所有窗口、任务栏、开始菜单、按钮和菜单均使用自绘的 Windows XP Luna 蓝色外观。桌面图标文字为白色阴影样式，经典菜单和按钮采用 Luna 渐变。\r\n\r\n其他系统控件和第三方应用的界面由 Windows 11 管理。", Theme.FontSmall, Color.FromArgb(72, 80, 96), 28, 416, 434, 74);
            }
            else
            {
                DialogPaint.Text(g, "屏幕分辨率(S):", Theme.FontUi, Theme.ControlText, 28, 294, 120, 22, StringAlignment.Near, StringAlignment.Center);
                DrawValueBox(g, new Rectangle(160, 292, 260, 26), Screen.PrimaryScreen.Bounds.Width + " × " + Screen.PrimaryScreen.Bounds.Height + " 像素");
                DialogPaint.Text(g, "颜色质量(C):", Theme.FontUi, Theme.ControlText, 28, 334, 120, 22, StringAlignment.Near, StringAlignment.Center);
                DrawValueBox(g, new Rectangle(160, 332, 260, 26), "最高 (32 位)");
            DialogPaint.Wrap(g, "LunaShell XP 不会更改显示分辨率或缩放比例，XP 接管模式也不打开 Windows 11 的现代显示设置页面。\r\n\r\n屏幕分辨率、刷新率和文本缩放由 Windows 11 管理；按 Ctrl+Alt+Q 返回 Windows 11 后可修改。当前 LunaShell XP 界面会随系统 DPI 缩放自动适配。", Theme.FontSmall, Color.FromArgb(72, 80, 96), 28, 370, 434, 74);
            }
        }

        private static void DrawValueBox(Graphics g, Rectangle r, string text)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(249, 249, 246))) g.FillRectangle(b, r);
            using (Pen p = new Pen(Color.FromArgb(160, 158, 148))) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            DialogPaint.Text(g, text, Theme.FontUi, Theme.ControlText, r.X + 7, r.Y, r.Width - 14, r.Height, StringAlignment.Near, StringAlignment.Center);
        }
    }
}
