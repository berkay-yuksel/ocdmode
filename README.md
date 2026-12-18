# OCD MODE

🇬🇧 *Lines up your desktop icons in one click. Turkish and English.*

Masaüstündeki ikonları tek tıkla hizalar. Seçtiğin ikonlar düzgünce dizilir ve sıralanır; seçmediğin ikonlara dokunulmaz.

## Kullanım

1. `OCDMode_Setup.exe`'yi çalıştır ve kur (yönetici izni gerekmez).
2. Masaüstünde birkaç ikon seç (Ctrl+tık veya kutu çizerek).
3. Seçili ikonlardan birine sağ tıkla:
   - **OCD MODE**: otomatik dizer ve isme göre sıralar.
   - **OCD Plus**: küçük bir pencere açar. Yatay, dikey, karemsi, 2 satırlık ya da özel grid; isme, boyuta, tarihe veya türe göre sıralama.

Masaüstünde sağ tık > Görünüm > **"Simgeleri otomatik düzenle" kapalı** olmalı, yoksa Windows ikonları geri kaydırır.

Kaldırmak için: Ayarlar > Uygulamalar > OCD MODE.

## Kurulum ne yapar?

- Programı `%LOCALAPPDATA%\OCDMode` klasörüne kopyalar.
- Sağ tık menüsüne OCD MODE ve OCD Plus ekler (`HKCU\Software\Classes`).
- Windows 11'de klasik sağ tık menüsünü açar ve bunun için Explorer'ı birkaç saniyeliğine yeniden başlatır.
- İstersen masaüstüne "OCD Plus" kısayolu koyar. Kısayol doğrudan OCD Plus'ı açar; pencere açıkken ikonları seçip Uygula'ya basarsın.
- Kurulumun ilk sayfasında dil seçilir (Türkçe / English). Sonradan OCD Plus penceresinin altındaki dil kutusundan değiştirilebilir.
- Ayarlar > Uygulamalar listesine kaldırıcıyla birlikte eklenir.

## Derleme

Ek bir şey kurmana gerek yok. Windows'ta hazır gelen .NET Framework 4 derleyicisi yeterli:

```
build.bat
```

Çıktı `dist\` klasörüne düşer: `OCDMode.exe` (asıl program) ve `OCDMode_Setup.exe` (programı içine gömülü taşıyan kurulum).

Linux/macOS'ta Mono ile: `./build.sh`

Yeni bir metin eklerken `L.T("Türkçe", "English")` şeklinde iki dili birlikte yaz. Sürüm numarası ve GitHub linki `src/Shared/AppInfo.cs` dosyasında; `AssemblyInfo.cs` dosyalarındaki sürümü de aynı tut.

## Klasör yapısı

```
src/OCDMode/    asıl program: hizalama (Aligner.cs), OCD Plus penceresi, komut satırı
src/Setup/      kurulum sihirbazı ve kaldırıcı
src/Shared/     ortak dosyalar: sürüm/GitHub bilgisi, dil desteği (L.cs), Hakkında penceresi
assets/app.ico  uygulama ikonu
extras/         DeskAlign.ps1: kurulum gerektirmeyen eski PowerShell sürümü
```

## Komut satırı

```
OCDMode.exe /align --layout auto|row|col|square|two|grid|keep --sort none|name-asc|name-desc|size-asc|size-desc|date-asc|date-desc|type
OCDMode.exe /plus
OCDMode.exe            (Hakkında penceresi)
OCDMode_Setup.exe /uninstall [/S]
```
