<div align="center">
  <img src="docs/screenshots/android-showcase-irl-fullscreen.jpg" alt="Primetime Twitch Player V2 on Android shown inside an iPhone 17 Pro Max showcase frame - live video in landscape with blurred side bars and chat overlay" width="100%" />
</div>

<h1 align="center">Primetime Twitch Player</h1>
<p align="center"><strong>Twitch in a clean, fullscreen player - now on Android and Windows.</strong></p>

<p align="center">
  <img src="https://img.shields.io/badge/Android-8.0%2B-3DDC84?style=flat-square&logo=android&logoColor=white" alt="Android 8.0+" />
  <img src="https://img.shields.io/badge/Android%20release-2.5.5-9146FF?style=flat-square" alt="Android v2.5.5" />
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D6?style=flat-square" alt="Windows 10 | 11 x64" />
  <img src="https://img.shields.io/badge/Windows%20release-1.2.0-0078D6?style=flat-square" alt="Windows v1.2.0" />
</p>

---

## Download

| Platform | Latest release | Download | Requirements |
|---|---|---|---|
| **Android** | **v2.5.5** | [PrimetimeTwitchPlayer-Android-v2.5.5.apk](https://github.com/primension/primetime-twitch-player/releases/download/v2.5.5/PrimetimeTwitchPlayer-Android-v2.5.5.apk) | Android 8.0 or newer |
| **Windows PC** | **v1.2.0** | [PrimetimeTwitchPlayer-v1.2.0-win-x64.zip](https://github.com/primension/primetime-twitch-player/releases/download/v1.2.0/PrimetimeTwitchPlayer-v1.2.0-win-x64.zip) | Windows 10 or 11, 64-bit, with Microsoft Edge WebView2 Runtime |

All builds are on the [Releases page](https://github.com/primension/primetime-twitch-player/releases).

---

## Table of contents

- [Android app](#android-app)
  - [Screenshots](#android-screenshots)
  - [What you get](#what-you-get)
  - [How it works](#how-it-works)
  - [Settings](#settings)
  - [Good to know](#good-to-know)
- [Windows desktop](#windows-desktop)
  - [Quick start](#windows-quick-start)
  - [Desktop screenshots](#desktop-screenshots)
- [Notes and trademarks](#notes-and-trademarks)

---

## Android app

**Primetime Twitch Player V2 for Android** is a fullscreen Twitch viewer built for phones. It opens on a portrait browsing page, plays live streams in portrait or landscape, and keeps chat, Following, stream controls and optional speech-to-text right beside the video.

You can browse and watch without an account. Log in with Twitch when you want your Following feed, live notifications, follow/unfollow, and to send chat messages.

### Android screenshots

**Landing pages** - direct captures from the app:

<p align="center">
  <img src="docs/screenshots/android-discover.jpg" alt="Discover page with live Twitch channels and categories" width="31%" />
  &nbsp;
  <img src="docs/screenshots/android-live-channels.jpg" alt="Browse Live Channels list with viewer counts and categories" width="31%" />
  &nbsp;
  <img src="docs/screenshots/android-categories.jpg" alt="Browse Categories grid" width="31%" />
</p>
<p align="center"><sub><b>Discover</b> &nbsp;&middot;&nbsp; <b>Live Channels</b> &nbsp;&middot;&nbsp; <b>Categories</b></sub></p>

**Player showcase** - real app captures presented inside an iPhone 17 Pro Max showcase frame, with a background matched to the colours of each screenshot.

<p align="center">
  <img src="docs/screenshots/android-showcase-portrait-chat.jpg" alt="Portrait player in an iPhone 17 Pro Max showcase frame - livestream with LIVE CHAT and SPECTRUM footer" width="44%" />
  &nbsp;
  <img src="docs/screenshots/android-showcase-portrait-following.jpg" alt="Portrait player in an iPhone 17 Pro Max showcase frame - livestream with FOLLOWED CHANNELS list" width="44%" />
</p>
<p align="center"><sub><b>Portrait</b> &nbsp;-&nbsp; LIVE CHAT &nbsp;&middot;&nbsp; FOLLOWED CHANNELS</sub></p>

<p align="center">
  <img src="docs/screenshots/android-showcase-landscape-following.jpg" alt="Landscape player in an iPhone 17 Pro Max showcase frame - live gameplay with the FOLLOWING panel" width="48%" />
  &nbsp;
  <img src="docs/screenshots/android-showcase-landscape-chat.jpg" alt="Landscape player in an iPhone 17 Pro Max showcase frame - live gameplay with the CHAT panel" width="48%" />
</p>
<p align="center"><sub><b>Landscape</b> &nbsp;-&nbsp; FOLLOWING panel &nbsp;&middot;&nbsp; CHAT panel</sub></p>

<p align="center">
  <img src="docs/screenshots/android-showcase-irl-fullscreen.jpg" alt="Landscape player in an iPhone 17 Pro Max showcase frame - fullscreen livestream with blurred side bars and chat overlay" width="48%" />
  &nbsp;
  <img src="docs/screenshots/android-showcase-irl-chat-keyboard.jpg" alt="Landscape player in an iPhone 17 Pro Max showcase frame - livestream with chat input and on-screen keyboard" width="48%" />
</p>
<p align="center"><sub><b>Fullscreen with blurred bars</b> &nbsp;&middot;&nbsp; <b>Chat input with keyboard</b></sub></p>

<p align="center">
  <img src="docs/screenshots/android-showcase-speech-listening.jpg" alt="Landscape player in an iPhone 17 Pro Max showcase frame - speech-to-text bubble while listening" width="48%" />
  &nbsp;
  <img src="docs/screenshots/android-showcase-speech-bubble.jpg" alt="Landscape player in an iPhone 17 Pro Max showcase frame - speech bubble after dictation" width="48%" />
</p>
<p align="center"><sub><b>Speech-to-text</b> &nbsp;-&nbsp; listening &nbsp;&middot;&nbsp; speech bubble</sub></p>

<p align="center">
  <img src="docs/screenshots/android-showcase-wow-chat.jpg" alt="Landscape player in an iPhone 17 Pro Max showcase frame - gameplay with CHAT panel and player controls" width="48%" />
  &nbsp;
  <img src="docs/screenshots/android-showcase-wow-gameplay.jpg" alt="Landscape player in an iPhone 17 Pro Max showcase frame - clean gameplay view" width="48%" />
</p>
<p align="center"><sub><b>Landscape gameplay</b> &nbsp;-&nbsp; CHAT and player controls &nbsp;&middot;&nbsp; clean view</sub></p>

<p align="center">
  <img src="docs/screenshots/android-showcase-following-room.jpg" alt="Landscape player in an iPhone 17 Pro Max showcase frame - IRL stream with FOLLOWING list" width="48%" />
  &nbsp;
  <img src="docs/screenshots/android-showcase-clip-chat.jpg" alt="Landscape player in an iPhone 17 Pro Max showcase frame - chat panel beside a YouTube clip playing in the browser" width="48%" />
</p>
<p align="center"><sub><b>Following list</b> &nbsp;&middot;&nbsp; <b>Chat beside a YouTube clip</b></sub></p>

All screenshots are real captures from the apps. The player showcase images place those captures inside an iPhone 17 Pro Max showcase frame with colour-matched backgrounds; no AI-generated imagery is used. Channel names, streams and chat belong to their creators.

### What you get

#### Find something to watch

- **Home** - three tabs: **Following**, **Discover** and **Clips**. Following shows live followed channels and followed categories. Discover has recommended shelves, live channels, categories and "More" pages. Clips shows popular clips and loads more as you scroll.
- **Browse** - **Categories** in a three-column grid, **Live Channels** sorted by viewers, and a dedicated **Search** button for live channels. Search results include channel avatars, and the keyboard stays closed until you tap the search field.
- **Sorting and filters** - use the filter icon on Discover, Live Channels, Categories and Clips. Lists default to **Viewers (High to Low)**, except Discover which starts on **Recommended For You**.
- **Activity** - notifications when followed channels go live (requires login).
- **Profile** - log in with Twitch or log out.
- **Clips** open in your phone's default browser.

#### Watch

- **Portrait player** - a 16:9 video at the top, a stream bar with **LIVE CHAT**, stream title, viewer count, uptime, **Follow / Unfollow**, **Notify** and **Subscribe**, and the active Chat or Following panel below. Portrait starts on **Chat**. The **LIVE CHAT** and **FOLLOWED CHANNELS** headings automatically scale to the largest size that fits without moving the action buttons or other bar elements.
- **Landscape player** - fullscreen video with a full-height Chat or Following panel overlaid on the right. Landscape starts on **Following**. The LIVE timer (top-right) and stream title (top-left, up to 3 lines) stay inside the visible video area in panel, Fit/fullscreen and Stretched modes. The landscape Chat view uses a floating SPECTRUM footer above the bottom edge; Following has no footer.
- **Switch panels** - swipe up or down on the video to switch between Chat and Following. In landscape, swipe right on the video to enter fullscreen with blurred bars, swipe left in fullscreen to return to the panel, and pinch out/in to switch between Fit and Stretched video. Static gesture instruction pills (no animations) appear briefly over the video area whenever the orientation or video mode changes.
- **Fit or fill** - in landscape fullscreen, the video uses fit mode with a blurred background. Spread two fingers to switch to stretched/cover view; pinch in from stretched view to go back.
- **Resize the side panel** - drag the black grip on the left edge of the landscape panel. The width is remembered for next time.
- **Auto-rotate aware** - the app follows your phone's auto-rotate setting. If auto-rotate is off, use the **Rotate** button beside the player controls to switch orientation manually.
- **Immersive layout** - edge-to-edge black background, hidden system bars, and cutout/notch areas kept black. In Picture-in-Picture, all app bars and overlays are hidden.
- **Player cogwheel** - quality, playback speed, audio track, plus the app **Blurred background** row. The menu uses the footer background (`#0E0E10`) with rounded corners.

#### Chat

- Colored usernames, Twitch badges, native Twitch emotes, plus **7TV**, **BetterTTV** and **FrankerFaceZ** emotes and badges. Animated emotes and GIFs are supported.
- Emote autocomplete while typing, an emote picker with live search, and your recently used emotes kept at the front.
- Long-press a message to reply to it. Tap a link in a message to open it in the browser.
- Scroll up to pause auto-scroll: a **Chat paused** pill appears while new messages wait. Scroll back down or tap the pill to jump to the newest message.
- Pinch with two fingers in the chat area to change the chat text size. The size is saved.
- Your own sent messages appear immediately, with your Twitch badge shown before your name.
- **Portrait chat box** - tap **SPECTRUM** in the footer to open the chat input. It floats over the chat with a frosted blur and emoji/menu buttons, and hides again after sending, clearing the text, closing the keyboard, or tapping **SPECTRUM** again. Text inside the input box aligns with the middle-bar text, and a two-step fading hint appears above the footer when entering a stream ("Tap SPECTRUM to open chat" then "Hold SPECTRUM to activate Speech-to-Text").
- **Landscape chat box** - tap **SPECTRUM** in the floating Chat footer to open the same portrait-style input pill (its text aligns with the middle-bar text); tap **SPECTRUM** again (or dismiss the keyboard) to hide it. The footer back arrow closes an open emote picker/input bar before returning to the landing page. A two-step hint appears above the footer when you enter a stream: "Tap SPECTRUM to open chat", then after a short pause "Hold SPECTRUM to activate Speech-to-Text". In portrait the emote picker panel is larger (300dp) with rounded corners. The **Chat paused** pill uses the same solid theme background and accent border/glow style as the speech-to-text bubble. The emote autocomplete suggestion box shows 2 rows and has rounded corners. The emote picker uses the same background color as the active Chat panel, the autocomplete suggestion box uses `#1F1F23`, the emote search field sits borderless at the bottom of the picker, and selecting an emote reopens the chat input box and keyboard.

#### Talk instead of typing

- Hold on the video to start dictation: anywhere on the video in landscape, or while Chat is active in portrait.
- Release to stop. A compact speech bubble shows the result with **Send** and **Undo** buttons; the first letter is capitalized automatically.
- The bubble uses a live blurred backdrop and a glowing purple border while listening. Rotation is locked while speech is active.
- Requires microphone permission and an Android speech recognition service. Android 12 and newer shows the system microphone privacy indicator while listening.

#### Keep watching

- **Background play** keeps the stream running when the app is in the background or the screen is locked.
- **Picture-in-Picture** puts the stream in a small floating window when you leave the app. Links tapped in chat can also pop the stream into PiP; clips and Subscribe open in the browser directly.
- **Data controls** - optionally allow video only on Wi-Fi, or disable video rendering on mobile data.

### How it works

1. **Install and open.** Install `PrimetimeTwitchPlayer-Android-v2.5.5.apk` (allow installing from your browser or file manager if asked). The app opens on the portrait Home page.
2. **Pick a channel.** Use the bottom bar for **Home**, **Browse**, **Activity**, **Profile** and **Settings**. On Home, use Following, Discover or Clips. On Browse, open Categories or Live Channels, or tap Search. Tap any live channel to start watching.
3. **Rotate when you want.** Turn the phone for landscape, or let auto-rotate do it. With auto-rotate off, tap **Rotate** in the player controls.
4. **Switch panels and views.** Swipe up/down on the video to switch Chat and Following. In landscape, swipe right for fullscreen with blurred bars and swipe left to come back. Drag the panel seam to resize.
5. **Chat.** In portrait, tap **SPECTRUM** in the footer to open the input box. In landscape, tap **SPECTRUM** in the floating Chat footer to open the same portrait-style input box. To send messages for the first time, log in from **Profile** or tap a **Log in with Twitch** prompt.
6. **Log in safely.** The app shows a short code, copies it to the clipboard and opens Twitch's activation page in your browser. Sign in there, paste the code, and return to the app - the dialog updates by itself. The app never asks for your Twitch password.
7. **Dictate a message.** Hold on the video while Chat is active, speak, then release and choose **Send** or **Undo**.
8. **Leave and come back.** Press Home while watching to pop the stream into PiP (if enabled); background play keeps it running when you switch apps or lock the screen. To leave a stream in portrait, tap the back arrow in the SPECTRUM footer.

### Settings

Open the full-screen **Settings** page from the gear at the right end of the landing page's bottom bar. Changes are saved automatically.

| Section | Setting | What it does |
|---|---|---|
| **Playback** | Background play | Keeps the stream playing while the app is in the background or the screen is locked. |
| **Playback** | Picture-in-picture | Keeps the stream in a small floating window when minimizing or opening links. |
| **Playback** | Only allow video on Wi-Fi | Blocks video playback whenever the phone is not on Wi-Fi. |
| **Playback** | Disable video rendering on mobile data | Does not load or render video while using mobile data. |
| **Video** | Blurred background | Fills the bars behind the video with a blurred copy of the stream in fullscreen mode. |
| **Video** | Rounded landscape panel seam | Rounds the corner where the video meets the side panel in landscape. |
| **Portrait** | Portrait border opacity | Fades accent borders and divider lines with equal-size centered live portrait and landscape previews while dragging. At 100% header bottom corners are rounded and lines are visible; at 0% lines disappear. Footer borders stay at full opacity in portrait, landing and landscape, and footer top corners always keep their full rounded shape regardless of this slider. Portrait header/chat box backgrounds blend black (100%) to #0E0E10 (0%); middle bar and footer stay #0E0E10. The active-stream row highlight is not affected by this slider. |
| **Portrait** | Accent color | Colour palette slider under the opacity slider: both ends are #FF4747, every hue in between shares the same palette row (brightest channel 255, lowest #47), and the default is #9147FF. It recolours portrait and landscape accents, borders, divider lines, the always-visible current-stream highlight row, switches, live accents and both live previews. |
| **Chat** | Readable chat colors | Brightens dark usernames so they are easier to read. |
| **Chat** | Animated emotes | Allows animated third-party emotes. |
| **Chat** | Animated GIFs | Allows animated GIF emotes. |
| **Chat** | Show GIFs in chat | Renders GIF emotes and images in chat messages. |
| **Chat** | Emote & GIF size | Scales emotes and GIFs in chat from 50% to 200% (default 100%). |
| **Integrations** | 7TV emotes & badges | Loads global and channel 7TV assets. |
| **Integrations** | BetterTTV emotes & badges | Loads BetterTTV channel and global assets. |
| **Integrations** | FrankerFaceZ emotes & badges | Loads FrankerFaceZ channel and global assets. |

### Good to know

- **Do I need a Twitch account?** Not to browse or watch. You need to log in to see your Following feed and notifications, follow channels, and send chat messages.
- **Where did the chat box go in portrait?** It is hidden by default to keep chat readable. Tap **SPECTRUM** in the footer to open it. It hides again after sending, clearing the text, or closing the keyboard.
- **How do I switch between Chat and Following?** Swipe up or down on the video. Portrait defaults to Chat and landscape defaults to Following.
- **How do I open chat or dictate in landscape?** Tap **SPECTRUM** in the floating landscape Chat footer to open the same floating chat input box used in portrait; tap **SPECTRUM** again to hide the input and keyboard. Hold **SPECTRUM** to start speech-to-text (portrait works the same way). The speech-to-text bubble has a solid theme background with the animated accent border and appears in the middle of the screen (in portrait it is centered over the video rendering area), and the current stream title and LIVE timer stay aligned inside the visible video area in landscape (fullscreen/panel modes).
- **How do I get back from an open input or emote box in landscape?** Press the back arrow in the footer to close the emote picker/input bar; press it again to return to the landing page.
- **How are emotes grouped?** The emote picker shows **LAST USED**, **CURRENT STREAMER** (emotes from the channel you are watching), then **7TV**, **BTTV**, and **FFZ** sections, sorted alphabetically within each section.
- **Why is "Chat paused" showing?** You scrolled up in chat. New messages are waiting and will not move your view. Tap the pill or scroll back to the bottom to resume.
- **A chat message will not send.** Make sure you are logged in; without login chat is read-only. After logging in, your own messages should appear immediately.
- **How do I open a clip or Subscribe?** Clips and Subscribe open in your phone's default browser. Subscribe goes straight to the streamer's Twitch subscription page.
- **Why did PiP open when I left the app?** Picture-in-Picture is on by default. Turn it off in **Settings > Playback** if you prefer to leave the app completely.
- **Is the microphone indicator normal?** Yes. Android 12 and newer display the system privacy indicator whenever speech recognition is active. The app requests microphone permission the first time you use dictation.
- **Where are my settings and login kept?** On your device. Clearing the app's storage or uninstalling the app removes them.

---

## Windows desktop

**Primetime Twitch Player for Windows v1.2.0** is a tiny, native, borderless Twitch player: live video, docked chat, a Following panel, fullscreen overlays and a compact type-anywhere chat box in one portable window.

**Download:** [PrimetimeTwitchPlayer-v1.2.0-win-x64.zip](https://github.com/primension/primetime-twitch-player/releases/download/v1.2.0/PrimetimeTwitchPlayer-v1.2.0-win-x64.zip)

Unzip it anywhere and run `PrimetimeTwitchPlayer.exe`. No installer is required; keep the WebView2 DLLs in the same folder.

### Windows quick start

1. Run `PrimetimeTwitchPlayer.exe`. The stream opens in a borderless window, with Chat and Following hidden at startup.
2. Move the pointer near the **top-right corner** to reveal the minimize/close buttons and the vertical **CHAT** and **FOLLOWING** pills, or use the keyboard shortcuts.
3. Press **F7** to toggle Chat, **F9** to toggle Following, and **F11** for fullscreen. **F8** toggles always-on-top.
4. Press **Ctrl+L** to log in to Twitch (needed for your Following list and for sending chat messages).
5. Type anywhere in the player to open the compact chat type box. **Enter** sends and **Esc** closes it.
6. Right-click for the menu (always-on-top, channel, login, minimize, exit). Hold **Shift** while right-clicking to see the page's own menu.

| Shortcut | Action |
|---|---|
| **F7** | Show or hide chat |
| **F9** | Show or hide Following |
| **F10** | Refresh followed channels |
| **F11** | Toggle fullscreen |
| **F8** | Toggle always-on-top |
| **Ctrl+L** | Log in to Twitch |
| **Ctrl+K** | Change channel |
| **Ctrl+B** | Back to player |
| **Ctrl+M** | Minimize |
| **Ctrl+Q** | Exit |
| **F5** | Reload |
| **F1** | Keyboard shortcut help |

#### Windows requirements

| Component | Requirement |
|---|---|
| OS | Windows 10 or Windows 11, 64-bit (x64) |
| Runtime | Microsoft Edge WebView2 Runtime (preinstalled on Windows 11 and most up-to-date Windows 10 systems) |
| Display | Any DPI; per-monitor DPI-aware |

#### What the Windows app includes

- Borderless rounded window with no title bar, drag from the video, edge/corner resizing, and optional always-on-top.
- Built-in **Chat** and **Following** panels with live viewer counts and categories, updated followed channels, and a custom rounded scrollbar.
- Fullscreen overlays for Chat and Following, with windowed state restored when you leave fullscreen.
- Compact bottom-center chat type box that sends through Twitch IRC using your Twitch login - even when the Chat panel is closed.
- Twitch login in a private WebView2 profile; your password is never stored by the app.
- Data is kept in `%LOCALAPPDATA%\TwitchBorderless\` (`WebView2` profile and `settings.ini`). No installer or registry keys.

### Desktop screenshots

<p align="center">
  <a href="docs/showcase/windowed-chat-demo.mp4" title="Open the full 1080p60 recording">
    <img src="docs/showcase/windowed-chat-demo.gif" alt="Primetime Twitch Player desktop showcase - launch windowed, dock chat, minimize the video while chat stays live, drag chat around, restore the video with chat snapping back, and move the video with the docked chat following" width="96%" />
  </a>
</p>

Click the GIF to open the full-resolution **1080p60** recording: [`docs/showcase/windowed-chat-demo.mp4`](docs/showcase/windowed-chat-demo.mp4).

<p align="center">
  <img src="docs/screenshots/main-window.png" alt="Main Windows player window with a streamer overlay and bright Planet Coaster 2 water park gameplay" width="92%" />
</p>
<p align="center"><sub><b>Player window</b> - borderless video with a clean player control bar.</sub></p>

<p align="center">
  <img src="docs/screenshots/chat-docked.png" alt="Docked chat window next to bright Astroneer gameplay" width="96%" />
</p>
<p align="center"><sub><b>Docked chat</b> - chat sits beside the video in the same window.</sub></p>

<p align="center">
  <img src="docs/screenshots/following-windowed.png" alt="Windowed Following panel next to bright Palworld gameplay" width="96%" />
</p>
<p align="center"><sub><b>Following panel</b> - live followed channels and categories beside the stream.</sub></p>

<p align="center">
  <img src="docs/screenshots/fullscreen-chat.png" alt="Fullscreen chat overlay over bright Disney Dreamlight Valley gameplay" width="96%" />
</p>
<p align="center"><sub><b>Fullscreen chat</b> - a tall chat overlay over the video.</sub></p>

<p align="center">
  <img src="docs/screenshots/fullscreen-following.png" alt="Fullscreen Following overlay over bright Minecraft Dungeons II gameplay" width="96%" />
</p>
<p align="center"><sub><b>Fullscreen Following</b> - your followed channels over the video.</sub></p>

<p align="center">
  <img src="docs/screenshots/compact-input.png" alt="Compact chat type box over bright Astroneer gameplay" width="96%" />
</p>
<p align="center"><sub><b>Compact chat type box</b> - just start typing anywhere in the player.</sub></p>

---

## Notes and trademarks

- Primetime Twitch Player is an unofficial companion viewer and is not affiliated with, endorsed by, or sponsored by Twitch Interactive, Inc.
- Streams, clips, chat messages, channel names, categories, badges, emotes and Twitch trademarks belong to Twitch and their respective owners and creators.
- 7TV, BetterTTV and FrankerFaceZ emotes, badges and names belong to their respective projects.
- All app screenshots in this README are real captures of the apps. Channel names and content shown in the screenshots were live at capture time and belong to their creators.
- Questions or bug reports are welcome on the [Issues page](https://github.com/primension/primetime-twitch-player/issues).

