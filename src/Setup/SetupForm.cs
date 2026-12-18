﻿using System;
using System.Drawing;
using System.Windows.Forms;

namespace OCDMode
{
    // 3 sayfali kurulum sihirbazi: Hos geldin (dil secimi) -> Kurulmaya hazir -> Bitti
    class SetupForm : Form
    {
        Panel[] pages;
        Label statusLabel, doneTitle, doneText;
        LinkLabel linkFallback;
        CheckBox chkShortcut;
        ComboBox langBox;
        Button btnNext, btnBack, btnCancel, btnRemove;
        int page = 0;
        bool shortcutChoice = true;

        public SetupForm()
        {
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(520, 424);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            BuildUi();
            ShowPage(0);
        }

        // Tum kontrolleri gecerli dilde olusturur; dil degisince yeniden cagrilir.
        void BuildUi()
        {
            SuspendLayout();
            Controls.Clear();
            Text = L.T("OCD MODE Kurulum", "OCD MODE Setup");
            pages = new Panel[3];

            var header = new Label
            {
                Text = AppInfo.Name, Dock = DockStyle.Top, Height = 60, Padding = new Padding(24, 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 18f, FontStyle.Bold)
            };

            // Dil secimi
            var langRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 14, 0, 0) };
            langRow.Controls.Add(new Label
            {
                Text = "Dil / Language:", AutoSize = true, Margin = new Padding(0, 6, 8, 0)
            });
            langBox = new ComboBox { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 2, 0, 0) };
            langBox.Items.AddRange(new object[] { "Türkçe", "English" });
            langBox.SelectedIndex = L.IsTr ? 0 : 1;
            langBox.SelectedIndexChanged += (s, e) =>
            {
                string lang = langBox.SelectedIndex == 0 ? L.Tr : L.En;
                if (lang == L.Current) return;
                L.Current = lang;
                BeginInvoke(new Action(() => { BuildUi(); ShowPage(page); }));
            };
            langRow.Controls.Add(langBox);

            statusLabel = MakeLabel("", 9f, false, 14, Color.DimGray);
            var aboutLink = new LinkLabel
            {
                Text = L.T("Hakkında", "About"), AutoSize = true, Margin = new Padding(0, 6, 0, 0), Font = new Font("Segoe UI", 9f)
            };
            aboutLink.LinkClicked += (s, e) => { using (var f = new AboutForm(false)) f.ShowDialog(this); };

            pages[0] = MakePage(
                MakeLabel(L.T("Masaüstü ikonlarını tek tıkla hizala", "Line up your desktop icons in one click"), 11f, true, 0, null),
                MakeLabel(L.T("Dağınık duran ikonları seç, birine sağ tıkla ve OCD MODE'a bas. Seçtiğin ikonlar düzgünce dizilir ve isme göre sıralanır. Seçmediğin ikonlara dokunulmaz.",
                              "Select the scattered icons, right-click one of them and choose OCD MODE. The selected icons are lined up neatly and sorted by name. Icons you didn't select are left alone."), 9.5f, false, 10, null),
                MakeLabel(L.T("Bu kurulum, sağ tık menüsüne OCD MODE ve OCD Plus seçeneklerini ekler. OCD Plus küçük bir pencere açar; orada ikonları yatay, dikey, karemsi veya 2 satırlık dizebilir, isme, boyuta, tarihe ve türe göre sıralayabilirsin.",
                              "This setup adds OCD MODE and OCD Plus to the right-click menu. OCD Plus opens a small window where you can arrange icons horizontally, vertically, as a square or in two rows, and sort them by name, size, date or type."), 9.5f, false, 10, null),
                langRow,
                statusLabel,
                aboutLink);

            chkShortcut = new CheckBox
            {
                Text = L.T("Masaüstüne kısayol oluştur (OCD Plus'ı açar)", "Create a desktop shortcut (opens OCD Plus)"),
                Checked = shortcutChoice, AutoSize = true, Margin = new Padding(0, 12, 0, 0)
            };
            chkShortcut.CheckedChanged += (s, e) => shortcutChoice = chkShortcut.Checked;

            pages[1] = MakePage(
                MakeLabel(L.T("Kurulmaya hazır", "Ready to install"), 11f, true, 0, null),
                MakeLabel(L.T("•  Sağ tık menüsüne OCD MODE ve OCD Plus eklenir. Menü sadece masaüstü ikonlarında görünür.",
                              "•  OCD MODE and OCD Plus are added to the right-click menu. The menu only shows up on desktop icons."), 9.5f, false, 10, null),
                MakeLabel(L.T("•  Windows 11'in klasik sağ tık menüsü açılır, böylece \"Daha fazla seçenek göster\" demen gerekmez. Explorer birkaç saniyeliğine yeniden başlar.",
                              "•  The classic Windows 11 right-click menu is turned on, so you don't need \"Show more options\". Explorer restarts for a few seconds."), 9.5f, false, 8, null),
                MakeLabel(L.T("•  Programlar listene (Ayarlar > Uygulamalar) sürüm numarasıyla eklenir, oradan da kaldırabilirsin. Kaldırıcı kurulum klasöründe de durur.",
                              "•  It's added to your app list (Settings > Apps) with its version number, and you can uninstall it from there. The uninstaller is also kept in the install folder."), 9.5f, false, 8, null),
                MakeLabel(L.T("•  Yönetici izni gerekmez.", "•  No administrator rights needed."), 9.5f, false, 8, null),
                chkShortcut,
                MakeLabel(L.T("Başlamak için Kur'a bas.", "Press Install to begin."), 9.5f, false, 12, null));

            doneTitle = MakeLabel(L.T("Bitti!", "Done!"), 11f, true, 0, null);
            doneText = MakeLabel("", 9.5f, false, 10, null);
            linkFallback = new LinkLabel
            {
                Text = L.T("Menü sağ tıkta görünmüyorsa buraya tıkla (menü tüm dosyalarda gösterilir)",
                           "If the menu doesn't show up when you right-click, click here (the menu will show on all files)"),
                AutoSize = true, MaximumSize = new Size(456, 0), Margin = new Padding(0, 18, 0, 0),
                Font = new Font("Segoe UI", 9f)
            };
            linkFallback.LinkClicked += (s, e) => DoFallbackInstall();
            pages[2] = MakePage(doneTitle, doneText, linkFallback);

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 64 };
            var sep = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.Silver };
            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false,
                Padding = new Padding(0, 15, 24, 0)
            };
            btnNext = MakeButton("");
            btnBack = MakeButton(L.T("Geri", "Back"));
            btnCancel = MakeButton(L.T("İptal", "Cancel"));
            btnRemove = MakeButton(L.T("Kaldır", "Uninstall"));
            buttons.Controls.Add(btnNext);
            buttons.Controls.Add(btnBack);
            buttons.Controls.Add(btnCancel);
            buttons.Controls.Add(btnRemove);
            bottom.Controls.Add(buttons);
            bottom.Controls.Add(sep);

            btnNext.Click += (s, e) =>
            {
                if (page == 0) ShowPage(1);
                else if (page == 1) DoInstall();
                else Close();
            };
            btnBack.Click += (s, e) => ShowPage(0);
            btnCancel.Click += (s, e) => Close();
            btnRemove.Click += (s, e) => DoUninstall();

            foreach (var p in pages) Controls.Add(p);
            Controls.Add(header);
            Controls.Add(bottom);
            ResumeLayout(true);
        }

        Label MakeLabel(string text, float size, bool bold, int topMargin, Color? color)
        {
            var l = new Label
            {
                Text = text, AutoSize = true, MaximumSize = new Size(456, 0), Margin = new Padding(0, topMargin, 0, 0),
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular)
            };
            if (color.HasValue) l.ForeColor = color.Value;
            return l;
        }

        Panel MakePage(params Control[] controls)
        {
            var p = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
                Padding = new Padding(24, 4, 24, 0)
            };
            p.Controls.AddRange(controls);
            return p;
        }

        Button MakeButton(string text)
        {
            return new Button { Text = text, Size = new Size(100, 32), Margin = new Padding(8, 0, 0, 0) };
        }

        void ShowPage(int p)
        {
            page = p;
            for (int i = 0; i < pages.Length; i++) pages[i].Visible = i == p;
            bool installed = Installer.IsInstalled();
            string ver = Installer.InstalledVersion();
            statusLabel.Text = L.T("Sürüm ", "Version ") + AppInfo.Version + "   ·   " + (installed
                ? L.T("Kurulu", "Installed") + (ver != null ? L.T(" (sürüm ", " (version ") + ver + ")" : "") +
                  L.T(", güncellemek için İleri'ye bas", ", press Next to update")
                : L.T("Durum: kurulu değil", "Status: not installed"));
            btnBack.Visible = p == 1;
            btnCancel.Visible = p != 2;
            btnRemove.Visible = p == 0 && installed;
            btnNext.Text = p == 0 ? L.T("İleri", "Next") : p == 1 ? L.T("Kur", "Install") : L.T("Bitti", "Finish");
            btnNext.Enabled = true;
        }

        void DoInstall()
        {
            btnNext.Enabled = false;
            btnBack.Enabled = false;
            btnCancel.Enabled = false;
            btnNext.Text = L.T("Kuruluyor…", "Installing…");
            UseWaitCursor = true;
            Application.DoEvents();
            try
            {
                Installer.Install(true, true, shortcutChoice);
                doneTitle.Text = L.T("Bitti!", "Done!");
                doneText.Text =
                    L.T("Masaüstünde birkaç ikon seç, seçili ikonlardan birine sağ tıkla ve OCD MODE'u seç.",
                        "Select a few icons on the desktop, right-click one of them and choose OCD MODE.") +
                    (shortcutChoice
                        ? L.T("\r\n\r\nMasaüstündeki OCD Plus kısayolu doğrudan OCD Plus'ı açar: pencere açıkken ikonları seç ve Uygula'ya bas.",
                              "\r\n\r\nThe OCD Plus shortcut on your desktop opens OCD Plus directly: select icons while the window is open and press Apply.")
                        : "") +
                    L.T("\r\n\r\nDili sonradan OCD Plus penceresinden değiştirebilirsin.",
                        "\r\n\r\nYou can change the language later from the OCD Plus window.") +
                    L.T("\r\n\r\nKaldırmak için: Ayarlar > Uygulamalar > OCD MODE.",
                        "\r\n\r\nTo uninstall: Settings > Apps > OCD MODE.");
                linkFallback.Visible = true;
                UseWaitCursor = false;
                btnBack.Enabled = true;
                btnCancel.Enabled = true;
                ShowPage(2);
            }
            catch (Exception ex)
            {
                UseWaitCursor = false;
                btnBack.Enabled = true;
                btnCancel.Enabled = true;
                MessageBox.Show(L.T("Kurulum başarısız: ", "Setup failed: ") + ex.Message, AppInfo.Name,
                                MessageBoxButtons.OK, MessageBoxIcon.Hand);
                ShowPage(1);
            }
        }

        void DoFallbackInstall()
        {
            try
            {
                Installer.Install(false, true, shortcutChoice);
                MessageBox.Show(L.T("Menü artık tüm dosyalarda gösteriliyor. Yine görünmüyorsa Explorer'ı yeniden başlatmayı dene.",
                                    "The menu now shows on all files. If it still doesn't appear, try restarting Explorer."),
                                AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.T("Başarısız: ", "Failed: ") + ex.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }

        void DoUninstall()
        {
            if (MessageBox.Show(L.T("OCD MODE kaldırılsın mı?", "Uninstall OCD MODE?"), AppInfo.Name,
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            UseWaitCursor = true;
            Application.DoEvents();
            try
            {
                Installer.Uninstall();
                doneTitle.Text = L.T("Kaldırıldı", "Uninstalled");
                doneText.Text = L.T("OCD MODE sağ tık menüsünden kaldırıldı.", "OCD MODE has been removed from the right-click menu.");
                linkFallback.Visible = false;
                UseWaitCursor = false;
                ShowPage(2);
            }
            catch (Exception ex)
            {
                UseWaitCursor = false;
                MessageBox.Show(L.T("Kaldırma başarısız: ", "Uninstall failed: ") + ex.Message, AppInfo.Name,
                                MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }
    }
}
