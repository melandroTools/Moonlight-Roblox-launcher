# Moonlight for Windows

Version 1.1.0 adds a monochrome moon theme and a local graphics settings editor.

Moonlight is an unofficial Windows launcher utility built with Windows Forms. It opens Roblox's official website for sign-in and experiences. Sign-in happens in the user's browser; Moonlight does not request or store Roblox passwords, cookies, or tokens.

## Features

- Accepts a Roblox place ID or a direct `roblox.com/games/...` link and opens the official experience page.
- Opens `https://www.roblox.com/login` in the default browser for sign-in.
- Saves favorites and recent experience IDs locally in `%LOCALAPPDATA%\MoonlightLauncher`.
- Uses a black, gray, and white moon theme with animated stars and hover states, plus a **© 2026 Melandro** watermark.
- Provides **Graphics & FastFlags** to view and edit only the local FastFlags on Roblox's published allowlist. The editor has no custom flag-name field and does not patch Roblox files, assets, or memory. Roblox may ignore settings or change its allowlist; see the [official FastFlag allowlist](https://devforum.roblox.com/t/allowlist-for-local-client-configuration-via-fast-flags/3966569/).
- Makes a one-time copy of the current local settings before applying changes and provides **Restore backup**. Roblox must be closed to apply or restore settings. Changes take effect the next time the official desktop client starts.
- Links to Roblox's [graphics quality guide](https://en.help.roblox.com/hc/en-us/articles/203314310-Graphics-Quality) for the in-experience graphics slider.
- Logs startup exceptions locally to `%TEMP%\Moonlight-startup.log` and shows an error dialog.

## Run

Double-click `Moonlight.exe`. This is a Windows desktop application. It uses the .NET Framework included with supported Windows installations and has no separate asset files.

## Build from source

Open a Windows Developer Command Prompt or PowerShell with the .NET Framework 4.x compiler available, then run:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /out:Moonlight.exe /win32icon:Moonlight.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Core.dll /reference:System.Web.Extensions.dll Moonlight.cs
```

## Ownership and distribution

The source and executable include a Melandro copyright notice and company metadata. A watermark or metadata records attribution but cannot prevent copying or reverse engineering. The repository is public, so anyone can view or copy its contents; the notice does not replace copyright enforcement. The executable is not code-signed, so Windows may show a SmartScreen warning when downloaded from the internet.

Moonlight is an unofficial community utility, not affiliated with or endorsed by Roblox Corporation. Roblox names and marks belong to their respective owners. Roblox lists Linux as unsupported; Moonlight does not provide a Linux compatibility workaround.
