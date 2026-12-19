using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace LunaShell
{
    internal static class DialogPaint
    {
        public static void Text(Graphics g, string text, Font font, Color color, float x, float y, float width, float height, StringAlignment align, StringAlignment lineAlign)
        {
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = align; sf.LineAlignment = lineAlign;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(text, font, b, new RectangleF(x, y, width, height), sf);
            }
        }

        public static void Wrap(Graphics g, string text, Font font, Color color, float x, float y, float width, float height)
        {
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.Word;
                g.DrawString(text, font, b, new RectangleF(x, y, width, height), sf);
            }
        }

        public static void BulletList(Graphics g, string[] lines, Font font, Color textColor, float x, float y, float width, float maxY)
        {
            float cy = y;
            using (SolidBrush tb = new SolidBrush(textColor))
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.Word;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                foreach (string raw in lines)
                {
                    if (cy + 18 > maxY) break;
                    string line = raw ?? string.Empty;
                    if (line.StartsWith("##"))
                    {
                        using (SolidBrush hb = new SolidBrush(Color.FromArgb(22, 79, 166)))
                        using (Font hf = new Font(Theme.FontUi, FontStyle.Bold))
                        {
                            g.DrawString(line.Substring(2), hf, hb, new RectangleF(x, cy + 3, width, 20), sf);
                        }
                        cy += 25;
                        continue;
                    }
                    if (line.Length == 0) { cy += 8; continue; }
                    bool bullet = line.StartsWith("- ");
                    float indent = bullet ? 14 : 0;
                    SizeF sz = g.MeasureString(line, font, new SizeF(width - indent, 1000), sf);
                    if (cy + sz.Height > maxY) break;
                    if (bullet)
                    {
                        using (SolidBrush dot = new SolidBrush(Color.FromArgb(218, 132, 35))) g.FillEllipse(dot, x + 3, cy + 6, 4, 4);
                    }
                    g.DrawString(line, font, tb, new RectangleF(x + indent, cy, width - indent, sz.Height + 3), sf);
                    cy += sz.Height + 3;
                }
            }
        }
    }

    // ======================================================================
    // Run dialog
    // ======================================================================
    internal class XpRunDialog : XpWindowForm
    {
        private readonly XpTextBox input;
        private static readonly List<string> history = new List<string>();
        private XpButton okButton;

        public XpRunDialog()
        {
            IsDialogWindow = true;
            WindowIconKind = IconKind.Run;
            Text = "运行";
            SetFixedSize(432, 198);
            input = new XpTextBox();
            input.Location = new Point(66, 55);
            input.Size = new Size(Body.Width - 66 - 14, 24);
            input.Font = Theme.CloneFont(Theme.FontUi);
            input.Input.Font = Theme.CloneFont(Theme.FontUi);
            input.Input.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; ExecuteRun(); }
            };
            Body.Controls.Add(input);

            XpButton browse = new XpButton();
            browse.Text = "浏览(B)..."; browse.Size = new Size(78, 24); browse.Location = new Point(Body.Width - 14 - 78 * 3 - 12, Body.Height - 36);
            browse.BackColor = Theme.WindowBg;
            browse.Click += delegate
            {
                string startDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
                string p = XpFileDialog.ShowOpen(Core.Shell.GetDialogOwner(this), "浏览", startDir, "程序和可执行文件 (*.exe;*.bat;*.cmd;*.com)");
                if (!string.IsNullOrEmpty(p)) input.Text = p;
                input.Input.Focus();
            };
            Body.Controls.Add(browse);

            XpButton cancel = new XpButton();
            cancel.Text = "取消"; cancel.Size = new Size(78, 24); cancel.Location = new Point(Body.Width - 14 - 78 * 2 - 6, Body.Height - 36);
            cancel.BackColor = Theme.WindowBg; cancel.DialogResult = DialogResult.Cancel;
            Body.Controls.Add(cancel);

            okButton = new XpButton();
            okButton.Text = "确定"; okButton.Size = new Size(78, 24); okButton.Location = new Point(Body.Width - 14 - 78, Body.Height - 36);
            okButton.BackColor = Theme.WindowBg; okButton.IsDefault = true;
            okButton.Click += delegate { ExecuteRun(); };
            Body.Controls.Add(okButton);
            AcceptButton = okButton;
            CancelButton = cancel;
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintDialog(e.Graphics); };
            Shown += delegate { input.Input.Focus(); };
        }

        private void PaintDialog(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(IconKind.Run, 32), 20, 18, 32, 32);
            DialogPaint.Wrap(g, "请键入程序、文件夹、文档或 Internet 资源的名称，Windows 将为您打开它。", Theme.FontDialog, Theme.ControlText, 66, 13, Body.Width - 82, 38);
        }

        private void ExecuteRun()
        {
            string target = (input.Text ?? string.Empty).Trim();
            if (target.Length == 0) return;
            history.Remove(target);
            history.Insert(0, target);
            if (history.Count > 12) history.RemoveAt(history.Count - 1);
            DialogResult = DialogResult.OK;
            Close();
            // Let the modal loop finish and return focus before the launched window is activated.
            Core.Shell.Taskbar.BeginInvoke((Action)(delegate { Core.Shell.OpenPathOrUrl(target, Core.Shell.Taskbar); }));
        }
    }

    // ======================================================================
    // Power dialog
    // ======================================================================
    internal class XpPowerDialog : XpWindowForm
    {
        private readonly ShellController shell;
        private int hoverIndex = -1;
        private int pressedIndex = -1;
        private const int OptionW = 124, OptionH = 132;

        public XpPowerDialog(ShellController controller)
        {
            shell = controller;
            IsDialogWindow = true;
            WindowIconKind = IconKind.Power;
            Text = "关闭计算机";
            SetFixedSize(470, 296);
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintDialog(e.Graphics); };
            Body.MouseMove += delegate(object s, MouseEventArgs e) { int h = HitOption(e.Location); if (h != hoverIndex) { hoverIndex = h; Body.Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Body.Invalidate(); } };
            Body.MouseLeave += delegate { if (hoverIndex != -1) { hoverIndex = -1; Body.Invalidate(); } };
            Body.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressedIndex = HitOption(e.Location); Body.Invalidate(); } };
            Body.MouseUp += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                int p = pressedIndex; pressedIndex = -1; Body.Invalidate();
                if (p >= 0 && p == HitOption(e.Location)) Choose(p);
            };
        }

        private Rectangle OptionRect(int i)
        {
            int total = OptionW * 3 + 16;
            int startX = (Body.Width - total) / 2;
            return new Rectangle(startX + i * (OptionW + 8), 66, OptionW, OptionH);
        }

        private int HitOption(Point p)
        {
            for (int i = 0; i < 3; i++) if (OptionRect(i).Contains(p)) return i;
            return -1;
        }

        private void Choose(int index)
        {
            DialogResult = DialogResult.OK;
            Close();
            if (index == 0) shell.Deactivate();
            else if (index == 1) shell.ExitShell();
            else if (index == 2) shell.RestartShell();
        }

        private void PaintDialog(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            Rectangle full = new Rectangle(0, 0, Body.Width, Body.Height);
            using (LinearGradientBrush bg = new LinearGradientBrush(full, Color.FromArgb(13, 78, 203), Color.FromArgb(9, 55, 164), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(4);
                cb.Colors = new Color[] { Color.FromArgb(13, 82, 211), Color.FromArgb(34, 116, 235), Color.FromArgb(23, 92, 216), Color.FromArgb(9, 54, 161) };
                cb.Positions = new float[] { 0f, 0.36f, 0.66f, 1f };
                bg.InterpolationColors = cb;
                g.FillRectangle(bg, full);
            }
            using (LinearGradientBrush glow = new LinearGradientBrush(new Rectangle(0, 0, Body.Width, 110), Color.FromArgb(65, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                g.FillRectangle(glow, 0, 0, Body.Width, 110);
            using (Pen top = new Pen(Color.FromArgb(125, 185, 224, 255))) g.DrawLine(top, 0, 0, Body.Width, 0);
            DialogPaint.Text(g, "关闭计算机", Theme.FontBigTitle, Color.White, 0, 13, Body.Width, 24, StringAlignment.Center, StringAlignment.Center);
            DialogPaint.Text(g, "选择要执行的操作", Theme.FontUi, Color.FromArgb(215, 232, 247, 255), 0, 38, Body.Width, 18, StringAlignment.Center, StringAlignment.Center);
            string[] labels = new string[] { "切换用户", "关闭计算机", "重新启动" };
            string[] subs = new string[] { "返回 Windows 11", "退出 LunaShell", "重启 LunaShell" };
            IconKind[] icons = new IconKind[] { IconKind.Logoff, IconKind.Power, IconKind.Restart };
            for (int i = 0; i < 3; i++)
            {
                Rectangle r = OptionRect(i);
                bool hot = i == hoverIndex;
                bool pressed = i == pressedIndex;
                if (hot)
                {
                    using (GraphicsPath hp = Theme.RoundRect(new RectangleF(r.X, r.Y, r.Width, r.Height), 8f))
                    {
                        using (SolidBrush hb = new SolidBrush(Color.FromArgb(pressed ? 75 : 38, 255, 255, 255))) g.FillPath(hb, hp);
                        using (Pen pen = new Pen(Color.FromArgb(150, 215, 235, 255), 1.5f)) g.DrawPath(pen, hp);
                    }
                }
                Rectangle circle = new Rectangle(r.X + (r.Width - 72) / 2, r.Y + 10, 72, 72);
                using (GraphicsPath cp = new GraphicsPath())
                {
                    cp.AddEllipse(circle);
                    using (LinearGradientBrush cb = new LinearGradientBrush(circle, Color.FromArgb(95, 255, 255, 255), Color.FromArgb(22, 255, 255, 255), LinearGradientMode.Vertical)) g.FillPath(cb, cp);
                    using (Pen pen = new Pen(Color.FromArgb(170, 234, 244, 255), 2f)) g.DrawPath(pen, cp);
                }
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(XpIcons.Get(icons[i], 50), new Rectangle(circle.X + 11, circle.Y + 11, 50, 50));
                DialogPaint.Text(g, labels[i], Theme.FontUiBold, Color.White, r.X, r.Y + 89, r.Width, 20, StringAlignment.Center, StringAlignment.Center);
                DialogPaint.Text(g, subs[i], Theme.FontSmall, Color.FromArgb(225, 224, 239, 255), r.X, r.Y + 109, r.Width, 18, StringAlignment.Center, StringAlignment.Center);
            }
            DialogPaint.Text(g, "提示：按 Ctrl+Alt+Q 可随时在 Windows 11 与 LunaShell XP 之间切换。", Theme.FontSmall, Color.FromArgb(195, 222, 237, 255), 12, Body.Height - 25, Body.Width - 24, 18, StringAlignment.Center, StringAlignment.Center);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
        }
    }

    // ======================================================================
    // About dialog
    // ======================================================================
    internal class XpAboutDialog : XpWindowForm
    {
        public XpAboutDialog()
        {
            IsDialogWindow = true;
            WindowIconKind = IconKind.WindowsFlag;
            Text = "关于 LunaShell XP";
            SetFixedSize(530, 500);
            XpButton ok = new XpButton();
            ok.Text = "确定"; ok.Size = new Size(82, 24); ok.Location = new Point(Body.Width - 94, Body.Height - 34); ok.BackColor = Color.White; ok.IsDefault = true; ok.DialogResult = DialogResult.OK;
            Body.Controls.Add(ok);
            CancelButton = ok; AcceptButton = ok;
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintDialog(e.Graphics); };
        }

        private void PaintDialog(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            g.Clear(Color.White);
            Rectangle header = new Rectangle(0, 0, Body.Width, 94);
            using (LinearGradientBrush hb = new LinearGradientBrush(new Rectangle(0, 0, Body.Width, 95), Color.FromArgb(8, 67, 190), Color.FromArgb(38, 128, 244), LinearGradientMode.Horizontal))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { Color.FromArgb(9, 64, 184), Color.FromArgb(34, 124, 242), Color.FromArgb(7, 74, 203) };
                cb.Positions = new float[] { 0f, 0.55f, 1f };
                hb.InterpolationColors = cb;
                g.FillRectangle(hb, header);
            }
            using (LinearGradientBrush hg = new LinearGradientBrush(new Rectangle(0, 0, Body.Width, 46), Color.FromArgb(95, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical)) g.FillRectangle(hg, 0, 0, Body.Width, 46);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(IconKind.WindowsFlag, 54), 20, 19, 54, 54);
            DialogPaint.Text(g, "LunaShell XP", Theme.FontBigTitle, Color.White, 88, 15, Body.Width - 110, 32, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "Windows XP 经典桌面外壳  ·  版本 1.1.5", Theme.FontUi, Color.FromArgb(230, 235, 246, 255), 90, 52, Body.Width - 110, 22, StringAlignment.Near, StringAlignment.Center);

            DialogPaint.Text(g, "把 Windows 11 的桌面、任务栏和文件管理体验，重新带回 Windows XP Luna 的经典年代。", Theme.FontUi, Theme.ControlText, 24, 108, Body.Width - 48, 36, StringAlignment.Near, StringAlignment.Near);

            // left information card
            Rectangle leftHead = new Rectangle(22, 150, 232, 24);
            Rectangle leftBody = new Rectangle(22, 174, 232, 176);
            DrawCard(g, leftHead, leftBody, "系统信息");
            float ly = 185;
            string[] leftLines = new string[] {
                "操作系统:  Windows 11 (64 位)",
                "版本:  " + Environment.OSVersion.Version.ToString(),
                "外壳版本:  LunaShell XP 1.1.5",
                "运行环境:  .NET Framework 4.8",
                "屏幕分辨率:  " + Screen.PrimaryScreen.Bounds.Width + " × " + Screen.PrimaryScreen.Bounds.Height,
                "主题:  Windows XP Luna 蓝",
                "用户:  " + Core.UserDisplayName
            };
            foreach (string line in leftLines)
            {
                DialogPaint.Text(g, line, Theme.FontSmall, Theme.ControlText, 32, ly, 214, 18, StringAlignment.Near, StringAlignment.Center);
                ly += 21;
            }

            // right hotkeys card
            Rectangle rightHead = new Rectangle(266, 150, 242, 24);
            Rectangle rightBody = new Rectangle(266, 174, 242, 176);
            DrawCard(g, rightHead, rightBody, "键盘快捷键");
            string[,] keys = new string[,] {
                { "Ctrl + Alt + Q", "返回 Windows 11" }, { "Win", "打开或关闭开始菜单" }, { "Win + E", "打开资源管理器" },
                { "Win + D", "显示桌面" }, { "Win + R", "打开“运行”" }, { "Win + F", "搜索文件" }, { "Alt + F4", "关闭当前窗口" } };
            float ry = 185;
            for (int i = 0; i < keys.GetLength(0); i++)
            {
                using (Font kf = new Font("Tahoma", 8.25f, FontStyle.Bold))
                    DialogPaint.Text(g, keys[i, 0], kf, Color.FromArgb(18, 76, 171), 278, ry, 94, 18, StringAlignment.Near, StringAlignment.Center);
                DialogPaint.Text(g, keys[i, 1], Theme.FontSmall, Theme.ControlText, 374, ry, 128, 18, StringAlignment.Near, StringAlignment.Center);
                ry += 21;
            }

            DialogPaint.Wrap(g, "组件：Luna 任务栏与开始菜单 · 资源管理器 · 记事本 · 图片查看器 · 计算器 · 控制面板 · 显示属性 · 帮助和支持", Theme.FontSmall, Color.FromArgb(57, 66, 81), 24, 366, Body.Width - 48, 36);
            using (Pen sep = new Pen(Color.FromArgb(203, 209, 220))) g.DrawLine(sep, 24, 408, Body.Width - 24, 408);
            DialogPaint.Wrap(g, "本软件为原创复古桌面外壳，与 Microsoft 无关联；不包含 Windows XP 系统文件或 Microsoft 图标。Windows XP 为 Microsoft 商标。", Theme.FontSmall, Color.FromArgb(105, 111, 122), 24, 415, Body.Width - 130, 40);
        }

        private static void DrawCard(Graphics g, Rectangle head, Rectangle bodyRect, string title)
        {
            using (GraphicsPath hp = Theme.RoundRect(new RectangleF(head.X, head.Y, head.Width, head.Height + 6), 4f))
            using (LinearGradientBrush hb = new LinearGradientBrush(head, Color.FromArgb(88, 146, 231), Color.FromArgb(45, 108, 207), LinearGradientMode.Vertical)) g.FillPath(hb, hp);
            using (Pen pen = new Pen(Color.FromArgb(62, 116, 197))) g.DrawRectangle(pen, head.X, head.Y + 2, head.Width - 1, head.Height + 3);
            DialogPaint.Text(g, title, Theme.FontUiBold, Color.White, head.X + 10, head.Y, head.Width - 20, head.Height, StringAlignment.Near, StringAlignment.Center);
            using (SolidBrush wb = new SolidBrush(Color.FromArgb(249, 251, 254))) g.FillRectangle(wb, bodyRect);
            using (Pen border = new Pen(Color.FromArgb(188, 203, 225))) g.DrawRectangle(border, bodyRect.X, bodyRect.Y, bodyRect.Width - 1, bodyRect.Height - 1);
        }
    }

    // ======================================================================
    // Help and Support Center
    // ======================================================================
    internal class XpHelpDialog : XpWindowForm
    {
        private class HelpTopic
        {
            public string Title; public IconKind Icon; public string[] Lines;
            public HelpTopic(string title, IconKind icon, params string[] lines) { Title = title; Icon = icon; Lines = lines; }
        }

        private readonly List<HelpTopic> topics = new List<HelpTopic>();
        private int selected = 0;
        private int hover = -1;
        private readonly Rectangle[] topicRects = new Rectangle[6];

        public XpHelpDialog()
        {
            IsDialogWindow = true;
            WindowIconKind = IconKind.Help;
            Text = "帮助和支持中心";
            SetFixedSize(760, 560);
            BuildTopics();
            XpButton close = new XpButton();
            close.Text = "关闭"; close.Size = new Size(82, 24); close.Location = new Point(Body.Width - 94, Body.Height - 33); close.BackColor = Theme.WindowBg; close.DialogResult = DialogResult.Cancel;
            Body.Controls.Add(close);
            CancelButton = close;
            for (int i = 0; i < topics.Count; i++) topicRects[i] = new Rectangle(10, 112 + i * 36, 240, 32);
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintHelp(e.Graphics); };
            Body.MouseMove += delegate(object s, MouseEventArgs e) { int h = HitTopic(e.Location); if (h != hover) { hover = h; Body.Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Body.Invalidate(); } };
            Body.MouseLeave += delegate { if (hover != -1) { hover = -1; Body.Invalidate(); } };
            Body.MouseUp += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { int h = HitTopic(e.Location); if (h >= 0) { selected = h; Body.Invalidate(); } } };
        }

        private void BuildTopics()
        {
            topics.Add(new HelpTopic("LunaShell XP 使用指南", IconKind.Help,
                "##欢迎使用 LunaShell XP",
                "LunaShell XP 是一个运行在 Windows 11 上的原创 Windows XP Luna 风格桌面外壳。它用 XP 的视觉语言重新绘制了桌面、任务栏、开始菜单、资源管理器、记事本等常用界面。",
                "##界面组成",
                "- 底部任务栏：开始按钮、任务按钮和通知区域。单击任务按钮可切换或最小化窗口。",
                "- 开始菜单：按 Win 键或单击“开始”按钮打开；可启动我的电脑、记事本、计算器、画图、运行和搜索。",
                "- 桌面：显示我的电脑、我的文档、网上邻居、回收站、Internet Explorer 以及可选的桌面文件。",
                "- 窗口：所有 LunaShell XP 内置窗口都使用 XP 风格标题栏、菜单、工具栏和状态栏，可拖动、缩放、最小化、最大化和关闭。",
                "##返回 Windows 11",
                "按 Ctrl+Alt+Q 可随时在 LunaShell XP 与 Windows 11 之间切换。切换时，LunaShell XP 会自动恢复 Windows 11 的任务栏、桌面图标和工作区。"));
            topics.Add(new HelpTopic("键盘快捷键", IconKind.Run,
                "##全局快捷键",
                "Ctrl + Alt + Q    返回 Windows 11 / 重新启用 XP 桌面",
                "Ctrl + Alt + Shift + Q    备用切换键（当上一个热键被占用时自动启用）",
                "Win               打开或关闭开始菜单",
                "Win + E           打开 LunaShell XP 资源管理器",
                "Win + D           显示桌面（最小化或还原所有窗口）",
                "Win + R           打开“运行”对话框",
                "Win + F           打开“搜索”窗口",
                "Win + I           打开 XP 显示属性（屏蔽 Windows 11 设置）",
                "Win + S / Q       打开 XP 搜索（屏蔽 Windows 搜索）",
                "Win + A           打开 XP 控制面板（屏蔽快速设置）",
                "Win + X           打开 XP 系统属性（屏蔽 Win+X 快捷菜单）",
                "Win + P           打开 XP 显示属性（屏蔽投影面板）",
                "Win + Tab         在 XP 窗口间切换（屏蔽 Windows 11 任务视图）",
                "Alt + Tab         在 XP 窗口间切换；Shift+Alt+Tab 反向切换",
                "##资源管理器",
                "Alt + ←           后退        Alt + →           前进        Alt + ↑           向上一级",
                "Backspace         后退        F5                刷新        F2                重命名所选项目",
                "Delete            删除到回收站        Ctrl + C / X / V    复制 / 剪切 / 粘贴",
                "Ctrl + A          全选        Ctrl + L          编辑地址栏        Enter             打开所选项目",
                "##记事本",
                "Ctrl + N / O / S  新建 / 打开 / 保存        Ctrl + Shift + S  另存为",
                "Ctrl + F / F3     查找 / 查找下一个        F5                插入时间和日期"));
            topics.Add(new HelpTopic("资源管理器技巧", IconKind.Folder,
                "##浏览文件",
                "- 地址栏可直接输入路径，例如 C:\\Users，按 Enter 或单击“转到”。",
                "- 单击工具栏“视图”可在“图标”和“详细信息”之间切换；详细信息视图下单击列标题可排序。",
                "- 使用“后退 / 前进”历史按钮旁的下拉箭头可跳转到访问过的位置。",
                "##管理文件",
                "- 新建文件夹：单击左侧任务窗格中的“创建一个新文件夹”，输入名称后确定。",
                "- 重命名 / 删除：选择项目后按 F2 或 Delete，也可以使用右键菜单。删除的项目会先放入 Windows 回收站。",
                "- 复制 / 剪切 / 粘贴：选中项目后使用 Ctrl+C / Ctrl+X，在目标文件夹中按 Ctrl+V。",
                "- 属性：右键单击文件、文件夹或磁盘，选择“属性”查看详细信息。",
                "##特殊位置",
                "“我的电脑”显示所有磁盘；“控制面板”提供显示、系统、日期和时间等 XP 风格设置；双击“回收站”中的项目可以将其还原。"));
            topics.Add(new HelpTopic("自定义桌面", IconKind.Display,
                "##更换壁纸",
                "- 在桌面空白处右键单击，选择“属性”，打开“显示 属性”。",
                "- 在“桌面”选项卡中选择内置壁纸：绿丘晴空、碧海银沙、枫林晚照、星夜山岚或经典青绿。",
                "- 单击“浏览”可以选择自己的图片。支持拉伸、居中和平铺三种显示方式。",
                "- 单击“应用”立即生效，单击“确定”保存设置。设置保存在 %APPDATA%\\LunaShell\\settings.ini。",
                "##桌面图标",
                "- 右键单击桌面，勾选或取消“显示桌面文件”，可在 XP 精选桌面图标和真实桌面文件夹内容之间切换。",
                "- 直接删除桌面上的文件前会先询问确认，删除的项目进入 Windows 回收站。",
                "##外观",
                "“显示 属性”中的“主题”和“外观”选项卡显示当前使用的 Windows XP Luna 蓝主题。"));
            topics.Add(new HelpTopic("恢复 Windows 11", IconKind.Logoff,
                "##正常切换",
                "- 按 Ctrl+Alt+Q（被占用时为 Ctrl+Alt+Shift+Q），或单击开始按钮并选择“关闭计算机”中的“切换用户”，即可隐藏 LunaShell XP 并恢复 Windows 11 的桌面。",
                "- 恢复后，Windows 11 任务栏、桌面图标、原始工作区和最小化的窗口会自动还原。",
                "- LunaShell XP 仍在后台运行，并在 Windows 11 通知区域保留一个托盘图标。双击该图标可重新启用 XP 桌面。",
                "##深度 XP 接管",
                "- 激活期间会隐藏 Windows 11 任务栏，并屏蔽 Windows 11 的“设置”、开始菜单、搜索、快速设置、操作中心和小组件窗口；取消激活或退出后立即恢复。",
                "- 按 Win+I 打开 XP 显示属性；Win+S 打开 XP 搜索；Win+A 打开 XP 控制面板。其他 Windows 11 专用设置入口会显示 XP 风格提示，不会打开现代 Windows 11 设置。",
                "##完全退出",
                "- 右键单击通知区域中的 LunaShell XP 图标，选择“退出 LunaShell XP”；或在 XP 桌面按 Ctrl+Alt+Q 后使用托盘菜单退出。",
                "- 若记事本中有未保存的内容，退出前会逐个询问是否保存；从 Windows 11 托盘退出时不会重新弹出 XP 桌面。",
                "##紧急恢复",
                "- 如果热键或托盘不可用，请运行软件目录下的“恢复Windows11.cmd”。",
                "- 该脚本先通过内部退出事件请求 LunaShell XP 正常退出；若 5 秒内没有响应，会结束 LunaShellXP.exe，并按 Windows 11 真实任务栏的位置恢复工作区与任务栏。",
                "- 也可以在命令行执行 dist\\LunaShellXP.exe --restore-windows11，作用相同。"));
            topics.Add(new HelpTopic("关于本软件", IconKind.WindowsFlag,
                "##LunaShell XP 1.1.5",
                "一个使用 C# 和 .NET Framework 4.8 编写的 Windows XP Luna 风格桌面外壳，无需安装、无需管理员权限，也不依赖网络。",
                "- 核心：桌面接管、任务栏、开始菜单、Luna 窗口与菜单控件。",
                "- 应用：Windows 资源管理器、记事本、图片查看器、计算器、搜索、运行、显示属性、系统属性、日期和时间、帮助和支持。",
                "- 主题：原版 Bliss 壁纸、五张由程序实时绘制的怀旧壁纸和自定义图片支持。",
                "##声明",
                "本软件为原创复古桌面外壳，与 Microsoft Corporation 无关联，不包含 Windows XP 的系统文件。原版 Bliss 壁纸、开始按钮贴图与系统图标版权归 Microsoft，仅用于个人怀旧展示。Windows XP 是 Microsoft 的商标。",
                "更多信息请查看桌面右键菜单“属性”，或开始菜单中的“帮助和支持”。"));
        }

        private int HitTopic(Point p)
        {
            for (int i = 0; i < topics.Count; i++) if (topicRects[i].Contains(p)) return i;
            return -1;
        }

        private void PaintHelp(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            int w = Body.Width, h = Body.Height;
            g.Clear(Color.White);
            // header
            Rectangle header = new Rectangle(0, 0, w, 72);
            using (LinearGradientBrush hb = new LinearGradientBrush(new Rectangle(0, 0, w, 73), Color.FromArgb(13, 76, 194), Color.FromArgb(37, 131, 242), LinearGradientMode.Horizontal))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { Color.FromArgb(10, 68, 187), Color.FromArgb(34, 126, 240), Color.FromArgb(8, 74, 203) };
                cb.Positions = new float[] { 0f, 0.55f, 1f };
                hb.InterpolationColors = cb;
                g.FillRectangle(hb, header);
            }
            using (LinearGradientBrush hg = new LinearGradientBrush(new Rectangle(0, 0, w, 34), Color.FromArgb(95, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical)) g.FillRectangle(hg, 0, 0, w, 34);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(IconKind.WindowsFlag, 42), 18, 15, 42, 42);
            DialogPaint.Text(g, "帮助和支持中心", Theme.FontBigTitle, Color.White, 70, 11, 400, 32, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "LunaShell XP · Windows XP 经典桌面外壳使用指南", Theme.FontUi, Color.FromArgb(226, 235, 247, 255), 72, 42, 560, 20, StringAlignment.Near, StringAlignment.Center);
            // left pane
            int footerH = 46;
            Rectangle left = new Rectangle(0, 72, 258, h - 72 - footerH);
            using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(left.X, left.Y, left.Width, left.Height + 1), Color.FromArgb(237, 244, 253), Color.FromArgb(250, 252, 255), LinearGradientMode.Vertical)) g.FillRectangle(lb, left);
            using (Pen lsep = new Pen(Color.FromArgb(190, 205, 227))) g.DrawLine(lsep, 258, 72, 258, h - footerH);
            DialogPaint.Text(g, "选择一个任务", Theme.FontUiBold, Color.FromArgb(23, 77, 165), 18, 83, 220, 22, StringAlignment.Near, StringAlignment.Center);
            for (int i = 0; i < topics.Count; i++)
            {
                Rectangle r = topicRects[i];
                bool sel = i == selected;
                bool hot = i == hover;
                if (sel)
                {
                    using (GraphicsPath sp = Theme.RoundRect(new RectangleF(r.X, r.Y, r.Width, r.Height), 4f))
                    using (LinearGradientBrush sb = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, r.Height + 1), Color.White, Color.FromArgb(232, 242, 255), LinearGradientMode.Vertical))
                    {
                        g.FillPath(sb, sp);
                        using (Pen pen = new Pen(Color.FromArgb(148, 181, 227))) g.DrawPath(pen, sp);
                    }
                }
                else if (hot)
                {
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(216, 231, 250))) g.FillRectangle(hb, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
                }
                g.DrawImage(XpIcons.Get(topics[i].Icon, 20), r.X + 9, r.Y + 6, 20, 20);
                DialogPaint.Text(g, topics[i].Title, sel ? Theme.FontUiBold : Theme.FontUi, sel ? Color.FromArgb(13, 65, 151) : Theme.ControlText, r.X + 37, r.Y, r.Width - 42, r.Height, StringAlignment.Near, StringAlignment.Center);
            }
            // right content
            HelpTopic tp = topics[selected];
            DialogPaint.Text(g, tp.Title, Theme.FontBigTitle, Color.FromArgb(20, 77, 170), 278, 82, w - 298, 28, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "LunaShell XP 帮助", Theme.FontSmall, Color.FromArgb(119, 132, 153), 280, 108, 200, 16, StringAlignment.Near, StringAlignment.Center);
            using (Pen sep = new Pen(Color.FromArgb(201, 214, 233))) g.DrawLine(sep, 278, 126, w - 20, 126);
            DialogPaint.BulletList(g, tp.Lines, Theme.FontUi, Theme.ControlText, 280, 134, w - 304, h - footerH - 12);
            // footer
            Rectangle footer = new Rectangle(0, h - footerH, w, footerH);
            Theme.FillVGrad(g, footer, Color.FromArgb(248, 247, 241), Color.FromArgb(229, 227, 216));
            using (Pen ft = new Pen(Color.FromArgb(192, 189, 176))) g.DrawLine(ft, 0, footer.Y, w, footer.Y);
            DialogPaint.Text(g, "提示：按 Ctrl+Alt+Q 可随时返回 Windows 11。", Theme.FontSmall, Color.FromArgb(91, 97, 108), 16, footer.Y, w - 130, footerH, StringAlignment.Near, StringAlignment.Center);
        }
    }

    // ======================================================================
    // System properties
    // ======================================================================
    internal class XpSystemPropertiesDialog : XpWindowForm
    {
        private readonly string[] tabs = new string[] { "常规", "计算机名", "硬件", "高级" };
        private readonly Rectangle[] tabRects = new Rectangle[4];
        private int active = 0, hoverTab = -1;

        public XpSystemPropertiesDialog()
        {
            IsDialogWindow = true;
            WindowIconKind = IconKind.Computer;
            Text = "系统属性";
            SetFixedSize(476, 488);
            int x = 12;
            for (int i = 0; i < tabs.Length; i++)
            {
                int tw = TextRenderer.MeasureText(tabs[i], Theme.FontUi).Width + 20;
                tabRects[i] = new Rectangle(x, 6, tw, 26);
                x += tw + 2;
            }
            XpButton ok = new XpButton();
            ok.Text = "确定"; ok.Size = new Size(82, 24); ok.Location = new Point(Body.Width - 94, Body.Height - 34); ok.BackColor = Theme.WindowBg; ok.IsDefault = true; ok.DialogResult = DialogResult.OK;
            Body.Controls.Add(ok); AcceptButton = ok; CancelButton = ok;
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintDialog(e.Graphics); };
            Body.MouseMove += delegate(object s, MouseEventArgs e) { int h = HitTab(e.Location); if (h != hoverTab) { hoverTab = h; Body.Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Body.Invalidate(); } };
            Body.MouseLeave += delegate { if (hoverTab != -1) { hoverTab = -1; Body.Invalidate(); } };
            Body.MouseUp += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { int h = HitTab(e.Location); if (h >= 0) { active = h; Body.Invalidate(); } } };
        }

        private int HitTab(Point p)
        {
            for (int i = 0; i < tabRects.Length; i++) if (tabRects[i].Contains(p)) return i;
            return -1;
        }

        private void DrawTabs(Graphics g)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                Rectangle r = tabRects[i];
                bool sel = i == active;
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
        }

        private void DrawContentFrame(Graphics g)
        {
            Rectangle frame = new Rectangle(10, 33, Body.Width - 20, Body.Height - 33 - 46);
            using (Pen p = new Pen(Color.FromArgb(178, 175, 162))) g.DrawRectangle(p, frame.X, frame.Y, frame.Width - 1, frame.Height - 1);
            using (Pen p = new Pen(Color.FromArgb(255, 255, 252))) g.DrawRectangle(p, frame.X + 1, frame.Y + 1, frame.Width - 3, frame.Height - 3);
        }

        private void PaintDialog(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            g.Clear(Theme.WindowBg);
            DrawTabs(g); DrawContentFrame(g);
            if (active == 0) PaintGeneral(g);
            else if (active == 1) PaintComputerName(g);
            else if (active == 2) PaintHardware(g);
            else PaintAdvanced(g);
        }

        private void PaintGeneral(Graphics g)
        {
            g.DrawImage(XpIcons.Get(IconKind.WindowsFlag, 64), 38, 58, 64, 64);
            int x = 122, y = 54;
            DialogPaint.Text(g, "系统:", Theme.FontUiBold, Theme.ControlText, x, y, 80, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "Microsoft Windows 11 家庭中文版", Theme.FontUi, Theme.ControlText, x, y + 18, 312, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "版本 " + Environment.OSVersion.Version.ToString() + "  ·  LunaShell XP 1.1.5", Theme.FontUi, Theme.ControlText, x, y + 37, 320, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "LunaShell XP 经典桌面外壳正在运行。", Theme.FontUi, Theme.ControlText, x, y + 57, 320, 20, StringAlignment.Near, StringAlignment.Center);
            using (Pen sep = new Pen(Color.FromArgb(198, 195, 182))) g.DrawLine(sep, 38, 138, 438, 138);
            DialogPaint.Text(g, "注册到:", Theme.FontUiBold, Theme.ControlText, 38, 150, 80, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, Core.UserDisplayName, Theme.FontUi, Theme.ControlText, 124, 150, 300, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "LunaShell XP  ·  Windows XP Luna 经典桌面", Theme.FontUi, Theme.ControlText, 124, 169, 320, 20, StringAlignment.Near, StringAlignment.Center);
            using (Pen sep = new Pen(Color.FromArgb(198, 195, 182))) g.DrawLine(sep, 38, 198, 438, 198);
            DialogPaint.Text(g, "计算机:", Theme.FontUiBold, Theme.ControlText, 38, 210, 80, 20, StringAlignment.Near, StringAlignment.Center);
            string processor = "x64 处理器";
            try { string env = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER"); if (!string.IsNullOrEmpty(env)) processor = env; } catch { }
            DialogPaint.Text(g, "处理器:  " + processor, Theme.FontUi, Theme.ControlText, 124, 210, 316, 20, StringAlignment.Near, StringAlignment.Center);
            string ram = "未知";
            try { ram = FileOps.FormatSize((long)new Microsoft.VisualBasic.Devices.ComputerInfo().TotalPhysicalMemory); } catch { }
            DialogPaint.Text(g, "物理内存:  " + ram + "       逻辑处理器:  " + Environment.ProcessorCount.ToString() + " 个", Theme.FontUi, Theme.ControlText, 124, 231, 320, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "系统类型:  64 位操作系统，基于 x64 的处理器", Theme.FontUi, Theme.ControlText, 124, 252, 320, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Wrap(g, "提示：此电脑的物理硬件和 Windows 11 系统信息由宿主系统提供。LunaShell XP 仅替换桌面外壳界面，不会修改 Windows 内核、驱动或系统文件。", Theme.FontSmall, Color.FromArgb(88, 94, 105), 38, 292, 400, 50);
        }

        private void PaintComputerName(Graphics g)
        {
            DialogPaint.Text(g, "Windows 使用以下信息在网络中标识您的计算机。", Theme.FontUi, Theme.ControlText, 36, 56, 396, 30, StringAlignment.Near, StringAlignment.Near);
            DialogPaint.Text(g, "计算机描述:", Theme.FontUi, Theme.ControlText, 36, 102, 100, 20, StringAlignment.Near, StringAlignment.Center);
            DrawField(g, 146, 100, 280, "LunaShell XP 桌面 · " + Core.UserDisplayName);
            DialogPaint.Text(g, "完整的计算机名称:", Theme.FontUi, Theme.ControlText, 36, 138, 122, 20, StringAlignment.Near, StringAlignment.Center);
            string machine = Environment.MachineName;
            DrawField(g, 164, 136, 262, machine);
            DialogPaint.Text(g, "域:", Theme.FontUi, Theme.ControlText, 36, 174, 100, 20, StringAlignment.Near, StringAlignment.Center);
            DrawField(g, 146, 172, 280, "WORKGROUP");
            DialogPaint.Wrap(g, "计算机名、域和工作组设置由 Windows 11 系统管理。LunaShell XP 不会更改您的网络身份。\r\n\r\n若要重命名此计算机或更改域，请使用 Windows 11 的“系统设置”。", Theme.FontSmall, Color.FromArgb(88, 94, 105), 36, 220, 392, 86);
        }

        private void PaintHardware(Graphics g)
        {
            g.DrawImage(XpIcons.Get(IconKind.Computer, 42), 38, 54, 42, 42);
            DialogPaint.Text(g, "所有硬件设备及其驱动程序都由 Windows 11 管理。", Theme.FontUi, Theme.ControlText, 92, 54, 340, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "设备管理器会列出所有硬件设备。", Theme.FontUi, Theme.ControlText, 92, 76, 340, 22, StringAlignment.Near, StringAlignment.Center);
            using (Pen sep = new Pen(Color.FromArgb(198, 195, 182))) g.DrawLine(sep, 36, 116, 438, 116);
            string[][] rows = new string[][]
            {
                new string[] { "处理器", Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "x64 处理器" },
                new string[] { "逻辑处理器", Environment.ProcessorCount.ToString() + " 个" },
                new string[] { "系统类型", "64 位操作系统，基于 x64 的处理器" },
                new string[] { "显示适配器", "由 Windows 11 提供" },
                new string[] { "外壳渲染", "GDI+ 双缓冲自绘 (Luna 蓝)" }
            };
            int y = 132;
            foreach (string[] row in rows)
            {
                DialogPaint.Text(g, row[0], Theme.FontUiBold, Theme.ControlText, 40, y, 110, 20, StringAlignment.Near, StringAlignment.Center);
                DialogPaint.Text(g, row[1], Theme.FontUi, Theme.ControlText, 154, y, 290, 20, StringAlignment.Near, StringAlignment.Center);
                y += 27;
            }
            DialogPaint.Wrap(g, "提示：如需查看或更新驱动程序，请打开 Windows 11 的“设备管理器”。", Theme.FontSmall, Color.FromArgb(88, 94, 105), 40, 292, 388, 40);
        }

        private void PaintAdvanced(Graphics g)
        {
            DialogPaint.Text(g, "您必须作为管理员登录才能查看或更改大多数高级系统设置。", Theme.FontUi, Theme.ControlText, 36, 56, 392, 32, StringAlignment.Near, StringAlignment.Near);
            DialogPaint.Text(g, "LunaShell XP 外壳高级选项", Theme.FontUiBold, Theme.ControlText, 36, 98, 300, 20, StringAlignment.Near, StringAlignment.Center);
            using (Pen sep = new Pen(Color.FromArgb(198, 195, 182))) g.DrawLine(sep, 36, 122, 438, 122);
            DialogPaint.Text(g, "性能", Theme.FontUiBold, Theme.ControlText, 42, 138, 100, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "外观和性能:  调整为最佳外观（Windows XP Luna 主题）", Theme.FontUi, Theme.ControlText, 54, 160, 368, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "用户配置文件", Theme.FontUiBold, Theme.ControlText, 42, 198, 140, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "桌面设置保存在:  %APPDATA%\\LunaShell\\settings.ini", Theme.FontUi, Theme.ControlText, 54, 220, 368, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "启动和故障恢复", Theme.FontUiBold, Theme.ControlText, 42, 258, 140, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "LunaShell XP 不会更改 Windows 启动选项或系统服务。", Theme.FontUi, Theme.ControlText, 54, 280, 368, 20, StringAlignment.Near, StringAlignment.Center);
        }

        private static void DrawField(Graphics g, int x, int y, int w, string text)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(250, 250, 247))) g.FillRectangle(b, x, y, w, 22);
            using (Pen p = new Pen(Color.FromArgb(160, 158, 148))) g.DrawRectangle(p, x, y, w - 1, 21);
            DialogPaint.Text(g, text, Theme.FontUi, Theme.ControlText, x + 5, y, w - 10, 22, StringAlignment.Near, StringAlignment.Center);
        }
    }

    // ======================================================================
    // Date and time
    // ======================================================================
    internal class XpDateTimeDialog : XpWindowForm
    {
        private readonly Timer timer;
        private readonly XpButton settingsButton;
        private readonly XpButton okButton;

        public XpDateTimeDialog()
        {
            IsDialogWindow = true;
            WindowIconKind = IconKind.Clock;
            Text = "日期和时间 属性";
            SetFixedSize(438, 528);
            settingsButton = new XpButton();
            settingsButton.Text = "打开 XP 控制面板...";
            settingsButton.Size = new Size(180, 24);
            settingsButton.Location = new Point(20, Body.Height - 68);
            settingsButton.BackColor = Theme.WindowBg;
            settingsButton.Click += delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
                Core.Shell.Taskbar.BeginInvoke((Action)(delegate { Core.Shell.OpenExplorerSpecial(SpecialLocation.ControlPanel); }));
            };
            Body.Controls.Add(settingsButton);
            okButton = new XpButton();
            okButton.Text = "确定"; okButton.Size = new Size(82, 24); okButton.Location = new Point(Body.Width - 94, Body.Height - 34); okButton.BackColor = Theme.WindowBg; okButton.IsDefault = true; okButton.DialogResult = DialogResult.OK;
            Body.Controls.Add(okButton);
            AcceptButton = okButton; CancelButton = okButton;
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintDialog(e.Graphics); };
            timer = new Timer();
            timer.Interval = 500;
            timer.Tick += delegate { Body.Invalidate(new Rectangle(14, 56, Body.Width - 28, 150)); };
            timer.Start();
            FormClosed += delegate { timer.Stop(); timer.Dispose(); };
        }

        private void PaintDialog(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            g.Clear(Theme.WindowBg);
            int w = Body.Width;
            DialogPaint.Text(g, "日期和时间", Theme.FontHeading, Color.FromArgb(20, 70, 155), 18, 10, 300, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "查看当前系统的日期、时间和时区。", Theme.FontSmall, Color.FromArgb(87, 94, 108), 18, 31, 380, 18, StringAlignment.Near, StringAlignment.Center);
            Rectangle card = new Rectangle(14, 56, w - 28, 146);
            using (GraphicsPath p = Theme.RoundRect(new RectangleF(card.X, card.Y, card.Width, card.Height), 5f))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(card.X, card.Y, card.Width, card.Height + 1), Color.White, Color.FromArgb(245, 249, 255), LinearGradientMode.Vertical)) g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(188, 203, 225))) g.DrawPath(pen, p);
            }
            DateTime now = DateTime.Now;
            DrawClockFace(g, new Rectangle(30, 72, 116, 116), now);
            int x = 168;
            DialogPaint.Text(g, "当前时间", Theme.FontSmall, Color.FromArgb(100, 109, 125), x, 72, 220, 18, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, now.ToString("HH:mm:ss"), new Font("Tahoma", 14f, FontStyle.Bold), Color.Black, x, 92, 240, 28, StringAlignment.Near, StringAlignment.Center);
            DateTimeFormatInfo dfi = CultureInfo.GetCultureInfo("zh-CN").DateTimeFormat;
            DialogPaint.Text(g, now.ToString("yyyy年M月d日") + "  " + dfi.GetDayName(now.DayOfWeek), Theme.FontUiBold, Theme.ControlText, x, 128, 244, 22, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "时区: 中国标准时间 (UTC+08:00)", Theme.FontSmall, Color.FromArgb(75, 84, 100), x, 153, 244, 18, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "系统时间由 Windows 11 提供，只读显示。", Theme.FontSmall, Color.FromArgb(118, 124, 136), x, 173, 244, 18, StringAlignment.Near, StringAlignment.Center);

            Rectangle cal = new Rectangle(14, 214, w - 28, 196);
            using (GraphicsPath p = Theme.RoundRect(new RectangleF(cal.X, cal.Y, cal.Width, cal.Height), 5f))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(cal.X, cal.Y, cal.Width, cal.Height + 1), Color.White, Color.FromArgb(246, 249, 254), LinearGradientMode.Vertical)) g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(188, 203, 225))) g.DrawPath(pen, p);
            }
            DialogPaint.Text(g, now.ToString("yyyy年M月"), Theme.FontUiBold, Color.FromArgb(20, 70, 155), 30, 222, 200, 24, StringAlignment.Near, StringAlignment.Center);
            Rectangle todayRect = new Rectangle(w - 120, 223, 90, 22);
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(225, 237, 253))) { using (GraphicsPath tp = Theme.RoundRect(new RectangleF(todayRect.X, todayRect.Y, todayRect.Width, todayRect.Height), 4f)) g.FillPath(tb, tp); }
            DialogPaint.Text(g, "今天  " + now.ToString("M月d日"), Theme.FontSmall, Color.FromArgb(22, 77, 166), todayRect.X, todayRect.Y, todayRect.Width, todayRect.Height, StringAlignment.Center, StringAlignment.Center);
            string[] week = new string[] { "日", "一", "二", "三", "四", "五", "六" };
            int gridX = 28, gridY = 252, colW = (w - 56) / 7, rowH = 24;
            for (int c = 0; c < 7; c++)
            {
                Color wc = c == 0 || c == 6 ? Color.FromArgb(184, 62, 48) : Color.FromArgb(74, 87, 108);
                DialogPaint.Text(g, week[c], Theme.FontSmall, wc, gridX + c * colW, gridY, colW, 20, StringAlignment.Center, StringAlignment.Center);
            }
            using (Pen sep = new Pen(Color.FromArgb(218, 226, 238))) g.DrawLine(sep, gridX, gridY + 22, w - 28, gridY + 22);
            DateTime first = new DateTime(now.Year, now.Month, 1);
            int offset = (int)first.DayOfWeek;
            int days = DateTime.DaysInMonth(now.Year, now.Month);
            for (int d = 1; d <= days; d++)
            {
                int idx = offset + d - 1;
                int col = idx % 7, row = idx / 7;
                Rectangle dr = new Rectangle(gridX + col * colW + (colW - 26) / 2, gridY + 27 + row * rowH, 26, 21);
                bool isToday = d == now.Day;
                if (isToday)
                {
                    using (GraphicsPath tp = Theme.RoundRect(new RectangleF(dr.X, dr.Y, dr.Width, dr.Height), 4f))
                    {
                        using (SolidBrush tb = new SolidBrush(Color.FromArgb(245, 245, 240))) g.FillPath(tb, tp);
                        using (Pen tpen = new Pen(Color.FromArgb(180, 178, 168))) g.DrawPath(tpen, tp);
                    }
                }
                Color dc = isToday ? Color.FromArgb(186, 40, 30) : (col == 0 || col == 6 ? Color.FromArgb(170, 67, 54) : Theme.ControlText);
                DialogPaint.Text(g, d.ToString(), isToday ? Theme.FontUiBold : Theme.FontUi, dc, dr.X, dr.Y, dr.Width, dr.Height, StringAlignment.Center, StringAlignment.Center);
                if (isToday) using (Pen circle = new Pen(Color.FromArgb(196, 48, 35), 1.2f)) g.DrawEllipse(circle, dr.X - 2, dr.Y, dr.Width + 4, dr.Height);
            }
            DialogPaint.Text(g, "LunaShell XP 不会更改 Windows 系统时间。", Theme.FontSmall, Color.FromArgb(118, 124, 136), 20, Body.Height - 88, 390, 18, StringAlignment.Near, StringAlignment.Center);
        }

        private static void DrawClockFace(Graphics g, Rectangle r, DateTime now)
        {
            Rectangle shadow = new Rectangle(r.X + 2, r.Y + 4, r.Width, r.Height);
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(28, 0, 0, 0))) g.FillEllipse(sb, shadow);
            using (GraphicsPath rim = new GraphicsPath())
            {
                rim.AddEllipse(r);
                using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(247, 250, 255), Color.FromArgb(90, 125, 176), 45f)) g.FillPath(b, rim);
                using (Pen p = new Pen(Color.FromArgb(42, 67, 106), 1.8f)) g.DrawPath(p, rim);
            }
            Rectangle face = new Rectangle(r.X + 7, r.Y + 7, r.Width - 14, r.Height - 14);
            using (GraphicsPath fp = new GraphicsPath())
            {
                fp.AddEllipse(face);
                using (LinearGradientBrush b = new LinearGradientBrush(face, Color.White, Color.FromArgb(215, 230, 247), LinearGradientMode.Vertical)) g.FillPath(b, fp);
                using (Pen p = new Pen(Color.FromArgb(77, 101, 140), 1.2f)) g.DrawPath(p, fp);
                g.SetClip(fp);
                using (LinearGradientBrush gl = new LinearGradientBrush(new Rectangle(face.X, face.Y, face.Width, face.Height / 2), Color.FromArgb(120, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical)) g.FillEllipse(gl, face.X, face.Y - 4, face.Width, face.Height / 2 + 6);
                g.ResetClip();
            }
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
            float radius = face.Width / 2f;
            using (Pen tick = new Pen(Color.FromArgb(42, 59, 90), 1.6f))
                for (int i = 0; i < 12; i++)
                {
                    double a = i * Math.PI / 6;
                    float inner = i % 3 == 0 ? radius - 10 : radius - 7;
                    g.DrawLine(tick, cx + (float)Math.Cos(a) * inner, cy + (float)Math.Sin(a) * inner, cx + (float)Math.Cos(a) * (radius - 3), cy + (float)Math.Sin(a) * (radius - 3));
                }
            double ha = ((now.Hour % 12) + now.Minute / 60.0) * Math.PI / 6 - Math.PI / 2;
            double ma = (now.Minute + now.Second / 60.0) * Math.PI / 30 - Math.PI / 2;
            double sa = now.Second * Math.PI / 30 - Math.PI / 2;
            using (Pen hp = new Pen(Color.FromArgb(25, 48, 86), 4f)) { hp.StartCap = LineCap.Round; hp.EndCap = LineCap.Round; g.DrawLine(hp, cx, cy, cx + (float)Math.Cos(ha) * radius * 0.46f, cy + (float)Math.Sin(ha) * radius * 0.46f); }
            using (Pen mp = new Pen(Color.FromArgb(35, 65, 110), 2.8f)) { mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round; g.DrawLine(mp, cx, cy, cx + (float)Math.Cos(ma) * radius * 0.68f, cy + (float)Math.Sin(ma) * radius * 0.68f); }
            using (Pen sp = new Pen(Color.FromArgb(213, 78, 44), 1.4f)) { sp.StartCap = LineCap.Round; sp.EndCap = LineCap.Round; g.DrawLine(sp, cx - (float)Math.Cos(sa) * 6, cy - (float)Math.Sin(sa) * 6, cx + (float)Math.Cos(sa) * radius * 0.76f, cy + (float)Math.Sin(sa) * radius * 0.76f); }
            using (SolidBrush cb = new SolidBrush(Color.FromArgb(230, 143, 28))) g.FillEllipse(cb, cx - 3.5f, cy - 3.5f, 7, 7);
        }
    }

    // ======================================================================
    // File / folder / drive properties
    // ======================================================================
    internal class XpPropertiesDialog : XpWindowForm
    {
        private readonly string targetPath;
        private readonly bool isDirectory;
        private readonly bool isDrive;
        private readonly FileInfo fileInfo;
        private readonly DirectoryInfo dirInfo;
        private readonly DriveInfo driveInfo;

        public XpPropertiesDialog(string path)
        {
            targetPath = path ?? string.Empty;
            IsDialogWindow = true;
            SetFixedSize(424, 494);
            if (File.Exists(targetPath)) fileInfo = new FileInfo(targetPath);
            else if (Directory.Exists(targetPath))
            {
                try { driveInfo = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(targetPath))); } catch { }
                if (targetPath.Length <= 3 && targetPath.EndsWith(":\\", StringComparison.Ordinal)) isDrive = true;
                else { isDirectory = true; dirInfo = new DirectoryInfo(targetPath); }
            }
            string name = isDrive ? driveInfo.Name : (isDirectory || dirInfo != null ? new DirectoryInfo(targetPath).Name : (fileInfo != null ? fileInfo.Name : Path.GetFileName(targetPath)));
            Text = string.IsNullOrEmpty(name) ? "属性" : name + " 的属性";
            if (isDrive) WindowIconKind = IconKind.Drive;
            else if (isDirectory) WindowIconKind = IconKind.Folder;
            else
            {
                IconKind k = ShellIcons.KnownExtensionIcon(Path.GetExtension(targetPath));
                WindowIconKind = k != IconKind.None ? k : IconKind.GenericFile;
            }
            XpButton ok = new XpButton();
            ok.Text = "确定"; ok.Size = new Size(82, 24); ok.Location = new Point(Body.Width - 94, Body.Height - 34); ok.BackColor = Theme.WindowBg; ok.IsDefault = true; ok.DialogResult = DialogResult.OK;
            Body.Controls.Add(ok); AcceptButton = ok; CancelButton = ok;
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintDialog(e.Graphics); };
        }

        private void PaintDialog(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            g.Clear(Theme.WindowBg);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(XpIcons.Get(WindowIconKind, 48), 20, 18, 48, 48);
            string name = isDrive && driveInfo != null ? driveInfo.Name : Path.GetFileName(targetPath.TrimEnd('\\'));
            if (string.IsNullOrEmpty(name)) name = targetPath;
            DialogPaint.Text(g, name, Theme.FontUiBold, Theme.ControlText, 82, 20, Body.Width - 100, 22, StringAlignment.Near, StringAlignment.Center);
            string type = isDrive ? ExplorerData.DriveTypeName(driveInfo.DriveType) : (isDirectory ? "文件夹" : FileOps.GetTypeName(targetPath, false, false));
            DialogPaint.Text(g, type, Theme.FontUi, Color.FromArgb(87, 94, 108), 82, 43, Body.Width - 100, 20, StringAlignment.Near, StringAlignment.Center);
            using (Pen sep = new Pen(Color.FromArgb(197, 194, 181))) g.DrawLine(sep, 20, 82, Body.Width - 20, 82);
            float y = 98;
            if (!isDrive)
            {
                string parent = isDirectory ? Path.GetDirectoryName(targetPath.TrimEnd('\\')) : Path.GetDirectoryName(targetPath);
                if (string.IsNullOrEmpty(parent)) parent = Path.GetPathRoot(targetPath);
                DrawRow(g, "位置:", parent, ref y);
                if (fileInfo != null)
                {
                    DrawRow(g, "大小:", FileOps.FormatSize(fileInfo.Length) + " (" + fileInfo.Length.ToString("N0") + " 字节)", ref y);
                    DrawRow(g, "占用空间:", FileOps.FormatSize(((fileInfo.Length + 4095) / 4096) * 4096), ref y);
                    DrawRow(g, "修改时间:", fileInfo.LastWriteTime.ToString("yyyy年M月d日 HH:mm:ss"), ref y);
                    DrawRow(g, "创建时间:", fileInfo.CreationTime.ToString("yyyy年M月d日 HH:mm:ss"), ref y);
                }
                else if (dirInfo != null)
                {
                    try
                    {
                        int files = dirInfo.GetFiles().Length;
                        int dirs = dirInfo.GetDirectories().Length;
                        DrawRow(g, "包含:", files.ToString() + " 个文件, " + dirs.ToString() + " 个文件夹", ref y);
                    }
                    catch { DrawRow(g, "包含:", "无法读取文件夹内容", ref y); }
                    DrawRow(g, "修改时间:", dirInfo.LastWriteTime.ToString("yyyy年M月d日 HH:mm:ss"), ref y);
                }
                y += 6;
                using (Pen sep = new Pen(Color.FromArgb(210, 207, 194))) g.DrawLine(sep, 24, y, Body.Width - 24, y);
                y += 12;
                FileAttributes attr = 0;
                try { attr = fileInfo != null ? fileInfo.Attributes : (dirInfo != null ? dirInfo.Attributes : 0); } catch { }
                DialogPaint.Text(g, "属性:", Theme.FontUi, Theme.ControlText, 24, y, 68, 20, StringAlignment.Near, StringAlignment.Center);
                DrawCheck(g, 100, y + 2, "只读", (attr & FileAttributes.ReadOnly) != 0);
                DrawCheck(g, 182, y + 2, "隐藏", (attr & FileAttributes.Hidden) != 0);
                if (!isDirectory) DrawCheck(g, 264, y + 2, "存档", (attr & FileAttributes.Archive) != 0);
            }
            else
            {
                DrawRow(g, "文件系统:", SafeDriveFormat(driveInfo), ref y);
                DrawRow(g, "类型:", ExplorerData.DriveTypeName(driveInfo.DriveType), ref y);
                try
                {
                    if (driveInfo.IsReady)
                    {
                        DrawRow(g, "总大小:", FileOps.FormatSize(driveInfo.TotalSize), ref y);
                        DrawRow(g, "可用空间:", FileOps.FormatSize(driveInfo.AvailableFreeSpace), ref y);
                        long used = driveInfo.TotalSize - driveInfo.AvailableFreeSpace;
                        DrawRow(g, "已用空间:", FileOps.FormatSize(used), ref y);
                        y += 8;
                        Rectangle bar = new Rectangle(28, (int)y, Body.Width - 56, 18);
                        using (SolidBrush bg = new SolidBrush(Color.White)) g.FillRectangle(bg, bar);
                        using (Pen bp = new Pen(Color.FromArgb(128, 140, 164))) g.DrawRectangle(bp, bar.X, bar.Y, bar.Width - 1, bar.Height - 1);
                        double ratio = driveInfo.TotalSize > 0 ? (double)used / driveInfo.TotalSize : 0;
                        using (LinearGradientBrush fb = new LinearGradientBrush(new Rectangle(bar.X + 2, bar.Y + 2, Math.Max(1, bar.Width - 4), bar.Height - 4), Color.FromArgb(90, 169, 250), Color.FromArgb(24, 103, 218), LinearGradientMode.Vertical))
                            g.FillRectangle(fb, bar.X + 2, bar.Y + 2, (int)((bar.Width - 4) * ratio), bar.Height - 4);
                        y += 34;
                    }
                    else DrawRow(g, "状态:", "请将磁盘插入驱动器。", ref y);
                }
                catch (Exception ex) { DrawRow(g, "状态:", "无法读取驱动器信息: " + ex.Message, ref y); }
            }
        }

        private static string SafeDriveFormat(DriveInfo di)
        {
            try { return di.IsReady ? di.DriveFormat : "未知"; } catch { return "未知"; }
        }

        private void DrawRow(Graphics g, string label, string value, ref float y)
        {
            DialogPaint.Text(g, label, Theme.FontUi, Color.FromArgb(68, 75, 89), 24, y, 76, 20, StringAlignment.Near, StringAlignment.Center);
            float h = 20;
            using (Graphics g2 = CreateGraphics())
            using (StringFormat sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.Word;
                SizeF sz = g2.MeasureString(value, Theme.FontUi, new SizeF(Body.Width - 118, 200), sf);
                h = Math.Max(20, sz.Height + 2);
            }
            DialogPaint.Wrap(g, value, Theme.FontUi, Theme.ControlText, 100, y, Body.Width - 122, h + 4);
            y += h + 4;
        }

        private static void DrawCheck(Graphics g, int x, float y, string text, bool check)
        {
            using (SolidBrush wb = new SolidBrush(Color.White)) g.FillRectangle(wb, x, y, 13, 13);
            using (Pen bp = new Pen(Color.FromArgb(111, 125, 150))) g.DrawRectangle(bp, x, (int)y, 12, 12);
            if (check)
            {
                using (Pen p = new Pen(Color.FromArgb(30, 94, 195), 2.1f))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLines(p, new PointF[] { new PointF(x + 2.5f, y + 6), new PointF(x + 5.2f, y + 9), new PointF(x + 10.2f, y + 2.8f) });
                }
            }
            DialogPaint.Text(g, text, Theme.FontUi, Theme.ControlText, x + 17, y - 2, 62, 18, StringAlignment.Near, StringAlignment.Center);
        }
    }
}
