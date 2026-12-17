using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace LunaShell
{
    internal class FolderDropButton : Control
    {
        public event Action DropClicked;
        private bool hover, pressed;
        private string display = string.Empty;

        public string DisplayText
        {
            get { return display; }
            set { display = value ?? string.Empty; Invalidate(); }
        }

        public FolderDropButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 24;
            Cursor = Cursors.Hand;
            BackColor = Theme.WindowBg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillVGrad(g, new Rectangle(1, 1, Width - 2, Height - 2), Color.White, Color.FromArgb(246, 247, 248));
            using (Pen p = new Pen(pressed || hover ? Color.FromArgb(60, 127, 177) : Color.FromArgb(127, 157, 185))) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            g.DrawImage(XpIcons.Get(IconKind.Folder, 16), 4, 4, 16, 16);
            Rectangle arrow = new Rectangle(Width - 21, 2, 19, Height - 4);
            if (hover || pressed)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(89, 156, 255))) g.FillRectangle(b, arrow);
            }
            using (Pen sp = new Pen(Color.FromArgb(200, 208, 219))) g.DrawLine(sp, arrow.X, 3, arrow.X, Height - 4);
            using (SolidBrush ab = new SolidBrush(hover || pressed ? Color.White : Color.FromArgb(45, 45, 45)))
                g.FillPolygon(ab, new PointF[] { new PointF(arrow.X + 6, 9), new PointF(arrow.X + 10, 13.5f), new PointF(arrow.X + 14, 9) });
            TextRenderer.DrawText(g, display, Theme.FontUi, new Rectangle(24, 0, Width - 48, Height), Theme.ControlText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                bool fire = pressed && ClientRectangle.Contains(e.Location);
                pressed = false; Invalidate();
                if (fire && DropClicked != null) DropClicked();
            }
        }
    }

    internal class FilePlacesBar : Control
    {
        public event Action<SpecialLocation, string> PlaceChosen;
        private class PlaceInfo { public string Label; public IconKind Icon; public SpecialLocation Special; public string Path; public Rectangle Rect; }
        private readonly List<PlaceInfo> places = new List<PlaceInfo>();
        private int hoverIndex = -1;

        public FilePlacesBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Width = 104;
            BackColor = Color.FromArgb(105, 149, 226);
            places.Add(MakePlace("最近的文档", IconKind.Folder, SpecialLocation.None, Environment.GetFolderPath(Environment.SpecialFolder.Recent)));
            places.Add(MakePlace("桌面", IconKind.Desktop, SpecialLocation.Desktop, ""));
            places.Add(MakePlace("我的文档", IconKind.MyDocuments, SpecialLocation.MyDocuments, ""));
            places.Add(MakePlace("我的电脑", IconKind.Computer, SpecialLocation.MyComputer, ""));
            places.Add(MakePlace("网上邻居", IconKind.Network, SpecialLocation.NetworkPlaces, ""));
        }

        private PlaceInfo MakePlace(string label, IconKind icon, SpecialLocation special, string path)
        {
            PlaceInfo p = new PlaceInfo(); p.Label = label; p.Icon = icon; p.Special = special; p.Path = path;
            return p;
        }

        private void ArrangePlaces()
        {
            int itemH = Math.Min(74, Math.Max(48, Height / Math.Max(1, places.Count)));
            int total = itemH * places.Count;
            int y = Math.Max(4, (Height - total) / 2);
            foreach (PlaceInfo p in places) { p.Rect = new Rectangle(4, y, Width - 8, itemH); y += itemH; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, Width, Math.Max(1, Height + 1)), Color.FromArgb(86, 135, 220), Color.FromArgb(214, 230, 251), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { Color.FromArgb(86, 135, 220), Color.FromArgb(142, 180, 238), Color.FromArgb(218, 233, 252) };
                cb.Positions = new float[] { 0f, 0.55f, 1f };
                bg.InterpolationColors = cb;
                g.FillRectangle(bg, 0, 0, Width, Height);
            }
            using (Pen bp = new Pen(Color.FromArgb(116, 150, 205))) g.DrawRectangle(bp, 0, 0, Width - 1, Height - 1);
            ArrangePlaces();
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            for (int i = 0; i < places.Count; i++)
            {
                PlaceInfo p = places[i];
                bool hot = i == hoverIndex;
                if (hot)
                {
                    using (GraphicsPath hp = Theme.RoundRect(new RectangleF(p.Rect.X, p.Rect.Y, p.Rect.Width, p.Rect.Height), 4f))
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(55, 255, 255, 255))) g.FillPath(hb, hp);
                }
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(XpIcons.Get(p.Icon, 28), new Rectangle(p.Rect.X + (p.Rect.Width - 28) / 2, p.Rect.Y + 4, 28, 28));
                Rectangle lr = new Rectangle(p.Rect.X + 2, p.Rect.Y + 32, p.Rect.Width - 4, 19);
                using (SolidBrush tb = new SolidBrush(Color.White))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    g.DrawString(p.Label, Theme.FontSmall, tb, new RectangleF(lr.X + 1, lr.Y + 1, lr.Width, lr.Height), sf);
                    g.DrawString(p.Label, Theme.FontSmall, tb, lr, sf);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = -1;
            for (int i = 0; i < places.Count; i++) if (places[i].Rect.Contains(e.Location)) { hit = i; break; }
            if (hit != hoverIndex) { hoverIndex = hit; Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1) { hoverIndex = -1; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < places.Count; i++)
            {
                if (places[i].Rect.Contains(e.Location))
                {
                    if (PlaceChosen != null) PlaceChosen(places[i].Special, places[i].Path);
                    return;
                }
            }
        }
    }

    internal class XpFileDialog : XpWindowForm
    {
        public bool SaveMode;
        public string InitialDirectory;
        public string InitialName = string.Empty;
        public string FilterLabel = "文本文档 (*.txt)";
        public string DefaultExtension = ".txt";
        public string SelectedPath = string.Empty;

        private string currentDir = string.Empty;
        private FolderDropButton placeButton;
        private XpButton upButton;
        private XpButton newFolderButton;
        private FilePlacesBar placesBar;
        private FileListView listView;
        private XpTextBox nameBox;
        private XpButton okButton;
        private XpButton cancelButton;
        private Rectangle bottomY;
        private const int PlacesW = 104;
        private const int LeftX = 122;

        public XpFileDialog(string title, bool saveMode)
        {
            IsDialogWindow = true;
            WindowIconKind = IconKind.Folder;
            Text = title;
            SaveMode = saveMode;
            SetFixedSize(648, 448);
            BuildUi();
            Shown += delegate { nameBox.Input.Focus(); nameBox.SelectAll(); };
        }

        private void BuildUi()
        {
            int bodyW = Body.Width, bodyH = Body.Height;
            placeButton = new FolderDropButton();
            placeButton.Location = new Point(104, 8);
            placeButton.Size = new Size(bodyW - 104 - 152, 24);
            placeButton.DropClicked += ShowPlacesMenu;
            Body.Controls.Add(placeButton);

            upButton = new XpButton();
            upButton.Text = "向上一级";
            upButton.Size = new Size(68, 24);
            upButton.Location = new Point(bodyW - 152, 8);
            upButton.BackColor = Theme.WindowBg;
            upButton.Click += delegate { GoUp(); };
            Body.Controls.Add(upButton);

            newFolderButton = new XpButton();
            newFolderButton.Text = "新建文件夹";
            newFolderButton.Size = new Size(78, 24);
            newFolderButton.Location = new Point(bodyW - 80, 8);
            newFolderButton.BackColor = Theme.WindowBg;
            newFolderButton.Click += delegate { CreateNewFolder(); };
            Body.Controls.Add(newFolderButton);

            placesBar = new FilePlacesBar();
            placesBar.Location = new Point(10, 40);
            placesBar.Size = new Size(PlacesW, bodyH - 40 - 88 - 4);
            placesBar.PlaceChosen += OnPlaceChosen;
            Body.Controls.Add(placesBar);

            listView = new FileListView();
            listView.SingleSelect = true;
            listView.Location = new Point(LeftX, 40);
            listView.Size = new Size(bodyW - LeftX - 12, bodyH - 40 - 88 - 4);
            listView.SetView(FileListViewMode.Details);
            listView.SelectionChanged += delegate
            {
                List<ExplorerEntry> sel = listView.GetSelectedEntries();
                if (sel.Count == 1 && !sel[0].IsDirectory) nameBox.Text = sel[0].Name;
            };
            listView.OpenRequested += delegate(ExplorerEntry entry)
            {
                if (entry.IsDirectory) NavigateTo(entry.FullPath);
                else { nameBox.Text = entry.Name; Confirm(); }
            };
            Body.Controls.Add(listView);

            bottomY = new Rectangle(0, bodyH - 88, bodyW, 88);
            nameBox = new XpTextBox();
            nameBox.Location = new Point(196, bottomY.Y + 8);
            nameBox.Size = new Size(bodyW - 196 - 186, 23);
            nameBox.Font = Theme.CloneFont(Theme.FontUi);
            nameBox.Input.Font = Theme.CloneFont(Theme.FontUi);
            nameBox.Input.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; Confirm(); }
            };
            Body.Controls.Add(nameBox);

            okButton = new XpButton();
            okButton.Text = SaveMode ? "保存(S)" : "打开(O)";
            okButton.Size = new Size(82, 24);
            okButton.Location = new Point(bodyW - 92, bottomY.Y + 8);
            okButton.BackColor = Theme.WindowBg;
            okButton.IsDefault = true;
            okButton.Click += delegate { Confirm(); };
            Body.Controls.Add(okButton);

            cancelButton = new XpButton();
            cancelButton.Text = "取消";
            cancelButton.Size = new Size(82, 24);
            cancelButton.Location = new Point(bodyW - 92, bottomY.Y + 37);
            cancelButton.BackColor = Theme.WindowBg;
            cancelButton.DialogResult = DialogResult.Cancel;
            Body.Controls.Add(cancelButton);
            AcceptButton = okButton;
            CancelButton = cancelButton;

            string start = InitialDirectory;
            if (string.IsNullOrEmpty(start) || !Directory.Exists(start)) start = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(start) || !Directory.Exists(start)) start = Path.GetPathRoot(Environment.SystemDirectory);
            nameBox.Text = InitialName ?? string.Empty;
            upButton.Enabled = false;
            Body.Paint += delegate(object s, PaintEventArgs e) { PaintBody(e.Graphics); };
            NavigateTo(start);
        }

        private void NavigateTo(string dir)
        {
            try
            {
                if (string.IsNullOrEmpty(dir)) return;
                dir = Path.GetFullPath(dir);
                if (File.Exists(dir)) dir = Path.GetDirectoryName(dir);
                if (!Directory.Exists(dir)) return;
                currentDir = dir;
                placeButton.DisplayText = dir;
                DirectoryInfo parent = Directory.GetParent(dir);
                upButton.Enabled = parent != null;
                List<ExplorerEntry> entries = new List<ExplorerEntry>();
                ExplorerData.AddDirectoryEntries(entries, dir, false);
                entries.Sort(delegate(ExplorerEntry x, ExplorerEntry y)
                {
                    if (x.IsDirectory != y.IsDirectory) return x.IsDirectory ? -1 : 1;
                    return FileOps.Natural.Compare(x.Name, y.Name);
                });
                listView.SetEntries(entries);
            }
            catch (Exception ex)
            {
                XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "无法打开文件夹：\r\n" + ex.Message, Text);
            }
        }

        private void GoUp()
        {
            try
            {
                DirectoryInfo parent = Directory.GetParent(currentDir);
                if (parent != null) NavigateTo(parent.FullName);
            }
            catch { }
        }

        private void CreateNewFolder()
        {
            string name = XpInputBox.Show(Core.Shell.GetDialogOwner(this), "新建文件夹", "请输入新文件夹的名称：", "新建文件夹", IconKind.None);
            if (name == null) return;
            name = name.Trim();
            if (name.Length == 0) return;
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) { XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "文件夹名称包含无效字符。", "新建文件夹"); return; }
            try
            {
                string path = Path.Combine(currentDir, name);
                if (Directory.Exists(path) || File.Exists(path)) { XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "已存在同名的文件或文件夹。", "新建文件夹"); return; }
                Directory.CreateDirectory(path);
                NavigateTo(currentDir);
                listView.SelectPath(path);
            }
            catch (Exception ex) { XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "无法创建文件夹：\r\n" + ex.Message, "新建文件夹"); }
        }

        private void ShowPlacesMenu()
        {
            List<XpMenuItem> items = new List<XpMenuItem>();
            items.Add(XpMenuItem.Make("桌面", IconKind.Desktop, delegate { NavigateTo(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)); }));
            items.Add(XpMenuItem.Make("我的文档", IconKind.MyDocuments, delegate { NavigateTo(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)); }));
            items.Add(XpMenuItem.Make("我的图片", IconKind.MyPictures, delegate { NavigateTo(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)); }));
            items.Add(XpMenuItem.Make("我的音乐", IconKind.MyMusic, delegate { NavigateTo(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)); }));
            items.Add(XpMenuItem.SeparatorItem());
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable) continue;
                    if (!d.IsReady) continue;
                    string root = d.Name;
                    string label = string.IsNullOrEmpty(d.VolumeLabel) ? ExplorerData.DriveTypeName(d.DriveType) : d.VolumeLabel;
                    items.Add(XpMenuItem.Make(label + " (" + root.TrimEnd('\\') + ")", IconKind.Drive, delegate { NavigateTo(root); }));
                }
                catch { }
            }
            Point screen = placeButton.PointToScreen(new Point(0, placeButton.Height));
            XpMenu.ShowAt(screen, items);
        }

        private void OnPlaceChosen(SpecialLocation special, string path)
        {
            if (special == SpecialLocation.None)
            {
                if (!string.IsNullOrEmpty(path) && Directory.Exists(path)) NavigateTo(path);
                else XpMessageBox.Info(Core.Shell.GetDialogOwner(this), "最近使用的文档文件夹当前不可用。", Text);
                return;
            }
            if (special == SpecialLocation.MyComputer)
            {
                string root = Path.GetPathRoot(Environment.SystemDirectory);
                NavigateTo(root);
                return;
            }
            if (special == SpecialLocation.NetworkPlaces)
            {
                string found = null;
                try { foreach (DriveInfo d in DriveInfo.GetDrives()) if (d.DriveType == DriveType.Network) { found = d.Name; break; } } catch { }
                if (found != null) NavigateTo(found);
                else XpMessageBox.Info(Core.Shell.GetDialogOwner(this), "当前没有已映射的网络驱动器。", "网上邻居");
                return;
            }
            string target = modePath(special);
            if (!string.IsNullOrEmpty(target) && Directory.Exists(target)) NavigateTo(target);
            else XpMessageBox.Info(Core.Shell.GetDialogOwner(this), "此位置当前不可用。", Text);
        }

        private static string modePath(SpecialLocation special)
        {
            if (special == SpecialLocation.Desktop) return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (special == SpecialLocation.MyDocuments) return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            return string.Empty;
        }

        private void Confirm()
        {
            string raw = (nameBox.Text ?? string.Empty).Trim();
            if (raw.Length == 0)
            {
                XpMessageBox.Info(Core.Shell.GetDialogOwner(this), "请键入文件名。", Text);
                return;
            }
            if (raw.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 && !Path.IsPathRooted(raw))
            {
                XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "文件名不能包含下列任何字符：\r\n\\ / : * ? \" < > |", Text);
                return;
            }
            string target;
            try
            {
                if (Path.IsPathRooted(raw)) target = raw;
                else target = Path.Combine(currentDir, raw);
                target = Path.GetFullPath(target);
            }
            catch (Exception ex)
            {
                XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "文件名无效：\r\n" + ex.Message, Text);
                return;
            }
            if (Directory.Exists(target))
            {
                string existing = target;
                if (File.Exists(existing))
                {
                    XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "已存在同名的文件夹。请使用其他文件名。", Text);
                    return;
                }
                NavigateTo(target);
                return;
            }
            if (SaveMode)
            {
                try
                {
                    string dir = Path.GetDirectoryName(target);
                    if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                    {
                        XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "路径不存在。请检查文件夹名称是否正确。", Text);
                        return;
                    }
                    if (!string.IsNullOrEmpty(DefaultExtension) && string.IsNullOrEmpty(Path.GetExtension(target))) target += DefaultExtension;
                    if (File.Exists(target))
                    {
                        DialogResult r = XpMessageBox.Show(Core.Shell.GetDialogOwner(this), "“" + Path.GetFileName(target) + "”已存在。\r\n要替换它吗？", "确认另存为", XpMessageButtons.YesNo, XpMessageIcon.Warning);
                        if (r != DialogResult.Yes) return;
                    }
                }
                catch (Exception ex)
                {
                    XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "无法保存到此位置：\r\n" + ex.Message, Text);
                    return;
                }
                SelectedPath = target;
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                if (!File.Exists(target))
                {
                    XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "找不到文件“" + raw + "”。\r\n请检查文件名是否正确，然后重试。", Text);
                    return;
                }
                SelectedPath = target;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void PaintBody(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush tb = new SolidBrush(Theme.ControlText))
            {
                g.DrawString("查找范围(I):", Theme.FontUi, tb, new RectangleF(18, 12, 86, 18), new StringFormat { LineAlignment = StringAlignment.Center });
                g.DrawString("文件名(N):", Theme.FontUi, tb, new RectangleF(LeftX, bottomY.Y + 11, 72, 18), new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap });
                g.DrawString("文件类型(T):", Theme.FontUi, tb, new RectangleF(LeftX, bottomY.Y + 41, 72, 18), new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap });
            }
            // sunken list border
            Rectangle lr = new Rectangle(listView.Left - 1, listView.Top - 1, listView.Width + 2, listView.Height + 2);
            using (Pen p = new Pen(Color.FromArgb(127, 154, 184))) g.DrawRectangle(p, lr);
            using (Pen p = new Pen(Color.FromArgb(218, 227, 238))) g.DrawLine(p, lr.X + 1, lr.Bottom - 1, lr.Right - 1, lr.Bottom - 1);
            // file type line
            Rectangle tr = new Rectangle(196, bottomY.Y + 40, Body.Width - 196 - 186, 20);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, tr);
            using (Pen p = new Pen(Color.FromArgb(160, 175, 197))) g.DrawRectangle(p, tr.X, tr.Y, tr.Width - 1, tr.Height - 1);
            TextRenderer.DrawText(g, FilterLabel, Theme.FontUi, new Rectangle(tr.X + 4, tr.Y, tr.Width - 8, tr.Height), Theme.ControlText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Back && !nameBox.Input.Focused) { GoUp(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public void Prepare(string initialDir, string initialName, string filterLabel, string defaultExt)
        {
            InitialDirectory = initialDir;
            InitialName = initialName ?? string.Empty;
            FilterLabel = filterLabel ?? FilterLabel;
            DefaultExtension = defaultExt ?? string.Empty;
            nameBox.Text = InitialName;
            string start = InitialDirectory;
            if (string.IsNullOrEmpty(start) || !Directory.Exists(start)) start = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(start) || !Directory.Exists(start)) start = Path.GetPathRoot(Environment.SystemDirectory);
            NavigateTo(start);
            Invalidate();
        }

        public static string ShowOpen(IWin32Window owner, string title, string initialDir, string filterLabel)
        {
            using (XpFileDialog dlg = new XpFileDialog(title, false))
            {
                dlg.Prepare(initialDir, string.Empty, filterLabel, string.Empty);
                if (owner == null) dlg.TopMost = true;
                DialogResult r = dlg.ShowDialog(owner);
                return r == DialogResult.OK ? dlg.SelectedPath : null;
            }
        }

        public static string ShowSave(IWin32Window owner, string title, string initialDir, string initialName, string filterLabel, string defaultExt)
        {
            using (XpFileDialog dlg = new XpFileDialog(title, true))
            {
                dlg.Prepare(initialDir, initialName, filterLabel, defaultExt);
                if (owner == null) dlg.TopMost = true;
                DialogResult r = dlg.ShowDialog(owner);
                return r == DialogResult.OK ? dlg.SelectedPath : null;
            }
        }
    }
}
