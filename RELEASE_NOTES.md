# Moonlight 2.3 (dev build)

## New
- **Pulse page.** A live look at the Roblox session on this PC: running state, CPU and memory
  sparklines, session length, and the newest lines from Roblox's own log file. Refreshes every
  two seconds while the page is open; nothing is uploaded anywhere.
- **Ctrl+7** jumps to Pulse. The command palette lists it under "Go to" and the Settings
  "Open on" choice can start Moonlight on it.

## Fixed
- The Home stat tiles and the two list cards were drawn over the hero card, hiding the
  Play / Open page / Copy link / Save to library buttons and clipping the tiles. The hero now
  stays on top of the list cards and the tiles sit below it.
- Pulse lays its cards out on every resize instead of only when the page is first shown.

## From 2.2
- Always on top (Ctrl+T), Roblox session time in the window title.
- Ctrl+K tools: logs, data folder, backup, PC info.
- Solid moonlit panels, hairline borders, calmer sky; less flicker while the background animates.
- Maximize lands correctly on a second monitor.
