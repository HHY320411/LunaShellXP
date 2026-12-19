using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace LunaShell
{
    internal class XpExplorerForm : XpWindowForm
    {
        private ExplorerPlace currentPlace;
        private readonly List<ExplorerPlace> backStack = new List<ExplorerPlace>();
        private readonly List<ExplorerPlace> forwardStack = new List<ExplorerPlace>();
        private List<ExplorerEntry> entries = new List<ExplorerEntry>();

        private FileListView fileView;
        private ExplorerTaskPane taskPane;
        private ExplorerToolbar toolbar;
        private ExplorerAddressBar addressBar;
        private ExplorerStatusBar statusBar;
        private XpMenuBar menuBar;

        private int sortColumn = 0;
        private bool sortAscending = true;
        private FileListViewMode viewMode = FileListViewMode.Icons;
        private bool taskPaneVisible = true;
        private bool statusBarVisible = true;

        public XpExplorerForm(string path) : this(ParseInitial(path)) { }
        public XpExplorerForm(SpecialLocation location) : this(new ExplorerPlace(location)) { }

        private static ExplorerPlace ParseInitial(string path)
        {
            if (string.IsNullOrEmpty(path)) return new ExplorerPlace(SpecialLocation.MyComputer);
            string t = path.Trim();
            if (t.Equals("我的电脑", StringComparison.OrdinalIgnoreCase)) return new ExplorerPlace(SpecialLocation.MyComputer);
            if (t.Equals("我的文档", StringComparison.OrdinalIgnoreCase)) return new ExplorerPlace(SpecialLocation.MyDocuments);
            if (t.Equals("我的图片", StringComparison.OrdinalIgnoreCase)) return new ExplorerPlace(SpecialLocation.MyPictures);
            if (t.Equals("我的音乐", StringComparison.OrdinalIgnoreCase)) return new ExplorerPlace(SpecialLocation.MyMusic);
            if (t.Equals("桌面", StringComparison.OrdinalIgnoreCase)) return new ExplorerPlace(SpecialLocation.Desktop);
            if (t.Equals("控制面板", StringComparison.OrdinalIgnoreCase)) return new ExplorerPlace(SpecialLocation.ControlPanel);
            if (t.Equals("回收站", StringComparison.OrdinalIgnoreCase)) return new ExplorerPlace(SpecialLocation.RecycleBin);
            if (t.Equals("网上邻居", StringComparison.OrdinalIgnoreCase)) return new ExplorerPlace(SpecialLocation.NetworkPlaces);
            return new ExplorerPlace(path);
        }

        private XpExplorerForm(ExplorerPlace place)
        {
            IsDialogWindow = false;
            WindowIconKind = IconKind.Folder;
            CanResize = true; CanMaximize = true; CanMinimize = true;
            MinimumSize = new Size(620, 420);
            ClientSize = new Size(900, 590);
            Body.BackColor = Theme.WindowBg;
            InitializeUi();
            currentPlace = place;
            LoadCurrent();
            Body.Resize += delegate { LayoutControls(); };
        }

        private void InitializeUi()
        {
            menuBar = new XpMenuBar();
            menuBar.ShowBrand = true;
            menuBar.AddMenu("文件(F)", BuildFileMenu);
            menuBar.AddMenu("编辑(E)", BuildEditMenu);
            menuBar.AddMenu("查看(V)", BuildViewMenu);
            menuBar.AddMenu("收藏夹(A)", BuildFavoritesMenu);
            menuBar.AddMenu("工具(T)", BuildToolsMenu);
            menuBar.AddMenu("帮助(H)", BuildHelpMenu);

            toolbar = new ExplorerToolbar();
            toolbar.ActionClicked += OnToolbarAction;

            addressBar = new ExplorerAddressBar();
            addressBar.GoRequested += NavigateAddress;
            addressBar.DropRequested += ShowHistoryMenu;

            statusBar = new ExplorerStatusBar();

            taskPane = new ExplorerTaskPane();

            fileView = new FileListView();
            fileView.SelectionChanged += delegate { UpdateTaskPane(); UpdateStatus(); };
            fileView.OpenRequested += OpenEntry;
            fileView.ContextRequested += ShowContextMenuForEntry;
            fileView.HeaderClicked += SortBy;

            Body.Controls.Add(fileView);
            Body.Controls.Add(taskPane);
            Body.Controls.Add(statusBar);
            Body.Controls.Add(addressBar);
            Body.Controls.Add(toolbar);
            Body.Controls.Add(menuBar);
            LayoutControls();
        }

        private void LayoutControls()
        {
            int w = Body.ClientSize.Width, h = Body.ClientSize.Height;
            if (w <= 0 || h <= 0) return;
            int y = 0;
            menuBar.SetBounds(0, y, w, 22); y += 22;
            toolbar.SetBounds(0, y, w, 42); y += 42;
            addressBar.SetBounds(0, y, w, 28); y += 28;
            int bottom = h - (statusBarVisible ? 22 : 0);
            statusBar.Visible = statusBarVisible;
            if (statusBarVisible) statusBar.SetBounds(0, bottom, w, 22);
            taskPane.Visible = taskPaneVisible;
            int paneW = taskPaneVisible ? 190 : 0;
            if (taskPaneVisible) taskPane.SetBounds(0, y, paneW, Math.Max(0, bottom - y));
            fileView.SetBounds(paneW, y, Math.Max(0, w - paneW), Math.Max(0, bottom - y));
        }

        // ------------------------------------------------------------------
        // Navigation
        // ------------------------------------------------------------------
        private void NavigateTo(ExplorerPlace place, bool addHistory)
        {
            if (place == null) return;
            if (addHistory && currentPlace != null)
            {
                backStack.Add(currentPlace);
                forwardStack.Clear();
            }
            currentPlace = place;
            LoadCurrent();
        }

        private void LoadCurrent()
        {
            try
            {
                entries = ExplorerData.GetEntries(currentPlace, false, this);
            }
            catch (UnauthorizedAccessException ex)
            {
                entries = new List<ExplorerEntry>();
                if (currentPlace != null && currentPlace.IsSpecial && currentPlace.Special == SpecialLocation.RecycleBin) Log.Write(ex);
                XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "无法访问此位置：\r\n" + (currentPlace != null ? ExplorerData.GetAddress(currentPlace) : "") + "\r\n\r\n" + ex.Message, "Windows 资源管理器");
            }
            catch (Exception ex)
            {
                entries = new List<ExplorerEntry>();
                XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "访问此位置时出错：\r\n" + ex.Message, "Windows 资源管理器");
            }
            if (currentPlace.Special == SpecialLocation.MyComputer)
            {
                // Preserve the original XP group order: user folders, hard disks, removable.
                entries.Sort(delegate(ExplorerEntry a, ExplorerEntry b)
                {
                    int ga = a.GroupName == "此计算机上存储的文件" ? 0 : (a.GroupName == "硬盘" ? 1 : (a.GroupName == "有可移动存储的设备" ? 2 : 3));
                    int gb = b.GroupName == "此计算机上存储的文件" ? 0 : (b.GroupName == "硬盘" ? 1 : (b.GroupName == "有可移动存储的设备" ? 2 : 3));
                    if (ga != gb) return ga.CompareTo(gb);
                    return string.Compare(a.FullPath, b.FullPath, StringComparison.OrdinalIgnoreCase);
                });
            }
            else ApplySort();
            fileView.SetView(viewMode);
            fileView.SetSort(sortColumn, sortAscending);
            fileView.ShowDriveGroups = currentPlace.Special == SpecialLocation.MyComputer;
            fileView.SetEntries(entries);
            string title = ExplorerData.GetDisplayName(currentPlace);
            WindowIconKind = ExplorerData.GetPlaceIcon(currentPlace);
            Text = title;
            Invalidate(new Rectangle(0, 0, Width, 40));
            addressBar.SetAddress(ExplorerData.GetAddress(currentPlace));
            UpdateToolbarState();
            UpdateTaskPane();
            UpdateStatus();
        }

        private void ApplySort()
        {
            if (entries == null) return;
            Comparison<ExplorerEntry> cmp = delegate(ExplorerEntry x, ExplorerEntry y)
            {
                int gx = x.IsDirectory ? 0 : 1, gy = y.IsDirectory ? 0 : 1;
                if (gx != gy) return gx - gy;
                int r = 0;
                if (sortColumn == 1) r = x.Size.CompareTo(y.Size);
                else if (sortColumn == 2) r = string.Compare(x.TypeName, y.TypeName, StringComparison.CurrentCultureIgnoreCase);
                else if (sortColumn == 3) r = x.Modified.CompareTo(y.Modified);
                else r = FileOps.Natural.Compare(x.Name, y.Name);
                if (r == 0) r = FileOps.Natural.Compare(x.Name, y.Name);
                return sortAscending ? r : -r;
            };
            entries.Sort(cmp);
        }

        private void SortBy(int col)
        {
            if (col < 0 || col > 3) return;
            if (sortColumn == col) sortAscending = !sortAscending;
            else { sortColumn = col; sortAscending = true; }
            ApplySort();
            fileView.SetSort(sortColumn, sortAscending);
            fileView.SetView(viewMode);
            fileView.SetEntries(entries);
            UpdateTaskPane();
            UpdateStatus();
        }

        private void GoBack()
        {
            if (backStack.Count == 0) return;
            forwardStack.Add(currentPlace);
            currentPlace = backStack[backStack.Count - 1];
            backStack.RemoveAt(backStack.Count - 1);
            LoadCurrent();
        }

        private void GoForward()
        {
            if (forwardStack.Count == 0) return;
            backStack.Add(currentPlace);
            currentPlace = forwardStack[forwardStack.Count - 1];
            forwardStack.RemoveAt(forwardStack.Count - 1);
            LoadCurrent();
        }

        private void GoUp()
        {
            ExplorerPlace parent = ExplorerData.GetParent(currentPlace);
            if (parent != null) NavigateTo(parent, true);
        }

        private void UpdateToolbarState()
        {
            if (toolbar == null) return;
            toolbar.UpdateState(backStack.Count > 0, forwardStack.Count > 0, ExplorerData.GetParent(currentPlace) != null, taskPaneVisible);
        }

        private string ResolveSearchDirectory()
        {
            string dir = ExplorerData.ResolveRealDirectory(currentPlace);
            if (!string.IsNullOrEmpty(dir)) return dir;
            return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        private void ToggleTaskPane()
        {
            taskPaneVisible = !taskPaneVisible;
            LayoutControls();
            UpdateToolbarState();
        }

        private void SetViewMode(FileListViewMode newMode)
        {
            viewMode = newMode;
            fileView.SetView(newMode);
            UpdateTaskPane();
        }

        private void ShowViewMenu(Point screenPoint)
        {
            List<XpMenuItem> list = new List<XpMenuItem>();
            list.Add(XpMenuItem.Check("图标(I)", viewMode == FileListViewMode.Icons, delegate { SetViewMode(FileListViewMode.Icons); }));
            list.Add(XpMenuItem.Check("详细信息(D)", viewMode == FileListViewMode.Details, delegate { SetViewMode(FileListViewMode.Details); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("刷新(R)", IconKind.Undo, "F5", delegate { LoadCurrent(); }));
            XpMenu.ShowAt(screenPoint, list);
        }

        private void ShowHistoryMenu(Point screenPoint)
        {
            List<XpMenuItem> list = new List<XpMenuItem>();
            XpMenuItem cur = XpMenuItem.Make(ExplorerData.GetDisplayName(currentPlace), delegate { });
            cur.Checked = true; cur.Enabled = false;
            list.Add(cur);
            if (backStack.Count > 0 || forwardStack.Count > 0) list.Add(XpMenuItem.SeparatorItem());
            for (int i = backStack.Count - 1; i >= 0; i--)
            {
                ExplorerPlace p = backStack[i];
                list.Add(XpMenuItem.Make(ExplorerData.GetAddress(p), delegate { NavigateTo(p, true); }));
            }
            foreach (ExplorerPlace p in forwardStack)
            {
                ExplorerPlace target = p;
                list.Add(XpMenuItem.Make(ExplorerData.GetAddress(target), delegate { NavigateTo(target, true); }));
            }
            XpMenu.ShowAt(screenPoint, list);
        }

        private void NavigateAddress(string input)
        {
            string t = (input ?? string.Empty).Trim().Trim('"');
            if (t.Length == 0) { addressBar.SetAddress(ExplorerData.GetAddress(currentPlace)); return; }
            ExplorerPlace place = null;
            switch (t.ToLowerInvariant())
            {
                case "我的电脑": case "my computer": place = new ExplorerPlace(SpecialLocation.MyComputer); break;
                case "我的文档": case "my documents": place = new ExplorerPlace(SpecialLocation.MyDocuments); break;
                case "我的图片": case "my pictures": place = new ExplorerPlace(SpecialLocation.MyPictures); break;
                case "我的音乐": case "my music": place = new ExplorerPlace(SpecialLocation.MyMusic); break;
                case "桌面": case "desktop": place = new ExplorerPlace(SpecialLocation.Desktop); break;
                case "控制面板": case "control panel": place = new ExplorerPlace(SpecialLocation.ControlPanel); break;
                case "回收站": case "recycle bin": place = new ExplorerPlace(SpecialLocation.RecycleBin); break;
                case "网上邻居": case "my network places": place = new ExplorerPlace(SpecialLocation.NetworkPlaces); break;
            }
            if (place == null)
            {
                string expanded = Environment.ExpandEnvironmentVariables(t);
                if (Directory.Exists(expanded)) place = new ExplorerPlace(expanded);
                else if (File.Exists(expanded))
                {
                    addressBar.SetAddress(ExplorerData.GetAddress(currentPlace));
                    FileOps.OpenPathInXpShell(Core.Shell.GetDialogOwner(this), expanded);
                    return;
                }
            }
            if (place == null)
            {
                XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "Windows 找不到“" + t + "”。请检查拼写并重试。", "Windows 资源管理器");
                addressBar.SetAddress(ExplorerData.GetAddress(currentPlace));
                return;
            }
            NavigateTo(place, true);
        }

        private void OnToolbarAction(ExplorerToolbarAction action)
        {
            if (action == ExplorerToolbarAction.Back) GoBack();
            else if (action == ExplorerToolbarAction.Forward) GoForward();
            else if (action == ExplorerToolbarAction.Up) GoUp();
            else if (action == ExplorerToolbarAction.Search) Core.Shell.OpenSearch(ResolveSearchDirectory());
            else if (action == ExplorerToolbarAction.Folders) ToggleTaskPane();
            else if (action == ExplorerToolbarAction.View) ShowViewMenu(toolbar.PointToScreen(new Point(364, toolbar.Height - 4)));
        }

        // ------------------------------------------------------------------
        // Entry activation
        // ------------------------------------------------------------------
        private void OpenEntry(ExplorerEntry entry)
        {
            if (entry == null) return;
            if (entry.Action != null)
            {
                entry.Action(this);
                return;
            }
            if (entry.IsRecycle)
            {
                if (XpMessageBox.Show(Core.Shell.GetDialogOwner(this), "要将“" + entry.Name + "”还原到它的原始位置吗？", "回收站", XpMessageButtons.YesNo, XpMessageIcon.Question) == DialogResult.Yes)
                {
                    if (ExplorerData.RestoreRecycleEntry(Core.Shell.GetDialogOwner(this), entry)) LoadCurrent();
                }
                return;
            }
            if (entry.IsDirectory)
            {
                if (entry.IsDrive)
                {
                    try
                    {
                        DriveInfo di = entry.Tag as DriveInfo;
                        if (di != null && !di.IsReady)
                        {
                            XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "请将磁盘插入驱动器 " + entry.Name + "。", "Windows 资源管理器");
                            return;
                        }
                    }
                    catch { }
                }
                if (string.IsNullOrEmpty(entry.FullPath)) return;
                NavigateTo(new ExplorerPlace(entry.FullPath), true);
                return;
            }
            FileOps.OpenPathInXpShell(Core.Shell.GetDialogOwner(this), entry.FullPath);
        }

        private void OpenSelectedOrFocused()
        {
            List<ExplorerEntry> sel = fileView.GetSelectedEntries();
            if (sel.Count == 1) { OpenEntry(sel[0]); return; }
            ExplorerEntry f = fileView.GetFocusedEntry();
            if (f != null) OpenEntry(f);
        }

        private void OpenSelectedInNewWindow()
        {
            List<ExplorerEntry> sel = fileView.GetSelectedEntries();
            int opened = 0;
            foreach (ExplorerEntry e in sel)
            {
                if (e.IsRecycle || e.IsApplet) continue;
                if (e.IsDirectory && !string.IsNullOrEmpty(e.FullPath))
                {
                    Core.Shell.OpenExplorer(e.FullPath);
                    opened++;
                }
            }
            if (opened == 0) XpMessageBox.Info(Core.Shell.GetDialogOwner(this), "请选择一个文件夹，然后再试一次。", "Windows 资源管理器");
        }

        // ------------------------------------------------------------------
        // File operations
        // ------------------------------------------------------------------
        private IWin32Window Owner { get { return Core.Shell.GetDialogOwner(this); } }

        private void NewFolder()
        {
            string dir = ExplorerData.ResolveRealDirectory(currentPlace);
            if (string.IsNullOrEmpty(dir))
            {
                XpMessageBox.Info(Owner, "当前位置不支持创建文件夹。请在“我的文档”或磁盘文件夹中执行此操作。", "新建文件夹");
                return;
            }
            string name = XpInputBox.Show(Owner, "新建文件夹", "请输入新文件夹的名称：", "新建文件夹", IconKind.None);
            if (name == null) return;
            name = name.Trim();
            if (name.Length == 0) return;
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                XpMessageBox.Error(Owner, "文件夹名称不能包含下列任何字符：\r\n\\ / : * ? \" < > |", "新建文件夹");
                return;
            }
            string path = Path.Combine(dir, name);
            if (File.Exists(path) || Directory.Exists(path))
            {
                XpMessageBox.Error(Owner, "无法创建文件夹“" + name + "”：已存在同名的文件或文件夹。", "新建文件夹");
                return;
            }
            try
            {
                Directory.CreateDirectory(path);
                LoadCurrent();
                fileView.SelectPath(path);
            }
            catch (Exception ex)
            {
                XpMessageBox.Error(Owner, "无法创建文件夹：\r\n" + ex.Message, "新建文件夹");
            }
        }

        private void RenameSelected()
        {
            List<ExplorerEntry> sel = fileView.GetSelectedEntries();
            if (sel.Count != 1)
            {
                XpMessageBox.Info(Owner, sel.Count == 0 ? "请先选择要重命名的项目。" : "一次只能重命名一个项目。", "重命名");
                return;
            }
            ExplorerEntry entry = sel[0];
            if (!entry.CanRenameOrDelete)
            {
                XpMessageBox.Info(Owner, "无法重命名所选项目。它可能是磁盘、系统项目或位于回收站中。", "重命名");
                return;
            }
            string newName = XpInputBox.Show(Owner, "重命名", "请输入新名称：", entry.Name, IconKind.None);
            if (newName == null || newName.Trim().Length == 0 || newName.Trim() == entry.Name) return;
            newName = newName.Trim();
            if (FileOps.RenamePath(Owner, entry.FullPath, newName))
            {
                string target = Path.Combine(Path.GetDirectoryName(entry.FullPath), newName);
                LoadCurrent();
                fileView.SelectPath(target);
            }
        }

        private void DeleteSelected()
        {
            if (currentPlace != null && currentPlace.IsSpecial && currentPlace.Special == SpecialLocation.RecycleBin)
            {
                XpMessageBox.Info(Owner, "回收站中的项目无法通过此操作删除。\r\n如果要永久删除所有项目，请使用“清空回收站”。", "回收站");
                return;
            }
            List<ExplorerEntry> sel = fileView.GetSelectedEntries();
            List<string> paths = new List<string>();
            foreach (ExplorerEntry e in sel) if (e.CanRenameOrDelete) paths.Add(e.FullPath);
            if (paths.Count == 0)
            {
                XpMessageBox.Info(Owner, sel.Count == 0 ? "请先选择要删除的项目。" : "无法删除所选项目。它可能是磁盘或系统项目。", "删除");
                return;
            }
            if (FileOps.RecyclePaths(Owner, paths)) LoadCurrent();
        }

        private void CopySelection(bool cut)
        {
            List<ExplorerEntry> sel = fileView.GetSelectedEntries();
            List<string> paths = new List<string>();
            foreach (ExplorerEntry e in sel) if (e.CanRenameOrDelete) paths.Add(e.FullPath);
            if (paths.Count == 0)
            {
                XpMessageBox.Info(Owner, "请先选择要" + (cut ? "剪切" : "复制") + "的文件或文件夹。", cut ? "剪切" : "复制");
                return;
            }
            Core.Clipboard.Clear();
            Core.Clipboard.Paths.AddRange(paths);
            Core.Clipboard.Cut = cut;
            UpdateTaskPane();
        }

        private void PasteSelection()
        {
            string dir = ExplorerData.ResolveRealDirectory(currentPlace);
            if (string.IsNullOrEmpty(dir) || !Core.Clipboard.HasFiles) return;
            if (FileOps.Paste(Owner, dir, Core.Clipboard))
            {
                LoadCurrent();
            }
            else UpdateTaskPane();
        }

        private void SelectAllItems()
        {
            fileView.SelectAll();
        }

        // ------------------------------------------------------------------
        // Menus
        // ------------------------------------------------------------------
        private List<XpMenuItem> BuildFileMenu()
        {
            List<XpMenuItem> l = new List<XpMenuItem>();
            l.Add(XpMenuItem.Make("打开(O)", delegate { OpenSelectedOrFocused(); }));
            l.Add(XpMenuItem.Make("在新窗口中打开(N)", delegate { OpenSelectedInNewWindow(); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("新建文件夹(F)", IconKind.Folder, delegate { NewFolder(); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("复制(C)", IconKind.Copy, "Ctrl+C", delegate { CopySelection(false); }));
            l.Add(XpMenuItem.Make("剪切(T)", IconKind.Cut, "Ctrl+X", delegate { CopySelection(true); }));
            l.Add(XpMenuItem.Make("粘贴(P)", IconKind.Paste, "Ctrl+V", delegate { PasteSelection(); }).DisableIf(!Core.Clipboard.HasFiles));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("删除(D)", IconKind.Delete, "Delete", delegate { DeleteSelected(); }));
            l.Add(XpMenuItem.Make("重命名(M)", delegate { RenameSelected(); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("属性(R)", IconKind.Properties, delegate { ShowPropertiesForSelection(); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("关闭(C)", delegate { Close(); }));
            return l;
        }

        private List<XpMenuItem> BuildEditMenu()
        {
            List<XpMenuItem> l = new List<XpMenuItem>();
            l.Add(XpMenuItem.Make("撤消(U)", IconKind.Undo, "Ctrl+Z", delegate { }).Disable());
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("剪切(T)", IconKind.Cut, "Ctrl+X", delegate { CopySelection(true); }));
            l.Add(XpMenuItem.Make("复制(C)", IconKind.Copy, "Ctrl+C", delegate { CopySelection(false); }));
            l.Add(XpMenuItem.Make("粘贴(P)", IconKind.Paste, "Ctrl+V", delegate { PasteSelection(); }).DisableIf(!Core.Clipboard.HasFiles));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("全选(A)", "Ctrl+A", delegate { SelectAllItems(); }));
            return l;
        }

        private List<XpMenuItem> BuildViewMenu()
        {
            List<XpMenuItem> l = new List<XpMenuItem>();
            l.Add(XpMenuItem.Check("图标(I)", viewMode == FileListViewMode.Icons, delegate { SetViewMode(FileListViewMode.Icons); }));
            l.Add(XpMenuItem.Check("详细信息(D)", viewMode == FileListViewMode.Details, delegate { SetViewMode(FileListViewMode.Details); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("刷新(R)", IconKind.Undo, "F5", delegate { LoadCurrent(); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Check("状态栏(B)", statusBarVisible, delegate { statusBarVisible = !statusBarVisible; LayoutControls(); UpdateToolbarState(); }));
            l.Add(XpMenuItem.Check("任务窗格(K)", taskPaneVisible, delegate { ToggleTaskPane(); }));
            return l;
        }

        private List<XpMenuItem> BuildFavoritesMenu()
        {
            List<XpMenuItem> l = new List<XpMenuItem>();
            l.Add(XpMenuItem.Make("我的文档", IconKind.MyDocuments, delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyDocuments), true); }));
            l.Add(XpMenuItem.Make("我的图片", IconKind.MyPictures, delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyPictures), true); }));
            l.Add(XpMenuItem.Make("我的音乐", IconKind.MyMusic, delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyMusic), true); }));
            l.Add(XpMenuItem.Make("桌面", IconKind.Desktop, delegate { NavigateTo(new ExplorerPlace(SpecialLocation.Desktop), true); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("我的电脑", IconKind.Computer, delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyComputer), true); }));
            return l;
        }

        private List<XpMenuItem> BuildToolsMenu()
        {
            List<XpMenuItem> l = new List<XpMenuItem>();
            l.Add(XpMenuItem.Make("文件夹选项(O)...", IconKind.Folder, delegate
            {
                XpMessageBox.Info(Owner, "LunaShell XP 资源管理器\r\n\r\n• 双击项目可打开文件或进入文件夹\r\n• 按 F2 重命名，Delete 删除到回收站\r\n• Ctrl+C / Ctrl+X / Ctrl+V 复制、剪切和粘贴\r\n• 按 Alt+← 后退，Alt+→ 前进，Alt+↑ 向上\r\n• 按 Ctrl+L 可直接编辑地址栏", "文件夹选项");
            }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("映射网络驱动器(N)...", IconKind.NetworkDrive, delegate { XpMessageBox.Info(Owner, "网络驱动器由 Windows 11 管理。\r\n请在“网上邻居”中查看已经映射的驱动器。", "映射网络驱动器"); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("返回 Windows 11 桌面", IconKind.Logoff, delegate { Core.Shell.Deactivate(); }));
            return l;
        }

        private List<XpMenuItem> BuildHelpMenu()
        {
            List<XpMenuItem> l = new List<XpMenuItem>();
            l.Add(XpMenuItem.Make("帮助和支持中心(H)", IconKind.Help, "F1", delegate { Core.Shell.ShowHelp(Owner); }));
            l.Add(XpMenuItem.SeparatorItem());
            l.Add(XpMenuItem.Make("关于 Windows(W)", IconKind.WindowsFlag, delegate { Core.Shell.ShowAbout(Owner); }));
            return l;
        }

        private void ShowPropertiesForSelection()
        {
            List<ExplorerEntry> sel = fileView.GetSelectedEntries();
            if (sel.Count == 1 && sel[0].CanRenameOrDelete)
            {
                Core.Shell.ShowProperties(sel[0].FullPath, Owner);
                return;
            }
            if (sel.Count == 1 && sel[0].IsDrive)
            {
                Core.Shell.ShowProperties(sel[0].FullPath, Owner);
                return;
            }
            string real = ExplorerData.ResolveRealDirectory(currentPlace);
            if (!string.IsNullOrEmpty(real)) Core.Shell.ShowProperties(real, Owner);
            else XpMessageBox.Info(Owner, ExplorerData.GetDisplayName(currentPlace) + "\r\n\r\n这是一个虚拟位置，由 LunaShell XP 提供。", "属性");
        }

        private void ShowContextMenuForEntry(ExplorerEntry entry, Point screenPoint)
        {
            if (entry == null)
            {
                ShowBackgroundContextMenu(screenPoint);
                return;
            }
            List<XpMenuItem> list = new List<XpMenuItem>();
            XpMenuItem open = XpMenuItem.Make("打开(O)", delegate { OpenEntry(entry); });
            open.Bold = true; list.Add(open);
            if (entry.IsDirectory && !entry.IsRecycle)
                list.Add(XpMenuItem.Make("在新窗口中打开(N)", delegate { if (entry.IsDrive) Core.Shell.OpenExplorer(entry.FullPath); else Core.Shell.OpenExplorer(entry.FullPath); }));
            if (entry.Action == null && !entry.IsRecycle && (entry.IsDirectory || ShellIcons.IsTextExtension(Path.GetExtension(entry.FullPath))))
            {
                // nothing extra for folders; text files get a convenience item below
            }
            if (!entry.IsDirectory && entry.Action == null && ShellIcons.IsTextExtension(Path.GetExtension(entry.FullPath)))
                list.Add(XpMenuItem.Make("用记事本打开", IconKind.Notepad, delegate { Core.Shell.OpenNotepad(entry.FullPath); }));
            if (!entry.IsDirectory && entry.Action == null && ShellIcons.IsImageExtension(Path.GetExtension(entry.FullPath)))
                list.Add(XpMenuItem.Make("用图片查看器打开", IconKind.ImageFile, delegate { Core.Shell.OpenImageViewer(entry.FullPath); }));
            list.Add(XpMenuItem.SeparatorItem());
            if (entry.IsRecycle)
            {
                list.Add(XpMenuItem.Make("还原(E)", IconKind.Undo, delegate
                {
                    if (ExplorerData.RestoreRecycleEntry(Owner, entry)) LoadCurrent();
                }));
            }
            else if (entry.CanRenameOrDelete)
            {
                list.Add(XpMenuItem.Make("复制(C)", IconKind.Copy, delegate { CopySelection(false); }));
                list.Add(XpMenuItem.Make("剪切(T)", IconKind.Cut, delegate { CopySelection(true); }));
                if (ExplorerData.ResolveRealDirectory(currentPlace) != null)
                    list.Add(XpMenuItem.Make("粘贴(P)", IconKind.Paste, delegate { PasteSelection(); }).DisableIf(!Core.Clipboard.HasFiles));
                list.Add(XpMenuItem.SeparatorItem());
                list.Add(XpMenuItem.Make("删除(D)", IconKind.Delete, delegate { DeleteSelected(); }));
                list.Add(XpMenuItem.Make("重命名(M)", delegate { RenameSelected(); }));
            }
            if (entry.CanRenameOrDelete || entry.IsDrive)
            {
                list.Add(XpMenuItem.SeparatorItem());
                list.Add(XpMenuItem.Make("属性(R)", IconKind.Properties, delegate
                {
                    if (entry.IsDrive) Core.Shell.ShowProperties(entry.FullPath, Owner);
                    else Core.Shell.ShowProperties(entry.FullPath, Owner);
                }));
            }
            XpMenu.ShowAt(screenPoint, list);
        }

        private void ShowBackgroundContextMenu(Point screenPoint)
        {
            List<XpMenuItem> list = new List<XpMenuItem>();
            list.Add(XpMenuItem.Check("图标(I)", viewMode == FileListViewMode.Icons, delegate { SetViewMode(FileListViewMode.Icons); }));
            list.Add(XpMenuItem.Check("详细信息(D)", viewMode == FileListViewMode.Details, delegate { SetViewMode(FileListViewMode.Details); }));
            list.Add(XpMenuItem.Make("刷新(E)", IconKind.Undo, delegate { LoadCurrent(); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("粘贴(P)", IconKind.Paste, delegate { PasteSelection(); }).DisableIf(!Core.Clipboard.HasFiles || ExplorerData.ResolveRealDirectory(currentPlace) == null));
            list.Add(XpMenuItem.Make("新建文件夹(W)", IconKind.Folder, delegate { NewFolder(); }).DisableIf(ExplorerData.ResolveRealDirectory(currentPlace) == null));
            list.Add(XpMenuItem.Make("全选(A)", "Ctrl+A", delegate { SelectAllItems(); }));
            list.Add(XpMenuItem.SeparatorItem());
            list.Add(XpMenuItem.Make("属性(R)", IconKind.Properties, delegate { ShowPropertiesForSelection(); }));
            XpMenu.ShowAt(screenPoint, list);
        }

        // ------------------------------------------------------------------
        // Task pane and status bar
        // ------------------------------------------------------------------
        private void UpdateTaskPane()
        {
            if (taskPane == null || fileView == null) return;
            List<ExplorerEntry> sel = fileView.GetSelectedEntries();
            List<TaskCard> cards = new List<TaskCard>();
            IWin32Window owner = Owner;
            SpecialLocation special = currentPlace.Special;

            if (special == SpecialLocation.MyComputer)
            {
                TaskCard c = new TaskCard(); c.Title = "系统任务";
                c.Links.Add(new TaskLink("查看系统信息", delegate { Core.Shell.ShowSystemProperties(Owner); }));
                c.Links.Add(new TaskLink("添加或删除程序", delegate { Core.Shell.ShowXpNotice("添加或删除程序", "XP 接管模式已屏蔽 Windows 11 的“应用和功能”设置。\r\n\r\n安装、卸载程序和管理 Windows 功能需要返回 Windows 11 后操作。按 Ctrl+Alt+Q 可立即返回。", Owner); }));
                c.Links.Add(new TaskLink("更改一个设置", delegate { Core.Shell.OpenExplorerSpecial(SpecialLocation.ControlPanel); }));
                cards.Add(c);
                TaskCard other = new TaskCard(); other.Title = "其他位置";
                other.Links.Add(new TaskLink("我的文档", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyDocuments), true); }));
                string publicDocs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments));
                other.Links.Add(new TaskLink("共享文档", delegate { if (Directory.Exists(publicDocs)) Core.Shell.OpenExplorer(publicDocs); }));
                other.Links.Add(new TaskLink("我的电脑", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyComputer), true); }));
                other.Links.Add(new TaskLink("网上邻居", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.NetworkPlaces), true); }));
                cards.Add(other);
                TaskCard details = new TaskCard(); details.Title = "详细信息"; details.IsDetails = true;
                if (sel.Count == 1 && sel[0].IsDrive)
                {
                    ExplorerEntry e = sel[0]; details.DetailsTitle = e.Name;
                    details.DetailsLines.Add("类型: " + e.TypeName);
                    DriveInfo di = e.Tag as DriveInfo;
                    try
                    {
                        if (di != null && di.IsReady)
                        {
                            details.DetailsLines.Add("文件系统: " + di.DriveFormat);
                            details.DetailsLines.Add("总大小: " + FileOps.FormatSize(di.TotalSize));
                            details.DetailsLines.Add("可用空间: " + FileOps.FormatSize(di.AvailableFreeSpace));
                        }
                        else details.DetailsLines.Add("请将磁盘插入此驱动器。");
                    }
                    catch { details.DetailsLines.Add("无法读取驱动器信息。"); }
                }
                else
                {
                    details.DetailsTitle = "我的电脑";
                    int driveCount = 0;
                    foreach (ExplorerEntry en in entries) if (en.IsDrive) driveCount++;
                    details.DetailsLines.Add(driveCount.ToString() + " 个驱动器");
                    details.DetailsLines.Add("-");
                    details.DetailsLines.Add("双击驱动器可查看其中的文件和文件夹。");
                }
                cards.Add(details);
            }
            else if (special == SpecialLocation.ControlPanel)
            {
                TaskCard c = new TaskCard(); c.Title = "控制面板";
                c.Links.Add(new TaskLink("切换到经典视图", delegate { XpMessageBox.Info(Owner, "LunaShell XP 控制面板始终使用经典视图。\r\n双击“显示”、“系统”或“日期和时间”等图标可打开对应的 XP 风格设置窗口。", "控制面板"); }));
                c.Links.Add(new TaskLink("更改桌面背景", delegate { Core.Shell.ShowDisplayProperties(Owner); }));
                cards.Add(c);
                TaskCard other = new TaskCard(); other.Title = "其它位置";
                other.Links.Add(new TaskLink("我的电脑", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyComputer), true); }));
                other.Links.Add(new TaskLink("我的文档", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyDocuments), true); }));
                cards.Add(other);
                TaskCard see = new TaskCard(); see.Title = "请参阅";
                see.Links.Add(new TaskLink("帮助和支持", delegate { Core.Shell.ShowHelp(Owner); }));
                see.Links.Add(new TaskLink("Windows Update", delegate { Core.Shell.ShowSecurityCenter(Owner); }));
                cards.Add(see);
                TaskCard details = new TaskCard(); details.Title = "详细信息"; details.IsDetails = true;
                details.DetailsTitle = sel.Count == 1 ? sel[0].Name : "控制面板";
                if (sel.Count == 1) details.DetailsLines.Add(Convert.ToString(sel[0].Tag));
                else details.DetailsLines.Add("控制面板包含用于自定义计算机外观和设置的实用程序。");
                cards.Add(details);
            }
            else if (special == SpecialLocation.RecycleBin)
            {
                TaskCard c = new TaskCard(); c.Title = "回收站任务";
                c.Links.Add(new TaskLink("清空回收站", delegate { if (ExplorerData.ClearRecycleBin(Owner)) LoadCurrent(); }));
                c.Links.Add(new TaskLink("还原所有项目", delegate { XpMessageBox.Info(Owner, "请选择要还原的项目，然后右键单击并选择“还原”。", "回收站"); }));
                cards.Add(c);
                TaskCard other = new TaskCard(); other.Title = "其它位置";
                other.Links.Add(new TaskLink("桌面", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.Desktop), true); }));
                other.Links.Add(new TaskLink("我的电脑", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyComputer), true); }));
                cards.Add(other);
                TaskCard details = new TaskCard(); details.Title = "详细信息"; details.IsDetails = true;
                details.DetailsTitle = sel.Count == 1 ? sel[0].Name : "回收站";
                if (sel.Count == 1) { details.DetailsLines.Add("原位置: 回收站"); details.DetailsLines.Add("大小: " + (sel[0].Size >= 0 ? FileOps.FormatSize(sel[0].Size) : "未知")); }
                else details.DetailsLines.Add(entries.Count.ToString() + " 个项目" + (entries.Count > 0 ? "\r\n双击项目可将其还原。" : "\r\n回收站是空的。"));
                cards.Add(details);
            }
            else if (special == SpecialLocation.NetworkPlaces)
            {
                TaskCard c = new TaskCard(); c.Title = "网络任务";
                c.Links.Add(new TaskLink("查看网络连接", delegate { Core.Shell.ShowXpNotice("网络连接", "XP 接管模式已屏蔽 Windows 11 的网络连接设置。\r\n\r\n网络适配器和连接仍由 Windows 11 管理；按 Ctrl+Alt+Q 返回 Windows 11 后可查看或修改。", Owner); }));
                c.Links.Add(new TaskLink("设置家庭或小型办公网络", delegate { XpMessageBox.Info(Owner, "LunaShell XP 会显示已经映射的网络驱动器。\r\n要添加或修改网络位置，请使用 Windows 11 的“网络连接”。", "网络设置"); }));
                cards.Add(c);
                TaskCard other = new TaskCard(); other.Title = "其它位置";
                other.Links.Add(new TaskLink("我的电脑", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyComputer), true); }));
                other.Links.Add(new TaskLink("我的文档", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyDocuments), true); }));
                cards.Add(other);
                TaskCard details = new TaskCard(); details.Title = "详细信息"; details.IsDetails = true;
                details.DetailsTitle = "网上邻居";
                details.DetailsLines.Add(entries.Count == 0 ? "当前没有已映射的网络驱动器。\r\n\r\n请使用 Windows 11 映射网络驱动器，然后按 F5 刷新。" : entries.Count.ToString() + " 个网络驱动器");
                cards.Add(details);
            }
            else
            {
                string realDir = ExplorerData.ResolveRealDirectory(currentPlace);
                TaskCard c = new TaskCard(); c.Title = "文件和文件夹任务";
                c.Links.Add(new TaskLink("创建一个新文件夹", delegate { NewFolder(); }));
                c.Links.Add(new TaskLink("重命名所选项目", delegate { RenameSelected(); }));
                c.Links.Add(new TaskLink("将所选项目复制到文件夹...", delegate { CopySelection(false); }));
                if (Core.Clipboard.HasFiles && realDir != null) c.Links.Add(new TaskLink("粘贴", delegate { PasteSelection(); }));
                c.Links.Add(new TaskLink("删除所选项目", delegate { DeleteSelected(); }));
                cards.Add(c);

                TaskCard other = new TaskCard(); other.Title = "其他位置";
                other.Links.Add(new TaskLink("我的文档", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyDocuments), true); }));
                other.Links.Add(new TaskLink("我的图片", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyPictures), true); }));
                other.Links.Add(new TaskLink("我的电脑", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.MyComputer), true); }));
                if (currentPlace.Special == SpecialLocation.None || realDir != null)
                    other.Links.Add(new TaskLink("桌面", delegate { NavigateTo(new ExplorerPlace(SpecialLocation.Desktop), true); }));
                cards.Add(other);

                TaskCard details = new TaskCard(); details.Title = "详细信息"; details.IsDetails = true;
                if (sel.Count == 1)
                {
                    ExplorerEntry e = sel[0];
                    details.DetailsTitle = e.Name;
                    details.DetailsLines.Add("类型: " + e.TypeName);
                    if (e.IsDirectory) details.DetailsLines.Add("大小: 未知");
                    else details.DetailsLines.Add("大小: " + (e.Size >= 0 ? FileOps.FormatSize(e.Size) : "未知"));
                    if (e.Modified > DateTime.MinValue.AddYears(1)) details.DetailsLines.Add("修改日期: " + e.Modified.ToString("yyyy/M/d HH:mm"));
                }
                else if (sel.Count > 1)
                {
                    details.DetailsTitle = "选中 " + sel.Count.ToString() + " 个项目";
                    long total = 0;
                    foreach (ExplorerEntry e in sel) if (!e.IsDirectory && e.Size > 0) total += e.Size;
                    details.DetailsLines.Add("总大小: " + (total > 0 ? FileOps.FormatSize(total) : "未知"));
                }
                else
                {
                    details.DetailsTitle = ExplorerData.GetDisplayName(currentPlace);
                    details.DetailsLines.Add("文件夹");
                    details.DetailsLines.Add(entries.Count.ToString() + " 个项目");
                    details.DetailsLines.Add("-");
                    details.DetailsLines.Add("选择文件或文件夹可查看详细信息。");
                }
                cards.Add(details);
            }
            taskPane.SetCards(cards);
        }

        private void UpdateStatus()
        {
            if (statusBar == null || fileView == null) return;
            List<ExplorerEntry> sel = fileView.GetSelectedEntries();
            string left;
            if (sel.Count == 0) left = entries.Count.ToString() + " 个对象";
            else
            {
                left = "选中 " + sel.Count.ToString() + " 个项目";
                long total = 0;
                foreach (ExplorerEntry e in sel) if (!e.IsDirectory && e.Size > 0) total += e.Size;
                if (total > 0) left += "    " + FileOps.FormatSize(total);
            }
            string right = currentPlace != null ? ExplorerData.GetDisplayName(currentPlace) : string.Empty;
            statusBar.SetText(left, right);
        }

        // ------------------------------------------------------------------
        // Keyboard shortcuts
        // ------------------------------------------------------------------
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (addressBar != null && addressBar.ContainsInputFocus)
                return base.ProcessCmdKey(ref msg, keyData);
            if (keyData == Keys.F5) { LoadCurrent(); return true; }
            if (keyData == Keys.Back) { GoBack(); return true; }
            if (keyData == Keys.Delete) { DeleteSelected(); return true; }
            if (keyData == Keys.F2) { RenameSelected(); return true; }
            if (keyData == Keys.F1) { Core.Shell.ShowHelp(Owner); return true; }
            if (keyData == (Keys.Control | Keys.C)) { CopySelection(false); return true; }
            if (keyData == (Keys.Control | Keys.X)) { CopySelection(true); return true; }
            if (keyData == (Keys.Control | Keys.V)) { PasteSelection(); return true; }
            if (keyData == (Keys.Control | Keys.A)) { fileView.SelectAll(); return true; }
            if (keyData == (Keys.Control | Keys.L) || keyData == (Keys.Control | Keys.D)) { addressBar.FocusAddress(); return true; }
            if (keyData == (Keys.Alt | Keys.Left)) { GoBack(); return true; }
            if (keyData == (Keys.Alt | Keys.Right)) { GoForward(); return true; }
            if (keyData == (Keys.Alt | Keys.Up)) { GoUp(); return true; }
            if (keyData == (Keys.Control | Keys.N)) { Core.Shell.OpenExplorer(ExplorerData.ResolveRealDirectory(currentPlace) ?? ""); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
