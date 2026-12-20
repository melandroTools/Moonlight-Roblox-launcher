# Moonlight for Windows

Version 1.0.1 fixes the startup crash in the previous Windows build.

Moonlight is a native Windows launcher utility built from scratch using Windows Forms. It opens Roblox's official website in the user's default browser. The app does not modify, patch, or replace Roblox.

## Features

- Accepts a Roblox place ID or a direct `roblox.com/games/...` link.
- Opens the canonical Roblox experience page.
- The **Sign in on Roblox** button opens `https://www.roblox.com/login` in the default browser. Moonlight never asks for or stores a Roblox password, session cookie, or token.
- Favorites and recent experience IDs are saved locally in `%LOCALAPPDATA%\MoonlightLauncher`.
- Dark moon theme with an alternate light theme, animated stars, animated hover states, and a subtle **© 2026 Melandro** ownership watermark.
- Windows file metadata identifies Melandro as the company and copyright holder.
- Startup exceptions are logged locally to `%TEMP%\Moonlight-startup.log` and shown in an error dialog.

## Run

Double-click `Moonlight.exe`. This is a Windows desktop application. It uses the .NET Framework included with supported Windows installations and has no separate asset files.

## Build from source

Open a Windows Developer Command Prompt or PowerShell with the .NET Framework 4.x compiler available, then run:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /out:Moonlight.exe /win32icon:Moonlight.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Core.dll Moonlight.cs
```

## Ownership and distribution

The source and executable carry a Melandro copyright notice and company metadata. A watermark or metadata can help show attribution, but cannot prevent copying or reverse engineering. Keep the source repository private if you do not want to publish the source. The shipped executable is not code-signed, so Windows may show a SmartScreen warning when it is downloaded from the internet.

Moonlight is an unofficial community utility, not affiliated with or endorsed by Roblox Corporation. Roblox names and marks belong to their respective owners. Roblox lists Linux as unsupported; Moonlight does not provide a Linux compatibility workaround.
