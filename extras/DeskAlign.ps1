# DeskAlign - Sadece SECILI masaustu ikonlarini kendi aralarinda hizalar.
#
# Kullanim:
#   DeskAlign.ps1                 (-Mode auto) akilli mod:
#        - hepsi tek satirdaysa  -> bosluksuz art arda yan yana dizer
#        - hepsi tek sutundaysa  -> bosluksuz alt alta dizer
#        - 3 ve altinda          -> yan yana
#        - digerleri             -> karemsi grid (4->2x2, 9->3x3, 12->3x4, 20->4x5 ...)
#   DeskAlign.ps1 -Cols 5         grid'in sutun sayisini kendin belirle
#   DeskAlign.ps1 -Mode snap      sadece kaymalari duzelt, dizilimi koru
#
# Grid sol ust kosesi, secili ikonlarin kapladigi alanin sol ust kosesidir.
# NOT: Masaustunde sag tik > Goruntule > "Simgeleri otomatik duzenle" KAPALI olmali.

param(
    [ValidateSet('auto','snap')]
    [string]$Mode = 'auto',
    [int]$Cols = 0
)

Add-Type -AssemblyName System.Windows.Forms

$code = @'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

public static class DeskAlign
{
    [DllImport("user32.dll")] static extern IntPtr FindWindow(string c, string w);
    [DllImport("user32.dll")] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string w);
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint pid);
    [DllImport("kernel32.dll")] static extern IntPtr VirtualAllocEx(IntPtr p, IntPtr a, UIntPtr s, uint t, uint pr);
    [DllImport("kernel32.dll")] static extern bool VirtualFreeEx(IntPtr p, IntPtr a, UIntPtr s, uint t);
    [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr p, IntPtr a, byte[] b, int s, out IntPtr r);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

    const int LVM_GETITEMCOUNT   = 0x1004;
    const int LVM_SETITEMPOSITION = 0x100F;
    const int LVM_GETITEMPOSITION = 0x1010;
    const int LVM_GETITEMSTATE   = 0x102C;
    const int LVM_GETITEMSPACING = 0x1033;
    const int LVIS_SELECTED = 2;

    class Item { public int Idx, X, Y, Col, Row; public bool Sel; }

    static IntPtr FindListView()
    {
        IntPtr defView = FindWindowEx(FindWindow("Progman", null), IntPtr.Zero, "SHELLDLL_DefView", null);
        if (defView == IntPtr.Zero)
        {
            EnumWindows(delegate(IntPtr h, IntPtr l)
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

    public static string Run(string mode, int forceCols)
    {
        IntPtr lv = FindListView();
        if (lv == IntPtr.Zero) return "Masaustu penceresi bulunamadi.";

        int count = (int)SendMessage(lv, LVM_GETITEMCOUNT, IntPtr.Zero, IntPtr.Zero);
        int sp = (int)SendMessage(lv, LVM_GETITEMSPACING, IntPtr.Zero, IntPtr.Zero);
        int cw = sp & 0xFFFF, ch = (sp >> 16) & 0xFFFF;
        if (cw <= 0 || ch <= 0) { cw = 75; ch = 100; }

        uint pid; GetWindowThreadProcessId(lv, out pid);
        IntPtr proc = OpenProcess(0x0008 | 0x0010 | 0x0020, false, pid);
        if (proc == IntPtr.Zero) return "Explorer surecine erisilemedi.";
        IntPtr mem = VirtualAllocEx(proc, IntPtr.Zero, (UIntPtr)8, 0x3000, 0x04);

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
                items.Add(new Item {
                    Idx = i,
                    X = BitConverter.ToInt32(buf, 0),
                    Y = BitConverter.ToInt32(buf, 4),
                    Sel = (st & LVIS_SELECTED) != 0
                });
            }

            var sel = items.Where(it => it.Sel).ToList();
            if (sel.Count < 2) return "En az 2 ikon sec (masaustunde Ctrl+tikla veya kutu cizerek).";

            int minX = sel.Min(it => it.X), minY = sel.Min(it => it.Y);
            int maxY = sel.Max(it => it.Y);

            var occ = new HashSet<long>();
            foreach (var it in items.Where(it => !it.Sel))
                occ.Add(Key((int)Math.Round((it.X - minX) / (double)cw), (int)Math.Round((it.Y - minY) / (double)ch)));

            foreach (var it in sel)
            {
                it.Col = (int)Math.Round((it.X - minX) / (double)cw);
                it.Row = (int)Math.Round((it.Y - minY) / (double)ch);
            }
            sel = sel.OrderBy(it => it.Col).ThenBy(it => it.Row).ToList();

            if (mode == "auto")
            {
                int n = sel.Count;
                int rowSpan = sel.Max(it => it.Row) - sel.Min(it => it.Row);
                int colSpan = sel.Max(it => it.Col) - sel.Min(it => it.Col);
                int cols, rows;
                if (forceCols > 0) { cols = Math.Min(forceCols, n); rows = (int)Math.Ceiling(n / (double)cols); }
                else if (rowSpan == 0) { cols = n; rows = 1; }
                else if (colSpan == 0) { cols = 1; rows = n; }
                else if (n <= 3) { cols = n; rows = 1; }
                else
                {
                    rows = Math.Max(1, (int)Math.Round(Math.Sqrt(n)));
                    cols = (int)Math.Ceiling(n / (double)rows);
                }
                var ordered = sel.OrderBy(it => it.Row).ThenBy(it => it.X).ToList();
                for (int k = 0; k < ordered.Count; k++) { ordered[k].Col = k % cols; ordered[k].Row = k / cols; }
                sel = ordered;
            }

            foreach (var it in sel)
            {
                bool placed = false;
                for (int d = 0; d < 80 && !placed; d++)
                {
                    for (int dc = -d; dc <= d && !placed; dc++)
                    for (int dr = -d; dr <= d && !placed; dr++)
                    {
                        if (Math.Max(Math.Abs(dc), Math.Abs(dr)) != d) continue;
                        int c = it.Col + dc, r = it.Row + dr;
                        int x = minX + c * cw, y = minY + r * ch;
                        if (x < 0 || y < 0) continue;
                        if (occ.Contains(Key(c, r))) continue;
                        occ.Add(Key(c, r));
                        IntPtr lp = (IntPtr)(((y & 0xFFFF) << 16) | (x & 0xFFFF));
                        SendMessage(lv, LVM_SETITEMPOSITION, (IntPtr)it.Idx, lp);
                        placed = true;
                    }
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
'@

Add-Type -TypeDefinition $code -ReferencedAssemblies System.Core

$result = [DeskAlign]::Run($Mode, $Cols)
if ($result) {
    [System.Windows.Forms.MessageBox]::Show($result, 'DeskAlign') | Out-Null
}
