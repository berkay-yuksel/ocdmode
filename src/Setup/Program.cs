﻿// OCD MODE kurulum programi.
//   Setup.exe                  -> kurulum sihirbazi
//   Uninstall.exe /uninstall   -> kaldirma (onay sorar)
//   Uninstall.exe /uninstall /S-> sessiz kaldirma
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OCDMode
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            bool silent = args.Any(a => a.Equals("/S", StringComparison.OrdinalIgnoreCase));
            bool uninstall = args.Any(a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase))
                || Path.GetFileNameWithoutExtension(Application.ExecutablePath).StartsWith("uninstall", StringComparison.OrdinalIgnoreCase);

            if (uninstall)
            {
                if (silent) { Installer.Uninstall(); return 0; }
                SetProcessDPIAware();
                string ver = Installer.InstalledVersion() ?? AppInfo.Version;
                string title = L.T("OCD MODE Kaldır", "Uninstall OCD MODE");
                if (MessageBox.Show(L.T("OCD MODE (sürüm " + ver + ") kaldırılsın mı?", "Uninstall OCD MODE (version " + ver + ")?"), title,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return 0;
                try
                {
                    Installer.Uninstall();
                    MessageBox.Show(L.T("OCD MODE kaldırıldı.", "OCD MODE has been uninstalled."), title, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(L.T("Kaldırma başarısız: ", "Uninstall failed: ") + ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Hand);
                }
                return 0;
            }

            SetProcessDPIAware();
            Application.Run(new SetupForm());
            return 0;
        }
    }
}
