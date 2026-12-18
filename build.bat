@echo off
rem OCD MODE derleme betigi - Windows'ta hazir gelen .NET Framework derleyicisini kullanir, ek kurulum gerekmez.
rem Cikti: dist\OCDMode.exe ve dist\OCDMode_Setup.exe
setlocal
cd /d "%~dp0"

set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo .NET Framework 4 derleyicisi bulunamadi.
  exit /b 1
)

if not exist dist mkdir dist
set REFS=/r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll
set OPTS=/nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /win32icon:assets\app.ico %REFS%

echo [1/2] OCDMode.exe derleniyor...
"%CSC%" %OPTS% /out:dist\OCDMode.exe src\OCDMode\*.cs src\Shared\*.cs || exit /b 1

echo [2/2] OCDMode_Setup.exe derleniyor...
"%CSC%" %OPTS% /out:dist\OCDMode_Setup.exe /resource:dist\OCDMode.exe,OCDMode.exe src\Setup\*.cs src\Shared\*.cs || exit /b 1

echo.
echo Tamam: dist\OCDMode_Setup.exe
endlocal
