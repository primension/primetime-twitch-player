<div align="center">
  <img src="docs/screenshots/hero.png" alt="Primetime Twitch Player" width="100%" />
</div>

<h1 align="center">Primetime Twitch Player</h1>
<p align="center"><strong>A tiny, borderless Twitch player for Windows — live video, docked chat, Following panel, fullscreen overlays and IRC messaging in one native desktop window.</strong></p>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D6?style=flat-square" alt="Platform" />
  <img src="https://img.shields.io/badge/.NET%20Framework-4.x-512BD4?style=flat-square" alt=".NET Framework 4.x" />
  <img src="https://img.shields.io/badge/WebView2-1.0.4402.50-9146ff?style=flat-square" alt="WebView2 SDK" />
  <img src="https://img.shields.io/badge/version-1.0.0-ff4d6d?style=flat-square" alt="Version 1.0.0" />
  <img src="https://img.shields.io/badge/download-~1.2%20MB-22c55e?style=flat-square" alt="Size ~1.2 MB" />
</p>

---

## Table of contents

- [Screenshots](#screenshots)
- [Why Primetime Twitch Player?](#why-primetime-twitch-player)
- [Quick start](#quick-start)
- [Feature overview](#feature-overview)
- [Full specification](#full-specification)
  - [Window, chrome & resizing](#window-chrome--resizing)
  - [Top-right controls & toggle pills](#top-right-controls--toggle-pills)
  - [Following panel](#following-panel)
  - [Chat window](#chat-window)
  - [Chat sending & the compact type box](#chat-sending--the-compact-type-box)
  - [Fullscreen mode & state memory](#fullscreen-mode--state-memory)
  - [Twitch login](#twitch-login)
  - [Settings & persistence](#settings--persistence)
- [Keyboard & mouse reference](#keyboard--mouse-reference)
- [How it works (technical architecture)](#how-it-works-technical-architecture)
- [Command-line options & environment variables](#command-line-options--environment-variables)
- [Build from source](#build-from-source)
- [Testing](#testing)
- [Release package & files](#release-package--files)
- [Troubleshooting](#troubleshooting)
- [Changelog — v1.0.0](#changelog--v100)

---

## Screenshots

> All gameplay screenshots were captured from the live app watching **Sardaco** at maximum source quality (**1920×1080**).

### Player window

<p align="center">
  <img src="docs/screenshots/main-window.png" alt="Main player window" width="92%" />
</p>

The frameless 16:9 player with the auto-hiding top-right **minimize / close** buttons and the **CHAT / FOLLOWING** toggle pills.

### Docked chat window

<p align="center">
  <img src="docs/screenshots/chat-docked.png" alt="Docked chat window next to the video" width="96%" />
</p>

In windowed mode the chat docks to the right of the video with the same height, a small 8 px (logical) gap, a pitch black body, the Following-style header with live viewer count, a bottom type box and the same thin rounded scrollbar as the Following panel.

### Following panel (windowed)

<p align="center">
  <img src="docs/screenshots/following-windowed.png" alt="Windowed Following panel" width="96%" />
</p>

The Following panel sits flush against the video (no gap, no black strip) and matches the chat window's height-dependent width. Toggling it expands or shrinks the main window to the right without moving the video or the window position.

### Fullscreen chat overlay

<p align="center">
  <img src="docs/screenshots/fullscreen-chat.png" alt="Fullscreen chat overlay" width="96%" />
</p>

In fullscreen the pinned **CHAT / FOLLOWING** pills open fixed overlay panels. The chat overlay uses a `#0f0f12` header bar, pitch black `#000000` body, no outer frame, live viewer count and a Following-style scrollbar.

### Fullscreen Following overlay

<p align="center">
  <img src="docs/screenshots/fullscreen-following.png" alt="Fullscreen Following overlay" width="96%" />
</p>

The fixed Following overlay over the fullscreen video — live followed channels, viewer counts, active-channel highlight and the same custom scrollbar.

### Compact chat type box

<p align="center">
  <img src="docs/screenshots/compact-input.png" alt="Compact chat type box" width="96%" />
</p>

Start typing anywhere in the player to open the compact bottom-center type box. **Enter** sends the message through Twitch IRC; **Esc** cancels and closes the box, even after clicking outside it.

---

## Why Primetime Twitch Player?

- **Clean video, no browser bloat.** One tiny native window (~1.2 MB on disk), no installer, no bundled browser, no background service. Uses the Microsoft Edge WebView2 Runtime already present on Windows 10/11.
- **Truly borderless.** Rounded corners, a black 1 px DWM outer frame, no title bar, no dark grip margin. Drag from anywhere on the video; resize from every edge/corner with a locked 16:9 video area.
- **Chat and Following built in.** A docked windowed chat, a live Following panel, and fixed fullscreen overlays — all styled to match, mutually exclusive where it matters, and remembered correctly across fullscreen and restarts.
- **Chat without opening chat.** Type directly in the video to send messages through Twitch IRC using the app's own login session — the chat window does not even need to be open.
- **Focused on the video.** Twitch extensions, hover overlays, leaderboards, badges and popups are stripped away so nothing blocks clicks or covers the stream.
- **Built for real desktop use.** Toggling chat never steals keyboard focus, dragging chat snaps it back, toggling Following never jumps the main window, and Escape always cancels the type box.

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
| Optional | Node.js only for running the automated smoke test (not needed to run the app) |

---

## Feature overview

| Area | Highlights |
|---|---|
| Window | Borderless rounded window, black DWM outer frame, drag from video or top edge, edge/corner resizing, locked 16:9 video area, no black grip margin |
| Top-right chrome | Auto-hiding black minimize & close buttons, vertical black **CHAT** / **FOLLOWING** pills with directional arrows, pinned in fullscreen when an overlay is open |
| Following panel | Live followed channels only, sorted by viewers, active-channel highlight, custom rounded scrollbar, refresh every 60 s / F10, falls back to legacy follows query |
| Windowed layout | Following is flush against the video and sized to match the chat window; toggling it expands/shrinks the window to the right without moving the main window |
| Chat window | Docked right of the video with 8 px gap, same height, proportional width; pitch black body, Following-style header with live viewer count and custom scrollbar; minimize + hide buttons; bottom type box; hide-not-close |
| Chat overlay | Fixed fullscreen overlay styled like the Following panel: `#0f0f12` header, `#000000` body, thin rounded scrollbar, `CHAT` + red live count |
| Chat sending | Compact bottom-center type box; sends through Twitch IRC WebSocket using the login token from the private WebView2 profile; works even when chat was never opened; Esc works after clicking outside |
| Focus | Toggling chat never steals keyboard focus from the video; typing immediately works in windowed and fullscreen modes; typing while chat has focus feeds its own input box / compact box |
| Fullscreen | F11 / double-click / Esc; HTML fullscreen support; overlays and pills re-parented into Twitch's fullscreen element; windowed chat/Following state snapshot restored on exit |
| Extensions | Disabled by default (`enableExtensions=false` + CSS/JS cleanup): Twitch top hover overlay, Prime crowns, paid-promotion labels, extension frames and popups removed |
| Twitch login | Built-in login page in the app window, persistent private WebView2 profile, automatic return to player after login, loads followed channels automatically |
| Persistence | Channel, window bounds, always-on-top, sidebar bounds, chat dimensions and toggle state saved to `settings.ini`; startup always hides chat and Following |
| Customization | Command-line channel/fullscreen/profile/settings/log/DevTools port options; environment variables for isolated testing |

---

## Full specification

### Window, chrome & resizing

- **Frameless WinForms window** (`FormBorderStyle.None`) with `WS_MINIMIZEBOX` and `WS_MAXIMIZEBOX` injected so clicking the taskbar button minimizes it like a normal Windows app.
- **Rounded corners** using DWM window corner preference (`DWMWA_WINDOW_CORNER_PREFERENCE`) in windowed mode; square fullscreen window in fullscreen mode.
- **Black outer frame** via `DWMWA_BORDER_COLOR` (`#000000`) on the main window, chat window and compact input popup. This replaces the default light 1 px Windows 11 DWM frame so rounded edges blend into the dark UI.
- **No dark grip margin.** `Grip = 0` and `Padding = 0`; the WebView2 video fills the entire rounded client area.
- **Move the window** by pressing and dragging anywhere on the video (a lightweight native move loop starts immediately), or by dragging the thin hidden strip along the top edge. The mouse cursor changes over interactive UI; left-clicking the video does not pause playback.
- **Resize the window** by dragging any edge or corner. Invisible hit zones inside the page start the native aspect-locked resize loop; the main form handles `WM_SIZING` and keeps the 16:9 video area exact.
- **Aspect-ratio lock.** Resizing from a width edge recomputes height; resizing from a height edge recomputes width (plus the current sidebar width when Following is open). Saved sizes are fitted to 16:9 at startup.
- **Auto-hide drag strip.** A subtle 46×4 px indicator appears at the top center only when hovering the top drag strip.
- **Screen-edge safety.** Position is never shifted by toggling Following; the window simply grows or shrinks to the right from its current Left/Top. Startup and fullscreen exit clamp the window to the visible work area.
- **DPI-aware.** Uses `GetDpiForWindow` / `GetDpiForSystem`; all logical measurements (padding, pills, borders, gaps, header text, popup) scale with the window DPI.

### Top-right controls & toggle pills

- **Window controls** appear when the pointer enters the top-right hotspot (`x ≥ width − 190 && y ≤ 72`) and fade out after the pointer leaves:
  - **Minimize** (`–`) and **Close** (`×`) buttons: 30×26 logical px, solid black `#000000`, subtle neutral border (`rgba(255,255,255,0.24)`), red hover on Close.
  - **CHAT** pill (top) and **FOLLOWING** pill (bottom): 28 px wide, black rounded pills; CHAT is 104 px tall, FOLLOWING 126 px tall, stacked 6 px apart under the window buttons.
- **Directional state:** each pill shows a right-pointing chevron when its panel is hidden and flips to left-pointing when open. The pill stays in place while its panel is open (not hovered away in windowed mode).
- **Fullscreen pinning:** in fullscreen, any open overlay pins the pills (and controls group) visible; closing the last overlay restores auto-hide.
- **Fullscreen re-parenting:** the injected controls, pills, drag zone and resize zones are moved into Twitch's HTML fullscreen element when a stream enters HTML fullscreen, so they stay clickable and visible.
- **Extension-proof:** on channels with Twitch extensions (e.g. extension supervisor iframes), the cleanup logic removes extension frames/overlays that would otherwise intercept hover/click events in fullscreen.

### Following panel

- **Data source:** Twitch's personalized SideNav persisted GQL query (`FollowsService`), authenticated with the app profile's `auth-token` cookie and `unique_id` device id, requesting up to 100 entries. Only live channels are kept, sorted by viewer count descending.
- **Fallback:** if SideNav fails, the legacy `FollowedChannels` query is used so recently followed live channels still appear.
- **Rows:** red live dot, channel display name, compact viewer count (e.g. `54.4K`), hover background, purple accent + tinted row for the channel currently playing. Click a row to switch channel immediately.
- **Header:** large gray `FOLLOWING` (Segoe UI 15.25 pt bold), red `<n> LIVE` count (Segoe UI 10 pt bold), refresh icon button, separator line and subtle left hairline border.
- **Scrolling:** mouse wheel and a custom rounded scrollbar (`5` logical px wide, 3 px right margin, track `#191921`, thumb `#4c4c61`, hover/drag `#787891`).
- **Refresh:** on startup, after login, every 60 seconds, when clicking the refresh icon, and with **F10**.
- **Windowed mode:**
  - Flush against the right edge of the video — **no gap and no black strip**.
  - Width is identical to the docked chat window width for the current window height: proportional to height using the remembered chat ratio (default `0.58`), clamped to 300–640 logical px.
  - Fills the full window height and scales its width when the window height changes.
  - Showing/hiding expands or shrinks the main window to the right by exactly the sidebar width, keeping the video area and the window's Left/Top fixed — it never jumps, even near a screen edge.
- **Fullscreen mode:** fixed, non-movable, non-resizable overlay panel (`ComputeOverlayPanelBounds`: 360×640 logical px, 48 px right margin, 42 px top margin, min 220 px), rounded region, dark `#0f0f12` background, same scrollbar, custom region corners. Mutually exclusive with the chat overlay: opening one closes the other.
- **Not logged in:** shows a compact "Log in to Twitch" prompt with a **Log in** button.
- **Privacy:** session token is read from the app's own WebView2 cookies in memory and sent only over HTTPS to Twitch's GQL endpoint; it is never written to settings, logs or elsewhere.

### Chat window

- **Manual toggle only:** chat starts hidden on every launch. Open/close with the **CHAT** pill, **F7**, or right-click → **Chat window**. Typing in the player never opens the chat window.
- **Hide, don't close:** hiding chat calls `Hide()`, leaving its WebView2 and Twitch connection alive. Reopening is instant with no navigation or reconnect log; only exiting the app destroys it.
- **Page cleanup (injected `ChatScript`):**
  - Pitch black `#000000` background on `html`, `body`, `.chat-room`, `.stream-chat`, `.chat-room__content`, `.scrollable-area` and `.chat-scrollable-area__message-container`.
  - Hides Twitch's chat header, input box, input buttons, badge carousel, consent banner, leaderboards and reply buttons. Only the message list is shown.
  - Same thin rounded scrollbar look as the Following panel: `11 px` scrollbar area with `3 px` transparent border + `background-clip: content-box` producing a 5 px rounded pill inset 3 px; track `#191921`, thumb `#4c4c61`, hover `#787891`; standard `scrollbar-width`/`scrollbar-color` reset so the WebKit styling renders.
  - `MutationObserver` + 600 ms interval keep cleanup applied as Twitch re-renders.
- **Header (both modes):** drawn natively in the WinForms window: `#0f0f12` background (the Following panel background), large gray `CHAT` title (`Segoe UI 15.25 pt bold`, `#9999a8`), red `<n> LIVE` count underneath (`Segoe UI 10 pt bold`, `#ff6870`), separator line (`#1f1f26`). Live count comes from authenticated GQL `user(login){stream{viewersCount}}` refreshed when chat opens, on channel change and on follows refresh; falls back to the last follows viewer count or plain `LIVE`.
  - Windowed mode adds **minimize** (`–`) and **close** (`×`) buttons on the right, same 30×26 logical size as the main window buttons.
  - Overlay mode has no buttons; header matches Following exactly (flat panel with thin left hairline border `#22222a` in overlay mode).
- **Windowed mode layout:**
  - Borderless, rounded corners, `ShowInTaskbar = true`.
  - Docked to the right of the main window: `X = main.Right + gap`, `Y = main.Top`, same height as the main window. Gap = `8` logical px (10 physical px at 125% DPI).
  - Width = `round(main.Height × chatRatio)` clamped between 300 and 640 logical px. `chatRatio` is derived from saved `chatwidth / chatheight` when valid (0.30–0.85), otherwise `0.58`.
  - Follows main window moves and resizes in real time.
  - **Dragging:** active chat window can be dragged by its header (native `HTCAPTION` move). When released, `WM_EXITSIZEMOVE` triggers a snap-back to the docked position beside the main window; offsets are always reset to zero (`chatoffsetx=0`, `chatoffsety=0`) and ignored when docking. Dragging while the main window is minimized is ignored; restoring main snaps chat back.
  - **Minimize button** minimizes chat to the taskbar; clicking CHAT or the taskbar restores it docked.
  - **Close button** hides chat (same as F7) without closing its WebView2.
- **Bottom type box (windowed):** rounded dark input (`#000000`) with a subtle neutral border (brighter on focus, no purple), placeholder `Send a message` hidden as soon as the box is focused, Segoe UI 10.5 pt text. **Enter** sends via `ChatSenderService`; **Esc** clears the input. Typing while the chat window has focus is forwarded from the chat page into this box automatically.
- **Fullscreen overlay:** fixed, non-movable, non-resizable panel over the video to the left of the pinned pills (same 360×640 logical bounds formula as the Following overlay), rounded region, no window buttons. Opening Following closes chat, opening chat closes Following, clicking the active pill closes it.
- **Channel sync:** switching channel in the player navigates the chat page to the new channel; chat shares the main app's WebView2 profile.
- **Link handling:** Twitch links inside chat navigate the chat window; external links open in the default browser.

### Chat sending & the compact type box

- **Compact type box (`ChatInputPopup`):** a small owned borderless topmost window (560×46 logical px, 700×58 physical at 125%), centered horizontally at the bottom of the video (92 logical px above the bottom edge), pitch black `#000000`, no border, rounded corners, Segoe UI 11.5 pt white text.
- **Open:** type any printable character while the player has focus (windowed or fullscreen). The injected page keydown handler intercepts the character before Twitch's single-key shortcuts, posts `tb:type:<char>` and opens the box with that character. Typing never opens the chat window.
- **While open:** subsequent characters go into the text box; **Enter** sends and closes; **Esc** cancels, clears the draft and closes.
- **Click-away safety:** clicking the video, chat, Following panel or another app window moves focus away, but **Esc still cancels and closes the type box** (and the first Esc does not exit fullscreen). Implemented across all focus paths:
  - Main page `keydown` → `tb:escape` → `PlayerForm.HandleEscape()` closes the popup first.
  - Main form `ProcessCmdKey` and chat form `ProcessCmdKey` / chat-page `Escape` event close the popup first.
  - After the popup closes, focus returns to the player WebView2 so you can keep typing immediately.
- **Reopen with text preserved:** clicking outside and then typing again re-activates the existing popup and appends characters; press Enter to send or Esc to cancel.
- **Sending (`ChatSenderService`):**
  - Connects to `wss://irc-ws.chat.twitch.tv:443` with the app profile's Twitch OAuth token and login from the `auth-token` cookie.
  - Sends `PASS oauth:…`, `NICK …`, joins `#channel`, then `PRIVMSG #channel :message`.
  - Serialized with semaphores; reuses the socket across messages; switches channels with `PART`/`JOIN`; reconnects and retries once if the socket dropped.
  - Sanitizes line breaks/whitespace and respects Twitch chat limits; message text is never logged (only `Chat message sent.` or a failure reason).
  - Works even if the chat window was never opened; when chat is open the sent message appears in the list like any other message.
- **Focus behavior:** toggling chat (windowed or fullscreen) shows the chat window with `ShowWithoutActivation`, so keyboard focus stays on the video. In windowed mode typing while chat itself has focus goes into the docked bottom type box; in fullscreen overlay mode typing while the overlay has focus is forwarded to the compact type box.

### Fullscreen mode & state memory

- **Enter/exit:** **F11**, **double-click** on the video, right-click menu → **Fullscreen**, or Twitch's own fullscreen button. Exit with **Esc**, **F11**, or double-click. Esc while the compact type box is open only closes the type box first.
- **Fullscreen window:** covers the entire monitor work area (1920×1080 at 100% on a 1080p display, bound to screen), square corners, topmost if always-on-top is enabled, resize zones disabled, sidebar becomes a fixed overlay instead of docked.
- **HTML fullscreen support:** listens for `ContainsFullScreenElementChanged`; when Twitch's player enters HTML fullscreen the injected chrome (buttons, pills, drag zone) is re-parented into the fullscreen element so it remains on top and clickable at all times.
- **Windowed state snapshot:** when entering fullscreen, the app records whether windowed Chat and Following were open, then hides any open windowed chat and disables/reset the docked sidebar. In fullscreen, overlays can be toggled freely without changing that snapshot.
- **Restore rule on exit:** exactly the saved windowed state is restored:
  - Chat open before entering → chat reappears docked on exit.
  - Chat closed before entering → stays hidden on exit, even if the chat overlay was opened in fullscreen.
  - Following open before entering → Following reappears windowed on exit.
  - Following closed before entering → stays hidden on exit, even if the Following overlay was opened in fullscreen.
  - Chat and Following remain mutually exclusive in windowed mode.
- **Fullscreen overlays:** CHAT and FOLLOWING open fixed panels to the left of the pinned pills. Only one can be open at a time; opening one closes the other; clicking the active pill closes it. Neither overlay can be moved or resized.

### Twitch login

- Open the login page in-app with **Ctrl+L**, the **Log in** button in the Following panel, or right-click → **Log in to Twitch…**.
- The Twitch login page loads inside the same borderless WebView2 window; enter username, password and (if requested) the 6-digit email verification code directly on Twitch's page.
- The app never sees, stores or logs your password or email code.
- A timer watches for Twitch redirecting back after login; the app automatically returns to the player and refreshes followed channels.
- The WebView2 profile at `%LOCALAPPDATA%\TwitchBorderless\WebView2` persists cookies so you stay logged in between launches. This folder is private to the app; delete it to sign out/reset the browser session.
- The legacy `TwitchBorderless` folder name is intentionally preserved so existing logins and settings continue to work after the rebrand.

### Settings & persistence

Settings are stored as UTF-8 `key=value` lines in `%LOCALAPPDATA%\TwitchBorderless\settings.ini` (override with `--settings FILE` or `TWITCH_BORDERLESS_SETTINGS`). Writes are atomic-friendly full rewrites; malformed values are ignored with safe defaults.

| Key | Type | Meaning |
|---|---|---|
| `channel` | login `[a-z0-9_]{2,25}` | Last watched channel (default `jokerdtv`) |
| `x`, `y`, `width`, `height` | int | Main window bounds with chat/Following hidden; fitted to 16:9 at startup |
| `topmost` | `0`/`1` | Always-on-top state |
| `sidebar` | `0`/`1` | Last windowed Following visibility (startup always resets hidden) |
| `sidex`, `sidey`, `sidewidth`, `sideheight` | int | Last window bounds with Following visible |
| `chatopen` | `0`/`1` | Last chat visibility during session (startup always resets hidden) |
| `chatx`, `chaty`, `chatwidth`, `chatheight` | int | Chat window bounds; width/height feed the remembered chat dock ratio |
| `chatoffsetx`, `chatoffsety` | int | Legacy offset fields; always written as `0`, values > 6000 discarded on load, ignored for docking |

- **Startup behavior:** both Following and Chat always start hidden. The app restores channel, main window position/size, aspect ratio and always-on-top; it derives docked panel widths from the remembered sizes.
- **Settings save points:** moving/resizing main window, toggling sidebar/chat/fullscreen/topmost, changing channel, app exit.
- **Logging:** optional via `--log FILE` or `TWITCH_BORDERLESS_LOG`; logs lifecycle, commands, window bounds, navigation, chat count/viewer count results and errors. Typed chat characters and message contents are never logged; auth tokens are never logged.

---

## Keyboard & mouse reference

| Action | Shortcut / gesture |
|---|---|
| Move window | Hold left mouse button on video and drag; or drag the top strip near the top edge |
| Resize window | Drag any window edge or corner (aspect-locked 16:9) |
| Fullscreen on/off | Double-click video, **F11**, or right-click → Fullscreen |
| Leave fullscreen | **Esc**, **F11**, or double-click |
| Always on top | **F8** |
| Show/hide Following | **F9**, click **FOLLOWING** pill, or right-click → Following sidebar |
| Refresh followed channels | **F10** or click refresh icon in Following header |
| Show/hide chat | **F7**, click **CHAT** pill, or right-click → Chat window |
| Show/hide top-right controls | Move pointer near top-right corner |
| Press/release chat overlay (fullscreen) | Click pinned **CHAT** pill; clicking **FOLLOWING** switches overlay |
| Open chat type box | Start typing any printable character while player has focus |
| Send message | **Enter** in compact type box |
| Cancel / close type box | **Esc** (works even after clicking outside; first Esc does not leave fullscreen) |
| Clear docked chat input | **Esc** in windowed chat bottom input |
| Change channel | **Ctrl+K**, or click a channel row in Following |
| Log in to Twitch | **Ctrl+L** |
| Back to player | **Ctrl+B** |
| Reload player | **F5** |
| Minimize | **Ctrl+M**, top-right minimize button, or taskbar button |
| Minimize chat | `–` button in windowed chat header |
| Help / shortcuts dialog | **F1** |
| App menu | Right-click anywhere (Shift+right-click keeps Twitch page context menu) |
| Exit | **Ctrl+Q** or top-right close button |

---

## How it works (technical architecture)

### Technology stack

| Layer | Technology |
|---|---|
| Language / runtime | C# compiled with the .NET Framework 4.x `csc.exe` (x64, `/optimize+`, C# 5 compatible) |
| UI framework | Windows Forms (`System.Windows.Forms`, `System.Drawing`) |
| Embedded browser | Microsoft Edge WebView2 SDK **1.0.4402.50** (Evergreen Runtime, tested on runtime 159.0.4402.55) |
| Networking | `HttpClient` + `System.Web.Script.Serialization` for Twitch GQL; `ClientWebSocket` (`System.Net.WebSockets`) for Twitch IRC; WebView2 cookie manager for session tokens |
| Native interop | `user32.dll`, `dwmapi.dll`, `kernel32.dll` P/Invoke for borderless window styles, DWM corners/border color, window dragging, aspect-locked resizing and taskbar minimize behavior |
| Injected page code | Self-contained JavaScript + CSS (`PageAssets.InjectedScript`, `ChatForm.ChatScript`) inserted via WebView2 `AddScriptToExecuteOnDocumentCreatedAsync` |
| Packaging | Portable folder: `PrimetimeTwitchPlayer.exe` + 3 WebView2 interop DLLs; no installer, no admin rights |

### Process & component map

```
PrimetimeTwitchPlayer.exe
├─ Program.cs                 STA entry point, CLI parsing, global error handling
└─ PlayerForm (main window)
   ├─ WebView2 (Twitch player page)
   │  └─ PageAssets injected JS/CSS
   │     • top-right buttons + CHAT/FOLLOWING pills
   │     • drag zone + resize hit zones
   │     • extension / overlay cleanup
   │     • keyboard interception (typing -> compact box, F-keys, Esc)
   ├─ FollowsSidebar (custom-painted control)
   │  • windowed docked panel / fullscreen overlay
   │  • custom header, rows, scrollbar
   ├─ ChatForm (separate borderless window)
   │  ├─ native header (CHAT + live count + min/X in windowed)
   │  ├─ bottom type box (windowed)
   │  └─ WebView2 (Twitch popout chat page)
   │     └─ ChatScript: black bg, Following-style scrollbar, cleanup,
   │        key forwarding (typing / Esc / F7)
   ├─ ChatInputPopup (compact bottom-center type box)
   ├─ ChatSenderService (Twitch IRC WebSocket sender)
   ├─ FollowsService (GQL follows, viewer counts, auth cookie reader)
   ├─ AppSettings / AppOptions / Logger / Native / ChannelDialog
   └─ DarkMenuRenderer (custom dark context menu)
```

### Key mechanisms

- **Injected page boot:** `PageAssets.InjectedScript` installs a style sheet (`#twitch-borderless-style`), a top drag strip, top-right window controls, the two toggle pills, and invisible resize hit zones. A 1 s watchdog re-installs missing UI after Twitch DOM updates and keeps extension cleanup applied.
- **Extension disabling:** the player URL is loaded with `enableExtensions=false&parent=twitch.tv&player=popout`, browser flag `--disable-features=CalculateNativeWinOcclusion` and `--autoplay-policy=no-user-gesture-required`. Injected CSS/JS hides Twitch's top hover overlay, info cards, Prime/benefit icons, paid-promotion labels, extension iframes (`.extension-view__iframe`, `ext-twitch.tv` supervisor frames) and extension popups.
- **Native dragging:** pressing the video sends `tb:drag-start` plus cursor coordinates; the host starts a 10 ms timer moving the window with `SetWindowPos`, ending on mouse-up (`GetAsyncKeyState(VK_LBUTTON)`). The top strip initiates drags from anywhere along the top edge.
- **Native aspect-locked resizing:** invisible edge/corner zones send `tb:resize-start:<direction>`; the form resolves screen coordinates and calls `SendMessage(WM_NCLBUTTONDOWN, HT*, cursorPos)` to enter the native resize loop, intercepts `WM_SIZING` and rewrites the proposed rect to keep the video 16:9 (plus sidebar width when visible).
- **Toggle pills state:** host calls `__tbSetToggleState(name, open)` and `__tbSetChromePinned(bool)` so arrows, open styling and fullscreen pinning stay in sync with native panel visibility.
- **Fullscreen re-parenting:** `ensureChromeParent()` moves the injected controls, pills, drag zone and resize container into `document.fullscreenElement` when Twitch enters HTML fullscreen, then restores them when leaving.
- **Chat window:** a separate WinForms `Form` owns its own WebView2 environment view sharing the same user data folder. Its native header and input box are custom-painted; the injected `ChatScript` strips Twitch chrome and installs the black background + Following-style scrollbar. `SetOverlayMode(true/false)` switches between docked rounded window and fixed rounded-region overlay, updates page CSS class `tb-overlay`, and applies regions.
- **Chat dock geometry:** `ComputeDockedChatBounds()` derives position/size from the main window bounds each time the main window moves, resizes, restores or exits fullscreen. `ChatForm` raises `WindowMoved` on `WM_EXITSIZEMOVE` and the host resets offsets and snaps it back to the docked side.
- **Panel width matching:** `SidebarWidthForHeight()` uses the same ratio/clamp formula as the docked chat (`round(height × GetChatDockRatio())`, min 300 logical px, max 640 logical px). `SetSidebarVisible()` expands/shrinks window width by exactly that delta while keeping Left/Top; `LayoutContent()` assigns the WebView video and sidebar bounds flush with no gap.
- **Live viewer count:** `FollowsService.GetStreamViewersAsync()` queries authenticated GQL `query { user(login: "...") { stream { viewersCount } } }`. ChatForm's `SetLiveCount` invalidates and repaints its header; fallbacks use the follows list's live viewers or the text `LIVE`.
- **Focus handling:** `ChatForm.ShowWithoutActivation` is enabled when toggling panels; `PlayerForm.FocusPlayerView()` refocuses the main WebView2; `ChatScript` forwards printable characters and Escape; `ChatInputPopup` restores player focus when hidden.
- **DWM frame:** `Native.SetRoundedCorners` sets both corner preference (`DWMWA_WINDOW_CORNER_PREFERENCE = 33`) and black border color (`DWMWA_BORDER_COLOR = 34`) on handle creation and whenever mode changes.
- **Error recovery:** WebView2 initialization failures offer a download page for the WebView2 Runtime; browser process crashes show a clear message; navigation failures show an in-app error page with retry (`F5`).

---

## Command-line options & environment variables

| Option | Description |
|---|---|
| `--channel NAME` | Start on this Twitch channel (login or Twitch URL; overrides saved channel for this run) |
| `--fullscreen` | Start in borderless fullscreen |
| `--profile DIR` | Use a different WebView2 user data folder (isolated login/cookies) |
| `--settings FILE` | Use a different settings file |
| `--log FILE` | Write diagnostics to this log file |
| `--remote-debugging-port PORT` | Enable WebView2 DevTools on `127.0.0.1:PORT` (used by smoke tests) |
| `--help`, `-h`, `/?` | Show shortcut/help dialog |
| `--option=value` | Inline form is supported for all value options |

Environment variables: `TWITCH_BORDERLESS_PROFILE`, `TWITCH_BORDERLESS_SETTINGS`, `TWITCH_BORDERLESS_LOG` (overridden by CLI flags).

```powershell
.\dist\PrimetimeTwitchPlayer.exe
.\dist\PrimetimeTwitchPlayer.exe --channel xqc
.\dist\PrimetimeTwitchPlayer.exe --channel theburntpeanut --fullscreen
.\dist\PrimetimeTwitchPlayer.exe --profile C:\temp\ptp-profile --settings C:\temp\ptp.ini --log C:\temp\ptp.log
```

---

## Build from source

Requirements: Windows 10/11 x64, Windows PowerShell 5.1+, .NET Framework 4.x (inbox `csc.exe`), internet access only on the first build to download the WebView2 SDK NuGet package.

```powershell
cd twitch-borderless
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

What `build.ps1` does:

1. Downloads `Microsoft.Web.WebView2` **1.0.4402.50** from NuGet once into `.build\packages` (cached).
2. Compiles all `src\*.cs` with `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`:
   - `/target:winexe /platform:x64 /optimize+ /codepage:65001`
   - References `System`, `System.Core`, `System.Drawing`, `System.Net.Http`, `System.Web.Extensions`, `System.Windows.Forms`, and the WebView2 SDK assemblies.
   - Embeds `src\app.manifest` and `assets\app.ico`.
3. Copies `PrimetimeTwitchPlayer.exe`, `Microsoft.Web.WebView2.Core.dll`, `Microsoft.Web.WebView2.WinForms.dll` and `WebView2Loader.dll` into `dist\`.
4. Optional: `-Clean` removes `.build\obj` and the output folder; `-OutDir <path>` writes to an alternate folder.

Build output (v1.0.0):

| File | Size |
|---|---|
| `dist\PrimetimeTwitchPlayer.exe` | ~285 KB |
| `dist\Microsoft.Web.WebView2.Core.dll` | 703,840 bytes |
| `dist\Microsoft.Web.WebView2.WinForms.dll` | 38,792 bytes |
| `dist\WebView2Loader.dll` | 195,424 bytes |
| **Total** | **~1.2 MB** |

---

## Testing

The end-to-end smoke test launches the real app with an isolated temporary profile and settings file, attaches over the local WebView2 DevTools port and drives both the page and native windows:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke-test.ps1 -Channel xqc
```

Optional parameters: `-Exe <path>`, `-Channel <live-channel>`. Requires Node.js (used by `tests\cdp.mjs` for CDP) and a live Twitch channel with playable video; internet access is required.

What the smoke test covers:

- Player URL parameters (`enableExtensions=false`, etc.), extension cleanup and injected drag/resize zones; video ready and audio state.
- Top-right chrome fade-in/out, button order, black styling and labels.
- Borderless native window style, no caption/thick frame, `WS_MINIMIZEBOX` present.
- Clean launch state (chat and Following hidden).
- Fresh-profile Following "not logged in" state.
- F8 always-on-top persistence.
- Aspect-ratio lock during simulated resizing with sidebar visible, including sidebar width matching chat width, flush layout and no window movement near screen edges.
- Following toggle show/hide width changes while video player width stays constant, arrows flipping both ways.
- Fullscreen snapshot restore rule for Following (hidden in fullscreen, restored based on windowed state).
- Double-click and F11 fullscreen enter/exit, Escape restore.
- Compact chat type box placement, typing path and Esc handling — including after clicking outside and not exiting fullscreen.
- Fullscreen overlay chat and Following panels, pinned buttons, mutual exclusivity and cleanup.
- Injected minimize button behavior.
- Windowed chat open, cleanup injection, hide-without-closing, instant reopen without navigation/reconnect.
- Windowed typing -> compact type box only; Enter submit skip on fresh profile.
- Built-in login page interactivity and return to player.
- Windowed chat docking gap, proportional width scaling, following main window moves, drag snap-back, minimized-window drag safety and fullscreen hide/restore rules.
- Clean exit/settings save and relaunch restoration of bounds plus docked chat geometry.

All checks pass on the release build (`All smoke checks passed.`).

Manual/visual verification during development also covered screenshots of every mode, pixel checks for black backgrounds/header colors/scrollbar colors, DWM border color application, native drag/resize behavior and live viewer counts/chat sending against Twitch with an authenticated profile.

---

## Release package & files

### Release download

A ready-to-run archive is generated at:

```
release\PrimetimeTwitchPlayer-v1.0.0-win-x64.zip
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
├─ src/
│  ├─ Program.cs             Entry point, CLI parsing, global exception handling
│  ├─ PlayerForm.cs          Main borderless player window, fullscreen, drag/resize, layout, toggles, login flow
│  ├─ PageAssets.cs          Injected player JS/CSS: controls, pills, cleanup, drag/resize zones, help/error pages
│  ├─ ChatForm.cs            Separate chat window/overlay: native header, input box, WebView2, ChatScript
│  ├─ ChatInputPopup.cs      Compact bottom-center chat type box
│  ├─ ChatSenderService.cs   Twitch IRC WebSocket chat sender
│  ├─ FollowsService.cs      Twitch GQL follows, viewer counts, cookie auth context
│  ├─ FollowsSidebar.cs      Custom-painted Following panel (windowed & overlay) with custom scrollbar
│  ├─ AppSettings.cs         settings.ini load/save and validation
│  ├─ AppOptions.cs          CLI arguments and environment variables
│  ├─ ChannelDialog.cs       Dark channel-switch dialog
│  ├─ DarkMenuRenderer.cs    Dark context menu renderer
│  ├─ Native.cs              Win32/DWM P/Invoke helpers
│  ├─ Logger.cs              Optional file logger (no secrets/chat text)
│  ├─ AssemblyInfo.cs        Assembly metadata (Primetime Twitch Player 1.0.0)
│  └─ app.manifest           Per-monitor DPI awareness manifest
├─ assets/
│  └─ app.ico                Application icon
├─ docs/screenshots/         Release screenshots used in this README
├─ tests/
│  ├─ smoke-test.ps1         End-to-end native + CDP smoke test
│  └─ cdp.mjs                Small Chrome DevTools Protocol CLI helper
├─ dist/                     Built portable binaries (exe + 3 DLLs)
├─ release/                  Packaged ZIP release
├─ build.ps1                 One-command build script
└─ README.md
```

### Data locations

- `%LOCALAPPDATA%\TwitchBorderless\WebView2` — private browser profile, Twitch login cookies and web storage.
- `%LOCALAPPDATA%\TwitchBorderless\settings.ini` — channel, window bounds, sidebar/chat dimensions, always-on-top and toggle state.
- No registry keys, services, scheduled tasks or files outside these locations (unless `--profile`/`--settings`/`--log` overrides are used).

---

## Troubleshooting

| Problem | Fix |
|---|---|
| Message about WebView2 Runtime | Install Microsoft Edge WebView2 Runtime (Evergreen) from Microsoft; the dialog offers to open the download page |
| Following panel shows "Log in to Twitch" | Press **Ctrl+L**, complete Twitch login (including email code if prompted); the app returns to the player automatically |
| Chat send skipped / not logged in | Log in to Twitch in the app with **Ctrl+L**; chat messages are sent using that session |
| Chat window opens but page looks stale | Press **F5** to reload; switching channel updates chat automatically |
| App opens with panels hidden | Intended: chat and Following always start hidden on launch. Use **F7** / **F9** or the pills |
| Window position reset unexpectedly | Startup/fullscreen exit clamps the saved bounds to the visible desktop area; move the window fully onto the screen and close it to save |
| Need a clean profile / sign out | Close the app and delete `%LOCALAPPDATA%\TwitchBorderless\WebView2` |
| Smoke test fails on a channel | Ensure the channel is live and playable; try another channel with `-Channel` |
| Debugging | Start with `--log C:\temp\ptp.log` and/or `--remote-debugging-port 9222` |

---

## Changelog — v1.0.0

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
