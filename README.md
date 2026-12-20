# Moonlight for Windows

Version 1.4.1 refreshes the Windows interface with a black-and-ice-blue moon theme, orbiting moon artwork, a Melandro founder badge, quick graphics controls, and simpler FastFlag switches.

Moonlight is an unofficial Windows launcher utility built with Windows Forms. It opens Roblox's official website for account sign-in and experience pages. It does not read the installed Roblox client's cookies or session tokens and does not request or store passwords.

## Features

- Accepts a Roblox place ID or a direct `roblox.com/games/...` link and opens the official experience page.
- Opens `https://www.roblox.com/login` in the default browser for sign-in. OAuth account linking is not configured yet.
- Saves favorites and recent experience IDs locally in `%LOCALAPPDATA%\MoonlightLauncher`.
- Opens with an animated starfield intro, orbiting moon illustration, a founder badge, and a **© 2026 Melandro** watermark.
- Graphics Studio has quick switches for Low Texture and Alt+Enter plus a mutually exclusive graphics-backend selector. Advanced boolean settings use visible **Auto / On / Off** segments; numeric settings remain editable.
- Uses only Roblox's published local-client FastFlag allowlist. Roblox can ignore local overrides or change its allowlist; see the [official FastFlag allowlist](https://devforum.roblox.com/t/allowlist-for-local-client-configuration-via-fast-flags/3966569/).
- The private local build embeds the cropped founder photo in its EXE and ZIP. The public source/build uses a crescent fallback so the personal image stays out of GitHub unless Melandro explicitly wants it public.
- Keeps low texture, Alt+Enter, and the renderer choice in the quick view. The searchable advanced view exposes the remaining allowlisted options.
- Backs up existing local settings before applying changes and provides **Restore original**. Close Roblox before applying or restoring settings; restart it for changes to take effect.
- Links to Roblox's [graphics quality guide](https://en.help.roblox.com/hc/en-us/articles/203314310-Graphics-Quality) for the in-experience graphics slider.
- Logs startup exceptions locally to `%TEMP%\Moonlight-startup.log` and shows an error dialog.

## Downloads

- [Download Moonlight v1.4.1 for Windows](https://github.com/melandroTools/Moonlight-Roblox-launcher/raw/refs/heads/main/downloads/Moonlight-v1.4.1-public.exe)
- [Download the Moonlight v1.4.1 ZIP](https://github.com/melandroTools/Moonlight-Roblox-launcher/raw/refs/heads/main/downloads/Moonlight-1.4.1-public.zip)

## Run

For the personalized local copy, double-click `Moonlight-v1.4.1.exe`. For the public build, use `Moonlight-v1.4.1-public.exe`; it shows the owner badge with a crescent fallback instead of the personal photo.

## Build from source

Open a Windows Developer Command Prompt or PowerShell with the .NET Framework 4.x compiler available, then run:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /out:Moonlight.exe /win32icon:Moonlight.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Core.dll /reference:System.Web.Extensions.dll Moonlight.cs
```

This source build uses the crescent fallback badge. The private personalized build adds `/resource:MoonlightFounder.jpg,MoonlightLauncher.FounderAvatar.jpg` to embed the cropped image.

## Ownership and distribution

The source and executable include a Melandro copyright notice and company metadata. A watermark or metadata records attribution but cannot prevent copying or reverse engineering. The repository is public, so anyone can view or copy its contents; the notice does not replace copyright enforcement. The executable is not code-signed, so Windows may show a SmartScreen warning when downloaded from the internet.

Moonlight is an unofficial community utility, not affiliated with or endorsed by Roblox Corporation. Roblox names and marks belong to their respective owners. Roblox lists Linux as unsupported; Moonlight does not provide a Linux compatibility workaround.

