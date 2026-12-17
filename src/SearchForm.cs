using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace LunaShell
{
    internal class XpSearchForm : XpWindowForm
    {
        private string searchRoot = string.Empty;
        private XpTextBox fileBox;
        private XpTextBox containsBox;
        private FolderDropButton folderButton;
        private XpButton searchButton;
        private XpButton clearButton;
        private FileListView resultList;
        private BackgroundWorker worker;
        private bool searching;
        private int lastCount;
        private bool lastHadSearch;
        private bool lastCancelled;

        public XpSearchForm(string folder)
        {
            IsDialogWindow = false;
            WindowIconKind = IconKind.Search;
            CanResize = true; CanMaximize = true; CanMinimize = true;
            MinimumSize = new Size(660, 440);
            ClientSize = new Size(850, 590);
            Body.BackColor = Theme.WindowBg;
            string start = folder;
            if (!string.IsNullOrEmpty(start) && File.Exists(start)) start = Path.GetDirectoryName(start);
            if (string.IsNullOrEmpty(start) || !Directory.Exists(start)) start = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(start) || !Directory.Exists(start)) start = Path.GetPathRoot(Environment.SystemDirectory);
            searchRoot = start;
            BuildUi();
            LayoutControls();
            Body.Resize += delegate { LayoutControls(); };
        }

        private void BuildUi()
        {
            fileBox = new XpTextBox();
            fileBox.Location = new Point(18, 91);
            fileBox.Size = new Size(196, 23);
            fileBox.Font = Theme.CloneFont(Theme.FontUi); fileBox.Input.Font = Theme.CloneFont(Theme.FontUi);
            fileBox.Input.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; ToggleSearch(); } };
            Body.Controls.Add(fileBox);

            containsBox = new XpTextBox();
            containsBox.Location = new Point(18, 141);
            containsBox.Size = new Size(196, 23);
            containsBox.Font = Theme.CloneFont(Theme.FontUi); containsBox.Input.Font = Theme.CloneFont(Theme.FontUi);
            containsBox.Input.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; ToggleSearch(); } };
            Body.Controls.Add(containsBox);

            folderButton = new FolderDropButton();
            folderButton.Location = new Point(18, 191);
            folderButton.Size = new Size(196, 24);
            folderButton.DisplayText = searchRoot;
            folderButton.BackColor = Color.White;
            folderButton.DropClicked += ShowFolderMenu;
            Body.Controls.Add(folderButton);

            searchButton = new XpButton();
            searchButton.Text = "搜索";
            searchButton.Size = new Size(90, 24);
            searchButton.Location = new Point(18, 229);
            searchButton.BackColor = Color.White;
            searchButton.Click += delegate { ToggleSearch(); };
            Body.Controls.Add(searchButton);

            clearButton = new XpButton();
            clearButton.Text = "清除";
            clearButton.Size = new Size(90, 24);
            clearButton.Location = new Point(116, 229);
            clearButton.BackColor = Color.White;
            clearButton.Click += delegate { ClearSearch(); };
            Body.Controls.Add(clearButton);

            resultList = new FileListView();
            resultList.SetView(FileListViewMode.Details);
            resultList.Location = new Point(238, 66);
            resultList.OpenRequested += delegate(ExplorerEntry entry)
            {
                if (entry == null) return;
                if (entry.IsDirectory) Core.Shell.OpenExplorer(entry.FullPath);
                else FileOps.OpenPathInXpShell(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), entry.FullPath);
            };
            resultList.ContextRequested += delegate(ExplorerEntry entry, Point screen)
            {
                if (entry == null) return;
                List<XpMenuItem> l = new List<XpMenuItem>();
                l.Add(XpMenuItem.Make("打开(O)", delegate
                {
                    if (entry.IsDirectory) Core.Shell.OpenExplorer(entry.FullPath);
                    else FileOps.OpenPathInXpShell(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), entry.FullPath);
                }));
                l.Add(XpMenuItem.Make("打开所在文件夹(F)", IconKind.Folder, delegate
                {
                    string dir = entry.IsDirectory ? entry.FullPath : Path.GetDirectoryName(entry.FullPath);
                    if (Directory.Exists(dir)) Core.Shell.OpenExplorer(dir);
                }));
                l.Add(XpMenuItem.SeparatorItem());
                l.Add(XpMenuItem.Make("属性(R)", IconKind.Properties, delegate { Core.Shell.ShowProperties(entry.FullPath, Core.Shell.GetDialogOwner(Core.Shell.Taskbar)); }));
                XpMenu.ShowAt(screen, l);
            };
            Body.Controls.Add(resultList);

            worker = new BackgroundWorker();
            worker.WorkerSupportsCancellation = true;
            worker.DoWork += DoSearch;
            worker.RunWorkerCompleted += SearchCompleted;

            Body.Paint += delegate(object s, PaintEventArgs e) { PaintSearch(e.Graphics); };
        }

        private void LayoutControls()
        {
            int w = Body.ClientSize.Width, h = Body.ClientSize.Height;
            if (resultList != null) resultList.SetBounds(238, 66, Math.Max(100, w - 246), Math.Max(80, h - 66 - 26));
            Body.Invalidate();
        }

        private void ShowFolderMenu()
        {
            List<XpMenuItem> items = new List<XpMenuItem>();
            items.Add(XpMenuItem.Make("我的文档", IconKind.MyDocuments, delegate { SetSearchRoot(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)); }));
            items.Add(XpMenuItem.Make("桌面", IconKind.Desktop, delegate { SetSearchRoot(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)); }));
            items.Add(XpMenuItem.Make("我的图片", IconKind.MyPictures, delegate { SetSearchRoot(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)); }));
            items.Add(XpMenuItem.Make("我的音乐", IconKind.MyMusic, delegate { SetSearchRoot(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)); }));
            items.Add(XpMenuItem.SeparatorItem());
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                try
                {
                    if (!d.IsReady) continue;
                    if (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable && d.DriveType != DriveType.Network) continue;
                    string root = d.Name;
                    string label = string.IsNullOrEmpty(d.VolumeLabel) ? ExplorerData.DriveTypeName(d.DriveType) : d.VolumeLabel;
                    items.Add(XpMenuItem.Make(label + " (" + root.TrimEnd('\\') + ")", IconKind.Drive, delegate { SetSearchRoot(root); }));
                }
                catch { }
            }
            Point screen = folderButton.PointToScreen(new Point(0, folderButton.Height));
            XpMenu.ShowAt(screen, items);
        }

        private void SetSearchRoot(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
            searchRoot = dir;
            folderButton.DisplayText = dir;
        }

        private void ToggleSearch()
        {
            if (searching)
            {
                worker.CancelAsync();
                searchButton.Enabled = false;
                searchButton.Text = "正在停止...";
                return;
            }
            StartSearch();
        }

        private void ClearSearch()
        {
            if (searching) worker.CancelAsync();
            fileBox.Text = string.Empty;
            containsBox.Text = string.Empty;
            lastCount = 0; lastHadSearch = false; lastCancelled = false;
            resultList.SetEntries(new List<ExplorerEntry>());
            Body.Invalidate();
        }

        private void StartSearch()
        {
            if (searching) return;
            if (!Directory.Exists(searchRoot))
            {
                XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "找不到要搜索的文件夹：\r\n" + searchRoot, "搜索助理");
                return;
            }
            string nameFilter = (fileBox.Text ?? string.Empty).Trim();
            string textFilter = (containsBox.Text ?? string.Empty).Trim();
            if (nameFilter.Length == 0 && textFilter.Length == 0)
            {
                XpMessageBox.Info(Core.Shell.GetDialogOwner(this), "请输入全部或部分文件名，或者输入要在文件中查找的字或词组。", "搜索助理");
                return;
            }
            searching = true;
            lastHadSearch = true; lastCancelled = false; lastCount = 0;
            searchButton.Text = "停止";
            resultList.SetEntries(new List<ExplorerEntry>());
            Body.Invalidate();
            worker.RunWorkerAsync(new string[] { searchRoot, nameFilter, textFilter });
        }

        private static bool IsTextSearchCandidate(string ext)
        {
            ext = (ext ?? string.Empty).ToLowerInvariant();
            return ext == ".txt" || ext == ".ini" || ext == ".log" || ext == ".md" || ext == ".csv" || ext == ".xml" || ext == ".json" || ext == ".html" || ext == ".htm" || ext == ".css" || ext == ".js" || ext == ".cs" || ext == ".ps1" || ext == ".bat" || ext == ".cmd" || ext == ".cfg" || ext == ".conf" || ext == ".yaml" || ext == ".yml";
        }

        private void DoSearch(object sender, DoWorkEventArgs e)
        {
            string[] args = (string[])e.Argument;
            string root = args[0], nameFilter = args[1], textFilter = args[2];
            List<ExplorerEntry> results = new List<ExplorerEntry>();
            Stack<string> dirs = new Stack<string>();
            dirs.Push(root);
            int visitedDirs = 0;
            while (dirs.Count > 0 && results.Count < 300)
            {
                if (worker.CancellationPending) { e.Cancel = true; e.Result = results; return; }
                string dir = dirs.Pop();
                visitedDirs++;
                if (visitedDirs > 8000) break;
                string[] subDirs;
                string[] files;
                try { subDirs = Directory.GetDirectories(dir); } catch { subDirs = new string[0]; }
                try { files = Directory.GetFiles(dir); } catch { files = new string[0]; }
                foreach (string sub in subDirs)
                {
                    if (worker.CancellationPending) { e.Cancel = true; e.Result = results; return; }
                    dirs.Push(sub);
                    if (nameFilter.Length == 0) continue;
                    string nm = Path.GetFileName(sub);
                    if (nm.IndexOf(nameFilter, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                    try
                    {
                        DirectoryInfo di = new DirectoryInfo(sub);
                        if ((di.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                        ExplorerEntry ent = new ExplorerEntry();
                        ent.Name = di.Name; ent.FullPath = di.FullName; ent.IsDirectory = true; ent.OverrideIcon = IconKind.Folder; ent.TypeName = "文件夹"; ent.Modified = di.LastWriteTime;
                        results.Add(ent);
                        if (results.Count >= 300) break;
                    }
                    catch { }
                }
                if (results.Count >= 300) break;
                foreach (string file in files)
                {
                    if (results.Count >= 300) break;
                    if (worker.CancellationPending) { e.Cancel = true; e.Result = results; return; }
                    try
                    {
                        FileInfo fi = new FileInfo(file);
                        if ((fi.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                        if (nameFilter.Length > 0 && fi.Name.IndexOf(nameFilter, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                        if (textFilter.Length > 0)
                        {
                            if (!IsTextSearchCandidate(fi.Extension) || fi.Length > 2 * 1024 * 1024) continue;
                            string content;
                            try { content = FileOps.ReadTextFileSmart(fi.FullName); } catch { continue; }
                            if (content.IndexOf(textFilter, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                        }
                        ExplorerEntry ent = new ExplorerEntry();
                        ent.Name = fi.Name; ent.FullPath = fi.FullName; ent.TypeName = FileOps.GetTypeName(fi.FullName, false, false); ent.Size = fi.Length; ent.Modified = fi.LastWriteTime;
                        ent.IsShortcut = fi.Extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase) || fi.Extension.Equals(".url", StringComparison.OrdinalIgnoreCase);
                        results.Add(ent);
                    }
                    catch { }
                }
            }
            results.Sort(delegate(ExplorerEntry a, ExplorerEntry b) { return FileOps.Natural.Compare(a.FullPath, b.FullPath); });
            e.Result = results;
        }

        private void SearchCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            searching = false;
            searchButton.Enabled = true;
            searchButton.Text = "搜索";
            if (e.Error != null)
            {
                lastCount = 0; lastCancelled = false;
                XpMessageBox.Error(Core.Shell.GetDialogOwner(this), "搜索时出错：\r\n" + e.Error.Message, "搜索助理");
                Body.Invalidate();
                return;
            }
            if (e.Cancelled)
            {
                lastCount = 0; lastCancelled = true;
                resultList.SetEntries(new List<ExplorerEntry>());
                Body.Invalidate();
                return;
            }
            List<ExplorerEntry> results = e.Result as List<ExplorerEntry>;
            if (results == null) results = new List<ExplorerEntry>();
            lastCount = results.Count;
            lastCancelled = false;
            resultList.SetEntries(results);
            Body.Invalidate();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { if (worker != null && worker.WorkerSupportsCancellation && worker.IsBusy) worker.CancelAsync(); } catch { }
            base.OnFormClosed(e);
        }

        private void PaintSearch(Graphics g)
        {
            Theme.ConfigureGraphics(g);
            int w = Body.Width, h = Body.Height;
            g.Clear(Theme.WindowBg);
            // left gradient pane
            using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(0, 0, 230, h + 1), Color.FromArgb(96, 143, 226), Color.FromArgb(215, 231, 252), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { Color.FromArgb(86, 135, 221), Color.FromArgb(136, 175, 237), Color.FromArgb(218, 233, 252) };
                cb.Positions = new float[] { 0f, 0.34f, 1f };
                lb.InterpolationColors = cb;
                g.FillRectangle(lb, 0, 0, 230, h);
            }
            using (Pen rsep = new Pen(Color.FromArgb(113, 148, 205))) g.DrawLine(rsep, 230, 0, 230, h);
            DialogPaint.Text(g, "搜索助理", Theme.FontBigTitle, Color.White, 16, 11, 200, 26, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "查找文件或文件夹", Theme.FontUi, Color.FromArgb(230, 238, 249, 255), 17, 34, 200, 16, StringAlignment.Near, StringAlignment.Center);
            // white card
            Rectangle card = new Rectangle(10, 54, 212, h - 112);
            using (GraphicsPath cp = Theme.RoundRect(new RectangleF(card.X, card.Y, card.Width, card.Height), 5f))
            {
                using (LinearGradientBrush cb = new LinearGradientBrush(new Rectangle(card.X, card.Y, card.Width, card.Height + 1), Color.FromArgb(255, 255, 255), Color.FromArgb(246, 250, 255), LinearGradientMode.Vertical)) g.FillPath(cb, cp);
                using (Pen pen = new Pen(Color.FromArgb(186, 205, 234))) g.DrawPath(pen, cp);
            }
            DialogPaint.Text(g, "全部或部分文件名:", Theme.FontUi, Theme.ControlText, 18, 69, 196, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "文件中的一个字或词组:", Theme.FontUi, Theme.ControlText, 18, 119, 196, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Text(g, "在这里寻找:", Theme.FontUi, Theme.ControlText, 18, 169, 196, 20, StringAlignment.Near, StringAlignment.Center);
            DialogPaint.Wrap(g, searching ? "正在搜索，请稍候……\r\n单击“停止”可取消搜索。" : "输入文件名或文件中的文字，选择搜索位置，然后单击“搜索”。\r\n\r\n将搜索所选文件夹及其所有子文件夹，最多显示 300 个结果。", Theme.FontSmall, Color.FromArgb(81, 94, 117), 18, 266, 194, 96);
            DialogPaint.Text(g, "提示：在结果中双击可直接打开文件。", Theme.FontSmall, Color.FromArgb(110, 121, 141), 18, 366, 194, 38, StringAlignment.Near, StringAlignment.Near);
            // right header
            using (LinearGradientBrush hb = new LinearGradientBrush(new Rectangle(230, 0, w - 230, 57), Color.FromArgb(13, 79, 205), Color.FromArgb(9, 66, 186), LinearGradientMode.Horizontal))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { Color.FromArgb(10, 71, 193), Color.FromArgb(35, 124, 240), Color.FromArgb(8, 73, 201) };
                cb.Positions = new float[] { 0f, 0.5f, 1f };
                hb.InterpolationColors = cb;
                g.FillRectangle(hb, 230, 0, w - 230, 56);
            }
            using (LinearGradientBrush hg = new LinearGradientBrush(new Rectangle(230, 0, w - 230, 26), Color.FromArgb(90, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical)) g.FillRectangle(hg, 230, 0, w - 230, 26);
            using (Pen bottom = new Pen(Color.FromArgb(50, 95, 170))) g.DrawLine(bottom, 230, 56, w, 56);
            DialogPaint.Text(g, "搜索结果", Theme.FontBigTitle, Color.White, 248, 7, w - 268, 28, StringAlignment.Near, StringAlignment.Center);
            string sub;
            if (searching) sub = "正在搜索“" + searchRoot + "”……";
            else if (!lastHadSearch) sub = "输入搜索条件，然后单击“搜索”。";
            else if (lastCancelled) sub = "搜索已停止。已找到 " + lastCount.ToString() + " 个对象。";
            else if (lastCount == 0) sub = "没有找到匹配的文件或文件夹。请尝试其他搜索条件。";
            else sub = "在“" + searchRoot + "”中找到 " + lastCount.ToString() + " 个对象。";
            DialogPaint.Text(g, sub, Theme.FontUi, Color.FromArgb(232, 238, 248, 255), 249, 32, w - 268, 18, StringAlignment.Near, StringAlignment.Center);
            // border around list
            Rectangle lr = new Rectangle(resultList.Left - 1, resultList.Top - 1, resultList.Width + 2, resultList.Height + 2);
            using (Pen p = new Pen(Color.FromArgb(127, 154, 184))) g.DrawRectangle(p, lr);
            // footer
            Rectangle footer = new Rectangle(0, h - 24, w, 24);
            Theme.FillVGrad(g, footer, Color.FromArgb(245, 243, 236), Color.FromArgb(227, 224, 211));
            using (Pen ft = new Pen(Color.FromArgb(186, 182, 168))) g.DrawLine(ft, 0, footer.Y, w, footer.Y);
            string foot = searching ? "正在搜索……" : (!lastHadSearch ? "就绪" : (lastCancelled ? "搜索已停止" : (lastCount == 0 ? "未找到匹配项" : "找到 " + lastCount.ToString() + " 个文件或文件夹")));
            DialogPaint.Text(g, foot, Theme.FontUi, Theme.ControlText, 12, footer.Y, w - 24, footer.Height, StringAlignment.Near, StringAlignment.Center);
        }
    }
}
