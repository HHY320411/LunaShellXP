using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace LunaShell
{
    public class NaturalStringComparer : IComparer<string>
    {
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        private static extern int StrCmpLogicalW(string x, string y);

        public int Compare(string x, string y)
        {
            if (x == null && y == null) return 0;
            if (x == null) return -1;
            if (y == null) return 1;
            try { return StrCmpLogicalW(x, y); }
            catch { return string.Compare(x, y, StringComparison.CurrentCultureIgnoreCase); }
        }
    }

    internal static class FileOps
    {
        public static readonly NaturalStringComparer Natural = new NaturalStringComparer();

        public static string FormatSize(long bytes)
        {
            if (bytes < 0) return string.Empty;
            if (bytes < 1024) return bytes.ToString("N0", CultureInfo.InvariantCulture) + " 字节";
            double v = bytes / 1024.0;
            if (v < 1024) return v.ToString("0.##", CultureInfo.InvariantCulture) + " KB";
            v /= 1024.0;
            if (v < 1024) return v.ToString("0.##", CultureInfo.InvariantCulture) + " MB";
            v /= 1024.0;
            return v.ToString("0.##", CultureInfo.InvariantCulture) + " GB";
        }

        public static string GetTypeName(string path, bool isDir, bool isDrive)
        {
            if (isDrive) return "本地磁盘";
            if (isDir) return "文件夹";
            string ext = (Path.GetExtension(path) ?? string.Empty).ToLowerInvariant();
            if (ext == ".txt") return "文本文档";
            if (ext == ".ini" || ext == ".cfg" || ext == ".conf") return "配置设置";
            if (ext == ".log") return "日志文件";
            if (ext == ".md") return "Markdown 文档";
            if (ext == ".csv") return "CSV 文件";
            if (ext == ".json") return "JSON 文件";
            if (ext == ".xml") return "XML 文档";
            if (ext == ".png") return "PNG 图像";
            if (ext == ".jpg" || ext == ".jpeg") return "JPEG 图像";
            if (ext == ".bmp") return "BMP 图像";
            if (ext == ".gif") return "GIF 图像";
            if (ext == ".webp") return "WebP 图像";
            if (ext == ".ico") return "图标";
            if (ext == ".lnk") return "快捷方式";
            if (ext == ".url") return "Internet 快捷方式";
            if (ext == ".exe") return "应用程序";
            if (ext == ".dll") return "应用程序扩展";
            if (ext == ".mp4") return "MP4 视频";
            if (ext == ".mp3") return "MP3 音频";
            if (ext == ".zip") return "压缩(zipped)文件夹";
            if (ext == ".rar") return "RAR 压缩文件";
            if (ext == ".7z") return "7Z 压缩文件";
            if (ext == ".pdf") return "PDF 文档";
            if (ext == ".doc" || ext == ".docx") return "Microsoft Word 文档";
            if (ext == ".xls" || ext == ".xlsx") return "Microsoft Excel 工作表";
            if (ext == ".ppt" || ext == ".pptx") return "Microsoft PowerPoint 演示文稿";
            if (ext == ".bat" || ext == ".cmd") return "Windows 批处理文件";
            if (ext == ".ps1") return "PowerShell 脚本";
            if (ext == ".msc") return "Microsoft 管理控制台";
            if (ext.Length > 1) return ext.Substring(1).ToUpperInvariant() + " 文件";
            return "文件";
        }

        public static string GetDisplayNameForDesktop(string path, bool isDir)
        {
            string name = Path.GetFileName(path);
            string ext = (Path.GetExtension(path) ?? string.Empty).ToLowerInvariant();
            if (ext == ".lnk" || ext == ".url") return Path.GetFileNameWithoutExtension(path);
            return name;
        }

        public static bool IsSpecialKnownFolder(string path)
        {
            return false;
        }

        public static string EnsureUniqueName(string directory, string baseName, string extension)
        {
            string candidate = Path.Combine(directory, baseName + extension);
            int n = 2;
            while (File.Exists(candidate) || Directory.Exists(candidate))
            {
                candidate = Path.Combine(directory, baseName + " (" + n.ToString(CultureInfo.InvariantCulture) + ")" + extension);
                n++;
            }
            return candidate;
        }

        public static bool IsSubPath(string candidate, string parent)
        {
            string p = Path.GetFullPath(parent).TrimEnd('\\') + "\\";
            string c = Path.GetFullPath(candidate);
            return c.StartsWith(p, StringComparison.OrdinalIgnoreCase);
        }

        public static DialogResult ConfirmRecycle(IWin32Window owner, IList<string> paths)
        {
            if (paths == null || paths.Count == 0) return DialogResult.No;
            string what;
            if (paths.Count == 1)
            {
                string name = Path.GetFileName(paths[0]);
                bool dir = Directory.Exists(paths[0]);
                what = "确实要将" + (dir ? "文件夹" : "文件") + "“" + name + "”放入回收站吗？";
            }
            else what = "确实要将这 " + paths.Count + " 个项目放入回收站吗？";
            return XpMessageBox.Show(owner, what, "确认删除", XpMessageButtons.YesNo, XpMessageIcon.Question);
        }

        public static bool RecyclePaths(IWin32Window owner, IList<string> paths)
        {
            if (paths == null || paths.Count == 0) return false;
            if (ConfirmRecycle(owner, paths) != DialogResult.Yes) return false;
            bool any = false;
            List<string> errors = new List<string>();
            foreach (string path in paths)
            {
                try
                {
                    if (Directory.Exists(path))
                    {
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(path,
                            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,
                            Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
                        any = true;
                    }
                    else if (File.Exists(path))
                    {
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,
                            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,
                            Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
                        any = true;
                    }
                }
                catch (Exception ex) { errors.Add("“" + Path.GetFileName(path) + "”: " + ex.Message); }
            }
            if (errors.Count > 0)
                XpMessageBox.Error(owner, "无法将某些项目放入回收站：\r\n\r\n" + string.Join("\r\n", errors.ToArray()), "删除文件时出错");
            return any;
        }

        public static bool RenamePath(IWin32Window owner, string path, string newName)
        {
            if (string.IsNullOrEmpty(newName)) return false;
            newName = newName.Trim();
            if (newName.Length == 0) return false;
            if (newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                XpMessageBox.Error(owner, "文件名不能包含下列任何字符：\r\n\\ / : * ? \" < > |", "重命名");
                return false;
            }
            string dir = Path.GetDirectoryName(path);
            string target = Path.Combine(dir, newName);
            if (string.Equals(path, target, StringComparison.OrdinalIgnoreCase)) return false;
            if (File.Exists(target) || Directory.Exists(target))
            {
                XpMessageBox.Error(owner, "无法重命名“" + Path.GetFileName(path) + "”：已存在同名的文件或文件夹。", "重命名");
                return false;
            }
            try
            {
                if (Directory.Exists(path)) Directory.Move(path, target);
                else File.Move(path, target);
                return true;
            }
            catch (Exception ex)
            {
                XpMessageBox.Error(owner, "无法重命名该项目：\r\n" + ex.Message, "重命名");
                return false;
            }
        }

        public static bool Paste(IWin32Window owner, string destinationDirectory, FileClipboard clip)
        {
            if (clip == null || !clip.HasFiles || string.IsNullOrEmpty(destinationDirectory) || !Directory.Exists(destinationDirectory)) return false;
            bool cut = clip.Cut;
            List<string> succeeded = new List<string>();
            List<string> errors = new List<string>();
            foreach (string src in new List<string>(clip.Paths))
            {
                try
                {
                    if (!File.Exists(src) && !Directory.Exists(src)) { errors.Add("找不到“" + src + "”。"); continue; }
                    string target = Path.Combine(destinationDirectory, Path.GetFileName(src));
                    if (string.Equals(Path.GetFullPath(src).TrimEnd('\\'), Path.GetFullPath(target).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    {
                        if (cut) { succeeded.Add(src); continue; }
                        target = FileOps.EnsureUniqueName(destinationDirectory, Path.GetFileNameWithoutExtension(src) + " - 副本", Path.GetExtension(src));
                    }
                    if (File.Exists(target) || Directory.Exists(target))
                    {
                        DialogResult r = XpMessageBox.Show(owner, "目标已包含名为“" + Path.GetFileName(target) + "”的文件或文件夹。\r\n是否要将其替换？", "确认文件替换", XpMessageButtons.YesNo, XpMessageIcon.Question);
                        if (r != DialogResult.Yes) continue;
                        if (Directory.Exists(target)) Directory.Delete(target, true); else File.Delete(target);
                    }
                    if (Directory.Exists(src))
                    {
                        if (cut) Directory.Move(src, target);
                        else CopyDirectory(src, target, errors);
                    }
                    else
                    {
                        if (cut) File.Move(src, target);
                        else File.Copy(src, target, true);
                    }
                    succeeded.Add(src);
                }
                catch (Exception ex) { errors.Add("“" + Path.GetFileName(src) + "”: " + ex.Message); }
            }
            if (errors.Count > 0) XpMessageBox.Error(owner, "无法完成某些复制或移动操作：\r\n\r\n" + string.Join("\r\n", errors.ToArray()), "复制文件时出错");
            if (cut && succeeded.Count > 0) clip.Clear();
            return succeeded.Count > 0;
        }

        private static void CopyDirectory(string src, string dst, List<string> errors)
        {
            if (IsSubPath(dst, src)) { errors.Add("无法将文件夹复制到其自身的子文件夹中。"); return; }
            Directory.CreateDirectory(dst);
            foreach (string dir in Directory.GetDirectories(src))
            {
                try { CopyDirectory(dir, Path.Combine(dst, Path.GetFileName(dir)), errors); }
                catch (Exception ex) { errors.Add(ex.Message); }
            }
            foreach (string file in Directory.GetFiles(src))
            {
                try { File.Copy(file, Path.Combine(dst, Path.GetFileName(file)), true); }
                catch (Exception ex) { errors.Add("“" + Path.GetFileName(file) + "”: " + ex.Message); }
            }
        }

        public static void OpenPathInXpShell(IWin32Window owner, string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (Directory.Exists(path)) { Core.Shell.OpenExplorer(path); return; }
            if (!File.Exists(path)) { XpMessageBox.Error(owner, "Windows 找不到文件“" + path + "”。", "LunaShell XP"); return; }
            string ext = (Path.GetExtension(path) ?? string.Empty).ToLowerInvariant();
            if (ext == ".lnk" || ext == ".url" || ext == ".exe" || ext == ".msc")
            {
                Core.Shell.OpenExternalFile(path);
                return;
            }
            if (ShellIcons.IsTextExtension(ext)) { Core.Shell.OpenNotepad(path); return; }
            if (ShellIcons.IsImageExtension(ext)) { Core.Shell.OpenImageViewer(path); return; }
            if (ext == ".calc") { Core.Shell.OpenCalculator(); return; }
            Core.Shell.OpenExternalFile(path);
        }

        public static void OpenFolderInNewExplorer(string path)
        {
            Core.Shell.OpenExplorer(path);
        }

        public static string ReadTextFileSmart(string path)
        {
            byte[] data = File.ReadAllBytes(path);
            if (data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF)
                return Encoding.UTF8.GetString(data, 3, data.Length - 3);
            if (data.Length >= 2 && data[0] == 0xFF && data[1] == 0xFE)
                return Encoding.Unicode.GetString(data, 2, data.Length - 2);
            if (data.Length >= 2 && data[0] == 0xFE && data[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(data, 2, data.Length - 2);
            try
            {
                UTF8Encoding strict = new UTF8Encoding(false, true);
                return strict.GetString(data);
            }
            catch
            {
                try { return Encoding.GetEncoding(936).GetString(data); }
                catch { return Encoding.Default.GetString(data); }
            }
        }

        public static void WriteTextFileSmart(string path, string text)
        {
            File.WriteAllText(path, text ?? string.Empty, new UTF8Encoding(true));
        }
    }
}
