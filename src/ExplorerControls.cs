using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace LunaShell
{
    internal enum FileListViewMode { Icons = 0, Details = 1 }
    internal enum ExplorerToolbarAction { Back, Forward, Up, Search, Folders, View }
    internal delegate void EntryContextHandler(ExplorerEntry entry, Point screenPoint);

    internal static class ExplorerIconPainter
    {
        public static void DrawEntryIcon(Graphics g, ExplorerEntry e, Rectangle dest, int size)
        {
            if (e == null) return;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (e.OverrideIcon != IconKind.None)
            {
                g.DrawImage(XpIcons.Get(e.OverrideIcon, size), dest);
            }
            else if (e.IsDirectory)
            {
                g.DrawImage(XpIcons.Get(IconKind.Folder, size), dest);
            }
            else
            {
                string ext = (Path.GetExtension(e.FullPath) ?? string.Empty).ToLowerInvariant();
                IconKind known = ShellIcons.KnownExtensionIcon(ext);
                if (known != IconKind.None) g.DrawImage(XpIcons.Get(known, size), dest);
                else
                {
                    Bitmap bmp = ShellIcons.GetFileIcon(e.FullPath, size <= 20, false);
                    g.DrawImage(bmp, dest);
                }
            }
            if (e.IsShortcut) XpIcons.DrawShortcutOverlay(g, dest);
        }
    }

    internal class FileListView : Control
    {
        public event EventHandler SelectionChanged;
        public event Action<ExplorerEntry> OpenRequested;
        public event EntryContextHandler ContextRequested;
        public event Action<int> HeaderClicked;

        private List<ExplorerEntry> entries = new List<ExplorerEntry>();
        private readonly HashSet<int> selected = new HashSet<int>();
        private int focusedIndex = -1;
        private int anchorIndex = -1;
        private int hoverIndex = -1;
        private int scrollY = 0;
        private FileListViewMode mode = FileListViewMode.Icons;
        private int sortColumn = 0;
        private bool sortAscending = true;

        // XP Tiles view: large 48px icons with the label to their right.
        private const int CellW = 230;
        private const int CellH = 60;
        private const int RowH = 21;
        private const int HeaderH = 24;
        private const int SBW = 16;
        private const int IconSize = 48;

        private bool draggingThumb;
        private int dragStartY;
        private int dragStartScroll;
        private int pressedHeaderColumn = -1;
        public bool SingleSelect = false;
        private bool showDriveGroups;
        public bool ShowDriveGroups
        {
            get { return showDriveGroups; }
            set { if (showDriveGroups != value) { showDriveGroups = value; scrollY = 0; Invalidate(); } }
        }
        // XP My Computer's tile view leaves room for the "硬盘" group heading.
        private int IconTop { get { return showDriveGroups && mode == FileListViewMode.Icons ? 30 : 6; } }
        private int[] groupX = new int[0];
        private int[] groupY = new int[0];
        private readonly List<int> groupHeaderY = new List<int>();
        private readonly List<string> groupHeaderText = new List<string>();
        private int groupBottom;

        private void RebuildGroupLayout()
        {
            int cols = IconColumns;
            groupX = new int[entries.Count]; groupY = new int[entries.Count];
            groupHeaderY.Clear(); groupHeaderText.Clear();
            int y = 6, i = 0;
            while (i < entries.Count)
            {
                string title = entries[i].GroupName ?? string.Empty;
                groupHeaderY.Add(y); groupHeaderText.Add(title); y += 24;
                int start = i;
                while (i < entries.Count && (entries[i].GroupName ?? string.Empty) == title) i++;
                int n = i - start;
                for (int j = 0; j < n; j++) { groupX[start + j] = 6 + (j % cols) * CellW; groupY[start + j] = y + (j / cols) * CellH; }
                y += ((n + cols - 1) / cols) * CellH;
            }
            groupBottom = y + 10;
        }

        public FileListView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, true);
            BackColor = Color.White;
            TabStop = true;
            AllowDrop = false;
            UpdateColumns();
        }

        public FileListViewMode ViewMode { get { return mode; } }
        public int Count { get { return entries.Count; } }
        public int ScrollOffset { get { return Math.Max(0, Math.Min(MaxScroll, scrollY)); } }
        public IList<ExplorerEntry> Entries { get { return entries; } }

        private int UsableWidth { get { return Math.Max(80, Width - SBW); } }
        private int IconColumns { get { return Math.Max(1, (Width - SBW - 6) / CellW); } }
        private int ViewportHeight { get { return mode == FileListViewMode.Details ? Math.Max(1, Height - HeaderH) : Math.Max(1, Height); } }
        private int ContentHeight
        {
            get
            {
                if (mode == FileListViewMode.Details) return entries.Count * RowH + 4;
                if (showDriveGroups) { RebuildGroupLayout(); return groupBottom; }
                int rows = (entries.Count + IconColumns - 1) / IconColumns;
                return rows * CellH + 10 + (showDriveGroups ? 24 : 0);
            }
        }
        private int MaxScroll { get { return Math.Max(0, ContentHeight - ViewportHeight); } }

        private int[] columnWidths = new int[4];
        private int[] columnX = new int[5];

        private void UpdateColumns()
        {
            int w = UsableWidth;
            if (w >= 680)
            {
                columnWidths[0] = w - 86 - 132 - 140;
                columnWidths[1] = 86;
                columnWidths[2] = 132;
                columnWidths[3] = 140;
            }
            else
            {
                columnWidths[1] = 70; columnWidths[2] = 96; columnWidths[3] = 106;
                columnWidths[0] = Math.Max(100, w - 272);
            }
            columnX[0] = 0;
            for (int i = 0; i < 4; i++) columnX[i + 1] = columnX[i] + columnWidths[i];
        }

        public void SetEntries(List<ExplorerEntry> items)
        {
            entries = items != null ? new List<ExplorerEntry>(items) : new List<ExplorerEntry>();
            selected.Clear();
            focusedIndex = -1; anchorIndex = -1; hoverIndex = -1; scrollY = 0;
            ClampScroll();
            UpdateColumns();
            Invalidate();
            RaiseSelectionChanged();
        }

        public void SetView(FileListViewMode newMode)
        {
            if (mode == newMode) return;
            mode = newMode;
            scrollY = 0;
            hoverIndex = -1;
            ClampScroll();
            Invalidate();
        }

        public void SetSort(int column, bool ascending)
        {
            sortColumn = column; sortAscending = ascending;
            if (mode == FileListViewMode.Details) Invalidate(new Rectangle(0, 0, Width, HeaderH));
        }

        public List<ExplorerEntry> GetSelectedEntries()
        {
            List<ExplorerEntry> list = new List<ExplorerEntry>();
            List<int> idx = new List<int>(selected);
            idx.Sort();
            foreach (int i in idx) if (i >= 0 && i < entries.Count) list.Add(entries[i]);
            return list;
        }

        public ExplorerEntry GetFocusedEntry()
        {
            if (focusedIndex < 0 || focusedIndex >= entries.Count) return null;
            return entries[focusedIndex];
        }

        public void SelectAll()
        {
            selected.Clear();
            if (SingleSelect) { if (entries.Count > 0) { selected.Add(focusedIndex >= 0 ? focusedIndex : 0); focusedIndex = selected.Count > 0 ? (focusedIndex >= 0 ? focusedIndex : 0) : -1; } }
            else for (int i = 0; i < entries.Count; i++) selected.Add(i);
            anchorIndex = focusedIndex;
            Invalidate();
            RaiseSelectionChanged();
        }

        public void ClearSelection()
        {
            if (selected.Count == 0 && focusedIndex < 0) return;
            selected.Clear(); focusedIndex = -1; anchorIndex = -1;
            Invalidate();
            RaiseSelectionChanged();
        }

        public void SelectPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            for (int i = 0; i < entries.Count; i++)
            {
                if (string.Equals(entries[i].FullPath, path, StringComparison.OrdinalIgnoreCase))
                {
                    selected.Clear(); selected.Add(i); focusedIndex = i; anchorIndex = i;
                    EnsureVisible(i);
                    Invalidate();
                    RaiseSelectionChanged();
                    return;
                }
            }
        }

        private void RaiseSelectionChanged()
        {
            if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
        }

        private void ClampScroll()
        {
            int max = MaxScroll;
            if (scrollY < 0) scrollY = 0;
            if (scrollY > max) scrollY = max;
        }

        private void SetScroll(int value)
        {
            int max = MaxScroll;
            if (value < 0) value = 0;
            if (value > max) value = max;
            if (value != scrollY) { scrollY = value; Invalidate(); }
        }

        private void ScrollBy(int delta)
        {
            SetScroll(ScrollOffset + delta);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateColumns();
            ClampScroll();
        }

        private int IndexAt(Point p)
        {
            if (p.X < 0 || p.Y < 0 || p.X >= Width - SBW) return -1;
            int sy = ScrollOffset;
            if (mode == FileListViewMode.Details)
            {
                if (p.Y < HeaderH) return -1;
                int idx = (p.Y - HeaderH + sy) / RowH;
                return (idx >= 0 && idx < entries.Count) ? idx : -1;
            }
            if (showDriveGroups)
            {
                RebuildGroupLayout();
                for (int k = 0; k < entries.Count; k++)
                    if (p.X >= groupX[k] && p.X < groupX[k] + CellW - 4 && p.Y >= groupY[k] - sy && p.Y < groupY[k] + CellH - 4 - sy) return k;
                return -1;
            }
            int cols = IconColumns;
            if (p.X < 6) return -1;
            int col = (p.X - 6) / CellW;
            if (p.Y < IconTop) return -1;
            int row = (p.Y - IconTop + sy) / CellH;
            if (col < 0 || col >= cols || row < 0) return -1;
            if (p.X - 6 - col * CellW >= CellW - 4) return -1;
            int i = row * cols + col;
            return i < entries.Count ? i : -1;
        }

        private int ColumnAtX(int x)
        {
            for (int i = 0; i < 4; i++) if (x >= columnX[i] && x < columnX[i + 1]) return i;
            return -1;
        }

        private void GetScrollbarMetrics(out Rectangle sb, out Rectangle up, out Rectangle down, out Rectangle track, out Rectangle thumb)
        {
            int top = mode == FileListViewMode.Details ? HeaderH : 0;
            sb = new Rectangle(Width - SBW, top, SBW, Height - top);
            up = new Rectangle(sb.X, sb.Y, SBW, 16);
            down = new Rectangle(sb.X, sb.Y + sb.Height - 16, SBW, 16);
            track = new Rectangle(sb.X, sb.Y + 16, SBW, Math.Max(0, sb.Height - 32));
            int content = Math.Max(1, ContentHeight);
            int view = Math.Max(1, ViewportHeight);
            int thumbH = Math.Max(22, (int)((long)track.Height * view / content));
            if (thumbH > track.Height) thumbH = track.Height;
            int max = MaxScroll;
            int pos = max <= 0 ? 0 : (int)((long)(track.Height - thumbH) * ScrollOffset / max);
            thumb = new Rectangle(track.X + 1, track.Y + pos, SBW - 2, thumbH);
        }

        private void EnsureVisible(int index)
        {
            if (index < 0 || index >= entries.Count) return;
            int sy = ScrollOffset;
            if (mode == FileListViewMode.Details)
            {
                int top = index * RowH;
                int bottom = top + RowH;
                if (top < sy) sy = top;
                else if (bottom > sy + ViewportHeight) sy = bottom - ViewportHeight;
            }
            else
            {
                if (showDriveGroups)
                {
                    RebuildGroupLayout();
                    int gt = groupY[index], gb = gt + CellH;
                    if (gt < sy + 4) sy = gt - 4;
                    else if (gb > sy + Height) sy = gb - Height;
                    SetScroll(sy); return;
                }
                int cols = IconColumns;
                int row = index / cols;
                int top = IconTop + row * CellH;
                int bottom = top + CellH;
                if (top < sy + 4) sy = top - 4;
                else if (bottom > sy + Height) sy = bottom - Height;
            }
            SetScroll(sy);
        }

        // ------------------------------------------------------------------
        // Painting
        // ------------------------------------------------------------------
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            if (mode == FileListViewMode.Details) PaintDetails(g); else PaintIcons(g);
            if (MaxScroll > 0)
            {
                Rectangle sb, up, down, track, thumb;
                GetScrollbarMetrics(out sb, out up, out down, out track, out thumb);
                PaintScrollbar(g, sb, up, down, track, thumb);
            }
        }

        private void PaintIcons(Graphics g)
        {
            int cols = IconColumns;
            int sy = ScrollOffset;
            int firstRow = showDriveGroups ? 0 : Math.Max(0, (sy - IconTop) / CellH);
            int lastRow = showDriveGroups ? (entries.Count + cols - 1) / cols : Math.Min((entries.Count + cols - 1) / cols, (sy + Height - IconTop) / CellH + 2);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            if (showDriveGroups)
            {
                RebuildGroupLayout();
                for (int gi = 0; gi < groupHeaderText.Count; gi++)
                {
                    int headingY = groupHeaderY[gi] - sy;
                    string heading = groupHeaderText[gi];
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(0, 47, 121)))
                        g.DrawString(heading, Theme.FontUiBold, hb, 10f, (float)headingY);
                    int lineX = 10 + (int)Math.Ceiling(g.MeasureString(heading, Theme.FontUiBold).Width) + 8;
                    if (lineX < Width - 24)
                        using (Pen hp = new Pen(Color.FromArgb(203, 216, 236))) g.DrawLine(hp, lineX, headingY + 11, Width - 21, headingY + 11);
                }
            }
            for (int row = firstRow; row < lastRow; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    int idx = row * cols + col;
                    if (idx >= entries.Count) break;
                    int x = showDriveGroups ? groupX[idx] : 6 + col * CellW;
                    int y = (showDriveGroups ? groupY[idx] : IconTop + row * CellH) - sy;
                    ExplorerEntry ent = entries[idx];
                    bool sel = selected.Contains(idx);
                    bool focus = idx == focusedIndex;
                    bool hover = idx == hoverIndex && !sel && Focused;
                    Rectangle tile = new Rectangle(x, y, CellW - 5, CellH - 4);
                    Rectangle iconRect = new Rectangle(x + 9, y + 5, IconSize, IconSize);
                    if (sel)
                    {
                        using (GraphicsPath p = Theme.RoundRect(new RectangleF(tile.X, tile.Y, tile.Width, tile.Height), 3f))
                        {
                            using (SolidBrush b = new SolidBrush(focus ? Color.FromArgb(215, 49, 106, 197) : Color.FromArgb(195, 145, 176, 224))) g.FillPath(b, p);
                            using (Pen pen = new Pen(focus ? Color.FromArgb(34, 85, 174) : Color.FromArgb(137, 164, 211), 1.2f)) g.DrawPath(pen, p);
                        }
                    }
                    else if (hover)
                    {
                        using (GraphicsPath p = Theme.RoundRect(new RectangleF(tile.X, tile.Y, tile.Width, tile.Height), 3f))
                        {
                            using (SolidBrush b = new SolidBrush(Color.FromArgb(232, 243, 255))) g.FillPath(b, p);
                            using (Pen pen = new Pen(Color.FromArgb(167, 196, 235), 1f)) g.DrawPath(pen, p);
                        }
                    }
                    if (sel)
                    {
                        // Windows XP Tiles view paints a soft blue backing behind the icon as well.
                        using (GraphicsPath p = Theme.RoundRect(new RectangleF(iconRect.X - 4, iconRect.Y - 3, iconRect.Width + 8, iconRect.Height + 6), 3f))
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(55, 255, 255, 255))) g.FillPath(b, p);
                    }
                    ExplorerIconPainter.DrawEntryIcon(g, ent, iconRect, IconSize);
                    Rectangle textRect = new Rectangle(x + 63, y + 6, CellW - 76, CellH - 14);
                    TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;
                    if (!string.IsNullOrEmpty(ent.TypeName))
                    {
                        // Original XP Tiles view shows the item name plus a type/secondary
                        // line (for drives: "本地磁盘", "CD 驱动器", etc.).
                        Rectangle nameRect = new Rectangle(textRect.X, y + 8, textRect.Width, 20);
                        Rectangle subRect = new Rectangle(textRect.X, y + 28, textRect.Width, 18);
                        TextRenderer.DrawText(g, ent.Name, Theme.FontUi, nameRect, sel ? Color.White : Theme.ControlText, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
                        TextRenderer.DrawText(g, ent.TypeName, Theme.FontSmall, subRect, sel ? Color.White : Color.FromArgb(85, 85, 85), TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
                    }
                    else TextRenderer.DrawText(g, ent.Name, Theme.FontUi, textRect, sel ? Color.White : Theme.ControlText, flags);
                }
            }
        }

        private void PaintDetails(Graphics g)
        {
            // header
            Rectangle header = new Rectangle(0, 0, UsableWidth, HeaderH);
            Theme.FillVGrad(g, header, Color.FromArgb(252, 251, 247), Color.FromArgb(228, 225, 214));
            using (Pen bottom = new Pen(Color.FromArgb(166, 163, 151))) g.DrawLine(bottom, 0, HeaderH - 1, UsableWidth, HeaderH - 1);
            using (Pen top = new Pen(Color.White)) g.DrawLine(top, 0, 0, UsableWidth, 0);
            string[] titles = new string[] { "名称", "大小", "类型", "修改日期" };
            using (Pen sep = new Pen(Color.FromArgb(196, 193, 181))) g.DrawLine(sep, UsableWidth - 1, 1, UsableWidth - 1, HeaderH - 2);
            for (int c = 0; c < 4; c++)
            {
                Rectangle cr = new Rectangle(columnX[c], 0, columnWidths[c], HeaderH);
                using (Pen sep = new Pen(Color.FromArgb(196, 193, 181))) g.DrawLine(sep, cr.Right - 1, 2, cr.Right - 1, HeaderH - 3);
                using (Pen sepHi = new Pen(Color.White)) g.DrawLine(sepHi, cr.Right, 2, cr.Right, HeaderH - 3);
                TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
                if (c == 1) flags |= TextFormatFlags.Right; else flags |= TextFormatFlags.Left;
                Rectangle tr = new Rectangle(cr.X + 7, 0, cr.Width - 14 - (c == sortColumn ? 12 : 0), HeaderH);
                TextRenderer.DrawText(g, titles[c], Theme.FontUi, tr, Theme.ControlText, flags);
                if (c == sortColumn)
                {
                    int ax = cr.Right - 13, ay = HeaderH / 2;
                    using (SolidBrush ab = new SolidBrush(Color.FromArgb(58, 85, 124)))
                    {
                        if (sortAscending) g.FillPolygon(ab, new PointF[] { new PointF(ax, ay + 3), new PointF(ax + 4, ay - 3), new PointF(ax + 8, ay + 3) });
                        else g.FillPolygon(ab, new PointF[] { new PointF(ax, ay - 3), new PointF(ax + 4, ay + 3), new PointF(ax + 8, ay - 3) });
                    }
                }
            }
            int sy = ScrollOffset;
            int first = Math.Max(0, (sy - HeaderH) / RowH);
            int last = Math.Min(entries.Count, (sy + Height) / RowH + 2);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            for (int i = first; i < last; i++)
            {
                int y = HeaderH + i * RowH - sy;
                if (y + RowH < HeaderH || y > Height) continue;
                ExplorerEntry ent = entries[i];
                bool sel = selected.Contains(i);
                bool focus = i == focusedIndex;
                bool hover = i == hoverIndex && !sel;
                Rectangle row = new Rectangle(0, y, UsableWidth, RowH);
                if (sel)
                {
                    using (SolidBrush b = new SolidBrush(focus ? Color.FromArgb(49, 106, 197) : Color.FromArgb(108, 152, 212))) g.FillRectangle(b, row);
                }
                else if (hover)
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(232, 242, 254))) g.FillRectangle(b, row);
                }
                Color tc = sel ? Color.White : Theme.ControlText;
                Rectangle ir = new Rectangle(6, y + 2, 16, 16);
                ExplorerIconPainter.DrawEntryIcon(g, ent, ir, 16);
                TextFormatFlags f = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
                TextRenderer.DrawText(g, ent.Name, Theme.FontUi, new Rectangle(27, y, columnWidths[0] - 31, RowH), tc, f | TextFormatFlags.Left);
                string sizeText = (ent.IsDirectory) ? string.Empty : (ent.Size >= 0 ? FileOps.FormatSize(ent.Size) : string.Empty);
                TextRenderer.DrawText(g, sizeText, Theme.FontUi, new Rectangle(columnX[1] + 4, y, columnWidths[1] - 10, RowH), tc, f | TextFormatFlags.Right);
                TextRenderer.DrawText(g, ent.TypeName, Theme.FontUi, new Rectangle(columnX[2] + 6, y, columnWidths[2] - 10, RowH), tc, f | TextFormatFlags.Left);
                string date = ent.Modified > DateTime.MinValue.AddYears(1) ? ent.Modified.ToString("yyyy/M/d HH:mm") : string.Empty;
                TextRenderer.DrawText(g, date, Theme.FontUi, new Rectangle(columnX[3] + 6, y, columnWidths[3] - 10, RowH), tc, f | TextFormatFlags.Left);
                if (focus && Focused)
                {
                    ControlPaint.DrawFocusRectangle(g, new Rectangle(1, y, UsableWidth - 3, RowH - 1), sel ? Color.White : Color.Black, sel ? Color.FromArgb(49, 106, 197) : Color.White);
                }
            }
        }

        private void PaintScrollbar(Graphics g, Rectangle sb, Rectangle up, Rectangle down, Rectangle track, Rectangle thumb)
        {
            g.SmoothingMode = SmoothingMode.None;
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(244, 242, 235))) g.FillRectangle(tb, track);
            using (Pen l = new Pen(Color.FromArgb(200, 197, 186))) g.DrawLine(l, sb.X, sb.Y, sb.X, sb.Bottom);
            using (Pen r = new Pen(Color.FromArgb(246, 245, 240))) g.DrawLine(r, sb.Right - 1, sb.Y, sb.Right - 1, sb.Bottom);
            // up button
            Theme.FillVGrad(g, up, Color.FromArgb(248, 247, 242), Color.FromArgb(215, 212, 201));
            Theme.FillVGrad(g, down, Color.FromArgb(248, 247, 242), Color.FromArgb(215, 212, 201));
            using (Pen p = new Pen(Color.FromArgb(122, 120, 111))) { g.DrawRectangle(p, up.X, up.Y, up.Width - 1, up.Height - 1); g.DrawRectangle(p, down.X, down.Y, down.Width - 1, down.Height - 1); }
            using (SolidBrush ab = new SolidBrush(Color.FromArgb(54, 54, 51)))
            {
                g.FillPolygon(ab, new PointF[] { new PointF(up.X + 4, up.Y + 10), new PointF(up.X + 8, up.Y + 5), new PointF(up.X + 12, up.Y + 10) });
                g.FillPolygon(ab, new PointF[] { new PointF(down.X + 4, down.Y + 6), new PointF(down.X + 8, down.Y + 11), new PointF(down.X + 12, down.Y + 6) });
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.FillVGrad(g, thumb, Color.FromArgb(239, 237, 230), Color.FromArgb(191, 189, 180));
            using (Pen p = new Pen(Color.FromArgb(136, 134, 126))) g.DrawRectangle(p, thumb.X, thumb.Y, thumb.Width - 1, thumb.Height - 1);
            using (Pen hi = new Pen(Color.FromArgb(180, 255, 255, 255))) g.DrawLine(hi, thumb.X + 1, thumb.Y + 1, thumb.Right - 2, thumb.Y + 1);
            using (SolidBrush grips = new SolidBrush(Color.FromArgb(110, 128, 126, 117)))
            {
                int gy = thumb.Y + thumb.Height / 2;
                for (int r = -1; r <= 1; r++)
                    for (int c = -1; c <= 1; c++)
                        g.FillRectangle(grips, thumb.X + thumb.Width / 2 + c * 3 - 1, gy + r * 3 - 1, 2, 2);
            }
            g.SmoothingMode = SmoothingMode.Default;
        }

        // ------------------------------------------------------------------
        // Mouse / keyboard
        // ------------------------------------------------------------------
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (draggingThumb)
            {
                Rectangle sb, up, down, track, thumb;
                GetScrollbarMetrics(out sb, out up, out down, out track, out thumb);
                int range = track.Height - thumb.Height;
                if (range > 0 && MaxScroll > 0)
                {
                    int delta = e.Y - dragStartY;
                    SetScroll(dragStartScroll + (int)((long)delta * MaxScroll / range));
                }
                return;
            }
            int hit = IndexAt(e.Location);
            if (hit != hoverIndex)
            {
                hoverIndex = hit;
                Cursor = hit >= 0 ? Cursors.Default : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!draggingThumb && hoverIndex != -1) { hoverIndex = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Left)
            {
                if (e.X >= Width - SBW && MaxScroll > 0)
                {
                    Rectangle sb, up, down, track, thumb;
                    GetScrollbarMetrics(out sb, out up, out down, out track, out thumb);
                    if (up.Contains(e.Location)) { ScrollBy(-(mode == FileListViewMode.Details ? RowH * 3 : CellH)); return; }
                    if (down.Contains(e.Location)) { ScrollBy(mode == FileListViewMode.Details ? RowH * 3 : CellH); return; }
                    if (thumb.Contains(e.Location))
                    {
                        draggingThumb = true; dragStartY = e.Y; dragStartScroll = ScrollOffset;
                        Capture = true; return;
                    }
                    if (track.Contains(e.Location))
                    {
                        ScrollBy(e.Y < thumb.Y ? -ViewportHeight : ViewportHeight);
                        return;
                    }
                    return;
                }
                if (mode == FileListViewMode.Details && e.Y < HeaderH)
                {
                    pressedHeaderColumn = ColumnAtX(e.X);
                    return;
                }
                int idx = IndexAt(e.Location);
                if (idx >= 0)
                {
                    Keys mods = SingleSelect ? Keys.None : ModifierKeys;
                    if ((mods & Keys.Shift) == Keys.Shift)
                    {
                        int start = anchorIndex >= 0 ? anchorIndex : (focusedIndex >= 0 ? focusedIndex : idx);
                        if ((mods & Keys.Control) != Keys.Control) selected.Clear();
                        int lo = Math.Min(start, idx), hi = Math.Max(start, idx);
                        for (int i = lo; i <= hi; i++) selected.Add(i);
                        focusedIndex = idx;
                    }
                    else if ((mods & Keys.Control) == Keys.Control)
                    {
                        if (selected.Contains(idx)) selected.Remove(idx); else selected.Add(idx);
                        focusedIndex = idx; anchorIndex = idx;
                    }
                    else
                    {
                        if (!(selected.Count == 1 && selected.Contains(idx))) { selected.Clear(); selected.Add(idx); }
                        focusedIndex = idx; anchorIndex = idx;
                    }
                    Invalidate();
                    RaiseSelectionChanged();
                }
                else
                {
                    if ((ModifierKeys & (Keys.Control | Keys.Shift)) == Keys.None)
                    {
                        selected.Clear(); focusedIndex = -1; anchorIndex = -1;
                        Invalidate();
                        RaiseSelectionChanged();
                    }
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                int idx = IndexAt(e.Location);
                if (idx >= 0 && !selected.Contains(idx))
                {
                    selected.Clear(); selected.Add(idx); focusedIndex = idx; anchorIndex = idx;
                    Invalidate(); RaiseSelectionChanged();
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                if (draggingThumb)
                {
                    draggingThumb = false; Capture = false;
                    return;
                }
                if (mode == FileListViewMode.Details && pressedHeaderColumn >= 0)
                {
                    int col = pressedHeaderColumn;
                    pressedHeaderColumn = -1;
                    if (e.Y < HeaderH && ColumnAtX(e.X) == col && HeaderClicked != null) HeaderClicked(col);
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                if (e.X >= Width - SBW && MaxScroll > 0) return;
                int idx = IndexAt(e.Location);
                ExplorerEntry ent = (idx >= 0 && idx < entries.Count) ? entries[idx] : null;
                if (ContextRequested != null) ContextRequested(ent, PointToScreen(e.Location));
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left) return;
            if (e.X >= Width - SBW && MaxScroll > 0) return;
            if (mode == FileListViewMode.Details && e.Y < HeaderH) return;
            int idx = IndexAt(e.Location);
            if (idx >= 0 && idx < entries.Count && OpenRequested != null) OpenRequested(entries[idx]);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (MaxScroll <= 0) return;
            int step = mode == FileListViewMode.Details ? RowH * 3 : CellH;
            ScrollBy(e.Delta > 0 ? -step : step);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys code = keyData & Keys.KeyCode;
            if (code == Keys.Up || code == Keys.Down || code == Keys.Left || code == Keys.Right || code == Keys.Home || code == Keys.End || code == Keys.PageUp || code == Keys.PageDown || code == Keys.Enter) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (entries.Count == 0) return;
            int current = focusedIndex >= 0 ? focusedIndex : 0;
            int next = current;
            bool move = false;
            if (e.KeyCode == Keys.Enter) { if (focusedIndex >= 0 && OpenRequested != null) OpenRequested(entries[focusedIndex]); e.Handled = true; return; }
            if (e.KeyCode == Keys.Space)
            {
                if (focusedIndex >= 0)
                {
                    if (!selected.Remove(focusedIndex)) { selected.Add(focusedIndex); anchorIndex = focusedIndex; }
                    Invalidate(); RaiseSelectionChanged();
                }
                e.Handled = true; return;
            }
            if (e.KeyCode == Keys.A && e.Control) { SelectAll(); e.Handled = true; e.SuppressKeyPress = true; return; }
            if (e.KeyCode == Keys.Home) { next = 0; move = true; }
            else if (e.KeyCode == Keys.End) { next = entries.Count - 1; move = true; }
            else if (e.KeyCode == Keys.PageUp) { next = Math.Max(0, current - Math.Max(1, ViewportHeight / RowH)); move = true; }
            else if (e.KeyCode == Keys.PageDown) { next = Math.Min(entries.Count - 1, current + Math.Max(1, ViewportHeight / RowH)); move = true; }
            else if (mode == FileListViewMode.Details)
            {
                if (e.KeyCode == Keys.Up) { next = current - 1; move = true; }
                else if (e.KeyCode == Keys.Down) { next = current + 1; move = true; }
                else if (e.KeyCode == Keys.Left && (focusedIndex < 0 || anchorIndex < 0)) { next = current - 1; move = true; }
                else if (e.KeyCode == Keys.Right && (focusedIndex < 0 || anchorIndex < 0)) { next = current + 1; move = true; }
            }
            else
            {
                int cols = IconColumns;
                if (e.KeyCode == Keys.Up) { next = current - cols; move = true; }
                else if (e.KeyCode == Keys.Down) { next = current + cols; move = true; }
                else if (e.KeyCode == Keys.Left) { next = current - 1; move = true; }
                else if (e.KeyCode == Keys.Right) { next = current + 1; move = true; }
            }
            if (move)
            {
                if (next < 0 || next >= entries.Count) { e.Handled = true; return; }
                if (e.Shift && !SingleSelect)
                {
                    if (anchorIndex < 0) anchorIndex = focusedIndex >= 0 ? focusedIndex : current;
                    if (focusedIndex < 0 || selected.Count == 0) { selected.Clear(); selected.Add(anchorIndex); }
                    int lo = Math.Min(anchorIndex, focusedIndex >= 0 ? focusedIndex : anchorIndex);
                    int hi = Math.Max(anchorIndex, focusedIndex >= 0 ? focusedIndex : anchorIndex);
                    if (next >= lo && next < hi)
                    {
                        selected.Remove(hi);
                    }
                    else selected.Add(next);
                    focusedIndex = next;
                }
                else
                {
                    selected.Clear(); selected.Add(next); focusedIndex = next; anchorIndex = next;
                }
                EnsureVisible(next);
                Invalidate();
                RaiseSelectionChanged();
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); hoverIndex = -1; Invalidate(); }
    }

    internal class TaskLink
    {
        public string Text;
        public Action Action;
        public bool Bold;
        public TaskLink(string text, Action action) { Text = text; Action = action; }
        public TaskLink(string text, bool bold, Action action) { Text = text; Action = action; Bold = bold; }
    }

    internal class TaskCard
    {
        public string Title;
        public List<TaskLink> Links = new List<TaskLink>();
        public string DetailsTitle;
        public List<string> DetailsLines = new List<string>();
        public bool IsDetails;
    }

    internal class ExplorerTaskPane : Control
    {
        private class LinkHit { public Rectangle Rect; public TaskLink Link; }
        private readonly List<TaskCard> cards = new List<TaskCard>();
        private readonly List<LinkHit> hits = new List<LinkHit>();
        private int hoverIndex = -1;
        private static readonly Font LinkFont = new Font("宋体", 9f, FontStyle.Regular);
        private static readonly Font LinkBoldFont = new Font("宋体", 9f, FontStyle.Bold);
        private static readonly Font LinkHoverFont = new Font("宋体", 9f, FontStyle.Underline);
        private static readonly Font LinkHoverBoldFont = new Font("宋体", 9f, FontStyle.Bold | FontStyle.Underline);

        public ExplorerTaskPane()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(120, 160, 230);
            Width = 190;
        }

        public void SetCards(List<TaskCard> newCards)
        {
            cards.Clear();
            if (newCards != null) cards.AddRange(newCards);
            hoverIndex = -1;
            Invalidate();
        }

        private int MeasureCard(Graphics g, TaskCard c, int width)
        {
            int h = 27 + 7;
            if (c.IsDetails)
            {
                if (!string.IsNullOrEmpty(c.DetailsTitle)) h += 20;
                foreach (string line in c.DetailsLines)
                {
                    if (line == "-") { h += 8; continue; }
                    Size sz = TextRenderer.MeasureText(g, line, Theme.FontUi, new Size(width - 22, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    h += Math.Max(16, sz.Height + 1);
                }
                h += 8;
            }
            else
            {
                h += c.Links.Count * 21 + 8;
            }
            return h;
        }

        private static void DrawCollapseGlyph(Graphics g, Rectangle r)
        {
            using (SolidBrush wb = new SolidBrush(Color.White)) g.FillEllipse(wb, r);
            using (Pen bp = new Pen(Color.FromArgb(136, 160, 208))) g.DrawEllipse(bp, r.X, r.Y, r.Width - 1, r.Height - 1);
            using (Pen gp = new Pen(Color.FromArgb(14, 61, 150), 1.7f))
            {
                gp.StartCap = LineCap.Round; gp.EndCap = LineCap.Round; gp.LineJoin = LineJoin.Round;
                float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
                g.DrawLines(gp, new PointF[] { new PointF(cx - 4f, cy + 1.5f), new PointF(cx, cy - 2.5f), new PointF(cx + 4f, cy + 1.5f) });
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            // Original XP Explorer task pane: medium cornflower-blue field with pale lavender
            // cards. Colors sampled from the XP Pro "My Computer" screenshot.
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, Width, Math.Max(1, Height + 1)), Color.FromArgb(119, 148, 225), Color.FromArgb(100, 122, 216), LinearGradientMode.Vertical))
                g.FillRectangle(bg, 0, 0, Width, Height);
            using (Pen right = new Pen(Color.FromArgb(83, 108, 188))) g.DrawLine(right, Width - 1, 0, Width - 1, Height);
            using (Pen right2 = new Pen(Color.FromArgb(163, 187, 238))) g.DrawLine(right2, Width - 2, 0, Width - 2, Height);
            hits.Clear();
            int x = 10, cardW = Width - 20;
            int y = 11;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            foreach (TaskCard card in cards)
            {
                int ch = MeasureCard(g, card, cardW);
                if (y + 38 > Height) break;
                if (y + ch > Height) ch = Math.Max(42, Height - y - 8);
                Rectangle cardRect = new Rectangle(x, y, cardW, ch);
                Rectangle headRect = new Rectangle(x, y, cardW, 27);
                Rectangle bodyRect = new Rectangle(x, y + 27, cardW, ch - 27);
                using (GraphicsPath full = Theme.RoundRect(new RectangleF(x, y, cardW, ch), 5f))
                using (LinearGradientBrush body = new LinearGradientBrush(new Rectangle(bodyRect.X, bodyRect.Y, bodyRect.Width, bodyRect.Height + 1), Color.FromArgb(222, 231, 251), Color.FromArgb(212, 222, 247), LinearGradientMode.Vertical))
                {
                    g.FillPath(body, full);
                    using (Pen pen = new Pen(Color.FromArgb(124, 146, 207))) g.DrawPath(pen, full);
                }
                using (GraphicsPath hp = new GraphicsPath())
                {
                    hp.AddArc(headRect.X, headRect.Y, 10, 10, 180, 90);
                    hp.AddArc(headRect.Right - 10, headRect.Y, 10, 10, 270, 90);
                    hp.AddLine(headRect.Right, headRect.Y + 27, headRect.X, headRect.Y + 27);
                    hp.CloseFigure();
                    using (LinearGradientBrush hb = new LinearGradientBrush(new Rectangle(headRect.X, headRect.Y, headRect.Width, 28), Color.White, Color.FromArgb(220, 232, 251), LinearGradientMode.Vertical)) g.FillPath(hb, hp);
                    using (Pen pen = new Pen(Color.FromArgb(166, 186, 226))) g.DrawPath(pen, hp);
                }
                using (Pen hi = new Pen(Color.White)) g.DrawLine(hi, x + 2, y + 1, x + cardW - 3, y + 1);
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(21, 77, 176)))
                using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                {
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    g.DrawString(card.Title, Theme.FontUiBold, tb, new RectangleF(x + 11, y + 5, cardW - 44, 18), sf);
                }
                DrawCollapseGlyph(g, new Rectangle(x + cardW - 25, y + 5, 18, 18));
                int cy = y + 27 + 7;
                if (card.IsDetails)
                {
                    if (!string.IsNullOrEmpty(card.DetailsTitle))
                    {
                        using (SolidBrush db = new SolidBrush(Theme.ControlText))
                        using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                        {
                            sf.Trimming = StringTrimming.EllipsisCharacter;
                            g.DrawString(card.DetailsTitle, Theme.FontUiBold, db, new RectangleF(x + 11, cy, cardW - 22, 18), sf);
                        }
                        cy += 19;
                    }
                    using (SolidBrush db = new SolidBrush(Color.FromArgb(28, 32, 42)))
                    {
                        foreach (string line in card.DetailsLines)
                        {
                            if (cy + 14 > y + ch - 4) break;
                            if (line == "-") { using (Pen sep = new Pen(Color.FromArgb(177, 193, 230))) g.DrawLine(sep, x + 11, cy + 3, x + cardW - 12, cy + 3); cy += 8; continue; }
                            Size sz = TextRenderer.MeasureText(g, line, Theme.FontUi, new Size(cardW - 22, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                            g.DrawString(line, Theme.FontUi, db, new RectangleF(x + 11, cy, cardW - 22, Math.Max(16, sz.Height + 1)), new StringFormat());
                            cy += Math.Max(16, sz.Height + 1);
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < card.Links.Count; i++)
                    {
                        TaskLink link = card.Links[i];
                        Rectangle hr = new Rectangle(x + 4, cy, cardW - 8, 21);
                        bool hot = hits.Count == hoverIndex;
                        if (hot)
                        {
                            using (LinearGradientBrush hb = new LinearGradientBrush(new Rectangle(hr.X, hr.Y, hr.Width, hr.Height + 1), Color.FromArgb(247, 251, 255), Color.FromArgb(220, 235, 255), LinearGradientMode.Vertical)) g.FillRectangle(hb, hr);
                            using (Pen hp = new Pen(Color.FromArgb(166, 195, 234))) g.DrawRectangle(hp, hr.X, hr.Y, hr.Width - 1, hr.Height - 1);
                        }
                        Color lc = hot ? Color.FromArgb(198, 72, 8) : Color.FromArgb(33, 93, 198);
                        Font lf = hot ? (link.Bold ? LinkHoverBoldFont : LinkHoverFont) : (link.Bold ? LinkBoldFont : LinkFont);
                        using (SolidBrush lb = new SolidBrush(lc))
                        using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                        {
                            sf.LineAlignment = StringAlignment.Center;
                            sf.Trimming = StringTrimming.EllipsisCharacter;
                            g.DrawString(link.Text, lf, lb, new RectangleF(hr.X + 9, hr.Y, hr.Width - 11, hr.Height), sf);
                        }
                        LinkHit hit = new LinkHit();
                        hit.Rect = hr; hit.Link = link;
                        hits.Add(hit);
                        cy += 21;
                    }
                }
                y += ch + 9;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = -1;
            for (int i = 0; i < hits.Count; i++) if (hits[i].Rect.Contains(e.Location)) { hit = i; break; }
            if (hit != hoverIndex)
            {
                hoverIndex = hit;
                Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1) { hoverIndex = -1; Cursor = Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < hits.Count; i++)
            {
                if (hits[i].Rect.Contains(e.Location))
                {
                    TaskLink link = hits[i].Link;
                    if (link.Action != null) link.Action();
                    return;
                }
            }
        }
    }

    internal class ExplorerToolbar : Control
    {
        public event Action<ExplorerToolbarAction> ActionClicked;

        private class HotButton { public ExplorerToolbarAction Action; public Rectangle Rect; public bool Enabled; }
        private readonly List<HotButton> buttons = new List<HotButton>();
        private ExplorerToolbarAction hoverAction;
        private bool hasHover;
        private ExplorerToolbarAction pressedAction;
        private bool hasPressed;

        public bool CanBack = false, CanForward = false, CanUp = false, TaskPaneVisible = true;

        public ExplorerToolbar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 42;
            BackColor = Color.FromArgb(236, 233, 216);
        }

        private void BuildButtons()
        {
            buttons.Clear();
            // XP Explorer toolbar: graphic + text side by side, compact, with separators before
            // Search and View; Up and View are icon-only dropdown buttons.
            int x = 4;
            AddButton(ExplorerToolbarAction.Back, ref x, 70, "后退", IconKind.Back, CanBack);
            AddButton(ExplorerToolbarAction.Forward, ref x, 78, "前进", IconKind.Forward, CanForward);
            AddButton(ExplorerToolbarAction.Up, ref x, 38, "", IconKind.FolderUp, CanUp);
            x += 4;
            AddButton(ExplorerToolbarAction.Search, ref x, 80, "搜索", IconKind.SearchFolder, true);
            AddButton(ExplorerToolbarAction.Folders, ref x, 82, "文件夹", IconKind.Folders, true);
            x += 4;
            AddButton(ExplorerToolbarAction.View, ref x, 48, "", IconKind.View, true);
        }

        private void AddButton(ExplorerToolbarAction action, ref int x, int width, string text, IconKind icon, bool enabled)
        {
            HotButton b = new HotButton();
            b.Action = action; b.Rect = new Rectangle(x, 2, width, Height - 4); b.Enabled = enabled;
            buttons.Add(b);
            x += width;
        }

        public void UpdateState(bool back, bool forward, bool up, bool taskPaneVisible)
        {
            CanBack = back; CanForward = forward; CanUp = up; TaskPaneVisible = taskPaneVisible;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            Theme.FillVGrad(g, ClientRectangle, Color.FromArgb(241, 241, 235), Color.FromArgb(238, 237, 229));
            using (Pen bottom = new Pen(Color.FromArgb(216, 210, 189))) g.DrawLine(bottom, 0, Height - 1, Width, Height - 1);
            using (Pen bottom2 = new Pen(Color.FromArgb(255, 255, 252))) g.DrawLine(bottom2, 0, Height - 2, Width, Height - 2);
            using (Pen hi = new Pen(Color.FromArgb(255, 255, 252))) g.DrawLine(hi, 0, 0, Width, 0);
            BuildButtons();
            for (int i = 0; i < buttons.Count; i++)
            {
                HotButton b = buttons[i];
                string label = b.Action == ExplorerToolbarAction.Back ? "后退" : b.Action == ExplorerToolbarAction.Forward ? "前进" : b.Action == ExplorerToolbarAction.Search ? "搜索" : b.Action == ExplorerToolbarAction.Folders ? "文件夹" : string.Empty;
                bool dropdown = b.Action == ExplorerToolbarAction.Back || b.Action == ExplorerToolbarAction.Forward || b.Action == ExplorerToolbarAction.View;
                IconKind ik = b.Action == ExplorerToolbarAction.Back ? IconKind.Back : b.Action == ExplorerToolbarAction.Forward ? IconKind.Forward : b.Action == ExplorerToolbarAction.Up ? IconKind.FolderUp : b.Action == ExplorerToolbarAction.Search ? IconKind.SearchFolder : b.Action == ExplorerToolbarAction.Folders ? IconKind.Folders : IconKind.View;
                bool hot = hasHover && hoverAction == b.Action && b.Enabled;
                bool pressed = hasPressed && pressedAction == b.Action && b.Enabled;
                if (hot)
                {
                    Rectangle hr = new Rectangle(b.Rect.X, 3, b.Rect.Width, Height - 8);
                    using (GraphicsPath p = Theme.RoundRect(new RectangleF(hr.X, hr.Y, hr.Width, hr.Height), 3f))
                    {
                        using (LinearGradientBrush hb = new LinearGradientBrush(new Rectangle(hr.X, hr.Y, hr.Width, hr.Height + 1), Color.FromArgb(255, 255, 250), pressed ? Color.FromArgb(255, 222, 145) : Color.FromArgb(255, 237, 181), LinearGradientMode.Vertical)) g.FillPath(hb, p);
                        using (Pen pen = new Pen(Color.FromArgb(232, 170, 68))) g.DrawPath(pen, p);
                    }
                }
                Image icon = XpIcons.Get(ik, 24);
                Rectangle ir;
                if (label.Length == 0) ir = new Rectangle(b.Rect.X + (b.Rect.Width - 24 - (dropdown ? 8 : 0)) / 2, (Height - 24) / 2 - 1, 24, 24);
                else ir = new Rectangle(b.Rect.X + 3, (Height - 24) / 2 - 1, 24, 24);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                if (b.Enabled) g.DrawImage(icon, ir);
                else
                {
                    using (ImageAttributes ia = new ImageAttributes())
                    {
                        ColorMatrix cm = new ColorMatrix(new float[][] {
                            new float[] { 0.30f, 0.30f, 0.30f, 0, 0 }, new float[] { 0.30f, 0.30f, 0.30f, 0, 0 }, new float[] { 0.30f, 0.30f, 0.30f, 0, 0 },
                            new float[] { 0, 0, 0, 0.42f, 0 }, new float[] { 0.36f, 0.36f, 0.36f, 0, 1 } });
                        ia.SetColorMatrix(cm);
                        g.DrawImage(icon, new Rectangle(ir.X, ir.Y, ir.Width, ir.Height), 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, ia);
                    }
                }
                Color tc = b.Enabled ? Theme.ControlText : Color.FromArgb(148, 147, 141);
                if (label.Length > 0)
                {
                    TextRenderer.DrawText(g, label, Theme.FontUi, new Rectangle(ir.Right + 2, 0, b.Rect.Width - 28, Height - 1), tc, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                }
                if (dropdown)
                {
                    using (SolidBrush db = new SolidBrush(b.Enabled ? Color.FromArgb(54, 61, 73) : Color.FromArgb(155, 155, 150)))
                    {
                        float ax = ir.Right + (label.Length > 0 ? 6 : 2);
                        float ay = Height / 2f;
                        g.FillPolygon(db, new PointF[] { new PointF(ax, ay - 1.5f), new PointF(ax + 3.5f, ay + 2f), new PointF(ax + 7f, ay - 1.5f) });
                    }
                }
            }
        }

        private HotButton Hit(Point p)
        {
            BuildButtons();
            foreach (HotButton b in buttons) if (b.Rect.Contains(p)) return b;
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            HotButton b = Hit(e.Location);
            bool nh = b != null && b.Enabled;
            ExplorerToolbarAction na = nh ? b.Action : ExplorerToolbarAction.Back;
            if (nh != hasHover || (nh && na != hoverAction))
            {
                hasHover = nh; hoverAction = na;
                Cursor = nh ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hasHover) { hasHover = false; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            HotButton b = Hit(e.Location);
            if (b != null && b.Enabled) { hasPressed = true; pressedAction = b.Action; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            if (hasPressed)
            {
                ExplorerToolbarAction pa = pressedAction;
                hasPressed = false;
                HotButton b = Hit(e.Location);
                Invalidate();
                if (b != null && b.Enabled && b.Action == pa && ActionClicked != null) ActionClicked(pa);
            }
        }
    }

    internal class ExplorerAddressBar : Control
    {
        public event Action<string> GoRequested;
        public event Action<Point> DropRequested;
        private readonly XpTextBox box;
        private Rectangle fieldRect, arrowRect, goRect;
        private bool hoverArrow, hoverGo, pressedGo, pressedArrow;

        public ExplorerAddressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 28;
            BackColor = Theme.WindowBg;
            box = new XpTextBox();
            box.Height = 22;
            box.Font = Theme.CloneFont(Theme.FontUi);
            box.Input.Font = Theme.CloneFont(Theme.FontUi);
            Controls.Add(box);
            box.Input.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true; e.SuppressKeyPress = true;
                    if (GoRequested != null) GoRequested(box.Text);
                }
            };
        }

        public void SetAddress(string text)
        {
            box.Text = text ?? string.Empty;
            box.Input.SelectionStart = 0;
            box.Input.SelectionLength = 0;
        }

        public void FocusAddress()
        {
            box.Input.Focus();
            box.SelectAll();
        }

        public bool ContainsInputFocus { get { return box.Input.Focused || box.Focused; } }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutChildren();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            LayoutChildren();
        }

        private void LayoutChildren()
        {
            if (box == null) return;
            int bw = Math.Max(40, Width - 44 - 74 - 24);
            fieldRect = new Rectangle(44, 3, bw + 24, 22);
            arrowRect = new Rectangle(44 + bw, 4, 22, 20);
            goRect = new Rectangle(Width - 64, 3, 56, 22);
            box.SetBounds(45, 4, bw, 20);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            Theme.FillVGrad(g, ClientRectangle, Color.FromArgb(246, 244, 237), Color.FromArgb(228, 225, 212));
            using (Pen bottom = new Pen(Color.FromArgb(193, 189, 176))) g.DrawLine(bottom, 0, Height - 1, Width, Height - 1);
            using (Pen top = new Pen(Color.FromArgb(255, 255, 253))) g.DrawLine(top, 0, 0, Width, 0);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush tb = new SolidBrush(Theme.ControlText))
                g.DrawString("地址", Theme.FontUi, tb, new RectangleF(8, 5, 34, 18), new StringFormat { LineAlignment = StringAlignment.Center });
            // dropdown arrow panel attached to the text box
            using (SolidBrush wb = new SolidBrush(box.Input.Focused ? Color.White : Color.FromArgb(250, 250, 249))) g.FillRectangle(wb, arrowRect.X, arrowRect.Y, arrowRect.Width, arrowRect.Height);
            using (Pen border = new Pen(Color.FromArgb(127, 157, 185))) g.DrawRectangle(border, fieldRect.X, fieldRect.Y, fieldRect.Width - 1, fieldRect.Height - 1);
            if (hoverArrow || pressedArrow)
            {
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(89, 156, 255))) g.FillRectangle(hb, arrowRect.X + 1, arrowRect.Y + 1, arrowRect.Width - 2, arrowRect.Height - 2);
            }
            using (SolidBrush ab = new SolidBrush(hoverArrow || pressedArrow ? Color.White : Color.FromArgb(45, 45, 45)))
                g.FillPolygon(ab, new PointF[] { new PointF(arrowRect.X + 6, arrowRect.Y + 8), new PointF(arrowRect.X + 10.5f, arrowRect.Y + 13), new PointF(arrowRect.X + 15, arrowRect.Y + 8) });
            // Go button
            Rectangle gr = goRect;
            if (pressedGo)
                Theme.FillVGrad(g, gr, Color.FromArgb(203, 218, 239), Color.FromArgb(226, 234, 246));
            else if (hoverGo)
                Theme.FillVGrad(g, gr, Color.FromArgb(255, 250, 224), Color.FromArgb(255, 214, 126));
            else
                Theme.FillVGrad(g, gr, Color.FromArgb(255, 255, 254), Color.FromArgb(224, 222, 213));
            using (Pen bp = new Pen(hoverGo ? Color.FromArgb(232, 157, 48) : Color.FromArgb(132, 131, 124))) g.DrawRectangle(bp, gr.X, gr.Y, gr.Width - 1, gr.Height - 1);
            // green arrow glyph
            using (SolidBrush gb = new SolidBrush(Color.FromArgb(52, 164, 56)))
                g.FillPolygon(gb, new PointF[] { new PointF(gr.X + 7, gr.Y + 7), new PointF(gr.X + 17, gr.Y + 11), new PointF(gr.X + 7, gr.Y + 15) });
            using (Pen gp = new Pen(Color.FromArgb(22, 108, 31))) g.DrawPolygon(gp, new PointF[] { new PointF(gr.X + 7, gr.Y + 7), new PointF(gr.X + 17, gr.Y + 11), new PointF(gr.X + 7, gr.Y + 15) });
            TextRenderer.DrawText(g, "转到", Theme.FontUi, new Rectangle(gr.X + 20, gr.Y, gr.Width - 22, gr.Height), Theme.ControlText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool ha = arrowRect.Contains(e.Location), hg = goRect.Contains(e.Location);
            if (ha != hoverArrow || hg != hoverGo) { hoverArrow = ha; hoverGo = hg; Cursor = ha || hg ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverArrow || hoverGo || pressedArrow || pressedGo)
            {
                hoverArrow = hoverGo = pressedArrow = pressedGo = false;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (arrowRect.Contains(e.Location)) { pressedArrow = true; Invalidate(); }
            else if (goRect.Contains(e.Location)) { pressedGo = true; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            bool wasArrow = pressedArrow, wasGo = pressedGo;
            pressedArrow = pressedGo = false;
            Invalidate();
            if (wasArrow && arrowRect.Contains(e.Location) && DropRequested != null) DropRequested(PointToScreen(new Point(arrowRect.X + 2, arrowRect.Bottom + 2)));
            else if (wasGo && goRect.Contains(e.Location) && GoRequested != null) GoRequested(box.Text);
        }
    }

    internal class ExplorerStatusBar : Control
    {
        private string leftText = string.Empty;
        private string rightText = string.Empty;

        public ExplorerStatusBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 22;
            BackColor = Theme.WindowBg;
        }

        public void SetText(string left, string right)
        {
            if (leftText == left && rightText == right) return;
            leftText = left ?? string.Empty; rightText = right ?? string.Empty;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            Theme.FillVGrad(g, ClientRectangle, Color.FromArgb(243, 241, 233), Color.FromArgb(229, 226, 213));
            using (Pen top = new Pen(Color.FromArgb(183, 179, 164))) g.DrawLine(top, 0, 0, Width, 0);
            using (Pen hi = new Pen(Color.FromArgb(255, 255, 252))) g.DrawLine(hi, 0, 1, Width, 1);
            int rw = 186;
            Rectangle left = new Rectangle(2, 3, Math.Max(10, Width - rw - 6), Height - 5);
            Rectangle right = new Rectangle(Width - rw, 3, rw - 3, Height - 5);
            using (Pen pb = new Pen(Color.FromArgb(164, 161, 149))) { g.DrawRectangle(pb, left.X, left.Y, left.Width - 1, left.Height - 1); g.DrawRectangle(pb, right.X, right.Y, right.Width - 1, right.Height - 1); }
            using (Pen pw = new Pen(Color.FromArgb(255, 255, 252))) { g.DrawLine(pw, left.X + 1, left.Y + 1, left.Right - 2, left.Y + 1); g.DrawLine(pw, right.X + 1, right.Y + 1, right.Right - 2, right.Y + 1); }
            TextRenderer.DrawText(g, leftText, Theme.FontUi, new Rectangle(left.X + 5, left.Y, left.Width - 10, left.Height), Theme.ControlText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, rightText, Theme.FontUi, new Rectangle(right.X + 5, right.Y, right.Width - 10, right.Height), Theme.ControlText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            // size grip dots in the bottom right corner
            using (SolidBrush db = new SolidBrush(Color.FromArgb(155, 151, 137)))
            {
                for (int r = 0; r < 3; r++) for (int c = 0; c < 3 - r; c++) g.FillRectangle(db, Width - 7 - c * 3, Height - 5 - r * 3, 2, 2);
            }
        }
    }
}
