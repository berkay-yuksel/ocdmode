﻿using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OCDMode
{
    // OCD Plus: dizilim + siralama secip secili ikonlara uygulayan kucuk pencere.
    class PlusForm : Form
    {
        static string[][] Layouts()
        {
            return new[]
            {
                new[] { "auto",   L.T("Otomatik (şekle göre)", "Automatic (by shape)") },
                new[] { "row",    L.T("Yatay (tek satır)", "Horizontal (one row)") },
                new[] { "col",    L.T("Dikey (tek sütun)", "Vertical (one column)") },
                new[] { "square", L.T("Karemsi", "Square-ish") },
                new[] { "two",    L.T("2 satırlık", "Two rows") },
                new[] { "grid",   L.T("Özel grid (satır × sütun)", "Custom grid (rows × columns)") },
                new[] { "keep",   L.T("Düzeni koru (sadece sırala)", "Keep layout (sort only)") },
            };
        }

        static string[][] Sorts()
        {
            return new[]
            {
                new[] { "none",      L.T("Sıralama yok", "No sorting") },
                new[] { "name-asc",  L.T("İsme göre (A → Z)", "By name (A → Z)") },
                new[] { "name-desc", L.T("İsme göre (Z → A)", "By name (Z → A)") },
                new[] { "size-asc",  L.T("Boyuta göre (küçük → büyük)", "By size (small → large)") },
                new[] { "size-desc", L.T("Boyuta göre (büyük → küçük)", "By size (large → small)") },
                new[] { "date-asc",  L.T("Tarihe göre (eski → yeni)", "By date (old → new)") },
                new[] { "date-desc", L.T("Tarihe göre (yeni → eski)", "By date (new → old)") },
                new[] { "type",      L.T("Türe göre (klasör → uzantı)", "By type (folder → extension)") },
            };
        }

        RadioButton[] rl, rs;
        Label status;
        GroupBox gridBox;
        NumericUpDown numRows, numCols;
        RadioButton fillRow, fillCol;
        ComboBox langBox;

        public PlusForm()
        {
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "OCD Plus";
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(520, 452);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Son kullanilan ayarlari geri yukle
            string layout = "auto", sort = "name-asc";
            int rows = 0, cols = 3;
            bool byCol = false;
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(AppInfo.RegKey))
                {
                    if (k != null)
                    {
                        layout = (k.GetValue("PlusLayout") as string) ?? layout;
                        sort = (k.GetValue("PlusSort") as string) ?? sort;
                        rows = Math.Max(0, Math.Min(60, Convert.ToInt32(k.GetValue("PlusRows", 0))));
                        cols = Math.Max(0, Math.Min(60, Convert.ToInt32(k.GetValue("PlusCols", 3))));
                        byCol = Convert.ToInt32(k.GetValue("PlusFillCol", 0)) == 1;
                    }
                }
            }
            catch { }
            if (rows == 0 && cols == 0 && !HasSaved()) cols = 3;

            BuildUi(layout, sort, rows, cols, byCol);
        }

        // Tum kontrolleri gecerli dilde olusturur. Dil degisince secimler korunarak tekrar cagrilir.
        void BuildUi(string layout, string sort, int rows, int cols, bool byCol)
        {
            SuspendLayout();
            Controls.Clear();
            Controls.Add(MakeGroup(L.T("Düzen", "Layout"), Layouts(), out rl, 10));
            Controls.Add(MakeGroup(L.T("Sıralama", "Sorting"), Sorts(), out rs, 266));

            gridBox = new GroupBox { Text = L.T("Özel grid", "Custom grid"), Left = 10, Top = 270, Width = 500, Height = 86 };
            gridBox.Controls.Add(new Label { Text = L.T("Satır", "Rows"), Left = 12, Top = 28, AutoSize = true });
            numRows = new NumericUpDown { Left = 66, Top = 24, Width = 62, Minimum = 0, Maximum = 60, Value = rows };
            gridBox.Controls.Add(numRows);
            gridBox.Controls.Add(new Label { Text = L.T("Sütun", "Columns"), Left = 146, Top = 28, AutoSize = true });
            numCols = new NumericUpDown { Left = 212, Top = 24, Width = 62, Minimum = 0, Maximum = 60, Value = cols };
            gridBox.Controls.Add(numCols);
            gridBox.Controls.Add(new Label { Text = L.T("0 = otomatik", "0 = automatic"), Left = 290, Top = 28, AutoSize = true, ForeColor = Color.DimGray });
            gridBox.Controls.Add(new Label { Text = L.T("Doldur:", "Fill:"), Left = 12, Top = 58, AutoSize = true });
            fillRow = new RadioButton { Text = L.T("Satır satır (→)", "Row by row (→)"), Left = 72, Top = 54, Width = 140, Height = 24, Checked = !byCol };
            fillCol = new RadioButton { Text = L.T("Sütun sütun (↓)", "Column by column (↓)"), Left = 216, Top = 54, Width = 170, Height = 24, Checked = byCol };
            gridBox.Controls.Add(fillRow);
            gridBox.Controls.Add(fillCol);
            Controls.Add(gridBox);

            foreach (var r in rl)
                r.CheckedChanged += (s, e) => gridBox.Enabled = Selected(rl) == "grid";

            status = new Label
            {
                Left = 16, Top = 362, Width = 488, Height = 38, ForeColor = Color.DimGray,
                Text = L.T("Masaüstünde ikonları seçili tut, seçenekleri seç ve Uygula'ya bas.",
                           "Keep the icons selected on the desktop, pick your options and press Apply.")
            };
            Controls.Add(status);

            var about = new LinkLabel { Text = L.T("Hakkında", "About"), Left = 16, Top = 413, AutoSize = true };
            about.LinkClicked += (s, e) => { using (var f = new AboutForm(false)) { f.TopMost = true; f.ShowDialog(this); } };
            Controls.Add(about);

            // Dil secici: degisince kaydedilir ve pencere ayni secimlerle yeni dilde yeniden kurulur
            langBox = new ComboBox { Left = 96, Top = 409, Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };
            langBox.Items.AddRange(new object[] { "Türkçe", "English" });
            langBox.SelectedIndex = L.IsTr ? 0 : 1;
            langBox.SelectedIndexChanged += (s, e) =>
            {
                string lang = langBox.SelectedIndex == 0 ? L.Tr : L.En;
                if (lang == L.Current) return;
                L.Current = lang;
                L.Save();
                BeginInvoke(new Action(() => BuildUi(Selected(rl), Selected(rs), (int)numRows.Value,
                                                     (int)numCols.Value, fillCol.Checked)));
            };
            Controls.Add(langBox);

            var apply = new Button { Text = L.T("Uygula", "Apply"), Left = 284, Top = 405, Width = 110, Height = 34 };
            var close = new Button { Text = L.T("Kapat", "Close"), Left = 402, Top = 405, Width = 102, Height = 34 };
            apply.Click += (s, e) => Apply();
            close.Click += (s, e) => Close();
            AcceptButton = apply;
            CancelButton = close;
            Controls.Add(apply);
            Controls.Add(close);

            Select(rl, layout);
            Select(rs, sort);
            gridBox.Enabled = Selected(rl) == "grid";
            ResumeLayout(true);
        }

        GroupBox MakeGroup(string title, string[][] opts, out RadioButton[] radios, int left)
        {
            var g = new GroupBox { Text = title, Left = left, Top = 12, Width = 244, Height = 252 };
            radios = new RadioButton[opts.Length];
            for (int i = 0; i < opts.Length; i++)
            {
                radios[i] = new RadioButton
                {
                    Text = opts[i][1], Tag = opts[i][0], AutoSize = false,
                    Left = 12, Top = 24 + i * 28, Width = 224, Height = 24
                };
                g.Controls.Add(radios[i]);
            }
            return g;
        }

        static string Selected(RadioButton[] rb)
        {
            foreach (var r in rb) if (r.Checked) return (string)r.Tag;
            return (string)rb[0].Tag;
        }

        static void Select(RadioButton[] rb, string tag)
        {
            foreach (var r in rb) r.Checked = (string)r.Tag == tag;
            if (!rb.Any(r => r.Checked)) rb[0].Checked = true;
        }

        static bool HasSaved()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(AppInfo.RegKey))
                    return k != null && k.GetValue("PlusCols") != null;
            }
            catch { return false; }
        }

        // Pencereyi farenin oldugu yerde ac (ekrandan tasmasin)
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Point p = Cursor.Position;
            Rectangle wa = Screen.FromPoint(p).WorkingArea;
            int x = Math.Max(wa.Left, Math.Min(p.X, wa.Right - Width));
            int y = Math.Max(wa.Top, Math.Min(p.Y, wa.Bottom - Height));
            Location = new Point(x, y);
        }

        void Apply()
        {
            string layout = Selected(rl), sort = Selected(rs);
            if (layout == "keep" && sort == "none")
            {
                status.Text = L.T("\"Düzeni koru\" için bir sıralama seç.", "Pick a sort order to use \"Keep layout\".");
                return;
            }
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(AppInfo.RegKey))
                {
                    k.SetValue("PlusLayout", layout);
                    k.SetValue("PlusSort", sort);
                    k.SetValue("PlusRows", (int)numRows.Value, RegistryValueKind.DWord);
                    k.SetValue("PlusCols", (int)numCols.Value, RegistryValueKind.DWord);
                    k.SetValue("PlusFillCol", fillCol.Checked ? 1 : 0, RegistryValueKind.DWord);
                }
            }
            catch { }

            status.Text = L.T("Uygulanıyor…", "Applying…");
            Update();
            string err = Aligner.Run(layout, sort, (int)numRows.Value, (int)numCols.Value, fillCol.Checked);
            status.Text = err ?? L.T("Tamam. Başka bir seçenek deneyebilirsin.", "Done. Feel free to try another option.");
        }
    }
}
