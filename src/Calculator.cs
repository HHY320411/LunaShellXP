using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace LunaShell
{
    /// <summary>
    /// Windows XP Calculator (Standard view), laid out after the original 260x260 XP
    /// screenshot: Edit/View/Help menu bar, six-column keypad and memory indicator square.
    /// </summary>
    internal class XpCalculatorForm : XpWindowForm
    {
        private class CalcKey
        {
            public string Label;
            public string Id;
            public int Row, Col, ColSpan;
            public Rectangle Rect;
            public bool IsMemory;
            public bool IsDanger;
        }

        private readonly List<CalcKey> keys = new List<CalcKey>();
        private string display = "0";
        private bool newEntry = true;
        private bool error;
        private string pendingOp;
        private double accumulator;
        private bool hasAccumulator;
        private double memory;
        private bool memorySet;

        private int hoverIndex = -1;
        private int pressedIndex = -1;
        private int hoverMenu = -1;
        private Rectangle displayRect;
        private Rectangle[] menuRects;
        private const int GridTop = 57;
        private const int GridGap = 4;
        private const int KeyH = 27;
        private const int KeyW = 38;
        private readonly string[] menuTitles = new string[] { "编辑(E)", "查看(V)", "帮助(H)" };

        public XpCalculatorForm()
        {
            IsDialogWindow = false;
            WindowIconKind = IconKind.Calculator;
            Text = "计算器";
            SetFixedSize(270, 263);
            CanMinimize = true; CanMaximize = false; CanResize = false;
            BuildKeys();
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintCalculator(e.Graphics); };
            Body.MouseMove += Body_MouseMove;
            Body.MouseLeave += delegate { if (hoverIndex != -1 || hoverMenu != -1) { hoverIndex = -1; hoverMenu = -1; Body.Cursor = Cursors.Default; Body.Invalidate(); } };
            Body.MouseDown += Body_MouseDown;
            Body.MouseUp += Body_MouseUp;
        }

        private void BuildKeys()
        {
            keys.Clear();
            menuRects = new Rectangle[menuTitles.Length];
            int mx = 5;
            for (int i = 0; i < menuTitles.Length; i++)
            {
                int w = TextRenderer.MeasureText(menuTitles[i], Theme.FontUi).Width + 6;
                menuRects[i] = new Rectangle(mx, 0, w, 20);
                mx += w;
            }
            int totalW = KeyW * 6 + GridGap * 5;
            int startX = (Body.Width - totalW) / 2;
            displayRect = new Rectangle(startX, 25, totalW, 22);
            // Row 0: memory indicator (col 0) + Backspace/CE/C spanning the remaining columns.
            AddKey("Backspace", "back", 0, 1, 2, false, true);
            AddKey("CE", "ce", 0, 3, 2, false, true);
            AddKey("C", "c", 0, 5, 1, false, true);
            // Rows 1..4: authentic XP Standard keypad (no M- key).
            string[][] labels = new string[][]
            {
                new string[] { "MC", "7", "8", "9", "/", "sqrt" },
                new string[] { "MR", "4", "5", "6", "*", "%" },
                new string[] { "MS", "1", "2", "3", "-", "1/x" },
                new string[] { "M+", "0", "+/-", ".", "+", "=" }
            };
            string[][] ids = new string[][]
            {
                new string[] { "mc", "7", "8", "9", "/", "sqrt" },
                new string[] { "mr", "4", "5", "6", "*", "%" },
                new string[] { "ms", "1", "2", "3", "-", "inv" },
                new string[] { "m+", "0", "neg", ".", "+", "=" }
            };
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 6; c++)
                {
                    bool mem = c == 0;
                    AddKey(labels[r][c], ids[r][c], r + 1, c, 1, mem, labels[r][c] == "C" || labels[r][c] == "CE");
                }
            foreach (CalcKey k in keys)
            {
                int x = startX + k.Col * (KeyW + GridGap);
                int y = k.Row == 0 ? GridTop : GridTop + k.Row * (KeyH + GridGap);
                int w = KeyW * k.ColSpan + GridGap * (k.ColSpan - 1);
                k.Rect = new Rectangle(x, y, w, KeyH);
            }
        }

        private void AddKey(string label, string id, int row, int col, int colSpan, bool memory, bool danger)
        {
            CalcKey k = new CalcKey();
            k.Label = label; k.Id = id; k.Row = row; k.Col = col; k.ColSpan = colSpan; k.IsMemory = memory; k.IsDanger = danger;
            keys.Add(k);
        }

        private int HitKey(Point p)
        {
            for (int i = 0; i < keys.Count; i++) if (keys[i].Rect.Contains(p)) return i;
            return -1;
        }

        private int HitMenu(Point p)
        {
            if (menuRects == null) return -1;
            for (int i = 0; i < menuRects.Length; i++) if (menuRects[i].Contains(p)) return i;
            return -1;
        }

        private void Body_MouseMove(object sender, MouseEventArgs e)
        {
            int key = HitKey(e.Location);
            int menu = key < 0 ? HitMenu(e.Location) : -1;
            if (key != hoverIndex || menu != hoverMenu)
            {
                hoverIndex = key; hoverMenu = menu;
                Body.Cursor = key >= 0 || menu >= 0 ? Cursors.Hand : Cursors.Default;
                Body.Invalidate();
            }
        }

        private void Body_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            pressedIndex = HitKey(e.Location);
            Body.Invalidate();
        }

        private void Body_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int p = pressedIndex; pressedIndex = -1; Body.Invalidate();
            if (p >= 0 && p == HitKey(e.Location)) Press(keys[p].Id);
            else
            {
                int menu = HitMenu(e.Location);
                if (menu >= 0) ShowCalcMenu(menu);
            }
        }

        private void ShowCalcMenu(int index)
        {
            List<XpMenuItem> items = new List<XpMenuItem>();
            if (index == 0)
            {
                items.Add(XpMenuItem.Make("复制(C)", IconKind.Copy, "Ctrl+C", delegate { try { Clipboard.SetText(DisplayedValue()); } catch { } }));
                items.Add(XpMenuItem.Make("粘贴(P)", IconKind.Paste, "Ctrl+V", delegate { PasteValue(); }));
            }
            else if (index == 1)
            {
                XpMenuItem std = XpMenuItem.Make("标准型(S)", delegate { });
                std.Checked = true; std.Enabled = false; items.Add(std);
                items.Add(XpMenuItem.Make("科学型(C)", delegate { }).Disable());
                items.Add(XpMenuItem.SeparatorItem());
                items.Add(XpMenuItem.Make("数字分组(I)", delegate { }).Disable());
            }
            else
            {
                items.Add(XpMenuItem.Make("帮助主题(H)", IconKind.Help, "F1", delegate { Core.Shell.ShowHelp(Core.Shell.GetDialogOwner(this)); }));
                items.Add(XpMenuItem.SeparatorItem());
                items.Add(XpMenuItem.Make("关于计算器(A)", IconKind.Calculator, delegate
                {
                    XpMessageBox.Info(Core.Shell.GetDialogOwner(this), "计算器\r\nLunaShell XP 标准计算器\r\n\r\n支持键盘输入、内存、百分比、平方根、倒数和剪贴板复制/粘贴。", "关于计算器");
                }));
            }
            Point p = Body.PointToScreen(new Point(menuRects[index].X, 22));
            XpMenu.ShowAt(p, items);
        }

        private void PaintCalculator(Graphics g)
        {
            g.Clear(Theme.WindowBg);
            Theme.ConfigureGraphics(g);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            int totalW = KeyW * 6 + GridGap * 5;
            int startX = (Body.Width - totalW) / 2;
            // menu strip
            Rectangle mb = new Rectangle(0, 0, Body.Width, 21);
            using (SolidBrush mbb = new SolidBrush(Color.FromArgb(241, 240, 233))) g.FillRectangle(mbb, mb);
            using (Pen mline = new Pen(Color.FromArgb(216, 210, 189))) g.DrawLine(mline, 0, 20, Body.Width, 20);
            for (int i = 0; i < menuTitles.Length; i++)
            {
                if (i == hoverMenu)
                {
                    Rectangle r = new Rectangle(menuRects[i].X - 1, 1, menuRects[i].Width + 1, 18);
                    using (LinearGradientBrush hb = new LinearGradientBrush(r, Color.White, Color.FromArgb(207, 226, 251), LinearGradientMode.Vertical)) g.FillRectangle(hb, r);
                    using (Pen hp = new Pen(Color.FromArgb(136, 166, 208))) g.DrawRectangle(hp, r.X, r.Y, r.Width - 1, r.Height - 1);
                }
                TextRenderer.DrawText(g, menuTitles[i], Theme.FontUi, menuRects[i], Theme.ControlText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }
            // display
            using (SolidBrush db = new SolidBrush(Color.White)) g.FillRectangle(db, displayRect);
            using (Pen outer = new Pen(Color.FromArgb(127, 157, 185))) g.DrawRectangle(outer, displayRect.X, displayRect.Y, displayRect.Width - 1, displayRect.Height - 1);
            using (Pen inner = new Pen(Color.FromArgb(228, 233, 240))) g.DrawRectangle(inner, displayRect.X + 1, displayRect.Y + 1, displayRect.Width - 3, displayRect.Height - 3);
            if (memorySet)
            {
                using (Font mf = new Font("Tahoma", 7.5f, FontStyle.Bold))
                using (SolidBrush mb2 = new SolidBrush(Color.FromArgb(170, 36, 36)))
                    g.DrawString("M", mf, mb2, displayRect.X + 4, displayRect.Y + 4);
            }
            string shown = DisplayedValue();
            using (Font df = new Font("Tahoma", error ? 9.5f : 11.5f, FontStyle.Regular))
            using (SolidBrush tb = new SolidBrush(Color.Black))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Far;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(shown, df, tb, new RectangleF(displayRect.X + 3, displayRect.Y + 1, displayRect.Width - 8, displayRect.Height - 2), sf);
            }
            // memory indicator square (empty sunken cell at row 0, col 0)
            Rectangle memSquare = new Rectangle(startX, GridTop, KeyW, KeyH);
            using (SolidBrush sb = new SolidBrush(Theme.WindowBg)) g.FillRectangle(sb, memSquare);
            using (Pen dark = new Pen(Color.FromArgb(128, 125, 116))) { g.DrawLine(dark, memSquare.X, memSquare.Y, memSquare.Right - 1, memSquare.Y); g.DrawLine(dark, memSquare.X, memSquare.Y, memSquare.X, memSquare.Bottom - 1); }
            using (Pen lightp = new Pen(Color.White)) { g.DrawLine(lightp, memSquare.X + 1, memSquare.Bottom - 1, memSquare.Right - 1, memSquare.Bottom - 1); g.DrawLine(lightp, memSquare.Right - 1, memSquare.Y + 1, memSquare.Right - 1, memSquare.Bottom - 1); }
            // keys
            for (int i = 0; i < keys.Count; i++)
            {
                CalcKey k = keys[i];
                bool hot = i == hoverIndex;
                bool pressed = i == pressedIndex;
                Color top, bottom, border;
                if (pressed) { top = Color.FromArgb(190, 211, 240); bottom = Color.FromArgb(224, 236, 251); border = Color.FromArgb(35, 84, 160); }
                else if (hot) { top = Color.White; bottom = Color.FromArgb(214, 230, 251); border = Color.FromArgb(38, 91, 172); }
                else { top = Color.FromArgb(255, 255, 253); bottom = Color.FromArgb(236, 234, 223); border = Color.FromArgb(47, 95, 168); }
                using (GraphicsPath path = Theme.RoundRect(new RectangleF(k.Rect.X + 0.5f, k.Rect.Y + 0.5f, k.Rect.Width - 1.5f, k.Rect.Height - 1.5f), 2.2f))
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(k.Rect.X, k.Rect.Y, Math.Max(1, k.Rect.Width), k.Rect.Height + 1), top, bottom, LinearGradientMode.Vertical))
                {
                    g.FillPath(b, path);
                    using (Pen pen = new Pen(border)) g.DrawPath(pen, path);
                }
                Color tc = (k.IsMemory || k.IsDanger) ? (k.Id == "back" || k.Id == "ce" || k.Id == "c" ? Color.FromArgb(196, 20, 20) : Color.FromArgb(176, 18, 18)) : Color.FromArgb(10, 28, 175);
                bool wideLabel = k.Label.Length > 2 || k.Label == "+/-";
                using (Font kf = wideLabel ? new Font("Tahoma", 7.8f, FontStyle.Regular) : new Font("Tahoma", 9f, FontStyle.Regular))
                using (StringFormat sf = new StringFormat())
                using (SolidBrush tb = new SolidBrush(tc))
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(k.Label, kf, tb, new RectangleF(k.Rect.X, k.Rect.Y + (pressed ? 1 : 0), k.Rect.Width, k.Rect.Height), sf);
                }
            }
        }

        private string DisplayedValue()
        {
            if (error) return display;
            if (display.IndexOf('.') < 0 && display.IndexOf('E') < 0 && display.IndexOf('e') < 0) return display + ".";
            return display;
        }

        private double CurrentValue()
        {
            double v;
            if (double.TryParse(display, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
            return 0;
        }

        private static string Format(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "0";
            if (Math.Abs(value) < 1e-14) value = 0;
            double rounded = double.Parse(value.ToString("G15", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            string s = rounded.ToString("G15", CultureInfo.InvariantCulture);
            if (s.IndexOf('E') >= 0) s = rounded.ToString("G10", CultureInfo.InvariantCulture);
            return s.Replace(",", string.Empty);
        }

        private void SetError(string msg)
        {
            error = true;
            display = msg;
            pendingOp = null; hasAccumulator = false; newEntry = true;
        }

        private void ClearAll()
        {
            display = "0"; pendingOp = null; accumulator = 0; hasAccumulator = false; newEntry = true; error = false;
        }

        private void PasteValue()
        {
            try
            {
                string s = (Clipboard.GetText() ?? string.Empty).Trim().Replace(",", string.Empty);
                double v;
                if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                {
                    error = false; display = Format(v); newEntry = true; Body.Invalidate();
                }
            }
            catch { }
        }

        private void Press(string id)
        {
            if (id == "c") { ClearAll(); Body.Invalidate(); return; }
            if (id == "ce") { if (error) ClearAll(); else { display = "0"; newEntry = true; } Body.Invalidate(); return; }
            if (error && id != "c" && id != "ce") { Body.Invalidate(); return; }
            if (id.Length == 1 && ((id[0] >= '0' && id[0] <= '9') || id[0] == '.')) { InputDigit(id[0]); Body.Invalidate(); return; }
            double v = CurrentValue();
            if (id == "back")
            {
                if (newEntry) { Body.Invalidate(); return; }
                if (display.Length <= 1) { display = "0"; newEntry = true; }
                else { display = display.Substring(0, display.Length - 1); if (display == "-" || display.Length == 0) { display = "0"; newEntry = true; } }
            }
            else if (id == "neg") { if (display != "0") { if (display.StartsWith("-")) display = display.Substring(1); else display = "-" + display; } }
            else if (id == "sqrt") { if (v < 0) SetError("函数输入无效。"); else { display = Format(Math.Sqrt(v)); newEntry = true; } }
            else if (id == "inv") { if (v == 0) SetError("除数不能为零。"); else { display = Format(1.0 / v); newEntry = true; } }
            else if (id == "%")
            {
                if (pendingOp != null && (pendingOp == "*" || pendingOp == "/")) v = accumulator * v / 100.0; else v = v / 100.0;
                display = Format(v); newEntry = true;
            }
            else if (id == "+" || id == "-" || id == "*" || id == "/")
            {
                if (pendingOp != null && !newEntry)
                {
                    if (!ComputePending()) { Body.Invalidate(); return; }
                    v = accumulator;
                }
                else if (!hasAccumulator) { accumulator = v; }
                pendingOp = id; hasAccumulator = true; newEntry = true; display = Format(accumulator);
            }
            else if (id == "=")
            {
                if (pendingOp != null) { ComputePending(); pendingOp = null; hasAccumulator = false; newEntry = true; }
            }
            else if (id == "mc") { memory = 0; memorySet = false; }
            else if (id == "mr") { if (memorySet) { display = Format(memory); newEntry = true; } }
            else if (id == "ms") { memory = v; memorySet = true; newEntry = true; }
            else if (id == "m+") { memory += v; memorySet = true; newEntry = true; }
            else if (id == "m-") { memory -= v; memorySet = true; newEntry = true; }
            Body.Invalidate();
        }

        private void InputDigit(char c)
        {
            if (error) ClearAll();
            if (newEntry)
            {
                display = c == '.' ? "0." : c.ToString();
                newEntry = false;
                return;
            }
            if (c == '.') { if (display.IndexOf('.') >= 0) return; display += "."; return; }
            if (display.Length >= 16) return;
            if (display == "0") display = c.ToString();
            else if (display == "-0") display = "-" + c.ToString();
            else display += c;
        }

        private bool ComputePending()
        {
            double b = CurrentValue();
            if (pendingOp == "/" && Math.Abs(b) < 1e-15) { SetError("除数不能为零。"); return false; }
            double r;
            switch (pendingOp)
            {
                case "+": r = accumulator + b; break;
                case "-": r = accumulator - b; break;
                case "*": r = accumulator * b; break;
                case "/": r = accumulator / b; break;
                default: r = b; break;
            }
            if (double.IsNaN(r) || double.IsInfinity(r)) { SetError("函数输入无效。"); return false; }
            accumulator = r;
            display = Format(r);
            newEntry = true;
            return true;
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            char c = e.KeyChar;
            if ((c >= '0' && c <= '9') || c == '.' || c == '+' || c == '-' || c == '*' || c == '/' || c == '%') { Press(c.ToString()); e.Handled = true; }
            else if (c == 27) { Press("c"); e.Handled = true; }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.C)) { try { Clipboard.SetText(DisplayedValue()); } catch { } return true; }
            if (keyData == (Keys.Control | Keys.V)) { PasteValue(); return true; }
            if (keyData == Keys.Enter) { Press("="); return true; }
            if (keyData == Keys.Back) { Press("back"); return true; }
            if (keyData == Keys.Delete) { Press("ce"); return true; }
            if (keyData == Keys.Escape) { Press("c"); return true; }
            if (keyData == Keys.F1) { Core.Shell.ShowHelp(Core.Shell.GetDialogOwner(this)); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
