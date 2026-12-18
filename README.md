<div align="center">
  <img src="docs/screenshots/hero.png" alt="Primetime Twitch Player" width="100%" />
</div>

<h1 align="center">Primetime Twitch Player</h1>
<p align="center"><strong>A tiny, borderless Twitch player for Windows — live video, docked chat, Following panel, fullscreen overlays and IRC messaging in one native desktop window.</strong></p>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D6?style=flat-square" alt="Platform" />
  <img src="https://img.shields.io/badge/.NET%20Framework-4.x-512BD4?style=flat-square" alt=".NET Framework 4.x" />
  <img src="https://img.shields.io/badge/WebView2-1.0.4402.50-9146ff?style=flat-square" alt="WebView2 SDK" />
  <img src="https://img.shields.io/badge/version-1.1.0-ff4d6d?style=flat-square" alt="Version 1.1.0" />
  <img src="https://img.shields.io/badge/download-~1.2%20MB-22c55e?style=flat-square" alt="Size ~1.2 MB" />
</p>

---

## Table of contents

- [Showcase](#showcase)
- [Screenshots](#screenshots)
- [Why Primetime Twitch Player?](#why-primetime-twitch-player)
- [Quick start](#quick-start)
- [Feature overview](#feature-overview)
- [Release package & files](#release-package--files)
- [Changelog](#changelog)

---

## Showcase

<p align="center">
  <a href="docs/showcase/windowed-chat-demo.mp4" title="Open the full 1080p60 recording">
    <img src="docs/showcase/windowed-chat-demo.gif" alt="Primetime Twitch Player windowed chat showcase — launch windowed, dock chat, minimize the video while chat stays live, drag chat around, move a browser window, restore the video with chat snapping back, and move the video with the docked chat following" width="96%" />
  </a>
</p>

The recording walks through the windowed workflow on a real desktop with the taskbar visible:

1. Launch **Primetime Twitch Player** windowed and open **CHAT** — it docks right beside the video at the same height.
2. Minimize the video — the chat window keeps running on its own, so you can keep reading chat while doing something else.
3. Drag the chat window around the desktop.
4. Restore Firefox, drag the browser around and scroll the page while chat stays visible on the right.
5. Bring the video back from the taskbar — the chat window snaps straight back into its docked slot beside the video.
6. Drag the video window around — the docked chat follows it, snapped to its side.

Click the GIF to open the full-resolution **1080p60** video: [`docs/showcase/windowed-chat-demo.mp4`](docs/showcase/windowed-chat-demo.mp4).

---

## Screenshots

> UI captured from Primetime Twitch Player. Chat and Following UI use the channels **summit1g**, **Quin69**, **Mendo** and **cdewx** (chat text is from those channels). Gameplay imagery uses publicly available screenshots from **Fall Guys**, **Slime Rancher 2**, **Sea of Thieves**, **Rocket League**, **It Takes Two** and **Forza Horizon 6** for illustration only; all game titles, trademarks and imagery belong to their respective owners. The streamer-cam avatar, LIVE badges and follower alerts are illustrative graphics, not real people.

### Player window — summit1g

<p align="center">
  <img src="docs/screenshots/main-window.png" alt="Main player window with summit1g streamer overlay and bright Fall Guys gameplay" width="92%" />
</p>

**summit1g** in the frameless 16:9 player with the top-right **minimize / close** buttons, the **CHAT / FOLLOWING** pills, an illustrative streamer-cam overlay and the cleaned bottom controls (play/pause, mute/volume and settings only). Gameplay shown: *Fall Guys*.

### Docked chat window — Quin69

<p align="center">
  <img src="docs/screenshots/chat-docked.png" alt="Docked chat window next to bright Slime Rancher 2 gameplay" width="96%" />
</p>

**Quin69** in windowed mode (chat text from Quin69's chat) with chat docked to the right of the video at the same height, a small 8 px (logical) gap, a pitch black body, the Following-style header with live viewer count, a bottom type box and the same thin rounded scrollbar as the Following panel. Gameplay shown: *Slime Rancher 2*.

### Following panel (windowed) — Mendo

<p align="center">
  <img src="docs/screenshots/following-windowed.png" alt="Windowed Following panel next to bright Sea of Thieves gameplay" width="96%" />
</p>

**Mendo** with the Following panel sitting flush against the video (no gap, no black strip) and matching the chat window's height-dependent width. The list shows live followed channels — including **summit1g**, **Quin69**, **cdewx** and **Mendo** — with the header category line reading `Mendo - Delta Force`. Toggling Following expands or shrinks the main window to the right without moving the video or the window position. Gameplay shown: *Sea of Thieves*.

### Fullscreen chat overlay — cdewx

<p align="center">
  <img src="docs/screenshots/fullscreen-chat.png" alt="Fullscreen chat overlay over bright Rocket League gameplay" width="96%" />
</p>

**cdewx** in fullscreen (chat text from cdewx's chat) with the pinned **CHAT** pill open. Fullscreen overlay panels run from the 42 px top margin to the 42 px bottom margin; the chat overlay uses a `#0f0f12` header bar, pitch black `#000000` body, no outer frame, live viewer count and a Following-style scrollbar. Gameplay shown: *Rocket League*.

### Fullscreen Following overlay — summit1g

<p align="center">
  <img src="docs/screenshots/fullscreen-following.png" alt="Fullscreen Following overlay over bright It Takes Two gameplay" width="96%" />
</p>

The fixed Following overlay on **summit1g**'s fullscreen view — live followed channels including **Quin69**, **cdewx** and **Mendo**, viewer counts, active-channel highlight, category line (`summit1g - World of Warcraft`), the same tall layout and the same custom scrollbar. Gameplay shown: *It Takes Two*.

### Compact chat type box — cdewx

<p align="center">
  <img src="docs/screenshots/compact-input.png" alt="Compact chat type box over bright Forza Horizon 6 gameplay" width="96%" />
</p>

Start typing anywhere in **cdewx**'s fullscreen player to open the compact type box. Its bottom edge lines up with the bottom of the fullscreen chat/Following overlays. **Enter** sends the message through Twitch IRC; **Esc** cancels and closes the box, even after clicking outside it. Gameplay shown: *Forza Horizon 6*.

---

## Why Primetime Twitch Player?

- **Clean video, no browser bloat.** One tiny native window (~1.2 MB on disk), no installer, no bundled browser, no background service. Uses the Microsoft Edge WebView2 Runtime already present on Windows 10/11.
- **Truly borderless.** Rounded corners, a black 1 px DWM outer frame, no title bar, no dark grip margin. Drag from anywhere on the video; resize from every edge/corner with a locked 16:9 video area.
- **Chat and Following built in.** A docked windowed chat, a live Following panel showing the current stream category, and tall fixed fullscreen overlays — all styled to match, mutually exclusive where it matters, and remembered correctly across fullscreen and restarts.
- **Clean player controls.** Twitch's fading bottom bar/shadow, promo/ad card, Clip button, Twitch logo and extra buttons are removed; only play/pause, mute/volume and settings remain.
- **Chat without opening chat.** Type directly in the video to send messages through Twitch IRC using the app's own login session — the chat window does not even need to be open.
- **Built for real desktop use.** Toggling chat never steals keyboard focus, dragging chat while the video is minimized lets it sit anywhere until the video returns and snaps it back beside it, toggling Following never jumps the main window, and Escape always cancels the type box.

---

## Quick start

1. Download or build the release (see [Release package & files](#release-package--files)).
2. Run **`PrimetimeTwitchPlayer.exe`** from the `dist` folder (keep the three WebView2 DLLs next to it).
3. The stream opens immediately in a borderless window. Both chat and Following start hidden.
4. Move the pointer near the **top-right corner** to reveal the window buttons and the vertical **CHAT** / **FOLLOWING** pills.
5. Click **CHAT** (top pill) or press **F7** to open chat; click **FOLLOWING** (lower pill) or press **F9** to open the Following panel.
6. Press **Ctrl+L** to log in to Twitch — required for the Following list and for sending chat messages.
7. Start typing anywhere in the video to open the compact chat type box.

### Requirements

| Component | Requirement |
|---|---|
| OS | Windows 10 or Windows 11, 64-bit (x64) |
| Runtime | Microsoft Edge WebView2 Runtime (preinstalled on Windows 11 and most up-to-date Windows 10 systems) |
| Display | Any DPI; per-monitor DPI-aware, tested at 125% scaling |

---

## Feature overview

| Area | Highlights |
|---|---|
| Window | Borderless rounded window, black DWM outer frame, drag from video or top edge, edge/corner resizing, locked 16:9 video area, no black grip margin |
| Top-right chrome | Auto-hiding minimize & close buttons and vertical **CHAT** / **FOLLOWING** pills with directional arrows, `#0f0f12` background, muted gray (`#9999a8`) icons/text and borders (Segoe UI labels); fullscreen Following pins the chrome, while fullscreen Chat keeps only the CHAT pill pinned and lets minimize/close and FOLLOWING fade away |
| Following panel | Live followed channels only, sorted by viewers, active-channel highlight, current stream category line (`Channel - Category`), custom rounded scrollbar, refresh every 60 s / F10, falls back to legacy follows query |
| Windowed layout | Following is flush against the video and sized to match the chat window; toggling it expands/shrinks the window to the right without moving the main window |
| Chat window | Docked right of the video with 8 px gap, same height, proportional width; pitch black body, Following-style header with live viewer count and custom scrollbar; minimize + hide buttons; bottom type box; hide-not-close |
| Chat overlay | Tall fixed fullscreen overlay (42 px top and bottom margins) styled like the Following panel: `#0f0f12` header, `#000000` body, thin rounded scrollbar, `CHAT` + red live count |
| Compact type box | Borderless black bottom-center input aligned with the overlay panel bottom; sends through Twitch IRC WebSocket using the login token from the private WebView2 profile; works even when chat was never opened; Esc works after clicking outside |
| Focus | Toggling chat never steals keyboard focus from the video; typing immediately works in windowed and fullscreen modes; typing while chat has focus feeds its own input box / compact box |
| Fullscreen | F11 / double-click / Esc; HTML fullscreen support; overlays and pills re-parented into Twitch's fullscreen element; windowed chat/Following state snapshot restored on exit |
| Extensions & cleanup | Disabled by default (`enableExtensions=false` + CSS/JS cleanup): Twitch top hover overlay, Prime crowns, paid-promotion labels, ad/promo cards, extension frames and popups removed |
| Player bottom bar | Twitch's fading bottom gradient/shadow, bottom-left promo/Music Kit ad card, Clip button, Twitch logo, fullscreen and extra buttons removed; only play/pause, mute/volume and settings remain |
| Twitch login | Built-in login page in the app window, persistent private WebView2 profile, automatic return to player after login, loads followed channels automatically |
| Persistence | Channel, window bounds, always-on-top, sidebar bounds, chat dimensions and toggle state saved to `settings.ini`; startup always hides chat and Following |

---

## Release package & files

### Release download

A ready-to-run archive is available on the GitHub Releases page and in the repository at:

```
release\PrimetimeTwitchPlayer-v1.1.0-win-x64.zip
```

It contains:

```
PrimetimeTwitchPlayer.exe
Microsoft.Web.WebView2.Core.dll
Microsoft.Web.WebView2.WinForms.dll
WebView2Loader.dll
README.md
```

Unzip anywhere and run `PrimetimeTwitchPlayer.exe`. No installation is required.

### Repository layout

```
primetime-twitch-player/
├─ src/                      C# application source
├─ assets/app.ico            Application icon
├─ docs/screenshots/         Release screenshots used in this README
├─ docs/showcase/            Windowed chat showcase (GIF + 1080p60 MP4)
├─ tests/                    Automated smoke test helpers
├─ dist/                     Built portable binaries (exe + 3 DLLs)
├─ release/                  Packaged ZIP release
├─ build.ps1                 One-command build script
└─ README.md
```

### Build output (v1.1.0)

| File | Size |
|---|---|
| `dist\PrimetimeTwitchPlayer.exe` | ~310 KB |
| `dist\Microsoft.Web.WebView2.Core.dll` | 703,840 bytes |
| `dist\Microsoft.Web.WebView2.WinForms.dll` | 38,792 bytes |
| `dist\WebView2Loader.dll` | 195,424 bytes |
| **Total** | **~1.25 MB** |

### Data locations

- `%LOCALAPPDATA%\TwitchBorderless\WebView2` — private browser profile, Twitch login cookies and web storage.
- `%LOCALAPPDATA%\TwitchBorderless\settings.ini` — channel, window bounds, sidebar/chat dimensions, always-on-top and toggle state.
- No registry keys, services, scheduled tasks or files outside these locations (unless `--profile`/`--settings`/`--log` overrides are used).

---

## Changelog

### Unreleased

- Reverted the automatic Source-quality forcing; Twitch's player quality setting behaves normally again.
- Added the current channel's streaming category to the Following panel header (for example `xQc - Just Chatting`).
- Fullscreen chat overlay now keeps only the **CHAT** pill pinned; the minimize/close buttons and the **FOLLOWING** pill fade away (minimize/close return briefly when the pointer moves into the top-right corner).
- Top-right minimize/close buttons and CHAT/FOLLOWING pills now use the `#0f0f12` background, muted gray (`#9999a8`) icons/text and borders, and the Segoe UI font.
- Following title (`FOLLOWING`) and the streamer-category line are white (category in Segoe UI Bold); the CHAT header title is white and the chat message list uses Segoe UI in both windowed and fullscreen modes.
- Added a windowed-chat showcase recording (GIF + 1080p60 MP4) under `docs/showcase/`: launch windowed, dock chat, minimize the video while chat stays live, drag chat and browser windows, restore the video with chat snapping back, and move the video with docked chat following.
- Refreshed all README screenshots with bright gameplay scenes (*Fall Guys*, *Slime Rancher 2*, *Sea of Thieves*, *Rocket League*, *It Takes Two*, *Forza Horizon 6*) plus illustrative streamer-cam, LIVE badge and follower-alert overlays; the UI uses the channels **summit1g**, **Quin69**, **Mendo** and **cdewx**.

### v1.1.0

- **Taller fullscreen overlays:** CHAT and FOLLOWING overlay panels now stretch from a 42 px top margin to a 42 px bottom margin (450×976 on 1920×1080 @125%) instead of the previous fixed 640 px height.
- **Aligned compact type box:** moved down to a 42 px bottom margin so its bottom edge lines up with the chat/Following overlay bottom; fullscreen positioning now clamps to full screen bounds instead of the taskbar working area.
- **Cleaner Twitch player:** removed the bottom control-bar gradient/shadow, the bottom-left promo/ad card (`ax-overlay` / Music Kit card), Clip button, Twitch logo, fullscreen and extra control buttons; only play/pause, mute/volume and the settings gear remain.
- **Refreshed screenshots & README:** all gameplay screenshots replaced with bright open-source game scenes (0 A.D., SuperTuxKart) plus an illustrative streamer-cam overlay; README trimmed and updated for v1.1.0.

### v1.0.0

Initial public release of **Primetime Twitch Player** (formerly developed as Twitch Borderless). Highlights included in this build:

- Borderless rounded 16:9 player window with black DWM frame and no dark grip margin; native drag anywhere on video and aspect-locked edge/corner resizing.
- Auto-hiding black top-right minimize/close buttons and vertical black CHAT/FOLLOWING pills with directional arrows and fullscreen pinning.
- Extension disabling and injected cleanup of Twitch hover overlays, Prime/promo icons, extension frames and popups; controls re-parent into Twitch HTML fullscreen.
- Live Following panel using Twitch SideNav GQL with legacy fallback, viewer counts, active-channel highlight, 60 s refresh, F10 refresh and custom rounded scrollbar.
- Windowed Following panel restored flush against video (no gap/black strip), resized horizontally to match docked chat width, expanding/shrinking the window to the right without ever moving the main window.
- Docked windowed chat with 8 px logical gap, same height, proportional width, snap-back after dragging, minimized-window drag protection, minimize/close buttons, hide-not-close WebView2 lifecycle, bottom type box and instant reopen.
- Fullscreen chat and Following overlays with fixed geometry, mutual exclusivity, pinned pills and exact windowed-state restore rules on entering/leaving fullscreen.
- Unified Following-style chat header (`CHAT` + red live viewer count) in both modes; `#0f0f12` header bar, `#000000` pitch black chat body, matching thin rounded scrollbar, black backgrounds and black outer window frame.
- Compact bottom-center chat type box with IRC WebSocket sending via the app login session, auto-appended typing after click-away, and Escape cancel/close that works from any focus location without leaving fullscreen.
- Focus fixes: toggling chat in windowed or fullscreen mode never steals keyboard focus from the video; typing while chat is focused feeds the docked input (windowed) or compact input (fullscreen).
- Rebranded as Primetime Twitch Player (`PrimetimeTwitchPlayer.exe`) while preserving the existing `%LOCALAPPDATA%\TwitchBorderless` profile/settings compatibility.
- Full README, release screenshots, packaged release ZIP and end-to-end smoke test suite.
