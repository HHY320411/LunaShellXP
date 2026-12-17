using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace LunaShell
{
    internal class FontChooserDialog : XpWindowForm
    {
        private ListBox fontList;
        private ListBox styleList;
        private ListBox sizeList;
        private Panel preview;
        private string previewText = "AaBbYyZz  你好，Windows XP";
        public Font ChosenFont;

        public FontChooserDialog(Font current)
        {
            IsDialogWindow = true;
            WindowIconKind = IconKind.Font;
            Text = "字体";
            SetFixedSize(510, 410);
            BuildUi(current);
        }

        private void BuildUi(Font current)
        {
            Label lbl = new Label();
            lbl.Text = "字体(F):"; lbl.AutoSize = true; lbl.Location = new Point(14, 14); lbl.BackColor = Theme.WindowBg; lbl.ForeColor = Theme.ControlText;
            Body.Controls.Add(lbl);
            Label lblStyle = new Label(); lblStyle.Text = "字形(Y):"; lblStyle.AutoSize = true; lblStyle.Location = new Point(242, 14); lblStyle.BackColor = Theme.WindowBg; lblStyle.ForeColor = Theme.ControlText; Body.Controls.Add(lblStyle);
            Label lblSize = new Label(); lblSize.Text = "大小(S):"; lblSize.AutoSize = true; lblSize.Location = new Point(404, 14); lblSize.BackColor = Theme.WindowBg; lblSize.ForeColor = Theme.ControlText; Body.Controls.Add(lblSize);

            fontList = new ListBox();
            fontList.Location = new Point(14, 34); fontList.Size = new Size(218, 214);
            fontList.IntegralHeight = false; fontList.BorderStyle = BorderStyle.FixedSingle; fontList.Font = Theme.CloneFont(Theme.FontUi); fontList.BackColor = Color.White; fontList.ForeColor = Theme.ControlText;
            fontList.DrawMode = DrawMode.OwnerDrawFixed; fontList.ItemHeight = 18;
            fontList.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                e.DrawBackground();
                if (e.Index >= 0)
                {
                    string name = Convert.ToString(fontList.Items[e.Index]);
                    Color c = (e.State & DrawItemState.Selected) == DrawItemState.Selected ? Color.White : Color.Black;
                    TextRenderer.DrawText(e.Graphics, name, Theme.FontUi, new Rectangle(e.Bounds.X + 3, e.Bounds.Y, e.Bounds.Width - 4, e.Bounds.Height), c, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                }
            };
            fontList.SelectedIndexChanged += delegate { UpdatePreview(); };
            Body.Controls.Add(fontList);
            List<string> families = new List<string>();
            using (InstalledFontCollection fc = new InstalledFontCollection())
                foreach (FontFamily ff in fc.Families) families.Add(ff.Name);
            families.Sort(StringComparer.CurrentCultureIgnoreCase);
            foreach (string f in families) fontList.Items.Add(f);

            styleList = new ListBox();
            styleList.Location = new Point(240, 34); styleList.Size = new Size(150, 214);
            styleList.IntegralHeight = false; styleList.BorderStyle = BorderStyle.FixedSingle; styleList.Font = Theme.CloneFont(Theme.FontUi); styleList.BackColor = Color.White; styleList.ForeColor = Theme.ControlText;
            styleList.DrawMode = DrawMode.OwnerDrawFixed; styleList.ItemHeight = 18;
            styleList.Items.AddRange(new object[] { "常规", "粗体", "斜体", "粗斜体" });
            styleList.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                e.DrawBackground();
                if (e.Index < 0) return;
                FontStyle fs = e.Index == 1 ? FontStyle.Bold : (e.Index == 2 ? FontStyle.Italic : (e.Index == 3 ? FontStyle.Bold | FontStyle.Italic : FontStyle.Regular));
                using (Font f = new Font("宋体", 9f, fs))
                {
                    Color c = (e.State & DrawItemState.Selected) == DrawItemState.Selected ? Color.White : Color.Black;
                    TextRenderer.DrawText(e.Graphics, Convert.ToString(styleList.Items[e.Index]), f, new Rectangle(e.Bounds.X + 3, e.Bounds.Y, e.Bounds.Width - 4, e.Bounds.Height), c, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            };
            styleList.SelectedIndexChanged += delegate { UpdatePreview(); };
            Body.Controls.Add(styleList);

            sizeList = new ListBox();
            sizeList.Location = new Point(398, 34); sizeList.Size = new Size(94, 214);
            sizeList.IntegralHeight = false; sizeList.BorderStyle = BorderStyle.FixedSingle; sizeList.Font = Theme.CloneFont(Theme.FontUi); sizeList.BackColor = Color.White; sizeList.ForeColor = Theme.ControlText;
            sizeList.Items.AddRange(new object[] { "8", "9", "10", "10.5", "11", "12", "14", "16", "18", "20", "22", "24", "26", "28", "36", "48", "72" });
            sizeList.SelectedIndexChanged += delegate { UpdatePreview(); };
            Body.Controls.Add(sizeList);

            if (current != null)
            {
                int fi = fontList.Items.IndexOf(current.FontFamily.Name);
                if (fi >= 0) { fontList.SelectedIndex = fi; fontList.TopIndex = Math.Max(0, fi - 3); } else fontList.SelectedIndex = 0;
                int si = current.Bold && current.Italic ? 3 : (current.Bold ? 1 : (current.Italic ? 2 : 0));
                styleList.SelectedIndex = si;
                string sizeStr = current.SizeInPoints.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
                int zi = sizeList.Items.IndexOf(sizeStr);
                if (zi < 0) zi = sizeList.Items.IndexOf("10");
                sizeList.SelectedIndex = zi >= 0 ? zi : 3;
            }
            else { fontList.SelectedIndex = 0; styleList.SelectedIndex = 0; sizeList.SelectedIndex = 3; }

            preview = new Panel();
            preview.Location = new Point(14, 262); preview.Size = new Size(478, 82); preview.BackColor = Color.White;
            preview.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.Clear(Color.White);
                using (Pen p = new Pen(Color.FromArgb(127, 157, 185))) e.Graphics.DrawRectangle(p, 0, 0, preview.Width - 1, preview.Height - 1);
                Font f = BuildPreviewFont();
                if (f != null)
                {
                    using (SolidBrush b = new SolidBrush(Color.Black))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        sf.Trimming = StringTrimming.EllipsisCharacter;
                        e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                        e.Graphics.DrawString(previewText, f, b, new RectangleF(8, 4, preview.Width - 16, preview.Height - 8), sf);
                    }
                }
            };
            Body.Controls.Add(preview);

            XpButton ok = new XpButton(); ok.Text = "确定"; ok.Size = new Size(82, 24); ok.Location = new Point(Body.Width - 190, Body.Height - 36); ok.BackColor = Theme.WindowBg; ok.IsDefault = true; ok.DialogResult = DialogResult.OK;
            XpButton cancel = new XpButton(); cancel.Text = "取消"; cancel.Size = new Size(82, 24); cancel.Location = new Point(Body.Width - 92, Body.Height - 36); cancel.BackColor = Theme.WindowBg; cancel.DialogResult = DialogResult.Cancel;
            ok.Click += delegate
            {
                ChosenFont = BuildPreviewFont();
                if (ChosenFont == null) { DialogResult = DialogResult.None; return; }
                Form pf = FindForm();
                DialogResult = DialogResult.OK;
            };
            Body.Controls.Add(ok); Body.Controls.Add(cancel);
            AcceptButton = ok; CancelButton = cancel;
        }

        private Font BuildPreviewFont()
        {
            try
            {
                string family = fontList.SelectedItem != null ? Convert.ToString(fontList.SelectedItem) : "宋体";
                FontStyle style = styleList.SelectedIndex == 1 ? FontStyle.Bold : (styleList.SelectedIndex == 2 ? FontStyle.Italic : (styleList.SelectedIndex == 3 ? FontStyle.Bold | FontStyle.Italic : FontStyle.Regular));
                float size = 10f;
                if (sizeList.SelectedItem != null) float.TryParse(Convert.ToString(sizeList.SelectedItem), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out size);
                return new Font(family, size, style, GraphicsUnit.Point);
            }
            catch { return null; }
        }

        private void UpdatePreview()
        {
            if (preview != null) preview.Invalidate();
        }
    }

    internal class XpNotepadForm : XpWindowForm
    {
        private string filePath;
        private bool dirty;
        private bool settingText;
        private bool wordWrap = true;
        private bool statusBarVisible = true;
        private string lastSearch = string.Empty;
        private bool closeConfirmed;

        private XpMenuBar menuBar;
        private Panel editorHost;
        private TextBox editor;
        private ExplorerStatusBar statusBar;
        private Font editorFont;

        public XpNotepadForm(string path)
        {
            IsDialogWindow = false;
            WindowIconKind = IconKind.Notepad;
            CanResize = true; CanMaximize = true; CanMinimize = true;
            MinimumSize = new Size(480, 320);
            ClientSize = new Size(720, 520);
            Body.BackColor = Theme.WindowBg;
            editorFont = new Font("宋体", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
            InitializeUi();
            UpdateTitle();
            if (!string.IsNullOrEmpty(path))
            {
                if (File.Exists(path)) LoadFile(path);
                else
                {
                    XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "找不到文件“" + path + "”。", "记事本");
                }
            }
            Shown += delegate { editor.Focus(); UpdateStatus(); };
            Body.Resize += delegate { LayoutControls(); };
        }

        private void InitializeUi()
        {
            menuBar = new XpMenuBar();
            menuBar.AddMenu("文件(F)", BuildFileMenu);
            menuBar.AddMenu("编辑(E)", BuildEditMenu);
            menuBar.AddMenu("格式(O)", BuildFormatMenu);
            menuBar.AddMenu("查看(V)", BuildViewMenu);
            menuBar.AddMenu("帮助(H)", BuildHelpMenu);

            editorHost = new Panel();
            editorHost.BackColor = Theme.WindowBg;
            editorHost.Paint += delegate(object s, PaintEventArgs e)
            {
                Rectangle r = new Rectangle(0, 0, editorHost.Width - 1, editorHost.Height - 1);
                using (Pen p = new Pen(Color.FromArgb(128, 128, 128))) { e.Graphics.DrawLine(p, 0, 0, r.Right, 0); e.Graphics.DrawLine(p, 0, 0, 0, r.Bottom); }
                using (Pen p = new Pen(Color.FromArgb(255, 255, 255))) { e.Graphics.DrawLine(p, 1, r.Bottom, r.Right, r.Bottom); e.Graphics.DrawLine(p, r.Right, 1, r.Right, r.Bottom); }
                using (Pen p = new Pen(Color.FromArgb(218, 218, 218))) { e.Graphics.DrawLine(p, 1, 1, r.Right - 1, 1); e.Graphics.DrawLine(p, 1, 1, 1, r.Bottom - 1); }
            };
            editor = new TextBox();
            editor.Multiline = true;
            editor.BorderStyle = BorderStyle.None;
            editor.BackColor = Color.White;
            editor.ForeColor = Color.Black;
            editor.Font = editorFont;
            editor.AcceptsTab = true;
            editor.WordWrap = wordWrap;
            editor.ScrollBars = wordWrap ? ScrollBars.Vertical : ScrollBars.Both;
            editor.HideSelection = false;
            editor.MaxLength = 100000000;
            editor.MouseUp += delegate { UpdateStatus(); };
            editor.TextChanged += delegate
            {
                if (!settingText)
                {
                    dirty = true;
                    UpdateTitle();
                }
                UpdateStatus();
            };
            editor.KeyUp += delegate { UpdateStatus(); };
            editorHost.Controls.Add(editor);
            statusBar = new ExplorerStatusBar();

            Body.Controls.Add(menuBar);
            Body.Controls.Add(editorHost);
            Body.Controls.Add(statusBar);
            LayoutControls();
        }

        private void LayoutControls()
        {
            int w = Body.ClientSize.Width, h = Body.ClientSize.Height;
            if (w <= 0 || h <= 0) return;
            menuBar.SetBounds(0, 0, w, 22);
            int sbH = statusBarVisible ? 22 : 0;
            statusBar.Visible = statusBarVisible;
            if (statusBarVisible) statusBar.SetBounds(0, h - 22, w, 22);
            int eh = Math.Max(20, h - 22 - sbH);
            editorHost.SetBounds(0, 22, w, eh);
            editor.SetBounds(4, 4, Math.Max(10, editorHost.Width - 8), Math.Max(10, editorHost.Height - 8));
        }

        private void UpdateTitle()
        {
            string name = string.IsNullOrEmpty(filePath) ? "无标题" : Path.GetFileName(filePath);
            Text = name + (dirty ? "*" : "") + " - 记事本";
        }

        private void UpdateStatus()
        {
            if (statusBar == null || editor == null) return;
            int pos = Math.Min(editor.SelectionStart, Math.Max(0, editor.TextLength));
            int line = editor.GetLineFromCharIndex(pos) + 1;
            int first = editor.GetFirstCharIndexOfCurrentLine();
            if (first < 0) first = 0;
            int col = Math.Max(1, pos - first + 1);
            statusBar.SetText("第 " + line.ToString() + " 行，第 " + col.ToString() + " 列", "UTF-8    Windows (CRLF)");
        }

        private void LoadFile(string path)
        {
            try
            {
                string text = FileOps.ReadTextFileSmart(path);
                settingText = true;
                editor.Text = text;
                editor.SelectionStart = 0; editor.SelectionLength = 0;
                settingText = false;
                dirty = false;
                editor.Modified = false;
                filePath = Path.GetFullPath(path);
                UpdateTitle();
                UpdateStatus();
                editor.Focus();
            }
            catch (Exception ex)
            {
                XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "无法打开文件“" + path + "”：\r\n" + ex.Message, "记事本");
            }
        }

        private bool SaveFile()
        {
            if (string.IsNullOrEmpty(filePath)) return SaveFileAs();
            try
            {
                FileOps.WriteTextFileSmart(filePath, editor.Text);
                dirty = false;
                editor.Modified = false;
                UpdateTitle();
                return true;
            }
            catch (Exception ex)
            {
                XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "保存文件时出错：\r\n" + ex.Message, "记事本");
                return false;
            }
        }

        private bool SaveFileAs()
        {
            string dir = string.IsNullOrEmpty(filePath) ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : Path.GetDirectoryName(filePath);
            string name = string.IsNullOrEmpty(filePath) ? "无标题.txt" : Path.GetFileName(filePath);
            string path = XpFileDialog.ShowSave(Core.Shell.GetDialogOwner(this), "另存为", dir, name, "文本文档 (*.txt)", ".txt");
            if (string.IsNullOrEmpty(path)) return false;
            try
            {
                FileOps.WriteTextFileSmart(path, editor.Text);
                filePath = path;
                dirty = false;
                editor.Modified = false;
                UpdateTitle();
                return true;
            }
            catch (Exception ex)
            {
                XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "保存文件时出错：\r\n" + ex.Message, "记事本");
                return false;
            }
        }

        private bool ConfirmSaveChanges()
        {
            if (!dirty) return true;
            string name = string.IsNullOrEmpty(filePath) ? "无标题" : Path.GetFileName(filePath);
            DialogResult r = XpMessageBox.Show(Core.Shell.GetDialogOwner(this), "是否保存对“" + name + "”所做的更改？", "记事本", XpMessageButtons.YesNoCancel, XpMessageIcon.Warning);
            if (r == DialogResult.Yes) return SaveFile();
            if (r == DialogResult.No) return true;
            return false;
        }

        public override bool ConfirmClose()
        {
            // Once the shell exit has asked and the user chose Save/Discard, the subsequent
            // w.Close() must not show the same prompt a second time.
            if (closeConfirmed) return true;
            if (!ConfirmSaveChanges()) return false;
            closeConfirmed = true;
            return true;
        }

        private void NewDocument()
        {
            if (!ConfirmSaveChanges()) return;
            settingText = true;
            editor.Clear();
            settingText = false;
            filePath = null;
            dirty = false;
            editor.Modified = false;
            UpdateTitle();
            UpdateStatus();
        }

        private void OpenDocument()
        {
            if (!ConfirmSaveChanges()) return;
            string dir = string.IsNullOrEmpty(filePath) ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : Path.GetDirectoryName(filePath);
            string path = XpFileDialog.ShowOpen(Core.Shell.GetDialogOwner(this), "打开", dir, "文本文档 (*.txt)");
            if (!string.IsNullOrEmpty(path)) LoadFile(path);
        }

        private void FindText()
        {
            string s = XpInputBox.Show(Core.Shell.GetDialogOwner(this), "查找", "查找内容(N):", lastSearch, IconKind.Search);
            if (s == null) return;
            if (s.Length == 0) return;
            lastSearch = s;
            FindNext();
        }

        private void FindNext()
        {
            if (string.IsNullOrEmpty(lastSearch))
            {
                FindText();
                return;
            }
            string text = editor.Text;
            int start = editor.SelectionStart + editor.SelectionLength;
            if (start >= text.Length) start = 0;
            int idx = -1;
            if (start < text.Length) idx = text.IndexOf(lastSearch, start, StringComparison.CurrentCultureIgnoreCase);
            if (idx < 0 && start > 0) idx = text.IndexOf(lastSearch, 0, Math.Min(start, text.Length), StringComparison.CurrentCultureIgnoreCase);
            if (idx < 0)
            {
                XpMessageBox.Info(Core.Shell.GetDialogOwner(this), "找不到“" + lastSearch + "”。", "记事本");
                return;
            }
            editor.Select(idx, lastSearch.Length);
            editor.ScrollToCaret();
            editor.Focus();
        }

        private void InsertDateTime()
        {
            editor.SelectedText = DateTime.Now.ToString("HH:mm yyyy-M-d");
        }

        private void ChangeFont()
        {
            using (FontChooserDialog dlg = new FontChooserDialog(editorFont))
            {
                DialogResult r = dlg.ShowDialog(Core.Shell.GetDialogOwner(this));
                if (r == DialogResult.OK && dlg.ChosenFont != null)
                {
                    Font old = editorFont;
                    editorFont = dlg.ChosenFont;
                    editor.Font = editorFont;
                    if (old != null) old.Dispose();
                }
            }
        }

        private List<XpMenuItem> BuildFileMenu()
        {
            List<XpMenuItem> l = new List<XpMenuItem>();
            l.Add(XpMenuItem.Make("新建(N)", IconKind.TextFile, "Ctrl+N", delegate { NewDocument(); }));
            l.Add(XpMenuItem.Make("打开(O)...", IconKind.FolderOpen, "Ctrl+O", delegate { OpenDocument(); }));
            l.Add(XpMenuItem.Make("保存(S)", IconKind.Notepad, "Ctrl+S", delegate { SaveFile(); }));
            l.Add(XpMenuItem.Make("另存为(A)...", IconKind.Notepad, "Ctrl+Shift+S", delegate { SaveFileAs(); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("页面设置(U)...", delegate { XpMessageBox.Info(Core.Shell.GetDialogOwner(this), "页面设置和打印由 Windows 11 的打印系统提供支持。\r\nLunaShell XP 记事本专注于纯文本编辑。", "页面设置"); }));
            l.Add(XpMenuItem.Make("打印(P)...", delegate { XpMessageBox.Info(Core.Shell.GetDialogOwner(this), "LunaShell XP 记事本不直接连接打印机。\r\n请先保存文件，然后使用支持打印的编辑器打开。", "打印"); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("退出(X)", IconKind.Logoff, "Alt+F4", delegate { Close(); }));
            return l;
        }

        private List<XpMenuItem> BuildEditMenu()
        {
            List<XpMenuItem> l = new List<XpMenuItem>();
            l.Add(XpMenuItem.Make("撤消(U)", IconKind.Undo, "Ctrl+Z", delegate { if (editor.CanUndo) editor.Undo(); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("剪切(T)", IconKind.Cut, "Ctrl+X", delegate { editor.Cut(); }));
            l.Add(XpMenuItem.Make("复制(C)", IconKind.Copy, "Ctrl+C", delegate { editor.Copy(); }));
            l.Add(XpMenuItem.Make("粘贴(P)", IconKind.Paste, "Ctrl+V", delegate { editor.Paste(); }));
            l.Add(XpMenuItem.Make("删除(L)", IconKind.Delete, "Del", delegate { editor.SelectedText = string.Empty; }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("查找(F)...", IconKind.Search, "Ctrl+F", delegate { FindText(); }));
            l.Add(XpMenuItem.Make("查找下一个(N)", IconKind.Search, "F3", delegate { FindNext(); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("全选(A)", "Ctrl+A", delegate { editor.SelectAll(); }));
            l.Add(XpMenuItem.Make("时间/日期(D)", IconKind.Clock, "F5", delegate { InsertDateTime(); }));
            return l;
        }

        private List<XpMenuItem> BuildFormatMenu()
        {
            List<XpMenuItem> l = new List<XpMenuItem>();
            l.Add(XpMenuItem.Check("自动换行(W)", wordWrap, delegate
            {
                wordWrap = !wordWrap;
                editor.WordWrap = wordWrap;
                editor.ScrollBars = wordWrap ? ScrollBars.Vertical : ScrollBars.Both;
            }));
            l.Add(XpMenuItem.Make("字体(F)...", IconKind.Font, delegate { ChangeFont(); }));
            return l;
        }

        private List<XpMenuItem> BuildViewMenu()
        {
            List<XpMenuItem> l = new List<XpMenuItem>();
            l.Add(XpMenuItem.Check("状态栏(S)", statusBarVisible, delegate
            {
                statusBarVisible = !statusBarVisible;
                LayoutControls();
            }));
            return l;
        }

        private List<XpMenuItem> BuildHelpMenu()
        {
            List<XpMenuItem> l = new List<XpMenuItem>();
            l.Add(XpMenuItem.Make("帮助主题(H)", IconKind.Help, delegate { Core.Shell.ShowHelp(Core.Shell.GetDialogOwner(this)); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("关于记事本(A)", IconKind.Notepad, delegate
            {
                XpMessageBox.Info(Core.Shell.GetDialogOwner(this), "记事本\r\nLunaShell XP 文本编辑器\r\n\r\n纯文本编辑 • 自动换行 • 查找 • 字体设置\r\n支持 UTF-8 与 ANSI (GBK) 文本文件。", "关于记事本");
            }));
            return l;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.N)) { NewDocument(); return true; }
            if (keyData == (Keys.Control | Keys.O)) { OpenDocument(); return true; }
            if (keyData == (Keys.Control | Keys.S)) { SaveFile(); return true; }
            if (keyData == (Keys.Control | Keys.Shift | Keys.S)) { SaveFileAs(); return true; }
            if (keyData == (Keys.Control | Keys.F)) { FindText(); return true; }
            if (keyData == Keys.F3) { FindNext(); return true; }
            if (keyData == Keys.F5) { InsertDateTime(); return true; }
            if (keyData == (Keys.Control | Keys.A)) { editor.SelectAll(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
