@echo off
setlocal enabledelayedexpansion
rem Moonlight 2.2 dev - builds Moonlight.exe with the .NET Framework compiler that ships with Windows.
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Could not find csc.exe. Install the .NET Framework 4.x developer tools.
  pause
  exit /b 1
)
set FILES=
for %%f in (Moonlight*.cs) do set FILES=!FILES! %%f
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /out:Moonlight.exe /win32icon:Moonlight.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Core.dll /reference:System.Web.Extensions.dll /reference:System.Security.dll !FILES!
if errorlevel 1 (
  echo Build failed. Copy the errors above and send them to me.
  pause
  exit /b 1
)
echo Built Moonlight.exe
pause
