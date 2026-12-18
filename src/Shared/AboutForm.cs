﻿using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace OCDMode
{
    // Hakkinda penceresi. Hem OCDMode.exe hem Setup.exe icinde kullanilir.
    class AboutForm : Form
    {
        public AboutForm() : this(true) { }

        // showPlusButton: OCDMode.exe yaninda duruyorsa "OCD Plus'i ac" dugmesini goster
        public AboutForm(bool showPlusButton)
        {
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = L.T(AppInfo.Name + " Hakkında", "About " + AppInfo.Name);
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = showPlusButton;
            string selfPath = typeof(AboutForm).Assembly.Location;
            try { Icon = Icon.ExtractAssociatedIcon(selfPath); } catch { }

            var pic = new PictureBox { Left = 24, Top = 24, Width = 64, Height = 64, SizeMode = PictureBoxSizeMode.Zoom };
            try { using (var ic = new Icon(Icon, 64, 64)) pic.Image = ic.ToBitmap(); } catch { }
            Controls.Add(pic);
            const int contentW = 392;

            Controls.Add(new Label
            {
                Text = AppInfo.Name, Left = 104, Top = 26, AutoSize = true,
                Font = new Font("Segoe UI", 18f, FontStyle.Bold)
            });
            Controls.Add(new Label
            {
                Text = L.T("Sürüm ", "Version ") + AppInfo.Version, Left = 106, Top = 66, AutoSize = true, ForeColor = Color.DimGray
            });

            // Yuksekligi metne gore hesaplanir, boylece hicbir satir ust uste binmez
            var desc = new Label
            {
                Left = 24, Top = 108, AutoSize = false, Width = contentW,
                Text = L.T("Masaüstü ikonlarını tek tıkla hizalar.\r\n\r\n" +
                           "Kullanım: masaüstünde birkaç ikon seç, birine sağ tıkla ve OCD MODE ya da " +
                           "OCD Plus'ı seç. Seçmediğin ikonlara dokunulmaz.",
                           "Lines up your desktop icons in one click.\r\n\r\n" +
                           "How to use: select a few icons on the desktop, right-click one of them and choose " +
                           "OCD MODE or OCD Plus. Icons you didn't select are left alone.")
            };
            desc.Height = Math.Max(72, TextRenderer.MeasureText(desc.Text, Font, new Size(contentW, int.MaxValue),
                                                                 TextFormatFlags.WordBreak).Height + 6);
            Controls.Add(desc);

            var ghLabel = new Label { Text = "GitHub", Left = 24, Top = desc.Bottom + 14, AutoSize = true, ForeColor = Color.DimGray };
            Controls.Add(ghLabel);
            var link = new LinkLabel
            {
                Text = AppInfo.GitHubUrl.Replace("https://", ""), Left = 24, AutoSize = true,
                Top = ghLabel.Top + ghLabel.GetPreferredSize(Size.Empty).Height + 2
            };
            link.LinkClicked += (s, e) =>
            {
                try { Process.Start(new ProcessStartInfo(AppInfo.GitHubUrl) { UseShellExecute = true }); }
                catch { }
            };
            Controls.Add(link);

            int btnTop = link.Top + link.GetPreferredSize(Size.Empty).Height + 24;
            ClientSize = new Size(440, btnTop + 32 + 18);

            var close = new Button { Text = L.T("Kapat", "Close"), Left = 316, Top = btnTop, Width = 100, Height = 32 };
            close.Click += (s, e) => Close();
            Controls.Add(close);
            CancelButton = close;
            AcceptButton = close;

            // Masaustu kisayolundan acildiysa (OCDMode.exe) OCD Plus'a gecis dugmesi
            string plusExe = selfPath;
            if (showPlusButton && File.Exists(plusExe))
            {
                var plus = new Button { Text = L.T("OCD Plus'ı aç", "Open OCD Plus"), Left = 186, Top = btnTop, Width = 122, Height = 32 };
                plus.Click += (s, e) =>
                {
                    try { Process.Start(plusExe, "/plus"); } catch { }
                    Close();
                };
                Controls.Add(plus);
            }
        }
    }
}
