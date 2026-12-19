using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace LunaShell
{
    internal enum DesktopAction { None, MyComputer, MyDocuments, Network, RecycleBin, InternetExplorer }

    internal class DesktopItem
    {
        public string Name;
        public string Path;
        public bool IsSpecial;
        public bool IsReal;
        public bool IsDirectory;
        public bool IsShortcut;
        public IconKind Icon;
        public DesktopAction Action;
    }

    internal class DesktopForm : Form
    {
        private readonly ShellController shell;
        private readonly List<DesktopItem> items = new List<DesktopItem>();
        private readonly List<Rectangle> cells = new List<Rectangle>();
        private int rows = 1;
        private int selectedIndex = -1;
        private int hoverIndex = -1;
        private int mouseDownIndex = -1;
        private Point mouseDownPoint;
        private bool rightButtonDown;
        private bool marqueeSelecting;
        private Point marqueeStart;
        private Rectangle marqueeRect;
        private int desktopIconSize = 32;
        private const int CellW = 82;
        private const int CellH = 82;
        private const int MarginX = 8;
        private const int MarginY = 8;
        private const int TaskbarH = 30;

        public DesktopForm(ShellController controller)
        {
            shell = controller;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Bounds = controller.ScreenBounds;
            BackColor = Color.FromArgb(18, 88, 192);
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            ReloadItems();
        }

        public void ReloadIconsAndInvalidate()
        {
            ReloadItems();
            Invalidate();
        }

        public void ReloadItems()
        {
            string previousPath = (selectedIndex >= 0 && selectedIndex < items.Count) ? items[selectedIndex].Path : null;
            items.Clear();
            DesktopItem a = new DesktopItem(); a.Name = "我的电脑"; a.IsSpecial = true; a.Icon = IconKind.Computer; a.Action = DesktopAction.MyComputer; items.Add(a);
            DesktopItem b = new DesktopItem(); b.Name = "我的文档"; b.IsSpecial = true; b.Icon = IconKind.MyDocuments; b.Action = DesktopAction.MyDocuments; items.Add(b);
            DesktopItem c = new DesktopItem(); c.Name = "网上邻居"; c.IsSpecial = true; c.Icon = IconKind.Network; c.Action = DesktopAction.Network; items.Add(c);
            DesktopItem d = new DesktopItem(); d.Name = "回收站"; d.IsSpecial = true; d.Icon = IconKind.RecycleBin; d.Action = DesktopAction.RecycleBin; items.Add(d);
            DesktopItem e = new DesktopItem(); e.Name = "Internet Explorer"; e.IsSpecial = true; e.Icon = IconKind.InternetExplorer; e.Action = DesktopAction.InternetExplorer; items.Add(e);

            if (Core.Settings.ShowDesktopFiles)
            {
                try
                {
                    string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    if (Directory.Exists(desktop))
                    {
                        List<FileSystemInfo> infos = new List<FileSystemInfo>(new DirectoryInfo(desktop).GetFileSystemInfos());
                        infos.Sort(delegate(FileSystemInfo x, FileSystemInfo y)
                        {
                            bool dx = (x.Attributes & FileAttributes.Directory) != 0;
                            bool dy = (y.Attributes & FileAttributes.Directory) != 0;
                            if (dx != dy) return dx ? -1 : 1;
                            return FileOps.Natural.Compare(x.Name, y.Name);
                        });
                        foreach (FileSystemInfo info in infos)
                        {
                            if ((info.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                            if (string.Equals(info.Name, "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                            DesktopItem it = new DesktopItem();
                            it.IsReal = true;
                            it.Path = info.FullName;
                            it.IsDirectory = (info.Attributes & FileAttributes.Directory) != 0;
                            it.IsShortcut = info.Extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase) || info.Extension.Equals(".url", StringComparison.OrdinalIgnoreCase);
                            it.Name = FileOps.GetDisplayNameForDesktop(info.FullName, it.IsDirectory);
                            items.Add(it);
                        }
                    }
                }
                catch (Exception ex) { Log.Write("加载桌面文件失败: " + ex.Message); }
            }
            selectedIndex = -1;
            hoverIndex = -1;
            if (previousPath != null)
            {
                for (int i = 0; i < items.Count; i++) if (items[i].Path == previousPath) { selectedIndex = i; break; }
            }
            RebuildLayout();
        }

        private void RebuildLayout()
        {
            cells.Clear();
            rows = Math.Max(1, (Height - TaskbarH - MarginY * 2) / CellH);
            for (int i = 0; i < items.Count; i++)
            {
                int col = i / rows;
                int row = i % rows;
                cells.Add(new Rectangle(MarginX + col * CellW, MarginY + row * CellH, CellW, CellH));
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RebuildLayout();
        }

        public void SendToDesktopBottom()
        {
            if (!IsHandleCreated) return;
            Native.SetWindowPos(Handle, Native.HWND_BOTTOM, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            IntPtr progman = Native.FindWindow("Progman", null);
            if (progman != IntPtr.Zero)
                Native.SetWindowPos(progman, Native.HWND_BOTTOM, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            foreach (IntPtr worker in Native.FindTopLevelWindows("WorkerW"))
                Native.SetWindowPos(worker, Native.HWND_BOTTOM, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            Native.SetWindowPos(Handle, Native.HWND_BOTTOM, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            if (progman != IntPtr.Zero)
                Native.SetWindowPos(progman, Native.HWND_BOTTOM, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }

        private int ItemAt(Point p)
        {
            for (int i = 0; i < cells.Count && i < items.Count; i++) if (cells[i].Contains(p)) return i;
            return -1;
        }

        private Rectangle IconRect(int i)
        {
            Rectangle c = cells[i];
            return new Rectangle(c.X + (CellW - desktopIconSize) / 2, c.Y + (44 - desktopIconSize) / 2, desktopIconSize, desktopIconSize);
        }

        private Rectangle LabelRect(int i)
        {
            Rectangle c = cells[i];
            return new Rectangle(c.X + 2, c.Y + 43, CellW - 4, 36);
        }

        /// <summary>
        /// Paints a slice of the desktop (used for the 18px collar above the XP taskbar
        /// that masks Windows 11's taller taskbar). The caller's Graphics is transformed
        /// and clipped for us; all desktop text uses GDI+ string drawing, which honors it.
        /// </summary>
        public void PaintScreenRegion(Graphics g, Rectangle screenRegion, int destX, int destY)
        {
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(new Rectangle(destX, destY, screenRegion.Width, screenRegion.Height), CombineMode.Intersect);
                g.TranslateTransform(destX - screenRegion.X, destY - screenRegion.Y);
                PaintEventArgs pe = new PaintEventArgs(g, new Rectangle(screenRegion.X, screenRegion.Y, screenRegion.Width, screenRegion.Height));
                this.OnPaint(pe);
            }
            finally { g.Restore(state); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            WallpaperPainter.PaintDesktop(g, ClientRectangle, Core.Settings);
            for (int i = 0; i < items.Count && i < cells.Count; i++)
            {
                DesktopItem it = items[i];
                Rectangle cell = cells[i];
                if (cell.Right < 0 || cell.Bottom < 0 || cell.Left > Width || cell.Top > Height) continue;
                // When painting only the bottom collar strip, skip every icon outside the
                // requested slice instead of rasterizing the whole desktop off-clip.
                if (!cell.IntersectsWith(e.ClipRectangle)) continue;
                bool selected = i == selectedIndex;
                Rectangle ir = IconRect(i);
                Rectangle lr = LabelRect(i);
                // Windows XP Luna selection is applied to the caption; the old hand-drawn
                // rounded blue block behind the icon (and white hover block) was a modern
                // Windows 7-style effect and made the desktop look wrong.
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                if (it.IsSpecial)
                {
                    g.DrawImage(XpIcons.Get(it.Icon, desktopIconSize), ir);
                }
                else
                {
                    if (it.IsDirectory)
                    {
                        g.DrawImage(XpIcons.Get(IconKind.Folder, desktopIconSize), ir);
                        if (it.IsShortcut) XpIcons.DrawShortcutOverlay(g, ir);
                    }
                    else
                    {
                        bool customKnown = ShellIcons.KnownExtensionIcon(Path.GetExtension(it.Path)) != IconKind.None;
                        if (customKnown)
                        {
                            g.DrawImage(XpIcons.Get(ShellIcons.KnownExtensionIcon(Path.GetExtension(it.Path)), desktopIconSize), ir);
                        }
                        else
                        {
                            Bitmap ico = ShellIcons.GetFileIcon(it.Path, false, false);
                            g.DrawImage(ShellIcons.ResizeBitmap(ico, desktopIconSize, desktopIconSize), ir);
                            if (it.IsShortcut) XpIcons.DrawShortcutOverlay(g, ir);
                        }
                    }
                }
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Near;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = 0;
                    if (selected)
                    {
                        Rectangle bg = new Rectangle(lr.X + 2, lr.Y, lr.Width - 4, Math.Min(lr.Height, 32));
                        using (SolidBrush sb = new SolidBrush(Color.FromArgb(49, 106, 197))) g.FillRectangle(sb, bg);
                        using (SolidBrush tb = new SolidBrush(Color.White)) g.DrawString(it.Name, Theme.FontDesktop, tb, new RectangleF(lr.X, lr.Y + 1, lr.Width, lr.Height), sf);
                        ControlPaint.DrawFocusRectangle(g, new Rectangle(bg.X + 1, bg.Y + 1, bg.Width - 2, bg.Height - 2), Color.White, Color.FromArgb(49, 106, 197));
                    }
                    else
                    {
                        using (SolidBrush sh = new SolidBrush(Color.FromArgb(180, 0, 0, 0)))
                            g.DrawString(it.Name, Theme.FontDesktop, sh, new RectangleF(lr.X + 1, lr.Y + 2, lr.Width, lr.Height), sf);
                        using (SolidBrush tb = new SolidBrush(Color.White))
                            g.DrawString(it.Name, Theme.FontDesktop, tb, new RectangleF(lr.X, lr.Y + 1, lr.Width, lr.Height), sf);
                    }
                }
            }
            // Classic XP translucent drag-selection rectangle.
            if (marqueeSelecting && marqueeRect.Width > 1 && marqueeRect.Height > 1)
            {
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(58, 49, 106, 197))) g.FillRectangle(fill, marqueeRect);
                using (Pen border = new Pen(Color.FromArgb(49, 106, 197), 1f)) g.DrawRectangle(border, marqueeRect.X, marqueeRect.Y, marqueeRect.Width - 1, marqueeRect.Height - 1);
            }
        }

        private void ActivateItem(int index)
        {
            if (index < 0 || index >= items.Count) return;
            DesktopItem it = items[index];
            if (!it.IsReal)
            {
                if (it.Action == DesktopAction.MyComputer) Core.Shell.OpenExplorerSpecial(SpecialLocation.MyComputer);
                else if (it.Action == DesktopAction.MyDocuments) Core.Shell.OpenExplorerSpecial(SpecialLocation.MyDocuments);
                else if (it.Action == DesktopAction.Network) Core.Shell.OpenExplorerSpecial(SpecialLocation.NetworkPlaces);
                else if (it.Action == DesktopAction.RecycleBin) Core.Shell.OpenExplorerSpecial(SpecialLocation.RecycleBin);
                else if (it.Action == DesktopAction.InternetExplorer) Core.Shell.OpenInternetExplorer();
                return;
            }
            FileOps.OpenPathInXpShell(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), it.Path);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (marqueeSelecting)
            {
                if ((Control.MouseButtons & MouseButtons.Left) == 0)
                {
                    marqueeSelecting = false;
                    marqueeRect = Rectangle.Empty;
                    Invalidate();
                    return;
                }
                marqueeRect = Rectangle.FromLTRB(
                    Math.Min(marqueeStart.X, e.X), Math.Min(marqueeStart.Y, e.Y),
                    Math.Max(marqueeStart.X, e.X), Math.Max(marqueeStart.Y, e.Y));
                Invalidate();
                return;
            }
            int hit = ItemAt(e.Location);
            if (hit != hoverIndex) { hoverIndex = hit; Invalidate(); Cursor = Cursors.Default; }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1) { hoverIndex = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (Core.Shell == null) return;
            Focus();
            int hit = ItemAt(e.Location);
            mouseDownIndex = hit;
            mouseDownPoint = e.Location;
            rightButtonDown = e.Button == MouseButtons.Right;
            if (e.Button == MouseButtons.Left)
            {
                if (hit < 0)
                {
                    // Start an XP translucent selection marquee on empty desktop.
                    marqueeSelecting = true;
                    marqueeStart = e.Location;
                    marqueeRect = Rectangle.Empty;
                    selectedIndex = -1;
                    hoverIndex = -1;
                    Invalidate();
                    return;
                }
                if (hit != selectedIndex) { selectedIndex = hit; Invalidate(); }
            }
            else if (e.Button == MouseButtons.Right)
            {
                if (hit >= 0 && hit != selectedIndex) { selectedIndex = hit; Invalidate(); }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && marqueeSelecting)
            {
                marqueeSelecting = false;
                int newlySelected = -1;
                if (marqueeRect.Width > 3 || marqueeRect.Height > 3)
                {
                    for (int i = 0; i < items.Count && i < cells.Count; i++)
                        if (cells[i].IntersectsWith(marqueeRect)) newlySelected = i;
                }
                if (newlySelected >= 0) selectedIndex = newlySelected;
                marqueeRect = Rectangle.Empty;
                Invalidate();
                return;
            }
            if (e.Button == MouseButtons.Right)
            {
                int hit = ItemAt(e.Location);
                Point screen = PointToScreen(e.Location);
                if (hit >= 0) ShowItemContextMenu(hit, screen); else ShowDesktopContextMenu(screen);
            }
            rightButtonDown = false;
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left)
            {
                int hit = ItemAt(e.Location);
                if (hit >= 0) ActivateItem(hit);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F5) { ReloadItems(); Invalidate(); return true; }
            if (keyData == Keys.Delete && selectedIndex >= 0 && items[selectedIndex].IsReal) { DeleteSelected(); return true; }
            if (keyData == Keys.F2 && selectedIndex >= 0 && items[selectedIndex].IsReal) { RenameSelected(); return true; }
            if (keyData == Keys.Enter && selectedIndex >= 0) { ActivateItem(selectedIndex); return true; }
            if (keyData == Keys.Escape) { selectedIndex = -1; Invalidate(); return true; }
            if (selectedIndex >= 0 && (keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Left || keyData == Keys.Right))
            {
                int idx = selectedIndex;
                if (keyData == Keys.Up) idx--;
                else if (keyData == Keys.Down) idx++;
                else if (keyData == Keys.Left) idx -= rows;
                else if (keyData == Keys.Right) idx += rows;
                if (idx >= 0 && idx < items.Count) { selectedIndex = idx; Invalidate(); }
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        private string DesktopDirectory
        {
            get
            {
                string d = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if (string.IsNullOrEmpty(d)) d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");
                return d;
            }
        }

        private void CreateNewFolder()
        {
            try
            {
                string dir = DesktopDirectory;
                Directory.CreateDirectory(dir);
                string path = FileOps.EnsureUniqueName(dir, "新建文件夹", string.Empty);
                Directory.CreateDirectory(path);
                ReloadItems();
                SelectPath(path);
            }
            catch (Exception ex) { XpMessageBox.Error(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), "无法创建文件夹：\r\n" + ex.Message, "新建文件夹"); }
        }

        private void CreateNewTextDocument()
        {
            try
            {
                string dir = DesktopDirectory;
                Directory.CreateDirectory(dir);
                string path = FileOps.EnsureUniqueName(dir, "新建 文本文档", ".txt");
                File.WriteAllText(path, string.Empty, new UTF8Encoding(true));
                ReloadItems();
                SelectPath(path);
            }
            catch (Exception ex) { XpMessageBox.Error(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), "无法创建文本文档：\r\n" + ex.Message, "新建文本文档"); }
        }

        private void SelectPath(string path)
        {
            for (int i = 0; i < items.Count; i++) if (string.Equals(items[i].Path, path, StringComparison.OrdinalIgnoreCase)) { selectedIndex = i; break; }
            Invalidate();
        }

        private void RenameSelected()
        {
            if (selectedIndex < 0 || !items[selectedIndex].IsReal) return;
            DesktopItem it = items[selectedIndex];
            if (it.Name.IndexOf('.') > 0 && !it.IsDirectory && (Path.GetExtension(it.Path) ?? "").Length > 0)
            {
                // XP selects only the name portion, not the extension.
                string name = XpInputBox.Show(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), "重命名", "请输入新名称：", it.Name, IconKind.None);
                if (name != null) { if (FileOps.RenamePath(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), it.Path, name)) { ReloadItems(); SelectPath(Path.Combine(Path.GetDirectoryName(it.Path), name)); } }
            }
            else
            {
                string name = XpInputBox.Show(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), "重命名", "请输入新名称：", it.Name, IconKind.None);
                if (name != null) { if (FileOps.RenamePath(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), it.Path, name)) { ReloadItems(); SelectPath(Path.Combine(Path.GetDirectoryName(it.Path), name)); } }
            }
        }

        private void DeleteSelected()
        {
            if (selectedIndex < 0 || !items[selectedIndex].IsReal) return;
            string path = items[selectedIndex].Path;
            List<string> list = new List<string>(); list.Add(path);
            if (FileOps.RecyclePaths(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), list))
            {
                ReloadItems();
                Invalidate();
            }
        }

        private void ShowNewMenu(Point screen)
        {
            List<XpMenuItem> sub = new List<XpMenuItem>();
            sub.Add(XpMenuItem.Make("快捷方式(S)", IconKind.Shortcut, CreateShortcutFromSelection));
            sub.Add(XpMenuItem.Make("文件夹(F)", IconKind.Folder, CreateNewFolder));
            sub.Add(XpMenuItem.Make("文本文档(T)", IconKind.TextFile, CreateNewTextDocument));
            Point p = screen;
            p.Offset(26, 10);
            XpMenu.ShowAt(p, sub);
        }

        private void ShowDesktopContextMenu(Point screen)
        {
            List<XpMenuItem> list = new List<XpMenuItem>();
            Point subPoint = screen;
            subPoint.Offset(168, 0);
            list.Add(XpMenuItem.Make("查看(V)", delegate { ShowViewMenu(subPoint); }));
            list.Add(XpMenuItem.Make("排列图标(I)", delegate { ShowArrangeMenu(subPoint); }));
            list.Add(XpMenuItem.Make("刷新(E)", IconKind.Undo, delegate { ReloadItems(); Invalidate(); }));
            XpMenuItem paste = XpMenuItem.Make("粘贴(P)", delegate
            {
                string dir = DesktopDirectory;
                if (FileOps.Paste(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), dir, Core.Clipboard)) { ReloadItems(); Invalidate(); }
            });
            paste.Enabled = Core.Clipboard.HasFiles;
            list.Add(paste);
            XpMenuItem pasteLink = XpMenuItem.Make("粘贴快捷方式(S)", IconKind.Shortcut, delegate
            {
                if (Core.Clipboard.Paths.Count == 0) return;
                string target = Core.Clipboard.Paths[0];
                if (CreateShortcutFile(target, Path.GetFileNameWithoutExtension(target.TrimEnd('\\')) + " 的快捷方式")) { ReloadItems(); Invalidate(); }
            });
            pasteLink.Enabled = Core.Clipboard.HasFiles;
            list.Add(pasteLink);
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("新建(W)", delegate { ShowNewMenu(subPoint); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Check("显示桌面文件", Core.Settings.ShowDesktopFiles, delegate { Core.Shell.ToggleDesktopFiles(); }));
            list.Add(XpMenuItem.Make("属性(R)", IconKind.Display, delegate { Core.Shell.ShowDisplayProperties(Core.Shell.Taskbar); }));
            list.Add(XpMenuItem.Make("返回 Windows 11 (Ctrl+Alt+Q)", IconKind.Logoff, delegate { Core.Shell.Deactivate(); }));
            XpMenu.ShowAt(screen, list);
        }

        private void ShowViewMenu(Point screen)
        {
            List<XpMenuItem> list = new List<XpMenuItem>();
            list.Add(XpMenuItem.Check("大图标(G)", desktopIconSize >= 48, delegate { desktopIconSize = 48; Invalidate(); }));
            list.Add(XpMenuItem.Check("小图标(N)", desktopIconSize <= 24, delegate { desktopIconSize = 24; Invalidate(); }));
            list.Add(XpMenuItem.Check("平铺(T)", desktopIconSize == 32, delegate { desktopIconSize = 32; Invalidate(); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("刷新(R)", IconKind.Undo, delegate { ReloadItems(); Invalidate(); }));
            XpMenu.ShowAt(screen, list);
        }

        private void ShowArrangeMenu(Point screen)
        {
            List<XpMenuItem> list = new List<XpMenuItem>();
            list.Add(XpMenuItem.Make("名称(N)", delegate { SortDesktopItems(0); }));
            list.Add(XpMenuItem.Make("大小(S)", delegate { SortDesktopItems(1); }));
            list.Add(XpMenuItem.Make("类型(T)", delegate { SortDesktopItems(2); }));
            list.Add(XpMenuItem.Make("修改日期(D)", delegate { SortDesktopItems(3); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Check("自动排列(A)", true, delegate { RebuildLayout(); Invalidate(); }));
            XpMenu.ShowAt(screen, list);
        }

        private void SortDesktopItems(int mode)
        {
            List<DesktopItem> specials = new List<DesktopItem>();
            List<DesktopItem> real = new List<DesktopItem>();
            foreach (DesktopItem it in items) { if (it.IsReal) real.Add(it); else specials.Add(it); }
            Comparison<DesktopItem> cmp = delegate(DesktopItem a, DesktopItem b)
            {
                try
                {
                    if (mode == 1)
                    {
                        long sa = File.Exists(a.Path) ? new FileInfo(a.Path).Length : 0, sb = File.Exists(b.Path) ? new FileInfo(b.Path).Length : 0;
                        int c = sa.CompareTo(sb); if (c != 0) return c;
                    }
                    else if (mode == 2)
                    {
                        int c = string.Compare(Path.GetExtension(a.Path), Path.GetExtension(b.Path), StringComparison.OrdinalIgnoreCase); if (c != 0) return c;
                    }
                    else if (mode == 3)
                    {
                        DateTime da = File.Exists(a.Path) ? File.GetLastWriteTime(a.Path) : Directory.GetLastWriteTime(a.Path);
                        DateTime db = File.Exists(b.Path) ? File.GetLastWriteTime(b.Path) : Directory.GetLastWriteTime(b.Path);
                        int c = da.CompareTo(db); if (c != 0) return c;
                    }
                }
                catch { }
                return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            };
            real.Sort(cmp);
            items.Clear();
            items.AddRange(specials);
            items.AddRange(real);
            RebuildLayout();
            Invalidate();
        }

        private void ShowItemContextMenu(int index, Point screen)
        {
            DesktopItem it = items[index];
            List<XpMenuItem> list = new List<XpMenuItem>();
            if (it.IsReal)
            {
                string path = it.Path;
                list.Add(XpMenuItem.Make("打开(O)", delegate { ActivateItem(index); }));
                if (it.IsReal) list.Add(XpMenuItem.Make("创建快捷方式(S)", IconKind.Shortcut, CreateShortcutFromSelection));
                if (!it.IsDirectory && ShellIcons.IsTextExtension(Path.GetExtension(path))) list.Add(XpMenuItem.Make("用记事本打开", IconKind.Notepad, delegate { Core.Shell.OpenNotepad(path); }));
                if (!it.IsDirectory && ShellIcons.IsImageExtension(Path.GetExtension(path))) list.Add(XpMenuItem.Make("用图片查看器打开", IconKind.ImageFile, delegate { Core.Shell.OpenImageViewer(path); }));
                list.Add(XpMenuItem.SeparatorItem());
                list.Add(XpMenuItem.Make("复制(C)", IconKind.Copy, delegate { Core.Clipboard.Clear(); Core.Clipboard.Paths.Add(path); Core.Clipboard.Cut = false; }));
                list.Add(XpMenuItem.Make("剪切(T)", IconKind.Cut, delegate { Core.Clipboard.Clear(); Core.Clipboard.Paths.Add(path); Core.Clipboard.Cut = true; }));
                list.Add(XpMenuItem.SeparatorItem());
                list.Add(XpMenuItem.Make("删除(D)", IconKind.Delete, delegate { DeleteSelected(); }));
                list.Add(XpMenuItem.Make("重命名(M)", delegate { RenameSelected(); }));
                list.Add(XpMenuItem.SeparatorItem());
                list.Add(XpMenuItem.Make("属性(R)", IconKind.Properties, delegate { Core.Shell.ShowProperties(path, Core.Shell.Taskbar); }));
            }
            else
            {
                list.Add(XpMenuItem.Make("打开(O)", delegate { ActivateItem(index); }));
                list.Add(XpMenuItem.SeparatorItem());
                if (it.Action == DesktopAction.RecycleBin)
                {
                    list.Add(XpMenuItem.Make("清空回收站(B)", IconKind.Delete, delegate
                    {
                        if (XpMessageBox.Show(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), "确实要删除回收站中的所有这些项目吗？", "确认删除多个文件", XpMessageButtons.YesNo, XpMessageIcon.Question) == DialogResult.Yes)
                        {
                            try { Native.SHEmptyRecycleBin(IntPtr.Zero, null, Native.SHERB_NOCONFIRMATION | Native.SHERB_NOPROGRESSUI); Invalidate(); }
                            catch (Exception ex) { XpMessageBox.Error(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), "清空回收站失败：\r\n" + ex.Message, "回收站"); }
                        }
                    }));
                    list.Add(XpMenuItem.SeparatorItem());
                }
                if (it.Action == DesktopAction.MyComputer)
                {
                    list.Add(XpMenuItem.Make("属性(R)", IconKind.Properties, delegate { Core.Shell.ShowSystemProperties(Core.Shell.Taskbar); }));
                }
                else if (it.Action == DesktopAction.InternetExplorer)
                {
                    list.Add(XpMenuItem.Make("属性(R)", IconKind.Properties, delegate { XpMessageBox.Info(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), "Internet Explorer 快捷方式\r\n\r\nLunaShell XP 会使用 Windows 11 的默认浏览器打开必应主页。", "Internet Explorer 属性"); }));
                }
                else
                {
                    XpMenuItem prop = XpMenuItem.Make("属性(R)", IconKind.Properties, delegate { });
                    prop.Enabled = false;
                    list.Add(prop);
                }
            }
            XpMenu.ShowAt(screen, list);
        }

        private void CreateShortcutFromSelection()
        {
            if (selectedIndex < 0 || selectedIndex >= items.Count || !items[selectedIndex].IsReal)
            {
                XpMessageBox.Info(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), "请先选择一个桌面项目，然后再创建快捷方式。", "创建快捷方式");
                return;
            }
            string target = items[selectedIndex].Path;
            if (CreateShortcutFile(target, Path.GetFileNameWithoutExtension(target.TrimEnd('\\')) + " 的快捷方式"))
            {
                ReloadItems(); Invalidate();
            }
        }

        private bool CreateShortcutFile(string target, string baseName)
        {
            try
            {
                string dir = DesktopDirectory;
                Directory.CreateDirectory(dir);
                string lnk = FileOps.EnsureUniqueName(dir, baseName, ".lnk");
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) throw new InvalidOperationException("WScript.Shell 不可用");
                object sh = Activator.CreateInstance(t);
                object sc = t.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
                Type st = sc.GetType();
                st.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { target });
                try { st.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { Directory.Exists(target) ? target : Path.GetDirectoryName(target) }); } catch { }
                st.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, sc, new object[0]);
                return true;
            }
            catch (Exception ex)
            {
                XpMessageBox.Error(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), "无法创建快捷方式：\r\n" + ex.Message, "创建快捷方式");
                return false;
            }
        }

        protected override void WndProc(ref Message m)
        {
            // Windows shutdown / logoff: allow the session to end and release our work-area
            // override and hooks instead of blocking Windows with an exit prompt.
            if (m.Msg == Native.WM_QUERYENDSESSION)
            {
                m.Result = new IntPtr(1);
                return;
            }
            if (m.Msg == Native.WM_ENDSESSION)
            {
                if (m.WParam != IntPtr.Zero && Core.Shell != null)
                {
                    try { Core.Shell.EmergencyExit(); } catch { }
                    try { Windows11Recovery.RestoreDesktopEnvironment(null); } catch { }
                }
                else if (m.WParam == IntPtr.Zero && Core.Shell != null)
                {
                    try { Core.Shell.OnWindowsLogoffCancelled(); } catch { }
                }
                m.Result = IntPtr.Zero;
                return;
            }
            if (Core.Shell != null && m.Msg == Native.WM_HOTKEY && (m.WParam.ToInt32() == Core.Shell.HotkeyId || m.WParam.ToInt32() == Core.Shell.FallbackHotkeyId))
            {
                Core.Shell.ToggleFromHotkey();
                return;
            }
            if (Core.Shell != null)
            {
                if (m.Msg == Native.WM_APP_TOGGLE_START) { Core.Shell.ToggleStartMenu(); return; }
                if (m.Msg == Native.WM_APP_OPEN_EXPLORER) { Core.Shell.OpenExplorerSpecial(SpecialLocation.MyComputer); return; }
                if (m.Msg == Native.WM_APP_SHOW_DESKTOP) { Core.Shell.ToggleShowDesktop(); return; }
                if (m.Msg == Native.WM_APP_RUN) { Core.Shell.ShowRunDialog(Core.Shell.Taskbar); return; }
                if (m.Msg == Native.WM_APP_FIND) { Core.Shell.OpenSearch(null); return; }
                if (m.Msg == Native.WM_APP_OPEN_DISPLAY) { Core.Shell.ShowDisplayProperties(Core.Shell.Taskbar); return; }
                if (m.Msg == Native.WM_APP_OPEN_CONTROL_PANEL) { Core.Shell.OpenExplorerSpecial(SpecialLocation.ControlPanel); return; }
                if (m.Msg == Native.WM_APP_OPEN_SYSTEM) { Core.Shell.ShowSystemProperties(Core.Shell.Taskbar); return; }
                if (m.Msg == Native.WM_APP_CYCLE_WINDOW) { Core.Shell.CycleXpWindows(m.WParam != IntPtr.Zero); return; }
            }
            base.WndProc(ref m);
        }
    }
}
