﻿using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OCDMode
{
    // Kurulum / kaldirma islemleri. Her sey HKCU ve %LOCALAPPDATA% altinda, yonetici izni gerekmez.
    static class Installer
    {
        const string Verb = "OCDMode";
        const string ArpKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\OCDMode";
        // Windows 11'de klasik sag tik menusunu acan bilinen ayar
        const string ClassicClsid = "Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
        const string FsShell = "Software\\Classes\\AllFilesystemObjects\\shell";
        const string BgShell = "Software\\Classes\\DesktopBackground\\Shell";
        const string ShortcutName = "OCD Plus.lnk";

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SHGetFileInfo(string path, uint attr, ref SHFILEINFO fi, uint size, uint flags);

        public static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OCDMode"); }
        }
        public static string InstalledExe { get { return Path.Combine(InstallDir, "OCDMode.exe"); } }
        public static string UninstallerExe { get { return Path.Combine(InstallDir, "Uninstall.exe"); } }

        public static string DesktopShortcutPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), ShortcutName); }
        }

        public static bool IsInstalled()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(BgShell + "\\" + Verb))
                return k != null;
        }

        public static string InstalledVersion()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(ArpKey))
                return k == null ? null : k.GetValue("DisplayVersion") as string;
        }

        // Ayarlar > Uygulamalar listesindeki kayit
        static void WriteArp()
        {
            long size = 0;
            try { foreach (string f in Directory.GetFiles(InstallDir)) size += new FileInfo(f).Length; } catch { }
            using (var k = Registry.CurrentUser.CreateSubKey(ArpKey))
            {
                k.SetValue("DisplayName", AppInfo.Name);
                k.SetValue("DisplayVersion", AppInfo.Version);
                k.SetValue("Publisher", AppInfo.Name);
                k.SetValue("DisplayIcon", "\"" + InstalledExe + "\",0");
                k.SetValue("InstallLocation", InstallDir);
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                k.SetValue("URLInfoAbout", AppInfo.GitHubUrl);
                k.SetValue("HelpLink", AppInfo.GitHubUrl);
                k.SetValue("UninstallString", "\"" + UninstallerExe + "\" /uninstall");
                k.SetValue("QuietUninstallString", "\"" + UninstallerExe + "\" /uninstall /S");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", (int)Math.Max(1L, size / 1024), RegistryValueKind.DWord);
            }
        }

        // Menunun sadece masaustundeki ogelerde cikmasi icin AppliesTo filtresi.
        // Turkce Windows'ta masaustu klasorunun gorunen adi "Masaüstü" oldugu icin onu da ekler.
        static string DesktopAppliesTo()
        {
            string name = "Desktop";
            try
            {
                var fi = new SHFILEINFO();
                SHGetFileInfo(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), 0, ref fi,
                              (uint)Marshal.SizeOf(fi), 0x200 /* SHGFI_DISPLAYNAME */);
                if (!string.IsNullOrEmpty(fi.szDisplayName)) name = fi.szDisplayName;
            }
            catch { }
            string q = "System.ItemFolderNameDisplay:=\"Desktop\"";
            if (!name.Equals("Desktop", StringComparison.OrdinalIgnoreCase))
                q += " OR System.ItemFolderNameDisplay:=\"" + name + "\"";
            return q;
        }

        static void WriteItem(string path, string title, string exe, string cmdArgs, int flags, string applies, bool icon)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(path))
            {
                k.SetValue("", title);
                k.SetValue("MUIVerb", title);
                if (icon) k.SetValue("Icon", "\"" + exe + "\",0");
                if (flags != 0) k.SetValue("CommandFlags", flags, RegistryValueKind.DWord);
                if (applies != null) k.SetValue("AppliesTo", applies);
                k.SetValue("MultiSelectModel", "Player");
                if (cmdArgs != null)
                {
                    using (var c = k.CreateSubKey("command"))
                        c.SetValue("", "\"" + exe + "\" " + cmdArgs);
                }
                else k.SetValue("SubCommands", "");
            }
        }

        static void WriteMenu(string shellRoot, string exe, string applies)
        {
            WriteItem(shellRoot + "\\OCDMode", "OCD MODE", exe, "/align --layout auto --sort name-asc", 0, applies, true);
            WriteItem(shellRoot + "\\OCDPlus", "OCD Plus", exe, "/plus", 0, applies, true);
        }

        static void RemoveMenu(string shellRoot)
        {
            Registry.CurrentUser.DeleteSubKeyTree(shellRoot + "\\OCDMode", false);
            Registry.CurrentUser.DeleteSubKeyTree(shellRoot + "\\OCDPlus", false);
        }

        public static void RestartExplorer()
        {
            var psi = new ProcessStartInfo("taskkill.exe", "/f /im explorer.exe") { CreateNoWindow = true, UseShellExecute = false };
            Process.Start(psi);
            Thread.Sleep(1500);
            if (Process.GetProcessesByName("explorer").Length == 0) Process.Start("explorer.exe");
        }

        // Kendi kopyaladigimiz dosyalarin "internetten indirildi" isaretini kaldirir
        static void Unblock(string path)
        {
            try { File.Delete(path + ":Zone.Identifier"); } catch { }
        }

        // WScript.Shell ile .lnk olusturur (ek referans gerektirmez)
        static void CreateShortcut(string lnkPath, string target, string args, string description)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) return;
            object sh = Activator.CreateInstance(t);
            object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnkPath });
            Type lt = lnk.GetType();
            lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { target });
            lt.InvokeMember("Arguments", BindingFlags.SetProperty, null, lnk, new object[] { args ?? "" });
            lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { Path.GetDirectoryName(target) });
            lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk, new object[] { target + ",0" });
            lt.InvokeMember("Description", BindingFlags.SetProperty, null, lnk, new object[] { description });
            lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
            Marshal.FinalReleaseComObject(lnk);
            Marshal.FinalReleaseComObject(sh);
        }

        static void RemoveDesktopShortcut()
        {
            string path = null;
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(AppInfo.RegKey))
                    if (k != null) path = k.GetValue("DesktopShortcut") as string;
            }
            catch { }
            if (string.IsNullOrEmpty(path)) path = DesktopShortcutPath;
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        public static void Install(bool desktopOnly, bool classicMenu, bool desktopShortcut)
        {
            Directory.CreateDirectory(InstallDir);
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("OCDMode.exe"))
            {
                if (s == null) throw new InvalidOperationException(L.T("Gömülü exe bulunamadı.", "Embedded exe not found."));
                using (FileStream f = File.Create(InstalledExe)) s.CopyTo(f);
            }

            // Kurulumun kendisi kaldirici olarak klasore kopyalanir
            string self = Application.ExecutablePath;
            if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(UninstallerExe), StringComparison.OrdinalIgnoreCase))
                File.Copy(self, UninstallerExe, true);

            Unblock(InstalledExe);
            Unblock(UninstallerExe);
            WriteArp();

            string applies = desktopOnly ? DesktopAppliesTo() : null;
            RemoveMenu(FsShell);
            RemoveMenu(BgShell);
            WriteMenu(FsShell, InstalledExe, applies);
            WriteMenu(BgShell, InstalledExe, null);

            L.Save(); // kurulumda secilen dil; OCD Plus penceresinden sonradan degistirilebilir

            if (desktopShortcut)
            {
                RemoveDesktopShortcut(); // onceki surumun kisayolu kalmasin
                string lnk = DesktopShortcutPath;
                CreateShortcut(lnk, InstalledExe, "/plus", L.T("OCD Plus - masaüstü ikonlarını hizala", "OCD Plus - line up desktop icons"));
                using (var k = Registry.CurrentUser.CreateSubKey(AppInfo.RegKey))
                    k.SetValue("DesktopShortcut", lnk);
            }
            else
            {
                RemoveDesktopShortcut();
                using (var k = Registry.CurrentUser.CreateSubKey(AppInfo.RegKey))
                    k.DeleteValue("DesktopShortcut", false);
            }

            if (classicMenu)
            {
                using (var k = Registry.CurrentUser.CreateSubKey(ClassicClsid + "\\InprocServer32"))
                    k.SetValue("", "");
                using (var k = Registry.CurrentUser.CreateSubKey(AppInfo.RegKey))
                    k.SetValue("ClassicMenu", 1);
                RestartExplorer();
            }
        }

        public static void Uninstall()
        {
            RemoveMenu(FsShell);
            RemoveMenu(BgShell);
            RemoveDesktopShortcut();
            Registry.CurrentUser.DeleteSubKeyTree(ArpKey, false);

            bool classic = false;
            using (var k = Registry.CurrentUser.OpenSubKey(AppInfo.RegKey))
                if (k != null && k.GetValue("ClassicMenu") != null) classic = true;
            if (classic)
            {
                Registry.CurrentUser.DeleteSubKeyTree(ClassicClsid, false);
                RestartExplorer();
            }
            Registry.CurrentUser.DeleteSubKeyTree(AppInfo.RegKey, false);

            // Kaldirici kendi klasorundeyken kendini silemez; cmd ile birkac deneme yapilir
            try
            {
                if (Directory.Exists(InstallDir))
                {
                    string dir = InstallDir;
                    var psi = new ProcessStartInfo("cmd.exe",
                        "/c for /l %x in (1,1,40) do (rd /s /q \"" + dir + "\" 2>nul & if not exist \"" + dir +
                        "\" exit /b & ping 127.0.0.1 -n 2 >nul)") { CreateNoWindow = true, UseShellExecute = false };
                    Process.Start(psi);
                }
            }
            catch { }
        }
    }
}
