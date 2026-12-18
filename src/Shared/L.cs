using System;
using System.Globalization;
using Microsoft.Win32;

namespace OCDMode
{
    // Basit iki dil destegi (Turkce / English).
    // Secilen dil HKCU\Software\OCDMode\Language altinda "tr" ya da "en" olarak saklanir.
    // Kayit yoksa Windows'un dili Turkce ise Turkce, degilse Ingilizce kullanilir.
    static class L
    {
        public const string Tr = "tr";
        public const string En = "en";

        static string current;

        public static string Current
        {
            get
            {
                if (current == null) current = Load();
                return current;
            }
            set { current = value == En ? En : Tr; }
        }

        public static bool IsTr { get { return Current == Tr; } }

        // Metnin Turkce ve Ingilizce halini birlikte verir, gecerli dile gore birini dondurur.
        public static string T(string tr, string en) { return IsTr ? tr : en; }

        public static string SystemDefault()
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? Tr : En;
        }

        static string Load()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(AppInfo.RegKey))
                {
                    string v = k == null ? null : k.GetValue("Language") as string;
                    if (v == Tr || v == En) return v;
                }
            }
            catch { }
            return SystemDefault();
        }

        public static void Save()
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(AppInfo.RegKey))
                    k.SetValue("Language", Current);
            }
            catch { }
        }
    }
}
