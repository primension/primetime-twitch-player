# Primetime Twitch Player — Android (fullscreen-only port)

A landscape, immersive fullscreen Android port of Primetime Twitch Player. It keeps the fullscreen
experience from the desktop app and leaves out the windowed mode (no docked chat window, no
Following side panel, no window snapping/minimize/close chrome).

## Features

- **Immersive landscape player** — edge-to-edge Twitch embedded player, system bars hidden, screen
  kept on, display cutouts supported.
- **Fullscreen CHAT overlay** — tall `#0f0f12` / `#000000` panel matching the desktop fullscreen
  overlay: `CHAT` title, red live viewer count, live chat messages with colored usernames, thin
  rounded scrollbar. Messages are read from Twitch IRC over WebSocket.
- **Fullscreen FOLLOWING overlay** — live followed channels sorted by viewers with red live dots,
  viewer counts, active-channel highlight, and a `Channel - Category` header line. Tapping a live
  channel switches the player to it.
- **Right-edge CHAT / FOLLOWING pills** — vertical `#0f0f12` pills with muted gray `#9999a8`
  icons/text/borders and chevrons that flip when a panel is open. Panels are mutually exclusive.
- **Compact chat type box** — pitch-black rounded input at the bottom of the video area aligned
  with the chat/Following panel bottom; sends messages over Twitch IRC when logged in. The hint
  changes to "Log in to send messages" for anonymous sessions.
- **Twitch login** — "Log in with Twitch" opens Twitch's login page in the same WebView with a
  current desktop Chrome user agent (derived from the installed WebView major version, minimum
  Chrome 159), avoiding the "browser not supported" warning caused by outdated WebView user agents.
  Cookies persist; "Back to player" returns to the stream and refreshes Following/chat auth.
- **Channel picker** — "Watch channel..." in the Following panel switches channel and remembers it.
- **Player cleanup** — injected CSS/JS hides Twitch hover chrome, promo/ad cards, extensions, Clip,
  fullscreen and extra buttons, leaving only play/pause, mute/volume and settings.

## Build

Requirements: JDK 17 and Android SDK Platform 35 (Build-Tools 35.0.0; the Gradle wrapper downloads
Gradle 8.9 automatically).

```powershell
$env:JAVA_HOME = '<jdk17>'
$env:ANDROID_HOME = '<android-sdk>'
cd android
.\gradlew.bat assembleRelease
```

The signed APK is written to `app/build/outputs/apk/release/app-release.apk`. A prebuilt copy is
also available at `release/PrimetimeTwitchPlayer-Android-v1.2.1.apk`.

The release build is signed with `keystore/ptp-release.jks` (alias `ptp`). Keep this keystore if
you want to publish updates that can be installed over the existing app.

## Runtime notes

- Minimum Android 8.0 (API 26), target SDK 34, landscape sensor orientation.
- First launch opens `summit1g`; use Following → **Watch channel...** to change it.
- Following list and chat sending require a Twitch login; anonymous chat reading and stream
  viewer/category metadata work without login.
- Live streams, chat messages, Following data and Twitch trademarks belong to Twitch and the
  respective channel owners.
- Some Twitch streams show Twitch's mature-content gate ("Start Watching") on first load; tap
  **Start Watching** in the player to begin playback.

## Verified on emulator

Tested on an Android 14 (API 34) x86_64 emulator:

- immersive fullscreen launch (no crash), CHAT / FOLLOWING pills and panel toggling,
- embedded Twitch player loading and live playback (after tapping Twitch's **Start Watching** gate),
- anonymous Twitch IRC chat reading in the CHAT overlay,
- compact type box above the soft keyboard (IME insets) aligned with the CHAT panel bottom,
- logged-out Following panel with live category line and **Watch channel...** switching,
- login page opening inside the WebView with the current Chrome user agent; a placeholder
  username reaches Twitch's normal "This username does not exist" response instead of the
  "browser not supported" block, and **Back to player** restores the player.

Logged-in Following list loading, sending chat messages and a real Twitch password login require a
real account session; those flows were not exercised with live credentials on the emulator.
