using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace LunaShell
{
    internal enum SpecialLocation { None, MyComputer, MyDocuments, MyPictures, MyMusic, Desktop, ControlPanel, RecycleBin, NetworkPlaces }

    internal class ExplorerPlace
    {
        public SpecialLocation Special;
        public string Path;

        public ExplorerPlace(SpecialLocation special) { Special = special; Path = string.Empty; }
        public ExplorerPlace(string path) { Special = SpecialLocation.None; Path = path; }

        public bool IsSpecial { get { return Special != SpecialLocation.None; } }
    }

    internal class ExplorerEntry
    {
        public string Name = string.Empty;
        public string FullPath = string.Empty;
        public string TypeName = string.Empty;
        public long Size = -1;
        public DateTime Modified = DateTime.MinValue;
        public bool IsDirectory;
        public bool IsDrive;
        public bool IsApplet;
        public bool IsRecycle;
        public bool IsShortcut;
        public bool IsHidden;
        public string GroupName = string.Empty;
        public IconKind OverrideIcon = IconKind.None;
        public Action<XpExplorerForm> Action;
        public object Tag;

        public bool CanRenameOrDelete
        {
            get { return !IsDrive && !IsApplet && !IsRecycle && !string.IsNullOrEmpty(FullPath) && (File.Exists(FullPath) || Directory.Exists(FullPath)); }
        }
    }

    internal static class ExplorerData
    {
        public static string GetDisplayName(ExplorerPlace place)
        {
            if (place == null) return string.Empty;
            switch (place.Special)
            {
                case SpecialLocation.MyComputer: return "我的电脑";
                case SpecialLocation.MyDocuments: return "我的文档";
                case SpecialLocation.MyPictures: return "我的图片";
                case SpecialLocation.MyMusic: return "我的音乐";
                case SpecialLocation.Desktop: return "桌面";
                case SpecialLocation.ControlPanel: return "控制面板";
                case SpecialLocation.RecycleBin: return "回收站";
                case SpecialLocation.NetworkPlaces: return "网上邻居";
            }
            if (string.IsNullOrEmpty(place.Path)) return "我的电脑";
            string trimmed = place.Path.TrimEnd('\\');
            if (trimmed.Length == 2 && trimmed[1] == ':')
            {
                string label = string.Empty;
                try { label = new DriveInfo(trimmed).VolumeLabel; } catch { }
                return (string.IsNullOrEmpty(label) ? "本地磁盘" : label) + " (" + trimmed.ToUpperInvariant() + ")";
            }
            string name = Path.GetFileName(trimmed);
            return string.IsNullOrEmpty(name) ? trimmed : name;
        }

        public static string GetAddress(ExplorerPlace place)
        {
            if (place == null) return string.Empty;
            if (place.IsSpecial) return GetDisplayName(place);
            return place.Path;
        }

        public static IconKind GetPlaceIcon(ExplorerPlace place)
        {
            if (place == null) return IconKind.Folder;
            switch (place.Special)
            {
                case SpecialLocation.MyComputer: return IconKind.Computer;
                case SpecialLocation.MyDocuments: return IconKind.MyDocuments;
                case SpecialLocation.MyPictures: return IconKind.MyPictures;
                case SpecialLocation.MyMusic: return IconKind.MyMusic;
                case SpecialLocation.Desktop: return IconKind.Desktop;
                case SpecialLocation.ControlPanel: return IconKind.ControlPanel;
                case SpecialLocation.RecycleBin: return IconKind.RecycleBin;
                case SpecialLocation.NetworkPlaces: return IconKind.Network;
            }
            return IconKind.Folder;
        }

        public static string GetSpecialFolderPath(SpecialLocation special)
        {
            try
            {
                switch (special)
                {
                    case SpecialLocation.MyDocuments: return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    case SpecialLocation.MyPictures: return Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                    case SpecialLocation.MyMusic: return Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
                    case SpecialLocation.Desktop: return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                }
            }
            catch { }
            return string.Empty;
        }

        public static string ResolveRealDirectory(ExplorerPlace place)
        {
            if (place == null) return null;
            if (!place.IsSpecial) return Directory.Exists(place.Path) ? place.Path : null;
            switch (place.Special)
            {
                case SpecialLocation.MyDocuments:
                case SpecialLocation.MyPictures:
                case SpecialLocation.MyMusic:
                case SpecialLocation.Desktop:
                    string p = GetSpecialFolderPath(place.Special);
                    return Directory.Exists(p) ? p : null;
            }
            return null;
        }

        public static ExplorerPlace GetParent(ExplorerPlace place)
        {
            if (place == null) return null;
            if (place.IsSpecial)
            {
                if (place.Special == SpecialLocation.MyComputer || place.Special == SpecialLocation.RecycleBin || place.Special == SpecialLocation.ControlPanel || place.Special == SpecialLocation.NetworkPlaces) return null;
                return new ExplorerPlace(SpecialLocation.MyComputer);
            }
            try
            {
                DirectoryInfo parent = Directory.GetParent(place.Path);
                if (parent == null) return new ExplorerPlace(SpecialLocation.MyComputer);
                return new ExplorerPlace(parent.FullName);
            }
            catch { return new ExplorerPlace(SpecialLocation.MyComputer); }
        }

        public static List<ExplorerEntry> GetEntries(ExplorerPlace place, bool showHidden, XpExplorerForm form)
        {
            List<ExplorerEntry> list = new List<ExplorerEntry>();
            if (place == null) return list;
            if (place.IsSpecial)
            {
                switch (place.Special)
                {
                    case SpecialLocation.MyComputer: AddMyComputer(list); break;
                    case SpecialLocation.MyDocuments:
                    case SpecialLocation.MyPictures:
                    case SpecialLocation.MyMusic:
                    case SpecialLocation.Desktop:
                        string dir = GetSpecialFolderPath(place.Special);
                        if (Directory.Exists(dir)) AddDirectoryEntries(list, dir, showHidden);
                        break;
                    case SpecialLocation.ControlPanel: AddControlPanel(list, form); break;
                    case SpecialLocation.RecycleBin: AddRecycleBin(list); break;
                    case SpecialLocation.NetworkPlaces: AddNetworkPlaces(list); break;
                }
                return list;
            }
            if (Directory.Exists(place.Path)) AddDirectoryEntries(list, place.Path, showHidden);
            return list;
        }

        private static void AddMyComputer(List<ExplorerEntry> list)
        {
            // XP My Computer starts with the two user-document folders, then groups the
            // drives under "硬盘" and "有可移动存储的设备".
            try
            {
                string shared = Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments);
                string docs = GetSpecialFolderPath(SpecialLocation.MyDocuments);
                if (Directory.Exists(shared))
                {
                    ExplorerEntry e = new ExplorerEntry(); e.Name = "共享文档"; e.FullPath = shared; e.TypeName = "文件夹"; e.IsDirectory = true; e.OverrideIcon = IconKind.Folder; e.GroupName = "此计算机上存储的文件"; list.Add(e);
                }
                if (Directory.Exists(docs))
                {
                    ExplorerEntry e = new ExplorerEntry(); e.Name = "我的文档"; e.FullPath = docs; e.TypeName = "文件夹"; e.IsDirectory = true; e.OverrideIcon = IconKind.MyDocuments; e.GroupName = "此计算机上存储的文件"; list.Add(e);
                }
            }
            catch { }
            AddDrives(list);
        }

        private static void AddDrives(List<ExplorerEntry> list)
        {
            try
            {
                DriveInfo[] drives = DriveInfo.GetDrives();
                List<DriveInfo> sorted = new List<DriveInfo>(drives);
                sorted.Sort(delegate(DriveInfo a, DriveInfo b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
                foreach (DriveInfo d in sorted)
                {
                    ExplorerEntry e = new ExplorerEntry();
                    string root = d.Name.TrimEnd('\\');
                    string typeName = DriveTypeName(d.DriveType);
                    string label = string.Empty;
                    long size = -1;
                    try
                    {
                        if (d.IsReady)
                        {
                            label = d.VolumeLabel;
                            size = d.TotalSize;
                        }
                    }
                    catch { }
                    e.Name = (string.IsNullOrEmpty(label) ? typeName : label) + " (" + root + ")";
                    e.FullPath = d.Name;
                    e.TypeName = typeName;
                    e.IsDirectory = true;
                    e.IsDrive = true;
                    e.Size = size;
                    e.OverrideIcon = d.DriveType == DriveType.CDRom ? IconKind.CdDrive : (d.DriveType == DriveType.Network ? IconKind.NetworkDrive : IconKind.Drive);
                    e.GroupName = (d.DriveType == DriveType.CDRom || d.DriveType == DriveType.Removable) ? "有可移动存储的设备" : "硬盘";
                    e.Tag = d;
                    list.Add(e);
                }
            }
            catch (Exception ex) { Log.Write("枚举驱动器失败: " + ex.Message); }
        }

        public static string DriveTypeName(DriveType type)
        {
            switch (type)
            {
                case DriveType.Fixed: return "本地磁盘";
                case DriveType.Removable: return "可移动磁盘";
                case DriveType.Network: return "网络驱动器";
                case DriveType.CDRom: return "CD 驱动器";
                case DriveType.Ram: return "RAM 磁盘";
                default: return "磁盘";
            }
        }

        public static void AddDirectoryEntries(List<ExplorerEntry> list, string dir, bool showHidden)
        {
            DirectoryInfo di = new DirectoryInfo(dir);
            FileSystemInfo[] infos = di.GetFileSystemInfos();
            foreach (FileSystemInfo info in infos)
            {
                FileAttributes attr;
                try { attr = info.Attributes; } catch { continue; }
                bool hidden = (attr & FileAttributes.Hidden) != 0;
                bool system = (attr & FileAttributes.System) != 0;
                if (system) continue;
                if (hidden && !showHidden) continue;
                ExplorerEntry e = new ExplorerEntry();
                bool isDir = (attr & FileAttributes.Directory) != 0;
                e.Name = info.Name;
                e.FullPath = info.FullName;
                e.IsDirectory = isDir;
                e.IsHidden = hidden;
                e.TypeName = FileOps.GetTypeName(info.FullName, isDir, false);
                try { e.Modified = info.LastWriteTime; } catch { }
                if (!isDir)
                {
                    try { e.Size = ((FileInfo)info).Length; } catch { }
                    string ext = info.Extension;
                    e.IsShortcut = ext.Equals(".lnk", StringComparison.OrdinalIgnoreCase) || ext.Equals(".url", StringComparison.OrdinalIgnoreCase);
                }
                if (isDir) e.OverrideIcon = IconKind.Folder;
                list.Add(e);
            }
        }

        private static void AddControlPanel(List<ExplorerEntry> list, XpExplorerForm form)
        {
            AddApplet(list, "Windows 安全中心", "查看 Windows 11 管理的防火墙、自动更新和病毒防护；XP 风格安全入口", IconKind.SecurityCenter, delegate(XpExplorerForm f) { Core.Shell.ShowSecurityCenter(Core.Shell.GetDialogOwner(f)); });
            AddApplet(list, "外观和主题", "自定义桌面、壁纸和显示设置", IconKind.Display, delegate(XpExplorerForm f) { Core.Shell.ShowDisplayProperties(Core.Shell.GetDialogOwner(f)); });
            AddApplet(list, "显示", "更改屏幕分辨率、壁纸和屏幕保护程序", IconKind.Display, delegate(XpExplorerForm f) { Core.Shell.ShowDisplayProperties(Core.Shell.GetDialogOwner(f)); });
            AddApplet(list, "系统", "查看计算机的基本信息和系统属性", IconKind.Computer, delegate(XpExplorerForm f) { Core.Shell.ShowSystemProperties(Core.Shell.GetDialogOwner(f)); });
            AddApplet(list, "日期和时间", "查看并设置系统的日期、时间和时区", IconKind.Clock, delegate(XpExplorerForm f) { Core.Shell.ShowDateTime(Core.Shell.GetDialogOwner(f)); });
            AddApplet(list, "字体", "预览、删除和安装字体", IconKind.Font, delegate(XpExplorerForm f)
            {
                string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                if (string.IsNullOrEmpty(fonts)) fonts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts");
                Core.Shell.OpenExplorer(fonts);
            });
            AddApplet(list, "声音和音频设备", "调整默认播放设备的音量与静音，查看音频设备", IconKind.Volume, delegate(XpExplorerForm f) { Core.Shell.ShowSoundProperties(Core.Shell.GetDialogOwner(f)); });
            AddApplet(list, "Internet 选项", "设置 Internet 连接、主页和浏览历史", IconKind.InternetExplorer, delegate(XpExplorerForm f) { Core.Shell.ShowXpNotice("Internet 选项", "XP 接管模式不打开 Windows 11 的现代 Internet 设置。\r\n\r\nInternet Explorer 入口使用系统默认浏览器；按 Ctrl+Alt+Q 返回 Windows 11 后可修改浏览器与网络设置。", f); });
            AddApplet(list, "添加或删除程序", "添加、更改或删除程序和 Windows 功能", IconKind.AddRemove, delegate(XpExplorerForm f) { Core.Shell.ShowXpNotice("添加或删除程序", "XP 接管模式已屏蔽 Windows 11 的“应用和功能”设置。\r\n\r\n安装、卸载程序和管理 Windows 功能需要返回 Windows 11 后操作。按 Ctrl+Alt+Q 可立即返回。", f); });
            AddApplet(list, "用户账户", "更改账户设置和用户权限", IconKind.UserAccounts, delegate(XpExplorerForm f)
            {
                Core.Shell.ShowXpNotice("用户账户", "XP 接管模式已屏蔽 Windows 11 的用户账户设置。\r\n\r\n账户、权限和登录方式仍由 Windows 11 管理；按 Ctrl+Alt+Q 返回 Windows 11 后可进行修改。", f);
            });
        }

        private static void AddApplet(List<ExplorerEntry> list, string name, string description, IconKind icon, Action<XpExplorerForm> action)
        {
            ExplorerEntry e = new ExplorerEntry();
            e.Name = name;
            e.TypeName = "控制面板项目";
            e.FullPath = "control://" + name;
            e.IsApplet = true;
            e.IsDirectory = false;
            e.OverrideIcon = icon;
            e.Action = action;
            e.Tag = description;
            list.Add(e);
        }

        private static void OpenExternalCpl(string file)
        {
            try
            {
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo("control.exe", file);
                psi.UseShellExecute = true;
                System.Diagnostics.Process.Start(psi);
            }
            catch (Exception ex) { XpMessageBox.Error(Core.Shell.GetDialogOwner(Core.Shell.Taskbar), "无法打开此控制面板项目。\r\n" + ex.Message, "控制面板"); }
        }

        private static void AddRecycleBin(List<ExplorerEntry> list)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("Shell.Application");
                if (shellType == null) return;
                dynamic shellApp = Activator.CreateInstance(shellType);
                dynamic folder = shellApp.NameSpace(10);
                if (folder == null) return;
                dynamic items = folder.Items();
                int count = items.Count;
                for (int i = 0; i < count; i++)
                {
                    try
                    {
                        dynamic item = items.Item(i);
                        ExplorerEntry e = new ExplorerEntry();
                        string name = Convert.ToString(item.Name);
                        e.Name = string.IsNullOrEmpty(name) ? "(未知项目)" : name;
                        try { e.IsDirectory = Convert.ToBoolean(item.IsFolder); } catch { e.IsDirectory = false; }
                        try
                        {
                            string path = Convert.ToString(item.Path);
                            e.FullPath = path ?? string.Empty;
                            if (!e.IsDirectory && !string.IsNullOrEmpty(path) && File.Exists(path))
                            {
                                try { e.Size = new FileInfo(path).Length; } catch { }
                                e.IsShortcut = path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".url", StringComparison.OrdinalIgnoreCase);
                            }
                        }
                        catch { }
                        try { e.Modified = Convert.ToDateTime(item.ModifyDate); } catch { }
                        e.IsRecycle = true;
                        e.TypeName = e.IsDirectory ? "文件夹" : FileOps.GetTypeName(e.FullPath, false, false);
                        if (e.IsDirectory) e.OverrideIcon = IconKind.Folder;
                        else if (!string.IsNullOrEmpty(e.FullPath))
                        {
                            IconKind known = ShellIcons.KnownExtensionIcon(Path.GetExtension(e.FullPath));
                            e.OverrideIcon = known;
                        }
                        e.Tag = item;
                        list.Add(e);
                    }
                    catch (Exception ex) { Log.Write("读取回收站项目失败: " + ex.Message); }
                }
            }
            catch (Exception ex) { Log.Write("枚举回收站失败: " + ex.Message); }
        }

        private static void AddNetworkPlaces(List<ExplorerEntry> list)
        {
            try
            {
                foreach (DriveInfo d in DriveInfo.GetDrives())
                {
                    if (d.DriveType != DriveType.Network) continue;
                    ExplorerEntry e = new ExplorerEntry();
                    string root = d.Name.TrimEnd('\\');
                    string label = string.Empty;
                    try { if (d.IsReady) label = d.VolumeLabel; } catch { }
                    e.Name = (string.IsNullOrEmpty(label) ? "网络驱动器" : label) + " (" + root + ")";
                    e.FullPath = d.Name;
                    e.TypeName = "网络驱动器";
                    e.IsDirectory = true;
                    e.IsDrive = true;
                    e.OverrideIcon = IconKind.NetworkDrive;
                    list.Add(e);
                }
            }
            catch { }
        }

        public static bool RestoreRecycleEntry(IWin32Window owner, ExplorerEntry entry)
        {
            if (entry == null || !entry.IsRecycle) return false;
            try
            {
                dynamic item = entry.Tag;
                item.InvokeVerb("undelete");
                return true;
            }
            catch (Exception ex)
            {
                XpMessageBox.Error(owner, "无法还原项目“" + entry.Name + "”。\r\n" + ex.Message, "回收站");
                return false;
            }
        }

        public static bool ClearRecycleBin(IWin32Window owner)
        {
            if (XpMessageBox.Show(owner, "确实要删除回收站中的所有这些项目吗？", "确认删除多个文件", XpMessageButtons.YesNo, XpMessageIcon.Question) != DialogResult.Yes) return false;
            try
            {
                Native.SHEmptyRecycleBin(IntPtr.Zero, null, Native.SHERB_NOCONFIRMATION | Native.SHERB_NOPROGRESSUI);
                return true;
            }
            catch (Exception ex)
            {
                XpMessageBox.Error(owner, "清空回收站失败：\r\n" + ex.Message, "回收站");
                return false;
            }
        }
    }
}
