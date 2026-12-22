# Moonlight for Windows

Version 2.3 **dev build**.

> Got this from someone unknown? Message Melandro on GitHub and download only from https://github.com/melandroTools/Moonlight-Roblox-launcher. Please do not share pirated copies.

Moonlight is an unofficial Windows launcher utility for Roblox experiences, built with Windows Forms on .NET Framework 4.x. It is not affiliated with or endorsed by Roblox Corporation.

## What's new in 2.0

- **Liquid-glass UI.** A drifting aurora backdrop feeds frosted glass panes with a specular rim, an animated rim glint, a cursor spotlight, button ripples, aurora ribbons, shooting stars and a real moon-phase widget.
- **Six accent themes** (Aurora, Ocean, Sunset, Lagoon, Rose, Mono), glass intensity, window opacity and text size.
- **Command palette (Ctrl+K).** Jump to any page, apply or restore FastFlags, change accent, toggle effects, or play a favorite or recent place.
- **Official account connection.** The Account page signs you in through Roblox's own OAuth 2.0 (authorization code + PKCE) in your browser. It shows your avatar, name, join date and friend/follower counts, has a public player lookup, and quick links. A sidebar chip shows who is connected.
- **Tabbed Settings.** Appearance, Effects, Behavior (start page, Enter-key play mode, clipboard link detection, close after launch, confirm before apply, update check at launch) and Tools.
- **Library and Graphics.** Favorites with rename, recents, graphics presets and a searchable FastFlag editor with import, export and named profiles.
- Shortcuts: Ctrl+1..7 switch pages, Ctrl+K opens the palette.

## New in 2.3

**Pulse** is a live read on the Roblox session on this PC: running state, CPU and memory
sparklines, session length and the newest lines from Roblox's log file. It refreshes every
two seconds while the page is open and nothing leaves the machine. **Ctrl+7** opens it.

The Home page also got a layout fix: the stat tiles and list cards were covering the hero
card's buttons.

## New in 2.2

Ctrl+T keeps the window on top. The title shows how long Roblox has been running. Ctrl+K adds: open Roblox logs, open Moonlight data, back up data to the Desktop, copy PC info.

## Account connection and privacy

Moonlight connects to Roblox only through the official OAuth flow:

1. In [Creator Hub](https://create.roblox.com/dashboard/credentials) create an OAuth 2.0 app as a **public client** (no secret). Roblox may require an ID-verified account to register apps.
2. Add the redirect URI shown on the Account page (`http://localhost:53682/callback`) and the scopes `openid` and `profile`.
3. Paste the numeric client ID into the Account page and click **Sign in with Roblox**.

You sign in on roblox.com in your own browser. Moonlight never sees your password and never reads cookies, `.ROBLOSECURITY`, session tokens or the Roblox client's files. Access and refresh tokens are encrypted with Windows DPAPI for your user account only, and are revoked with Roblox when you sign out. The public profile lookups use Roblox's public APIs over HTTPS to a fixed host allowlist.

Note: this build's sign-in could not be tested against Roblox itself. If Roblox does not accept a `localhost` redirect for your app, sign-in will report an error and the rest of Moonlight keeps working.

## Graphics and FastFlags

Moonlight edits only the 18 keys on Roblox's published local-client FastFlag allowlist ([official list](https://devforum.roblox.com/t/allowlist-for-local-client-configuration-via-fast-flags/3966569/)). Every apply shows a preview, backs up the original file first, and writes atomically. **Restore original** brings the backup back. Close Roblox before applying; settings take effect on the next launch. Roblox can ignore local overrides or change its allowlist.

## Build from source

Easiest: unzip the source and double-click **build.bat**. It uses the .NET Framework 4.x `csc.exe` that ships with Windows and makes `Moonlight.exe`.

Or by hand in PowerShell:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /out:Moonlight.exe /win32icon:Moonlight.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Core.dll /reference:System.Web.Extensions.dll /reference:System.Security.dll (Get-ChildItem Moonlight*.cs).Name
```

The source is C# 5 compatible. The public build uses a crescent fallback for the owner badge; add `/resource:MoonlightFounder.jpg,MoonlightLauncher.FounderAvatar.jpg` to embed a portrait in a private build.

Settings are stored in `%LOCALAPPDATA%\MoonlightLauncher`. Startup errors are logged to `%TEMP%\Moonlight-startup.log`.

## Ownership

Moonlight source and executable carry a **© 2026 Melandro** notice. The executable is not code-signed, so Windows SmartScreen may warn when it is downloaded. Roblox names and marks belong to their respective owners.
