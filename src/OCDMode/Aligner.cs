﻿using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace OCDMode
{
    // Masaustundeki (Explorer'in SysListView32 penceresi) SECILI ikonlari okuyup yeniden konumlar.
    static class Aligner
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string w);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string w);
        delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int StrCmpLogicalW(string a, string b);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint pid);
        [DllImport("kernel32.dll")] static extern IntPtr VirtualAllocEx(IntPtr p, IntPtr a, UIntPtr s, uint t, uint pr);
        [DllImport("kernel32.dll")] static extern bool VirtualFreeEx(IntPtr p, IntPtr a, UIntPtr s, uint t);
        [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr p, IntPtr a, byte[] b, int s, out IntPtr r);
        [DllImport("kernel32.dll")] static extern bool WriteProcessMemory(IntPtr p, IntPtr a, byte[] b, int s, out IntPtr w);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        const int LVM_GETITEMCOUNT    = 0x1004;
        const int LVM_SETITEMPOSITION = 0x100F;
        const int LVM_GETITEMPOSITION = 0x1010;
        const int LVM_GETITEMSTATE    = 0x102C;
        const int LVM_GETITEMSPACING  = 0x1033;
        const int LVM_GETITEMTEXTW    = 0x1073;
        const int LVIS_SELECTED       = 2;

        class Item
        {
            public int Idx, X, Y, Col, Row;
            public bool Sel;
            public string Name = "";
            public bool HasFile;
            public long Size = -1;
            public DateTime Date = DateTime.MinValue;
            public int TypeRank = 3;      // 0 klasor, 1 klasor kisayolu, 2 dosya, 3 bilinmiyor
            public string TypeExt = "";
        }

        class Cmp : IComparer<Item>
        {
            readonly Comparison<Item> f;
            public Cmp(Comparison<Item> f) { this.f = f; }
            public int Compare(Item a, Item b) { return f(a, b); }
        }

        static IntPtr FindListView()
        {
            IntPtr defView = FindWindowEx(FindWindow("Progman", null), IntPtr.Zero, "SHELLDLL_DefView", null);
            if (defView == IntPtr.Zero)
            {
                // Duvar kagidi slayt gosterisi vb. durumlarda DefView bir WorkerW altina tasinir
                EnumWindows((h, l) =>
                {
                    IntPtr d = FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null);
                    if (d != IntPtr.Zero) { defView = d; return false; }
                    return true;
                }, IntPtr.Zero);
            }
            if (defView == IntPtr.Zero) return IntPtr.Zero;
            return FindWindowEx(defView, IntPtr.Zero, "SysListView32", null);
        }

        static long Key(int c, int r) { return (long)(c + 10000) * 100000L + (r + 10000); }

        // Explorer surecinde ayrilan bellege LVITEMW (64-bit yerlesim) yazip ikon adini okur.
        static string ReadItemText(IntPtr proc, IntPtr lv, IntPtr mem, int idx)
        {
            long baseAddr = mem.ToInt64();
            byte[] lvi = new byte[0x58];
            BitConverter.GetBytes(1).CopyTo(lvi, 0);                       // mask = LVIF_TEXT
            BitConverter.GetBytes(idx).CopyTo(lvi, 4);                     // iItem
            BitConverter.GetBytes(0).CopyTo(lvi, 8);                       // iSubItem
            BitConverter.GetBytes(baseAddr + 128).CopyTo(lvi, 0x18);       // pszText
            BitConverter.GetBytes(260).CopyTo(lvi, 0x20);                  // cchTextMax
            IntPtr w;
            WriteProcessMemory(proc, (IntPtr)(baseAddr + 16), lvi, 0x58, out w);
            SendMessage(lv, LVM_GETITEMTEXTW, (IntPtr)idx, (IntPtr)(baseAddr + 16));

            long textAddr = baseAddr + 128;
            byte[] back = new byte[0x58];
            IntPtr r;
            if (ReadProcessMemory(proc, (IntPtr)(baseAddr + 16), back, 0x58, out r))
            {
                long p = BitConverter.ToInt64(back, 0x18);
                if (p != 0) textAddr = p;
            }
            byte[] text = new byte[520];
            if (!ReadProcessMemory(proc, (IntPtr)textAddr, text, 520, out r))
                ReadProcessMemory(proc, (IntPtr)(baseAddr + 128), text, 520, out r);
            string s = Encoding.Unicode.GetString(text);
            int z = s.IndexOf('\0');
            return z >= 0 ? s.Substring(0, z) : s;
        }

        static string ResolveLnk(string path)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return null;
                object sh = Activator.CreateInstance(t);
                object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { path });
                return lnk.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, lnk, null) as string;
            }
            catch { return null; }
        }

        static void ComputeType(Item it, FileSystemInfo fsi)
        {
            if (fsi is DirectoryInfo) { it.TypeRank = 0; it.TypeExt = ""; return; }
            string ext = (fsi.Extension ?? "").ToLowerInvariant();
            if (ext == ".lnk")
            {
                string target = ResolveLnk(fsi.FullName);
                if (!string.IsNullOrEmpty(target))
                {
                    if (Directory.Exists(target)) { it.TypeRank = 1; it.TypeExt = ""; return; }
                    string text = (Path.GetExtension(target) ?? "").ToLowerInvariant();
                    if (text != "") { it.TypeRank = 2; it.TypeExt = text; return; }
                }
            }
            it.TypeRank = 2;
            it.TypeExt = ext;
        }

        // Ikon adlarini kullanicinin ve ortak masaustu klasorundeki dosyalarla eslestirir.
        static void AttachFileInfo(List<Item> items)
        {
            var byFull = new Dictionary<string, FileSystemInfo>(StringComparer.OrdinalIgnoreCase);
            var byBare = new Dictionary<string, FileSystemInfo>(StringComparer.OrdinalIgnoreCase);
            var dirs = new List<string>
            {
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
            };
            foreach (string dir in dirs)
            {
                try
                {
                    foreach (FileSystemInfo fsi in new DirectoryInfo(dir).GetFileSystemInfos())
                    {
                        if (!byFull.ContainsKey(fsi.Name)) byFull[fsi.Name] = fsi;
                        string bare = fsi is DirectoryInfo ? fsi.Name : Path.GetFileNameWithoutExtension(fsi.Name);
                        if (!byBare.ContainsKey(bare)) byBare[bare] = fsi;
                    }
                }
                catch { }
            }
            foreach (Item it in items)
            {
                FileSystemInfo fsi;
                if (!byFull.TryGetValue(it.Name, out fsi) && !byBare.TryGetValue(it.Name, out fsi)) continue;
                it.HasFile = true;
                it.Date = fsi.LastWriteTime;
                var fi = fsi as FileInfo;
                it.Size = fi != null ? fi.Length : -1;
                ComputeType(it, fsi);
            }
        }

        static List<Item> SortItems(List<Item> list, string sort)
        {
            bool desc = sort.EndsWith("desc");
            Comparison<Item> byName = (a, b) => StrCmpLogicalW(a.Name ?? "", b.Name ?? "");
            Comparison<Item> cmp;
            if (sort.StartsWith("size") || sort.StartsWith("date"))
            {
                bool bySize = sort.StartsWith("size");
                cmp = (a, b) =>
                {
                    // Dosyasi bulunamayanlar (Bu bilgisayar, Geri Donusum Kutusu...) sona, isme gore
                    if (a.HasFile != b.HasFile) return a.HasFile ? -1 : 1;
                    if (!a.HasFile) return byName(a, b);
                    int c = bySize ? a.Size.CompareTo(b.Size) : a.Date.CompareTo(b.Date);
                    if (c == 0) return byName(a, b);
                    return desc ? -c : c;
                };
            }
            else if (sort == "type")
            {
                cmp = (a, b) =>
                {
                    if (a.HasFile != b.HasFile) return a.HasFile ? -1 : 1;
                    if (!a.HasFile) return byName(a, b);
                    int c = a.TypeRank.CompareTo(b.TypeRank);
                    if (c == 0) c = string.Compare(a.TypeExt, b.TypeExt, StringComparison.OrdinalIgnoreCase);
                    if (c == 0) c = byName(a, b);
                    return c;
                };
            }
            else
            {
                cmp = (a, b) => { int c = byName(a, b); return desc ? -c : c; };
            }
            return list.OrderBy(x => x, new Cmp(cmp)).ToList();
        }

        static void Move(IntPtr lv, int idx, int x, int y)
        {
            IntPtr lp = (IntPtr)(((y & 0xFFFF) << 16) | (x & 0xFFFF));
            SendMessage(lv, LVM_SETITEMPOSITION, (IntPtr)idx, lp);
        }

        public static string Run(string layout, string sort)
        {
            return Run(layout, sort, 0, 0, false);
        }

        public static string Run(string layout, string sort, int gridRows, int gridCols, bool fillByColumn)
        {
            SetProcessDPIAware();
            string[] layouts = { "auto", "row", "col", "square", "two", "grid", "keep" };
            string[] sorts = { "none", "name-asc", "name-desc", "size-asc", "size-desc", "date-asc", "date-desc", "type" };
            if (Array.IndexOf(layouts, layout) < 0) layout = "auto";
            if (Array.IndexOf(sorts, sort) < 0) sort = "name-asc";
            if (layout == "keep" && sort == "none") return null;

            IntPtr lv = FindListView();
            if (lv == IntPtr.Zero) return L.T("Masaüstü penceresi bulunamadı.", "Could not find the desktop window.");

            int count = (int)SendMessage(lv, LVM_GETITEMCOUNT, IntPtr.Zero, IntPtr.Zero);
            int sp = (int)SendMessage(lv, LVM_GETITEMSPACING, IntPtr.Zero, IntPtr.Zero);
            int cw = sp & 0xFFFF, ch = (sp >> 16) & 0xFFFF;
            if (cw <= 0 || ch <= 0) { cw = 75; ch = 100; }

            int clientW = 100000, clientH = 100000;
            RECT rc;
            if (GetClientRect(lv, out rc) && rc.Right > 0 && rc.Bottom > 0) { clientW = rc.Right; clientH = rc.Bottom; }

            uint pid;
            GetWindowThreadProcessId(lv, out pid);
            IntPtr proc = OpenProcess(0x0008 | 0x0010 | 0x0020, false, pid); // VM_OPERATION | VM_READ | VM_WRITE
            if (proc == IntPtr.Zero) return L.T("Explorer sürecine erişilemedi.", "Could not access the Explorer process.");
            IntPtr mem = VirtualAllocEx(proc, IntPtr.Zero, (UIntPtr)1024UL, 0x3000, 0x04);

            try
            {
                var items = new List<Item>();
                byte[] buf = new byte[8];
                for (int i = 0; i < count; i++)
                {
                    int st = (int)SendMessage(lv, LVM_GETITEMSTATE, (IntPtr)i, (IntPtr)LVIS_SELECTED);
                    SendMessage(lv, LVM_GETITEMPOSITION, (IntPtr)i, mem);
                    IntPtr rd;
                    ReadProcessMemory(proc, mem, buf, 8, out rd);
                    var it = new Item
                    {
                        Idx = i,
                        X = BitConverter.ToInt32(buf, 0),
                        Y = BitConverter.ToInt32(buf, 4),
                        Sel = (st & LVIS_SELECTED) != 0
                    };
                    if (it.Sel && sort != "none") it.Name = ReadItemText(proc, lv, mem, i);
                    items.Add(it);
                }

                var sel = items.Where(it => it.Sel).ToList();
                if (sel.Count < 2)
                    return L.T("En az 2 ikon seçili olmalı. Masaüstünde ikonları seç (Ctrl+tık veya kutu çizerek) ve tekrar dene.",
                               "Select at least 2 icons on the desktop (Ctrl+click or drag a box) and try again.");

                if (sort.StartsWith("size") || sort.StartsWith("date") || sort == "type")
                    AttachFileInfo(sel);

                int minX = sel.Min(it => it.X), minY = sel.Min(it => it.Y);
                foreach (var it in sel)
                {
                    it.Col = (int)Math.Round((it.X - minX) / (double)cw);
                    it.Row = (int)Math.Round((it.Y - minY) / (double)ch);
                }
                // Mevcut gorsel sira: once satir, sonra soldan saga
                var visual = sel.OrderBy(it => it.Row).ThenBy(it => it.X).ToList();
                var ordered = sort == "none" ? visual : SortItems(visual, sort);

                if (layout == "keep")
                {
                    // Yerler ayni kalir, ikonlar siralamaya gore bu yerlere dagitilir
                    for (int i = 0; i < ordered.Count; i++)
                        Move(lv, ordered[i].Idx, visual[i].X, visual[i].Y);
                    return null;
                }

                int n = sel.Count;
                int rowSpan = sel.Max(it => it.Row) - sel.Min(it => it.Row);
                int colSpan = sel.Max(it => it.Col) - sel.Min(it => it.Col);

                string mode = layout;
                if (layout == "auto")
                {
                    if (rowSpan == 0) mode = "row";
                    else if (colSpan == 0) mode = "col";
                    else if (n <= 3) mode = "row";
                    else mode = "square";
                }

                int maxCols = Math.Max(1, clientW / cw);
                int maxRows = Math.Max(1, clientH / ch);
                int cols, rows;
                bool byCol = false;

                switch (mode)
                {
                    case "row":
                        cols = n; rows = 1;
                        break;
                    case "col":
                        cols = 1; rows = n; byCol = true;
                        break;
                    case "two":
                        rows = Math.Min(2, n);
                        cols = (int)Math.Ceiling(n / (double)rows);
                        break;
                    case "grid":
                        if (gridRows <= 0 && gridCols <= 0)
                        {
                            rows = Math.Max(1, (int)Math.Round(Math.Sqrt(n)));
                            cols = (int)Math.Ceiling(n / (double)rows);
                        }
                        else if (gridRows <= 0)
                        {
                            cols = gridCols;
                            rows = (int)Math.Ceiling(n / (double)cols);
                        }
                        else if (gridCols <= 0)
                        {
                            rows = gridRows;
                            cols = (int)Math.Ceiling(n / (double)rows);
                        }
                        else
                        {
                            rows = gridRows; cols = gridCols;
                            if (rows * cols < n)
                                return L.T(rows + " satır × " + cols + " sütun = " + (rows * cols) + " yer var, ama " + n +
                                           " ikon seçili. Satır ya da sütun sayısını artır.",
                                           rows + " rows × " + cols + " columns = " + (rows * cols) + " slots, but " + n +
                                           " icons are selected. Increase the rows or columns.");
                        }
                        if (cols > maxCols || rows > maxRows)
                            return L.T("Bu grid ekrana sığmıyor (ekrana en fazla " + maxCols + " sütun ve " + maxRows + " satır sığıyor).",
                                       "This grid doesn't fit on the screen (at most " + maxCols + " columns and " + maxRows + " rows fit).");
                        byCol = fillByColumn;
                        break;
                    default: // square
                        rows = Math.Max(1, (int)Math.Round(Math.Sqrt(n)));
                        cols = (int)Math.Ceiling(n / (double)rows);
                        break;
                }

                // Ekrana sigmayan tek satir/sutunlari kir
                if (mode != "grid")
                {
                    if (byCol)
                    {
                        if (rows > maxRows) { rows = maxRows; cols = (int)Math.Ceiling(n / (double)rows); }
                    }
                    else if (cols > maxCols) { cols = maxCols; rows = (int)Math.Ceiling(n / (double)cols); }
                }

                // Grid'in sol ust kosesi: secimin sol ustu, ama ekrandan tasmayacak sekilde
                int originX = Math.Max(0, Math.Min(minX, clientW - cols * cw));
                int originY = Math.Max(0, Math.Min(minY, clientH - rows * ch));

                // Secili olmayan ikonlarin kapladigi hucreler dolu sayilir
                var occ = new HashSet<long>();
                foreach (var it in items.Where(it => !it.Sel))
                    occ.Add(Key((int)Math.Round((it.X - originX) / (double)cw), (int)Math.Round((it.Y - originY) / (double)ch)));

                for (int k = 0; k < ordered.Count; k++)
                {
                    Item it = ordered[k];
                    int col = byCol ? k / rows : k % cols;
                    int row = byCol ? k % rows : k / cols;

                    // Hedef hucre doluysa en yakin bos hucreyi halka halka ara
                    bool placed = false;
                    for (int d = 0; d < 80 && !placed; d++)
                    for (int dc = -d; dc <= d && !placed; dc++)
                    for (int dr = -d; dr <= d && !placed; dr++)
                    {
                        if (Math.Max(Math.Abs(dc), Math.Abs(dr)) != d) continue;
                        int c = col + dc, r = row + dr;
                        int x = originX + c * cw, y = originY + r * ch;
                        if (x < 0 || y < 0 || x + cw > clientW || y + ch > clientH) continue;
                        if (occ.Contains(Key(c, r))) continue;
                        occ.Add(Key(c, r));
                        Move(lv, it.Idx, x, y);
                        placed = true;
                    }
                }
                return null;
            }
            finally
            {
                VirtualFreeEx(proc, mem, UIntPtr.Zero, 0x8000);
                CloseHandle(proc);
            }
        }
    }
}
