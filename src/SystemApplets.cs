using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace LunaShell
{
    // ======================================================================
    // Windows Security Center (safe, read-only XP shell)
    // ======================================================================
    internal class XpSecurityCenterDialog : XpWindowForm
    {
        private readonly ShellController shell;
        private readonly XpButton manageButton;
        private readonly XpButton closeButton;

        public XpSecurityCenterDialog(ShellController controller)
        {
            shell = controller;
            IsDialogWindow = true;
            WindowIconKind = IconKind.SecurityCenter;
            Text = "Windows 安全中心";
            SetFixedSize(604, 526);
            closeButton = new XpButton();
            closeButton.Text = "关闭";
            closeButton.Size = new Size(82, 24);
            closeButton.Location = new Point(Body.Width - 94, Body.Height - 34);
            closeButton.BackColor = Theme.WindowBg;
            closeButton.DialogResult = DialogResult.Cancel;
            Body.Controls.Add(closeButton);
            manageButton = new XpButton();
            manageButton.Text = "返回 Windows 11 并打开安全中心…";
            manageButton.Size = new Size(232, 24);
            manageButton.Location = new Point(16, Body.Height - 34);
            manageButton.BackColor = Theme.WindowBg;
            Body.Controls.Add(manageButton);
            manageButton.Click += delegate
            {
                DialogResult = DialogResult.OK;
                Close();
                if (shell != null) shell.ReturnToWindowsSecurity();
            };
            CancelButton = closeButton;
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintDialog(e.Graphics); };
        }

        private void PaintDialog(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            g.Clear(Color.White);
            Rectangle header = new Rectangle(0, 0, Body.Width, 88);
            using (LinearGradientBrush hb = new LinearGradientBrush(header, Color.FromArgb(8, 75, 199), Color.FromArgb(52, 143, 250), LinearGradientMode.Horizontal))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { Color.FromArgb(7, 70, 192), Color.FromArgb(26, 111, 236), Color.FromArgb(49, 139, 248) };
                cb.Positions = new float[] { 0f, 0.55f, 1f };
                hb.InterpolationColors = cb;
                g.FillRectangle(hb, header);
            }
            using (LinearGradientBrush glow = new LinearGradientBrush(new Rectangle(0, 0, Body.Width, 46), Color.FromArgb(82, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                g.FillRectangle(glow, 0, 0, Body.Width, 46);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(IconKind.SecurityCenter, 56), new Rectangle(22, 16, 56, 56));
            DialogPaint.Text(g, "Windows 安全中心", Theme.FontBigTitle, Color.White, 92, 14, Body.Width - 112, 28, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "帮助保护您的计算机", Theme.FontUi, Color.FromArgb(227, 238, 253, 255), 94, 47, Body.Width - 112, 20, StringAlignment.Near, StringAlignment.Center);

            string[] titles = new string[] { "防火墙", "自动更新", "病毒防护" };
            string[] descriptions = new string[]
            {
                "Windows 防火墙及其保护规则由 Windows 11 管理；LunaShell XP 不会关闭防火墙或修改规则。",
                "Windows 更新由 Windows 11 管理；此界面不会安装更新或修改更新策略。",
                "Microsoft Defender 和其他安全服务继续由 Windows 11 管理；LunaShell XP 不会停止服务或更改保护设置。"
            };
            IconKind[] icons = new IconKind[] { IconKind.SecurityFirewall, IconKind.SecurityUpdate, IconKind.SecurityAntivirus };
            int y = 116;
            for (int i = 0; i < 3; i++)
            {
                Rectangle row = new Rectangle(20, y, Body.Width - 40, 82);
                using (GraphicsPath rp = Theme.RoundRect(new RectangleF(row.X, row.Y, row.Width, row.Height), 5f))
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(248, 251, 255))) g.FillPath(fill, rp);
                    using (Pen border = new Pen(Color.FromArgb(192, 209, 234))) g.DrawPath(border, rp);
                }
                g.DrawImage(XpIcons.Get(icons[i], 48), new Rectangle(32, y + 16, 48, 48));
                DialogPaint.Text(g, titles[i], Theme.FontUiBold, Color.FromArgb(13, 55, 118), 94, y + 8, 240, 20, StringAlignment.Near, StringAlignment.Center);
                DialogPaint.Text(g, "状态：由 Windows 11 管理", Theme.FontSmall, Color.FromArgb(14, 84, 158), 94, y + 28, 300, 18, StringAlignment.Near, StringAlignment.Center);
                DialogPaint.Wrap(g, descriptions[i], Theme.FontSmall, Color.FromArgb(64, 72, 86), 94, y + 47, Body.Width - 132, 32);
                y += 88;
            }

            Rectangle note = new Rectangle(20, y + 2, Body.Width - 40, 58);
            using (GraphicsPath np = Theme.RoundRect(new RectangleF(note.X, note.Y, note.Width, note.Height), 5f))
            {
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(238, 246, 255))) g.FillPath(fill, np);
                using (Pen border = new Pen(Color.FromArgb(173, 197, 231))) g.DrawPath(border, np);
            }
            g.DrawImage(XpIcons.Get(IconKind.SecurityAntivirus, 28), new Rectangle(30, note.Y + 14, 28, 28));
            DialogPaint.Text(g, "安全接管只改变界面，不修改任何安全设置。", Theme.FontUiBold, Color.FromArgb(19, 64, 130), 68, note.Y + 5, Body.Width - 110, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Wrap(g, "不更改 Defender、防火墙、Windows 更新、账户或 UAC；真实保护状态与开关请在 Windows 11 安全中心查看。", Theme.FontSmall, Color.FromArgb(74, 84, 100), 68, note.Y + 25, Body.Width - 110, 30);
        }
    }

    // ======================================================================
    // Sounds and Audio Devices Properties (safe, real default-endpoint volume)
    // ======================================================================
    internal class XpSoundPropertiesDialog : XpWindowForm
    {
        private readonly XpButton okButton;
        private readonly XpButton cancelButton;
        private readonly XpButton applyButton;
        private readonly AudioDeviceSession playback;
        private readonly AudioDeviceSession recording;
        private readonly string[] tabNames = new string[] { "音量", "声音", "音频", "语音", "硬件" };
        private int activeTab;
        private bool hasVolume;
        private bool hasMute;
        private float volume;
        private float baselineVolume;
        private bool muted;
        private bool baselineMute;
        private bool dragging;

        public XpSoundPropertiesDialog()
        {
            IsDialogWindow = true;
            WindowIconKind = IconKind.Volume;
            Text = "声音和音频设备 属性";
            SetFixedSize(458, 500);
            playback = new AudioDeviceSession(AudioDataFlow.Render);
            recording = new AudioDeviceSession(AudioDataFlow.Capture);
            float v = 0f; bool m = false;
            hasVolume = playback.HasVolume && playback.TryGetVolume(out v);
            if (hasVolume) { volume = v; baselineVolume = v; }
            hasMute = playback.HasVolume && playback.TryGetMute(out m);
            if (hasMute) { muted = m; baselineMute = m; }

            okButton = new XpButton();
            okButton.Text = "确定"; okButton.Size = new Size(82, 24);
            okButton.Location = new Point(Body.Width - 282, Body.Height - 34);
            okButton.BackColor = Color.White; okButton.IsDefault = true;
            okButton.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Body.Controls.Add(okButton);
            cancelButton = new XpButton();
            cancelButton.Text = "取消"; cancelButton.Size = new Size(82, 24);
            cancelButton.Location = new Point(Body.Width - 190, Body.Height - 34);
            cancelButton.BackColor = Color.White; cancelButton.DialogResult = DialogResult.Cancel;
            Body.Controls.Add(cancelButton);
            applyButton = new XpButton();
            applyButton.Text = "应用(A)"; applyButton.Size = new Size(82, 24);
            applyButton.Location = new Point(Body.Width - 98, Body.Height - 34);
            applyButton.BackColor = Color.White; applyButton.Enabled = false;
            Body.Controls.Add(applyButton);
            applyButton.Click += delegate { CommitBaseline(); };
            AcceptButton = okButton; CancelButton = cancelButton;
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintDialog(e.Graphics); };
            Body.MouseDown += delegate(object s, MouseEventArgs e) { BodyMouseDown(e); };
            Body.MouseMove += delegate(object s, MouseEventArgs e) { BodyMouseMove(e); };
            Body.MouseUp += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) dragging = false; };
            Body.MouseLeave += delegate { if (dragging) { dragging = false; Body.Invalidate(); } };
        }

        public void PreviewTab(int index)
        {
            activeTab = Math.Max(0, Math.Min(tabNames.Length - 1, index));
            if (Body != null) Body.Invalidate();
        }

        private bool IsDirty()
        {
            bool volDirty = hasVolume && Math.Abs(volume - baselineVolume) > 0.0005f;
            bool muteDirty = hasMute && muted != baselineMute;
            return volDirty || muteDirty;
        }

        private void CommitBaseline()
        {
            baselineVolume = volume;
            baselineMute = muted;
            applyButton.Enabled = false;
        }

        private Rectangle TabRect(int i)
        {
            return new Rectangle(12 + i * 78, 7, 76, 24);
        }

        private Rectangle SliderRect() { return new Rectangle(110, 94, 270, 24); }

        private Rectangle MuteHitRect() { return new Rectangle(106, 126, 170, 28); }

        private void SetVolumeFromX(int x)
        {
            if (!hasVolume) return;
            Rectangle sr = SliderRect();
            float left = sr.X + 7f, right = sr.Right - 7f;
            float t = (x - left) / (right - left);
            if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
            volume = t;
            playback.TrySetVolume(volume);
            applyButton.Enabled = IsDirty();
            Body.Invalidate(new Rectangle(sr.X - 4, sr.Y - 20, sr.Width + 44, 52));
        }

        private void BodyMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < tabNames.Length; i++)
            {
                if (new Rectangle(TabRect(i).X, 6, TabRect(i).Width, 27).Contains(e.Location))
                {
                    if (activeTab != i) { activeTab = i; Body.Invalidate(); }
                    return;
                }
            }
            if (activeTab != 0 || !hasVolume) return;
            if (MuteHitRect().Contains(e.Location) && hasMute)
            {
                muted = !muted;
                playback.TrySetMute(muted);
                applyButton.Enabled = IsDirty();
                Body.Invalidate();
                return;
            }
            Rectangle sr = SliderRect();
            if (new Rectangle(sr.X - 8, sr.Y - 6, sr.Width + 16, sr.Height + 28).Contains(e.Location))
            {
                dragging = true;
                SetVolumeFromX(e.X);
            }
        }

        private void BodyMouseMove(MouseEventArgs e)
        {
            if (dragging) { SetVolumeFromX(e.X); return; }
            bool hand = false;
            for (int i = 0; i < tabNames.Length; i++)
                if (new Rectangle(TabRect(i).X, 6, TabRect(i).Width, 27).Contains(e.Location)) { hand = true; break; }
            if (activeTab == 0 && hasVolume)
            {
                if (MuteHitRect().Contains(e.Location) && hasMute) hand = true;
                Rectangle sr = SliderRect();
                if (new Rectangle(sr.X - 8, sr.Y - 6, sr.Width + 16, sr.Height + 28).Contains(e.Location)) hand = true;
            }
            Body.Cursor = hand ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (DialogResult != DialogResult.OK && playback != null)
            {
                if (hasVolume) playback.TrySetVolume(baselineVolume);
                if (hasMute) playback.TrySetMute(baselineMute);
            }
            try { if (playback != null) playback.Dispose(); } catch { }
            try { if (recording != null) recording.Dispose(); } catch { }
            base.OnFormClosed(e);
        }

        private static void DrawGroup(Graphics g, Rectangle r, string title)
        {
            using (Pen pen = new Pen(Color.FromArgb(178, 190, 208))) g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, r.X + 10, r.Y - 8, TextRenderer.MeasureText(title, Theme.FontUi).Width + 6, 16);
            DialogPaint.Text(g, title, Theme.FontUi, Color.FromArgb(20, 44, 88), r.X + 13, r.Y - 10, 300, 18, StringAlignment.Near, StringAlignment.Center);
        }

        private void PaintDialog(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            g.Clear(Color.White);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle page = new Rectangle(8, 30, Body.Width - 16, Body.Height - 70);
            using (Pen border = new Pen(Color.FromArgb(157, 173, 200))) g.DrawRectangle(border, page);
            for (int i = 0; i < tabNames.Length; i++)
            {
                Rectangle tr = TabRect(i);
                bool active = i == activeTab;
                using (SolidBrush fill = new SolidBrush(active ? Color.White : Color.FromArgb(228, 224, 211))) g.FillRectangle(fill, tr);
                using (Pen pen = new Pen(active ? Color.FromArgb(157, 173, 200) : Color.FromArgb(184, 180, 166)))
                {
                    g.DrawLine(pen, tr.Left, tr.Top, tr.Right - 1, tr.Top);
                    g.DrawLine(pen, tr.Left, tr.Top, tr.Left, tr.Bottom);
                    g.DrawLine(pen, tr.Right - 1, tr.Top, tr.Right - 1, tr.Bottom);
                }
                if (active) using (Pen erase = new Pen(Color.White, 2f)) g.DrawLine(erase, tr.Left + 2, tr.Bottom, tr.Right - 3, tr.Bottom);
                DialogPaint.Text(g, tabNames[i], active ? Theme.FontUiBold : Theme.FontUi, Theme.ControlText, tr.X, tr.Y, tr.Width, tr.Height, StringAlignment.Center, StringAlignment.Center);
            }
            switch (activeTab)
            {
                case 0: DrawVolumeTab(g); break;
                case 1: DrawSoundsTab(g); break;
                case 2: DrawAudioTab(g); break;
                case 3: DrawVoiceTab(g); break;
                default: DrawHardwareTab(g); break;
            }
        }

        private void DrawVolumeTab(Graphics g)
        {
            Rectangle group = new Rectangle(20, 54, Body.Width - 40, 168);
            DrawGroup(g, group, "设备音量");
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(IconKind.AudioDevices, 48), new Rectangle(34, 86, 48, 48));
            DialogPaint.Text(g, "设备音量(&V):", Theme.FontUi, Theme.ControlText, 110, 68, 200, 20, StringAlignment.Near, StringAlignment.Center);
            Rectangle sr = SliderRect();
            if (hasVolume)
            {
                float left = sr.X + 7f, right = sr.Right - 7f;
                float thumbX = left + (right - left) * volume;
                using (GraphicsPath groove = Theme.RoundRect(new RectangleF(sr.X + 5, sr.Y + 9, sr.Width - 10, 6), 3f))
                {
                    using (SolidBrush gb = new SolidBrush(Color.FromArgb(220, 231, 246))) g.FillPath(gb, groove);
                    using (GraphicsPath fill = Theme.RoundRect(new RectangleF(sr.X + 5, sr.Y + 9, Math.Max(6f, thumbX - sr.X - 5), 6), 3f))
                    using (LinearGradientBrush fb = new LinearGradientBrush(new Rectangle(sr.X + 5, sr.Y + 8, sr.Width - 10, 8), Color.FromArgb(92, 164, 253), Color.FromArgb(24, 103, 225), LinearGradientMode.Vertical)) g.FillPath(fb, fill);
                    using (Pen gp = new Pen(Color.FromArgb(137, 162, 199))) g.DrawPath(gp, groove);
                }
                for (int i = 0; i <= 10; i++)
                {
                    float tx = left + (right - left) * i / 10f;
                    using (Pen tick = new Pen(Color.FromArgb(132, 150, 178))) g.DrawLine(tick, tx, sr.Y + 19, tx, sr.Y + 23);
                }
                RectangleF thumb = new RectangleF(thumbX - 6, sr.Y + 2, 12, 20);
                using (GraphicsPath tp = Theme.RoundRect(thumb, 3f))
                {
                    using (LinearGradientBrush tb = new LinearGradientBrush(new RectangleF(thumb.X, thumb.Y, thumb.Width, thumb.Height + 1), Color.FromArgb(255, 255, 255), Color.FromArgb(220, 233, 250), LinearGradientMode.Vertical)) g.FillPath(tb, tp);
                    using (Pen tp2 = new Pen(Color.FromArgb(79, 110, 165))) g.DrawPath(tp2, tp);
                }
                DialogPaint.Text(g, ((int)Math.Round(volume * 100f)).ToString() + "%", Theme.FontSmall, Theme.ControlText, 390, 68, 46, 20, StringAlignment.Far, StringAlignment.Center);
                Rectangle mr = MuteHitRect();
                using (SolidBrush mb = new SolidBrush(Color.White)) g.FillRectangle(mb, 112, 132, 14, 14);
                using (Pen mp = new Pen(Color.FromArgb(100, 125, 163))) g.DrawRectangle(mp, 112, 132, 13, 13);
                if (muted)
                {
                    using (Pen check = new Pen(Color.FromArgb(18, 88, 185), 2f)) g.DrawLines(check, new PointF[] { new PointF(115, 139), new PointF(119, 143), new PointF(125, 134) });
                }
                DialogPaint.Text(g, "静音(&M)", Theme.FontUi, Theme.ControlText, 134, 128, 160, 22, StringAlignment.Near, StringAlignment.Center);
            }
            else
            {
                DialogPaint.Text(g, "未检测到可用的默认播放设备，或该设备不支持音量控制。", Theme.FontUi, Color.FromArgb(150, 55, 45), 110, 86, Body.Width - 150, 24, StringAlignment.Near, StringAlignment.Center);
            }
            DialogPaint.Text(g, "默认播放设备：" + playback.Name, Theme.FontSmall, Color.FromArgb(64, 72, 86), 112, 164, Body.Width - 144, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Wrap(g, "拖动滑块可调整 Windows 11 当前默认播放设备的音量；勾选“静音”可暂时静音。\r\n\r\nLunaShell XP 只调用 Core Audio 调整播放设备的音量与静音，不会更改驱动、服务或其他应用的设置。", Theme.FontSmall, Color.FromArgb(62, 72, 88), 26, 240, Body.Width - 54, 100);
        }

        private void DrawSoundsTab(Graphics g)
        {
            DialogPaint.Text(g, "声音方案(S):", Theme.FontUi, Theme.ControlText, 24, 48, 100, 22, StringAlignment.Near, StringAlignment.Center);
            using (SolidBrush wb = new SolidBrush(Color.White)) g.FillRectangle(wb, 126, 46, 290, 24);
            using (Pen bp = new Pen(Color.FromArgb(127, 157, 185))) g.DrawRectangle(bp, 126, 46, 289, 23);
            DialogPaint.Text(g, "Windows 默认（由 Windows 11 管理）", Theme.FontUi, Theme.ControlText, 132, 47, 260, 22, StringAlignment.Near, StringAlignment.Center);
            using (SolidBrush ab = new SolidBrush(Color.FromArgb(42, 76, 122)))
                g.FillPolygon(ab, new PointF[] { new PointF(403, 54), new PointF(409, 54), new PointF(406, 59) });
            DialogPaint.Text(g, "程序事件(P):", Theme.FontUi, Theme.ControlText, 24, 82, 120, 20, StringAlignment.Near, StringAlignment.Center);
            Rectangle list = new Rectangle(24, 106, Body.Width - 48, 210);
            using (SolidBrush wb = new SolidBrush(Color.White)) g.FillRectangle(wb, list);
            using (Pen bp = new Pen(Color.FromArgb(127, 157, 185))) g.DrawRectangle(bp, list);
            string[] events = new string[] { "Windows 登录", "Windows 注销", "关键性停止", "默认提示音", "新邮件通知", "设备连接", "设备断开", "星号", "询问" };
            for (int i = 0; i < events.Length; i++)
            {
                int y = list.Y + 8 + i * 22;
                if (i == 3) using (SolidBrush hl = new SolidBrush(Color.FromArgb(49, 106, 197))) g.FillRectangle(hl, list.X + 2, y - 1, 140, 20);
                g.DrawImage(XpIcons.Get(IconKind.Volume, 16), new Rectangle(list.X + 8, y + 1, 16, 16));
                DialogPaint.Text(g, events[i], Theme.FontUi, i == 3 ? Color.White : Theme.ControlText, list.X + 32, y - 1, 220, 22, StringAlignment.Near, StringAlignment.Center);
                DialogPaint.Text(g, "Windows 11 管理", Theme.FontSmall, i == 3 ? Color.FromArgb(225, 238, 255) : Color.FromArgb(112, 120, 134), list.X + 270, y - 1, 140, 22, StringAlignment.Far, StringAlignment.Center);
            }
            DialogPaint.Wrap(g, "声音方案与事件声音由 Windows 11 管理。此页面为只读预览，不会更改系统提示音。", Theme.FontSmall, Color.FromArgb(62, 72, 88), 26, 330, Body.Width - 52, 50);
        }

        private void DrawAudioTab(Graphics g)
        {
            DrawGroup(g, new Rectangle(20, 54, Body.Width - 40, 104), "声音播放");
            g.DrawImage(XpIcons.Get(IconKind.AudioDevices, 40), new Rectangle(32, 74, 40, 40));
            DialogPaint.Text(g, "默认设备(D):", Theme.FontUi, Theme.ControlText, 90, 62, 140, 20, StringAlignment.Near, StringAlignment.Center);
            using (SolidBrush wb = new SolidBrush(Color.White)) g.FillRectangle(wb, 90, 84, Body.Width - 128, 24);
            using (Pen bp = new Pen(Color.FromArgb(127, 157, 185))) g.DrawRectangle(bp, 90, 84, Body.Width - 129, 23);
            DialogPaint.Text(g, playback.Name, Theme.FontUi, Theme.ControlText, 96, 85, Body.Width - 140, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Wrap(g, "仅显示 Windows 11 的当前默认播放设备；设备选择由 Windows 11 管理。", Theme.FontSmall, Color.FromArgb(62, 72, 88), 92, 112, Body.Width - 128, 36);

            DrawGroup(g, new Rectangle(20, 172, Body.Width - 40, 104), "录音");
            g.DrawImage(XpIcons.Get(IconKind.AudioDevices, 40), new Rectangle(32, 192, 40, 40));
            DialogPaint.Text(g, "默认设备(D):", Theme.FontUi, Theme.ControlText, 90, 180, 140, 20, StringAlignment.Near, StringAlignment.Center);
            using (SolidBrush wb = new SolidBrush(Color.White)) g.FillRectangle(wb, 90, 202, Body.Width - 128, 24);
            using (Pen bp = new Pen(Color.FromArgb(127, 157, 185))) g.DrawRectangle(bp, 90, 202, Body.Width - 129, 23);
            DialogPaint.Text(g, recording.Name, Theme.FontUi, Theme.ControlText, 96, 203, Body.Width - 140, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Wrap(g, "默认录音设备由 Windows 11 管理；此页面不会更改设备分配。", Theme.FontSmall, Color.FromArgb(62, 72, 88), 92, 230, Body.Width - 128, 34);
            DialogPaint.Wrap(g, "音量与静音请使用“音量”选项卡。LunaShell XP 不修改音频驱动、服务或设备权限。", Theme.FontSmall, Color.FromArgb(62, 72, 88), 26, 296, Body.Width - 52, 46);
        }

        private void DrawVoiceTab(Graphics g)
        {
            DrawGroup(g, new Rectangle(20, 54, Body.Width - 40, 88), "语音播放");
            DialogPaint.Text(g, "默认设备(D):", Theme.FontUi, Theme.ControlText, 34, 70, 110, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, playback.Name, Theme.FontUiBold, Color.FromArgb(20, 64, 130), 144, 70, Body.Width - 178, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Wrap(g, "Windows 11 管理语音播放设备；此页面只读，不会修改语音识别或语音合成设置。", Theme.FontSmall, Color.FromArgb(62, 72, 88), 34, 98, Body.Width - 76, 36);
            DrawGroup(g, new Rectangle(20, 160, Body.Width - 40, 88), "语音录制");
            DialogPaint.Text(g, "默认设备(D):", Theme.FontUi, Theme.ControlText, 34, 176, 110, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, recording.Name, Theme.FontUiBold, Color.FromArgb(20, 64, 130), 144, 176, Body.Width - 178, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Wrap(g, "Windows 11 管理语音录制设备；此页面只读，不会修改麦克风权限或驱动。", Theme.FontSmall, Color.FromArgb(62, 72, 88), 34, 204, Body.Width - 76, 36);
            DialogPaint.Wrap(g, "如需更改语音设备、训练语音识别或配置语音合成，请在返回 Windows 11 后使用系统设置。", Theme.FontSmall, Color.FromArgb(62, 72, 88), 26, 272, Body.Width - 52, 46);
        }

        private void DrawHardwareTab(Graphics g)
        {
            DialogPaint.Text(g, "设备列表：", Theme.FontUi, Theme.ControlText, 24, 46, 200, 20, StringAlignment.Near, StringAlignment.Center);
            Rectangle list = new Rectangle(24, 70, Body.Width - 48, 168);
            using (SolidBrush wb = new SolidBrush(Color.White)) g.FillRectangle(wb, list);
            using (Pen bp = new Pen(Color.FromArgb(127, 157, 185))) g.DrawRectangle(bp, list);
            g.DrawImage(XpIcons.Get(IconKind.AudioDevices, 32), new Rectangle(list.X + 8, list.Y + 8, 32, 32));
            DialogPaint.Text(g, "声音、视频和游戏控制器", Theme.FontUiBold, Color.FromArgb(20, 64, 130), list.X + 48, list.Y + 8, list.Width - 60, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "默认播放设备：" + playback.Name, Theme.FontUi, Theme.ControlText, list.X + 48, list.Y + 38, list.Width - 58, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "默认录音设备：" + recording.Name, Theme.FontUi, Theme.ControlText, list.X + 48, list.Y + 60, list.Width - 58, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Wrap(g, "硬件、驱动程序和设备管理器由 Windows 11 管理。\r\n\r\nLunaShell XP 不会安装、禁用、卸载或重置任何音频设备。如需查看设备详情或更改驱动，请返回 Windows 11 后使用“设备管理器”。", Theme.FontSmall, Color.FromArgb(62, 72, 88), 40, 252, Body.Width - 80, 96);
            DialogPaint.Wrap(g, "提示：音量与静音可在“音量”选项卡中调整；该操作只作用于 Windows 当前的默认播放设备。", Theme.FontSmall, Color.FromArgb(62, 72, 88), 26, 352, Body.Width - 52, 42);
        }
    }
}
