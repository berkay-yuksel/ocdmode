# OCD MODE

Line up your desktop icons in one click.

Select your desktop icons, right-click one of them and choose **OCD MODE**: they're lined up neatly and sorted by name. Icons you didn't select stay where they are. Want more control? Choose **OCD Plus** for custom layouts and sorting.

Windows only. Turkish & English.

## Install

1. Download `OCDMode-v1.0.0-windows-setup.exe` from [Releases](https://github.com/berkay-yuksel/ocdmode/releases).
2. Run it and press **Install**. No admin rights needed.

> **Note:** "Auto arrange icons" must be turned off (right-click the desktop > View). Otherwise Windows moves the icons back.

## How to use

1. Select a few icons on your desktop (Ctrl+click or drag a box).
2. Right-click one of the selected icons.
3. Choose **OCD MODE**: the icons are lined up neatly and sorted by name.

### OCD Plus

Choose **OCD Plus** instead of OCD MODE, or open it from the desktop shortcut, for more options:

- **Layout:** automatic, horizontal, vertical, square, two rows, custom grid (rows × columns), or keep the current layout and only sort
- **Sorting:** by name, size, date or type (folders first, then by extension)

OCD Plus remembers your last choices. If you open it from the desktop shortcut, select the icons while the window is open and press **Apply**.

## What the setup does

- Copies the app to `%LOCALAPPDATA%\OCDMode`
- Adds OCD MODE and OCD Plus to the right-click menu on desktop icons
- Turns on the classic Windows 11 right-click menu, so you don't need "Show more options" (Explorer restarts for a few seconds)
- Optionally adds an **OCD Plus** shortcut to your desktop
- Adds itself to Settings > Apps, so you can uninstall it from there

Everything is per-user, nothing is installed system-wide.

## Language

Pick Turkish or English on the first page of the setup. You can change it later from the language box at the bottom of the OCD Plus window.

## Uninstall

Settings > Apps > OCD MODE > Uninstall. This removes the menu items, the desktop shortcut and the app folder, and turns the Windows 11 menu back to normal.

## Build from source

No extra tools needed: Windows comes with the .NET Framework 4 compiler.

```
build.bat
```

Output goes to `dist\`: `OCDMode.exe` (the app) and `OCDMode_Setup.exe` (the setup, with the app embedded).

On Linux/macOS with Mono: `./build.sh`

When you add new text, write both languages together: `L.T("Türkçe", "English")`. The version number and GitHub link live in `src/Shared/AppInfo.cs`; keep the versions in the two `AssemblyInfo.cs` files in sync.

### Project layout

```
src/OCDMode/    the app: aligning (Aligner.cs), OCD Plus window, command line
src/Setup/      setup wizard and uninstaller
src/Shared/     shared files: version/GitHub info, language support (L.cs), About window
assets/app.ico  app icon
extras/         DeskAlign.ps1: older standalone PowerShell version, no install needed
```

### Command line

```
OCDMode.exe /align --layout auto|row|col|square|two|grid|keep --sort none|name-asc|name-desc|size-asc|size-desc|date-asc|date-desc|type
OCDMode.exe /plus
OCDMode.exe              (About window)
OCDMode_Setup.exe /uninstall [/S]
```

---

## Türkçe

Masaüstü ikonlarını tek tıkla hizalar.

**Kurulum:** [Releases](https://github.com/berkay-yuksel/ocdmode/releases) sayfasından `OCDMode-v1.0.0-windows-setup.exe`'yi indir, çalıştır ve **Kur**'a bas. Yönetici izni gerekmez.

**Kullanım:**
1. Masaüstünde birkaç ikon seç (Ctrl+tık veya kutu çizerek).
2. Seçili ikonlardan birine sağ tıkla.
3. **OCD MODE**'u seç: ikonlar düzgünce dizilir ve isme göre sıralanır.

Daha fazla seçenek için **OCD Plus**'ı seç ya da masaüstündeki kısayoldan aç.

Masaüstünde sağ tık > Görünüm > **"Simgeleri otomatik düzenle"** kapalı olmalı.

Dili kurulumun ilk sayfasında seçebilir, sonradan OCD Plus penceresinden değiştirebilirsin. Kaldırmak için: Ayarlar > Uygulamalar > OCD MODE.