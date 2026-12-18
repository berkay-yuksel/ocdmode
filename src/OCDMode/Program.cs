﻿// OCD MODE - masaustu ikon hizalayici
// Kullanim:
//   OCDMode.exe /align [--layout auto|row|col|square|two|grid|keep] [--sort none|name-asc|...]
//   OCDMode.exe /plus      -> OCD Plus penceresi
//   OCDMode.exe /about     -> Hakkinda penceresi
using System;
using System.Runtime.InteropServices;
using System.Threading;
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

            if (args.Length > 0 && args[0].Equals("/align", StringComparison.OrdinalIgnoreCase))
            {
                string layout = "auto", sort = "name-asc";
                for (int i = 1; i < args.Length; i++)
                {
                    if (args[i] == "--layout" && i + 1 < args.Length) layout = args[++i];
                    else if (args[i] == "--sort" && i + 1 < args.Length) sort = args[++i];
                }
                bool created;
                using (var m = new Mutex(true, "OCDModeAlignMutex", out created))
                {
                    if (!created) return 0;
                    string err = Aligner.Run(layout, sort);
                    if (err != null)
                        MessageBox.Show(err, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return 0;
            }

            if (args.Length > 0 && args[0].Equals("/plus", StringComparison.OrdinalIgnoreCase))
            {
                bool created;
                using (var m = new Mutex(true, "OCDModePlusMutex", out created))
                {
                    if (!created) return 0;
                    SetProcessDPIAware();
                    Application.Run(new PlusForm());
                }
                return 0;
            }

            // /about veya parametresiz calistirma (masaustu kisayolu) -> Hakkinda penceresi
            SetProcessDPIAware();
            Application.Run(new AboutForm());
            return 0;
        }
    }
}
