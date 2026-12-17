using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace LunaShell
{
    public class XpButton : Control, IButtonControl
    {
        private bool hover;
        private bool pressed;
        private bool isDefault;
        private DialogResult dialogResult = DialogResult.None;

        public DialogResult DialogResult
        {
            get { return dialogResult; }
            set { dialogResult = value; }
        }

        public bool IsDefault
        {
            get { return isDefault; }
            set { if (isDefault != value) { isDefault = value; Invalidate(); } }
        }

        public XpButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            BackColor = Theme.WindowBg;
            ForeColor = Theme.ControlText;
            Font = Theme.CloneFont(Theme.FontUi);
            Size = new Size(78, 24);
            TabStop = true;
            Cursor = Cursors.Default;
        }

        public void NotifyDefault(bool value)
        {
            IsDefault = value;
        }

        public void PerformClick()
        {
            if (Enabled) OnClick(EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color top, mid, bottom, border;
            if (!Enabled)
            {
                top = Color.FromArgb(247, 246, 242); mid = Color.FromArgb(238, 236, 229); bottom = Color.FromArgb(222, 220, 212); border = Color.FromArgb(174, 172, 164);
            }
            else if (pressed)
            {
                top = Color.FromArgb(203, 218, 239); mid = Color.FromArgb(214, 225, 241); bottom = Color.FromArgb(226, 234, 246); border = Color.FromArgb(84, 116, 166);
            }
            else if (hover)
            {
                top = Color.FromArgb(255, 254, 244); mid = Color.FromArgb(255, 240, 188); bottom = Color.FromArgb(255, 214, 126); border = Color.FromArgb(234, 155, 45);
            }
            else if (isDefault)
            {
                top = Color.FromArgb(255, 255, 255); mid = Color.FromArgb(243, 247, 253); bottom = Color.FromArgb(213, 228, 247); border = Color.FromArgb(47, 118, 196);
            }
            else
            {
                top = Color.FromArgb(255, 255, 254); mid = Color.FromArgb(244, 243, 237); bottom = Color.FromArgb(222, 220, 211); border = Color.FromArgb(133, 132, 124);
            }
            using (GraphicsPath path = Theme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 3f))
            using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(1, Width), Height + 1), top, bottom, LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { top, mid, bottom };
                cb.Positions = new float[] { 0f, 0.5f, 1f };
                b.InterpolationColors = cb;
                g.FillPath(b, path);
                using (Pen p = new Pen(border)) g.DrawPath(p, path);
                if (Enabled && !pressed)
                {
                    using (Pen inner = new Pen(Color.FromArgb(hover ? 150 : 135, 255, 255, 255)))
                        g.DrawLine(inner, 3, 2, Width - 4, 2);
                }
            }
            Color textColor = Enabled ? Color.Black : Theme.ButtonTextDisabled;
            using (SolidBrush tb = new SolidBrush(textColor))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.HotkeyPrefix = HotkeyPrefix.None;
                RectangleF tr = new RectangleF(2, pressed ? 1 : 0, Width - 4, Height - 1);
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                if (tr.Width < 1f || tr.Height < 1f) return;
                try { g.DrawString(Text ?? string.Empty, Font, tb, tr, sf); }
                catch (Exception ex)
                {
                    Log.Write("XpButton paint failed: text=[" + (Text ?? string.Empty) + "] size=" + Width + "x" + Height + " font=" + (Font != null ? Font.ToString() : "null") + " rect=" + tr + " clip=" + g.ClipBounds + " visible=" + Visible + "\r\n" + ex);
                    throw;
                }
            }
            if (Focused && ShowFocusCues)
            {
                Rectangle fr = new Rectangle(4, 4, Width - 8, Height - 8);
                ControlPaint.DrawFocusRectangle(g, fr, Color.Black, Color.Transparent);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { pressed = true; Focus(); Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                bool fire = pressed && ClientRectangle.Contains(e.Location);
                pressed = false;
                Invalidate();
                if (fire) OnClick(EventArgs.Empty);
            }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool now = ClientRectangle.Contains(e.Location);
            if (now != hover) { hover = now; Invalidate(); }
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); pressed = false; }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (dialogResult != DialogResult.None)
            {
                Form f = FindForm();
                if (f != null && f.Modal) f.DialogResult = dialogResult;
            }
        }
    }

    public class XpTextBox : UserControl
    {
        private readonly TextBox inner;
        private bool hover;

        public TextBox Input { get { return inner; } }

        public override string Text
        {
            get { return inner.Text; }
            set { inner.Text = value ?? string.Empty; }
        }

        public XpTextBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Size = new Size(200, 23);
            Padding = new Padding(0);
            inner = new TextBox();
            inner.BorderStyle = BorderStyle.None;
            inner.Font = Theme.CloneFont(Theme.FontUi);
            inner.ForeColor = Theme.ControlText;
            inner.BackColor = Color.White;
            inner.Location = new Point(4, 4);
            inner.TextChanged += delegate { base.OnTextChanged(EventArgs.Empty); };
            inner.GotFocus += delegate { Invalidate(); };
            inner.LostFocus += delegate { Invalidate(); };
            Controls.Add(inner);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutInner();
        }

        private void LayoutInner()
        {
            if (inner == null) return;
            inner.SetBounds(4, Math.Max(2, (Height - inner.PreferredHeight) / 2), Math.Max(10, Width - 8), inner.PreferredHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.WindowBg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color border = inner.Focused ? Color.FromArgb(60, 127, 177) : Color.FromArgb(127, 157, 185);
            using (SolidBrush b = new SolidBrush(inner.Focused ? Color.White : Color.FromArgb(250, 250, 249))) g.FillRectangle(b, 1, 1, Width - 2, Height - 2);
            using (Pen p = new Pen(border)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            using (Pen p = new Pen(Color.FromArgb(60, 195, 213, 231))) g.DrawLine(p, 1, Height - 2, Width - 2, Height - 2);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

        public void SelectAll()
        {
            inner.SelectAll();
        }
    }

    public class XpWindowForm : Form
    {
        protected const int TitleBarHeight = 30;
        protected const int SideBorder = 3;
        protected const int BottomBorder = 3;
        private const int BtnW = 21, BtnH = 21, BtnGap = 2, BtnTop = 4;

        public Panel Body { get; private set; }
        public IconKind WindowIconKind { get; set; }
        public Image WindowIconImage { get; set; }
        public bool CanResize { get; set; }
        public bool CanMaximize { get; set; }
        public bool CanMinimize { get; set; }
        public bool IsMaximized { get; private set; }
        public bool IsDialogWindow { get; protected set; }
        public virtual bool IsTaskbarWindow { get { return !IsDialogWindow; } }

        private Rectangle normalBounds;
        private int hoverButton = -1;
        private int pressedButton = -1;
        private bool registered;
        private bool updatingRegion;
        private bool dialogPositioned;

        public XpWindowForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.BorderActive;
            ForeColor = Theme.ControlText;
            Font = Theme.CloneFont(Theme.FontUi);
            KeyPreview = true;
            DoubleBuffered = true;
            MinimumSize = new Size(260, 160);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            WindowIconKind = IconKind.Window;
            CanResize = true;
            CanMaximize = true;
            CanMinimize = true;
            Body = new Panel();
            Body.BackColor = Theme.WindowBg;
            Body.ForeColor = Theme.ControlText;
            Body.Font = Theme.CloneFont(Theme.FontUi);
            Controls.Add(Body);
            UpdateBodyBounds();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected void SetFixedSize(int width, int height)
        {
            CanResize = false;
            CanMaximize = false;
            CanMinimize = false;
            ClientSize = new Size(width, height);
            MinimumSize = new Size(width, height);
            MaximumSize = new Size(width, height);
        }

        private static ColorBlend MakeBlend(Color[] colors, float[] positions)
        {
            ColorBlend cb = new ColorBlend(colors.Length);
            cb.Colors = colors;
            cb.Positions = positions;
            return cb;
        }

        private Rectangle CloseButtonRect { get { return new Rectangle(Width - SideBorder - BtnW - 2, BtnTop, BtnW, BtnH); } }
        private Rectangle MaxButtonRect { get { return new Rectangle(CloseButtonRect.X - BtnGap - BtnW, BtnTop, BtnW, BtnH); } }
        private Rectangle MinButtonRect { get { return new Rectangle(MaxButtonRect.X - BtnGap - BtnW, BtnTop, BtnW, BtnH); } }

        private int HitButton(Point p)
        {
            if (CanMinimize && MinButtonRect.Contains(p)) return 0;
            if (CanMaximize && MaxButtonRect.Contains(p)) return 1;
            if (CloseButtonRect.Contains(p)) return 2;
            return -1;
        }

        private Rectangle ButtonRect(int i)
        {
            if (i == 0) return MinButtonRect;
            if (i == 1) return MaxButtonRect;
            return CloseButtonRect;
        }

        protected void UpdateBodyBounds()
        {
            if (Body == null) return;
            int w = Math.Max(0, ClientSize.Width - SideBorder * 2);
            int h = Math.Max(0, ClientSize.Height - TitleBarHeight - BottomBorder);
            Body.SetBounds(SideBorder, TitleBarHeight, w, h);
        }

        private void UpdateWindowRegion()
        {
            if (!IsHandleCreated || updatingRegion) return;
            updatingRegion = true;
            try
            {
                Region old = Region;
                if (WindowState == FormWindowState.Normal && !IsMaximized && Width > 12 && Height > 12)
                {
                    using (GraphicsPath path = Theme.RoundRectTop(new RectangleF(0, 0, Width, Height), 7f))
                        Region = new Region(path);
                }
                else Region = null;
                if (old != null) old.Dispose();
            }
            catch { }
            finally { updatingRegion = false; }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            UpdateWindowRegion();
            if (IsDialogWindow && !dialogPositioned)
            {
                dialogPositioned = true;
                Point center;
                Rectangle area = Core.Shell != null && Core.Shell.IsActive ? Core.Shell.WorkArea : Screen.PrimaryScreen.WorkingArea;
                if (Owner != null && Owner.Visible)
                {
                    center = new Point(Owner.Left + Owner.Width / 2, Owner.Top + Owner.Height / 2);
                    area = Screen.FromControl(Owner).WorkingArea;
                }
                else center = new Point(area.Left + area.Width / 2, area.Top + area.Height / 2);
                int x = center.X - Width / 2;
                int y = center.Y - Height / 2;
                if (x < area.Left) x = area.Left;
                if (y < area.Top) y = area.Top;
                if (x + Width > area.Right) x = area.Right - Width;
                if (y + Height > area.Bottom) y = area.Bottom - Height;
                Location = new Point(x, y);
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateWindowRegion();
            if (IsTaskbarWindow && Core.Shell != null && !registered)
            {
                registered = true;
                Core.Shell.RegisterWindow(this);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (registered && Core.Shell != null) Core.Shell.UnregisterWindow(this);
            registered = false;
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            // WinForms controls dispose any Font explicitly assigned to them. Many of our
            // controls share Theme fonts, so restore any that were released with this form.
            if (disposing) Theme.EnsureFontsAlive();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateBodyBounds();
            if (WindowState == FormWindowState.Normal) UpdateWindowRegion();
            Invalidate();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (Core.Shell != null) Core.Shell.NotifyWindowActivated(this);
            Invalidate(false);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            Invalidate(false);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate(new Rectangle(0, 0, Width, TitleBarHeight));
        }

        public virtual bool ConfirmClose()
        {
            return true;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !ConfirmClose())
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        public void ToggleMaximize()
        {
            if (!CanMaximize || WindowState != FormWindowState.Normal) return;
            if (!IsMaximized)
            {
                normalBounds = Bounds;
                IsMaximized = true;
                Bounds = Core.Shell != null ? Core.Shell.WorkArea : Screen.FromControl(this).WorkingArea;
            }
            else
            {
                IsMaximized = false;
                Bounds = normalBounds;
            }
            UpdateBodyBounds();
            UpdateWindowRegion();
            Invalidate();
        }

        public void SyncMaximizedBounds()
        {
            if (IsMaximized && WindowState == FormWindowState.Normal && Core.Shell != null)
            {
                Bounds = Core.Shell.WorkArea;
                UpdateBodyBounds();
                UpdateWindowRegion();
            }
        }

        public void RestoreAndActivate()
        {
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            if (!Visible) Show();
            Core.Shell.ActivateExternal(Handle);
            Activate();
            BringToFront();
            Invalidate(false);
        }

        public void MinimizeWindow()
        {
            WindowState = FormWindowState.Minimized;
        }

        private void PerformCaptionButton(int i)
        {
            if (i == 0) WindowState = FormWindowState.Minimized;
            else if (i == 1) ToggleMaximize();
            else if (i == 2) Close();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitButton(e.Location);
            if (hit != hoverButton) { hoverButton = hit; Invalidate(new Rectangle(0, 0, Width, TitleBarHeight)); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverButton != -1) { hoverButton = -1; pressedButton = -1; Invalidate(new Rectangle(0, 0, Width, TitleBarHeight)); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                int hit = HitButton(e.Location);
                if (hit >= 0) { pressedButton = hit; hoverButton = hit; Invalidate(new Rectangle(0, 0, Width, TitleBarHeight)); }
                else if (e.Y < TitleBarHeight && e.X < 25) ShowSystemMenu(PointToScreen(e.Location));
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && pressedButton >= 0)
            {
                int pressed = pressedButton;
                pressedButton = -1;
                int hit = HitButton(e.Location);
                Invalidate(new Rectangle(0, 0, Width, TitleBarHeight));
                if (hit == pressed) PerformCaptionButton(pressed);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            bool active = Form.ActiveForm == this || Native.GetForegroundWindow() == Handle || (Core.Shell != null && Core.Shell.IsActiveModalFor(this)) || Core.PreviewActiveHandle == Handle;
            // Authentic Windows XP Luna chrome (colors sampled from the original XP Pro screenshots):
            // vertical title-bar gradient, bright top gloss line, blue side borders and dark bottom rim.
            Color border = active ? Theme.BorderActive : Theme.BorderInactive;
            using (SolidBrush b = new SolidBrush(border)) g.FillRectangle(b, ClientRectangle);
            if (active)
            {
                using (LinearGradientBrush side = new LinearGradientBrush(new Rectangle(0, 0, 1, Math.Max(1, Height)), Color.FromArgb(8, 49, 216), Color.FromArgb(0, 72, 241), LinearGradientMode.Vertical))
                {
                    side.InterpolationColors = MakeBlend(new Color[] { Color.FromArgb(8, 49, 216), Color.FromArgb(8, 85, 221), Color.FromArgb(8, 85, 221), Color.FromArgb(0, 72, 241) }, new float[] { 0f, 0.22f, 0.90f, 1f });
                    g.FillRectangle(side, 0, 0, SideBorder, Height - BottomBorder);
                    g.FillRectangle(side, Width - SideBorder, 0, SideBorder, Height - BottomBorder);
                }
                using (SolidBrush bb = new SolidBrush(Color.FromArgb(0, 30, 160))) g.FillRectangle(bb, 0, Height - BottomBorder, Width, BottomBorder);
            }
            Rectangle tr = new Rectangle(0, 0, Width, TitleBarHeight);
            using (LinearGradientBrush tb = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(1, Width), TitleBarHeight + 1), Color.FromArgb(0, 88, 235), Color.FromArgb(0, 77, 227), LinearGradientMode.Vertical))
            {
                if (active)
                {
                    tb.InterpolationColors = MakeBlend(
                        new Color[] { Color.FromArgb(0, 88, 235), Color.FromArgb(43, 144, 255), Color.FromArgb(3, 101, 241), Color.FromArgb(0, 84, 227), Color.FromArgb(0, 85, 229), Color.FromArgb(0, 91, 242), Color.FromArgb(2, 106, 254), Color.FromArgb(3, 110, 255), Color.FromArgb(3, 104, 250), Color.FromArgb(0, 77, 227), Color.FromArgb(0, 77, 227) },
                        new float[] { 0f, 0.04f, 0.10f, 0.22f, 0.34f, 0.60f, 0.74f, 0.82f, 0.90f, 0.97f, 1f });
                }
                else
                {
                    tb.InterpolationColors = MakeBlend(
                        new Color[] { Color.FromArgb(114, 155, 230), Color.FromArgb(133, 173, 239), Color.FromArgb(157, 191, 244), Color.FromArgb(169, 201, 245), Color.FromArgb(101, 142, 213) },
                        new float[] { 0f, 0.25f, 0.72f, 0.93f, 1f });
                }
                g.FillRectangle(tb, tr);
            }
            // Subtle dark outer rim so the rounded top edge reads like the original Luna frame.
            using (Pen rim = new Pen(Color.FromArgb(active ? 95 : 65, 0, 22, 110)))
            {
                g.DrawLine(rim, 0, 0, 0, TitleBarHeight - 1);
                g.DrawLine(rim, Width - 1, 0, Width - 1, TitleBarHeight - 1);
            }

            Image icon = WindowIconImage;
            if (icon == null) icon = XpIcons.Get(WindowIconKind, 16);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(icon, new Rectangle(7, 7, 16, 16));

            int leftButtons = int.MaxValue;
            if (CanMinimize) leftButtons = Math.Min(leftButtons, MinButtonRect.X);
            if (CanMaximize) leftButtons = Math.Min(leftButtons, MaxButtonRect.X);
            leftButtons = Math.Min(leftButtons, CloseButtonRect.X);
            Rectangle textRect = new Rectangle(28, 4, Math.Max(10, leftButtons - 28 - 8), TitleBarHeight - 7);
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(active ? 115 : 65, 0, 24, 104)))
            using (SolidBrush text = new SolidBrush(Color.White))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                RectangleF sr = new RectangleF(textRect.X + 1, textRect.Y + 1, textRect.Width, textRect.Height);
                g.DrawString(Text, Theme.FontTitle, shadow, sr, sf);
                g.DrawString(Text, Theme.FontTitle, text, textRect, sf);
            }

            if (CanMinimize) Theme.DrawCaptionButton(g, MinButtonRect, 0, hoverButton == 0, pressedButton == 0, active, false);
            if (CanMaximize) Theme.DrawCaptionButton(g, MaxButtonRect, 1, hoverButton == 1, pressedButton == 1, active, IsMaximized);
            Theme.DrawCaptionButton(g, CloseButtonRect, 2, hoverButton == 2, pressedButton == 2, active, false);
        }

        private int CursorHitTest(Point screen)
        {
            Point p = PointToClient(screen);
            if (CanResize && WindowState == FormWindowState.Normal && !IsMaximized)
            {
                const int e = 5;
                bool left = p.X >= 0 && p.X < e;
                bool right = p.X <= Width && p.X >= Width - e;
                bool top = p.Y >= 0 && p.Y < e;
                bool bottom = p.Y <= Height && p.Y >= Height - e;
                if (left && top) return Native.HTTOPLEFT;
                if (right && top) return Native.HTTOPRIGHT;
                if (left && bottom) return Native.HTBOTTOMLEFT;
                if (right && bottom) return Native.HTBOTTOMRIGHT;
                if (left) return Native.HTLEFT;
                if (right) return Native.HTRIGHT;
                if (top) return Native.HTTOP;
                if (bottom) return Native.HTBOTTOM;
            }
            if (p.Y >= 0 && p.Y < TitleBarHeight && p.X >= 0 && p.X < Width)
            {
                if (HitButton(p) >= 0) return Native.HTCLIENT;
                if (p.X < 25)
                {
                    // Icon and its immediate area stay client-side so a click can show the system menu.
                    return Native.HTCLIENT;
                }
                if (!IsMaximized && WindowState == FormWindowState.Normal) return Native.HTCAPTION;
                return Native.HTCLIENT;
            }
            return Native.HTCLIENT;
        }

        private void ShowSystemMenu(Point screenPoint)
        {
            List<XpMenuItem> items = new List<XpMenuItem>();
            if (CanResize || (CanMaximize && WindowState == FormWindowState.Normal))
            {
                items.Add(XpMenuItem.Make("还原(R)", delegate { if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; if (IsMaximized) ToggleMaximize(); }).DisableIf(!IsMaximized && WindowState != FormWindowState.Minimized));
                items.Add(XpMenuItem.Make("移动(M)", delegate { }).Disable());
                items.Add(XpMenuItem.Make("大小(S)", delegate { }).Disable());
            }
            items.Add(XpMenuItem.Make("最小化(N)", delegate { WindowState = FormWindowState.Minimized; }).DisableIf(!CanMinimize));
            items.Add(XpMenuItem.Make("最大化(X)", delegate { if (!IsMaximized) ToggleMaximize(); }).DisableIf(!CanMaximize || IsMaximized));
            items.Add(XpMenuItem.SeparatorItem());
            items.Add(XpMenuItem.Make("关闭(C)", delegate { Close(); }));
            Point p = PointToScreen(new Point(4, TitleBarHeight));
            XpMenu.ShowAt(p, items);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_NCHITTEST)
            {
                base.WndProc(ref m);
                if ((int)m.Result == Native.HTCLIENT && IsHandleCreated)
                {
                    Point screen = new Point(Native.LoWord(m.LParam), Native.HiWord(m.LParam));
                    int hit = CursorHitTest(screen);
                    if (hit != Native.HTCLIENT) m.Result = (IntPtr)hit;
                }
                return;
            }
            if (m.Msg == Native.WM_NCLBUTTONDBLCLK)
            {
                if ((int)m.WParam == Native.HTCAPTION && CanMaximize)
                {
                    ToggleMaximize();
                    m.Result = IntPtr.Zero;
                    return;
                }
            }
            if (m.Msg == Native.WM_NCLBUTTONDOWN)
            {
                if ((int)m.WParam == Native.HTCAPTION) pressedButton = -1;
            }
            base.WndProc(ref m);
        }

    }

    internal static class MenuItemExt
    {
        public static XpMenuItem DisableIf(this XpMenuItem item, bool condition)
        {
            if (condition) item.Enabled = false;
            return item;
        }
    }

    public enum XpMessageButtons { OK, OKCancel, YesNo, YesNoCancel }
    public enum XpMessageIcon { None, Information, Warning, Error, Question }

    public class XpMessageBoxForm : XpWindowForm
    {
        private readonly string message;
        private readonly XpMessageIcon icon;
        public XpMessageButtons Buttons;

        public XpMessageBoxForm(string text, string caption, XpMessageButtons buttons, XpMessageIcon msgIcon)
        {
            IsDialogWindow = true;
            CanResize = false;
            CanMaximize = false;
            CanMinimize = false;
            Buttons = buttons;
            message = text ?? string.Empty;
            icon = msgIcon;
            Text = caption;
            WindowIconKind = IconKind.Help;
            BackColor = Theme.WindowBg;
            BuildUi();
        }

        private void BuildUi()
        {
            int textWidth = 380;
            SizeF measured;
            using (Graphics g = CreateGraphics())
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.Word;
                measured = g.MeasureString(message, Theme.FontDialog, textWidth, sf);
            }
            int textHeight = (int)Math.Ceiling(measured.Height) + 4;
            int bodyW = 70 + textWidth + 24;
            if (bodyW < 330) bodyW = 330;
            int bodyH = Math.Max(88, 22 + Math.Max(textHeight, 34) + 22 + 26);
            int w = bodyW + SideBorder * 2;
            int h = TitleBarHeight + BottomBorder + bodyH;
            SetFixedSize(w, h);

            List<XpButton> buttons = new List<XpButton>();
            if (Buttons == XpMessageButtons.OK)
            {
                buttons.Add(MakeButton("确定", DialogResult.OK));
            }
            else if (Buttons == XpMessageButtons.OKCancel)
            {
                buttons.Add(MakeButton("确定", DialogResult.OK));
                buttons.Add(MakeButton("取消", DialogResult.Cancel));
            }
            else if (Buttons == XpMessageButtons.YesNo)
            {
                buttons.Add(MakeButton("是(Y)", DialogResult.Yes));
                buttons.Add(MakeButton("否(N)", DialogResult.No));
            }
            else
            {
                buttons.Add(MakeButton("是(Y)", DialogResult.Yes));
                buttons.Add(MakeButton("否(N)", DialogResult.No));
                buttons.Add(MakeButton("取消", DialogResult.Cancel));
            }
            int bx = Body.Width - 12;
            for (int i = buttons.Count - 1; i >= 0; i--)
            {
                XpButton b = buttons[i];
                b.Size = new Size(78, 24);
                b.Location = new Point(bx - b.Width, Body.Height - 12 - b.Height);
                bx -= b.Width + 7;
                Body.Controls.Add(b);
            }
            AcceptButton = buttons[0];
            CancelButton = buttons[buttons.Count - 1];
            buttons[0].IsDefault = true;
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintMessage(e.Graphics); };
        }

        private XpButton MakeButton(string text, DialogResult result)
        {
            XpButton b = new XpButton();
            b.Text = text;
            b.DialogResult = result;
            b.BackColor = Theme.WindowBg;
            return b;
        }

        private void PaintMessage(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            DrawMessageIcon(g, icon, new Rectangle(18, 18, 34, 34));
            using (SolidBrush tb = new SolidBrush(Theme.ControlText))
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.Word;
                RectangleF tr = new RectangleF(66, 18, Body.Width - 66 - 18, Body.Height - 18);
                g.DrawString(message, Theme.FontDialog, tb, tr, sf);
            }
        }

        public static void DrawMessageIcon(Graphics g, XpMessageIcon icon, Rectangle r)
        {
            if (icon == XpMessageIcon.None) return;
            Color c1, c2; string glyph = "i";
            if (icon == XpMessageIcon.Information) { c1 = Color.FromArgb(112, 201, 255); c2 = Color.FromArgb(15, 89, 207); glyph = "i"; }
            else if (icon == XpMessageIcon.Warning) { c1 = Color.FromArgb(255, 229, 126); c2 = Color.FromArgb(226, 138, 17); glyph = "!"; }
            else if (icon == XpMessageIcon.Error) { c1 = Color.FromArgb(255, 139, 117); c2 = Color.FromArgb(190, 38, 23); glyph = "×"; }
            else { c1 = Color.FromArgb(112, 201, 255); c2 = Color.FromArgb(15, 89, 207); glyph = "?"; }
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(r);
                using (LinearGradientBrush b = new LinearGradientBrush(r, c1, c2, 65f)) g.FillPath(b, p);
                GraphicsState s = g.Save();
                g.SetClip(p);
                using (LinearGradientBrush gl = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, r.Height / 2), Color.FromArgb(140, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                    g.FillEllipse(gl, r.X + 3, r.Y - 3, r.Width - 6, r.Height / 2);
                g.Restore(s);
                using (Pen pen = new Pen(Theme.Mix(c2, Color.Black, 0.35f), 1.5f)) g.DrawPath(pen, p);
            }
            using (Font f = new Font("Tahoma", r.Height * 0.58f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat())
            using (SolidBrush wb = new SolidBrush(Color.White))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(glyph, f, wb, new RectangleF(r.X, r.Y + (glyph == "i" ? 0 : -1), r.Width, r.Height), sf);
            }
        }
    }

    public static class XpMessageBox
    {
        public static DialogResult Show(IWin32Window owner, string text, string caption, XpMessageButtons buttons, XpMessageIcon icon)
        {
            using (XpMessageBoxForm f = new XpMessageBoxForm(text, caption, buttons, icon))
            {
                if (owner != null) return f.ShowDialog(owner);
                f.TopMost = true;
                return f.ShowDialog();
            }
        }

        public static DialogResult Show(IWin32Window owner, string text, string caption)
        {
            return Show(owner, text, caption, XpMessageButtons.OK, XpMessageIcon.Information);
        }

        public static DialogResult Info(IWin32Window owner, string text, string caption)
        {
            return Show(owner, text, caption, XpMessageButtons.OK, XpMessageIcon.Information);
        }

        public static DialogResult Error(IWin32Window owner, string text, string caption)
        {
            return Show(owner, text, caption, XpMessageButtons.OK, XpMessageIcon.Error);
        }

        public static DialogResult Confirm(IWin32Window owner, string text, string caption)
        {
            return Show(owner, text, caption, XpMessageButtons.YesNo, XpMessageIcon.Question);
        }
    }

    public class XpInputBoxForm : XpWindowForm
    {
        private readonly string prompt;
        private readonly IconKind promptIcon;
        public XpTextBox InputBox;
        public string Result;

        public XpInputBoxForm(string title, string promptText, string initial, IconKind icon)
        {
            IsDialogWindow = true;
            WindowIconKind = IconKind.Run;
            prompt = promptText ?? string.Empty;
            promptIcon = icon;
            Text = title;
            SetFixedSize(390, 168);
            InputBox = new XpTextBox();
            InputBox.Location = new Point(68, 48);
            InputBox.Size = new Size(Body.Width - 86, 24);
            InputBox.Text = initial ?? string.Empty;
            Body.Controls.Add(InputBox);
            XpButton ok = new XpButton();
            ok.Text = "确定"; ok.Size = new Size(78, 24); ok.Location = new Point(Body.Width - 86 - 86, Body.Height - 38); ok.BackColor = Theme.WindowBg; ok.IsDefault = true; ok.DialogResult = DialogResult.OK;
            XpButton cancel = new XpButton();
            cancel.Text = "取消"; cancel.Size = new Size(78, 24); cancel.Location = new Point(Body.Width - 86, Body.Height - 38); cancel.BackColor = Theme.WindowBg; cancel.DialogResult = DialogResult.Cancel;
            Body.Controls.Add(ok); Body.Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintInputPrompt(e.Graphics); };
            Shown += delegate { InputBox.Input.Focus(); InputBox.SelectAll(); };
        }

        private void PaintInputPrompt(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            XpMessageBoxForm.DrawMessageIcon(g, promptIcon == IconKind.None ? XpMessageIcon.None : XpMessageIcon.Information, new Rectangle(20, 18, 32, 32));
            using (SolidBrush b = new SolidBrush(Theme.ControlText))
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.Word;
                g.DrawString(prompt, Theme.FontDialog, b, new RectangleF(68, 18, Body.Width - 68 - 22, 32), sf);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (DialogResult == DialogResult.OK) Result = InputBox.Text;
            base.OnFormClosed(e);
        }

        public static string Show(IWin32Window owner, string title, string prompt, string initial, IconKind icon)
        {
            using (XpInputBoxForm f = new XpInputBoxForm(title, prompt, initial, icon))
            {
                if (owner != null) f.ShowDialog(owner); else { f.TopMost = true; f.ShowDialog(); }
                return f.DialogResult == DialogResult.OK ? f.Result : null;
            }
        }
    }

    public static class XpInputBox
    {
        public static string Show(IWin32Window owner, string title, string prompt, string initial, IconKind icon)
        {
            return XpInputBoxForm.Show(owner, title, prompt, initial, icon);
        }
    }

    public class XpMenuHeader
    {
        public string Text;
        public Func<List<XpMenuItem>> Build;
        public Rectangle Bounds;
    }

    public class XpMenuBar : Control
    {
        private readonly List<XpMenuHeader> headers = new List<XpMenuHeader>();
        private int hoverIndex = -1;
        private int openIndex = -1;
        private XpMenu openMenu;
        public bool ShowBrand = false;

        public XpMenuBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 22;
            Dock = DockStyle.Top;
            Font = Theme.CloneFont(Theme.FontUi);
            BackColor = Theme.WindowBg;
        }

        public void AddMenu(string text, Func<List<XpMenuItem>> builder)
        {
            XpMenuHeader h = new XpMenuHeader();
            h.Text = text;
            h.Build = builder;
            headers.Add(h);
            LayoutHeaders();
        }

        private void LayoutHeaders()
        {
            int x = 4;
            foreach (XpMenuHeader h in headers)
            {
                int w = TextRenderer.MeasureText(h.Text, Font).Width + 12;
                h.Bounds = new Rectangle(x, 0, w, Height);
                x += w;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutHeaders();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            // Luna menu-bar is a very light warm grey with a subtle beige bottom rule.
            Theme.FillVGrad(g, ClientRectangle, Color.FromArgb(244, 243, 238), Color.FromArgb(239, 238, 231));
            using (Pen bottom = new Pen(Color.FromArgb(214, 209, 188))) g.DrawLine(bottom, 0, Height - 1, Width, Height - 1);
            using (Pen bottom2 = new Pen(Color.FromArgb(255, 255, 253))) g.DrawLine(bottom2, 0, Height - 2, Width, Height - 2);
            if (ShowBrand && Width > 40)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(XpIcons.Get(IconKind.WindowsFlag, 16), new Rectangle(Width - 24, 3, 16, 16));
            }
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            foreach (XpMenuHeader h in headers)
            {
                bool isHover = h.Bounds.Contains(PointToClient(Cursor.Position)) && (hoverIndex == headers.IndexOf(h) || openIndex == headers.IndexOf(h));
                if (isHover)
                {
                    Rectangle r = new Rectangle(h.Bounds.X - 1, 1, h.Bounds.Width + 1, Height - 3);
                    using (GraphicsPath hp = Theme.RoundRect(new RectangleF(r.X, r.Y, r.Width, r.Height), 2f))
                    {
                        using (LinearGradientBrush hb = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, r.Height + 1), Color.White, Color.FromArgb(207, 226, 251), LinearGradientMode.Vertical)) g.FillPath(hb, hp);
                        using (Pen p = new Pen(Color.FromArgb(136, 166, 208))) g.DrawPath(p, hp);
                    }
                }
                Color tc = isHover ? Theme.ControlText : Theme.ControlText;
                using (SolidBrush b = new SolidBrush(tc))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(h.Text, Font, b, h.Bounds, sf);
                }
            }
        }

        private int HitHeader(Point p)
        {
            for (int i = 0; i < headers.Count; i++) if (headers[i].Bounds.Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitHeader(e.Location);
            if (idx != hoverIndex) { hoverIndex = idx; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1) { hoverIndex = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int idx = HitHeader(e.Location);
            if (idx < 0) return;
            if (openMenu != null && !openMenu.IsDisposed) { openMenu.Close(); openMenu = null; openIndex = -1; Invalidate(); return; }
            openIndex = idx;
            List<XpMenuItem> items = headers[idx].Build();
            Point screen = PointToScreen(new Point(headers[idx].Bounds.X, Height));
            openMenu = XpMenu.ShowAt(screen, items);
            if (openMenu != null)
            {
                XpMenu m = openMenu;
                m.FormClosed += delegate { if (openMenu == m) { openMenu = null; openIndex = -1; } Invalidate(); };
            }
            Invalidate();
        }
    }
}
