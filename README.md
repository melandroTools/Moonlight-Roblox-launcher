# Moonlight for Windows

Version 1.3.0 refreshes the Windows interface with a black and silver moonlit theme, animated details, clearer launch controls, and a redesigned graphics studio.

Moonlight is an unofficial Windows launcher utility built with Windows Forms. It opens Roblox's official website for account sign-in and experience pages. It does not read the installed Roblox client's cookies or session tokens and does not request or store passwords.

## Features

- Accepts a Roblox place ID or a direct `roblox.com/games/...` link and opens the official experience page.
- Opens `https://www.roblox.com/login` in the default browser for sign-in. OAuth account linking is not configured yet.
- Saves favorites and recent experience IDs locally in `%LOCALAPPDATA%\MoonlightLauncher`.
- Opens with an animated starfield intro, a moon illustration, a black, silver, and slate launcher UI, and a **© 2026 Melandro** watermark.
- Adds a custom animated graphics studio with a simple low-texture profile, searchable allowlisted settings, resize and drag support, and a matching save-favorite dialog.
- Uses fewer background redraws to keep the animation light and leaves more room for the launch controls at smaller window sizes.
- The **Graphics** page has one simple low-texture toggle. **More settings** reveals the individual options, limited to Roblox's published local FastFlag allowlist. Roblox may ignore settings or change its allowlist; see the [official FastFlag allowlist](https://devforum.roblox.com/t/allowlist-for-local-client-configuration-via-fast-flags/3966569/).
- Backs up existing local settings before applying changes and provides **Restore original**. Close Roblox before applying or restoring settings; restart it for changes to take effect.
- Links to Roblox's [graphics quality guide](https://en.help.roblox.com/hc/en-us/articles/203314310-Graphics-Quality) for the in-experience graphics slider.
- Logs startup exceptions locally to `%TEMP%\Moonlight-startup.log` and shows an error dialog.

## Run

Double-click `Moonlight-v1.3.0.exe`. This is a Windows desktop application. It uses the .NET Framework included with supported Windows installations and has no separate asset files.

## Build from source

Open a Windows Developer Command Prompt or PowerShell with the .NET Framework 4.x compiler available, then run:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /out:Moonlight.exe /win32icon:Moonlight.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Core.dll /reference:System.Web.Extensions.dll Moonlight.cs
```

## Ownership and distribution

The source and executable include a Melandro copyright notice and company metadata. A watermark or metadata records attribution but cannot prevent copying or reverse engineering. The repository is public, so anyone can view or copy its contents; the notice does not replace copyright enforcement. The executable is not code-signed, so Windows may show a SmartScreen warning when downloaded from the internet.

Moonlight is an unofficial community utility, not affiliated with or endorsed by Roblox Corporation. Roblox names and marks belong to their respective owners. Roblox lists Linux as unsupported; Moonlight does not provide a Linux compatibility workaround.

