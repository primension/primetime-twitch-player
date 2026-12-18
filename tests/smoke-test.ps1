#requires -Version 5.1
<#
.SYNOPSIS
End-to-end smoke test for Primetime Twitch Player.

.DESCRIPTION
Starts dist\PrimetimeTwitchPlayer.exe with an isolated temporary profile/settings and a local
DevTools port, then verifies:
  - the window is visible, borderless, and has WS_MINIMIZEBOX so the taskbar button can minimize it
  - the Twitch player video is actually playing with sound (not muted)
  - Twitch's hover info overlay (top bar / stream card / follow buttons) is suppressed
  - the top-right window buttons (minimize, close) and the new vertical Following/Chat toggle
    buttons start faded out, fade in near the top-right corner (toggles under the close button),
    and fade out again after the pointer leaves
  - a single left-click on the video no longer pauses it
  - pressing the mouse on the video starts a window drag immediately (injected pointer gesture -> host drag-start)
  - double-clicking the video toggles fullscreen and back
  - F8 toggles always-on-top and persists it
  - the new Following toggle shows/hides the sidebar, keeps its arrow flipped while open, and
    resizes the player area; the old edge tab/header collapse button are gone
  - F11 enters fullscreen; typing printable characters in fullscreen (and windowed mode) opens
    the new compact chat type box at the bottom center with the typed text, never the chat window
  - Enter submits the type box (fresh profile: send skipped because not logged in) and closes it;
    Escape closes it without submitting
  - Escape restores the saved window rectangle
  - the minimize button minimizes the window
  - the new Chat toggle opens the manual chat window (no top bar, no input box, message list fills
    the window), hides it without closing/reloading, and reopens it instantly with no navigation
  - Ctrl+L / "Log in to Twitch..." opens an interactive Twitch login page and the player can be restored
  - main window and chat positions/sizes are saved and restored on the next launch (both hidden at
    launch); typing after relaunch opens the type box, and the Chat toggle restores the saved chat rectangle
  - the close button exits cleanly and settings are saved

The authenticated followed-channels list needs a Twitch login and is verified separately
(see README). With a fresh profile this test checks the not-logged-in sidebar path.

Requires Node.js 22+ (tests\cdp.mjs uses the built-in WebSocket client) and an internet connection.
#>
param(
    [string]$Exe = (Join-Path (Split-Path -Parent $PSScriptRoot) 'dist\PrimetimeTwitchPlayer.exe'),
    [string]$Channel = 'jokerdtv'
)

if ($Channel -notmatch '^[a-z0-9_]{2,25}$') { throw "Invalid -Channel '$Channel'. Use a live Twitch channel login (a-z, 0-9, _)." }

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms

if (-not (Test-Path $Exe)) { throw "Executable not found: $Exe" }
$exePath = (Resolve-Path $Exe).Path
$node = Get-Command node -ErrorAction SilentlyContinue
if (-not $node) { throw 'Node.js is required to run the smoke test.' }
$cdp = Join-Path $PSScriptRoot 'cdp.mjs'

function Invoke-Cdp {
    param([Parameter(Mandatory = $true)][string[]]$CdpArgs)
    $output = & $node.Source $cdp @CdpArgs 2>&1
    if ($LASTEXITCODE -ne 0) { throw "CDP command failed: $($CdpArgs -join ' ') -> $output" }
    return ($output | Out-String).Trim()
}

function Get-TargetInfo {
    param([int]$Port)
    return (Invoke-Cdp -CdpArgs @('target', "$Port")) | ConvertFrom-Json
}

function Invoke-CdpEval {
    param([int]$Port, [string]$Expression)
    # Base64 keeps JavaScript quotes/braces intact through Windows PowerShell native-argument quoting.
    $encoded = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($Expression))
    return Invoke-Cdp -CdpArgs @('evalb64', "$Port", $encoded)
}

function Wait-Until {
    param([scriptblock]$Condition, [int]$TimeoutSeconds = 30, [string]$Label = 'condition')
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $value = & $Condition
            if ($value) { return $value }
        } catch { }
        Start-Sleep -Milliseconds 250
    }
    throw "Timed out waiting for $Label"
}

function Pass([string]$Message) { Write-Host ("PASS  " + $Message) -ForegroundColor Green }

Add-Type @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class SmokeWin {
    public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr lParam);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int n);
    public static IntPtr FindWindow(uint pid, string titlePrefix) {
        IntPtr res = IntPtr.Zero;
        EnumWindows((h, l) => {
            uint p; GetWindowThreadProcessId(h, out p);
            if (p == pid) {
                StringBuilder sb = new StringBuilder(256); GetWindowText(h, sb, 256);
                if (sb.ToString().StartsWith(titlePrefix)) { res = h; return false; }
            }
            return true;
        }, IntPtr.Zero);
        return res;
    }
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll")] public static extern IntPtr SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, StringBuilder lParam);
    public delegate bool EnumChildProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr parent, EnumChildProc cb, IntPtr lParam);
    public static void EnableDpiAwareness() {
        try { SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }
    }
    public static RECT Rect(IntPtr h) { RECT r; GetWindowRect(h, out r); return r; }
    public static IntPtr FindChildEdit(IntPtr parent) {
        IntPtr found = IntPtr.Zero;
        EnumChildWindows(parent, (h, l) => {
            StringBuilder sb = new StringBuilder(128); GetClassName(h, sb, 128);
            if (sb.ToString().IndexOf("EDIT", StringComparison.OrdinalIgnoreCase) >= 0) { found = h; return false; }
            return true;
        }, IntPtr.Zero);
        return found;
    }
    public static string WindowText(IntPtr h) {
        if (h == IntPtr.Zero) return "";
        StringBuilder sb = new StringBuilder(1024);
        SendMessage(h, 0x000D, new IntPtr(1024), sb);
        return sb.ToString();
    }
    public static void PressKey(IntPtr h, int vk) {
        if (h == IntPtr.Zero) return;
        PostMessage(h, 0x0100, new IntPtr(vk), IntPtr.Zero);
        System.Threading.Thread.Sleep(100);
        PostMessage(h, 0x0101, new IntPtr(vk), IntPtr.Zero);
    }
    public static RECT SimulateSizing(IntPtr h, int edge, int left, int top, int right, int bottom) {
        RECT rect; rect.Left = left; rect.Top = top; rect.Right = right; rect.Bottom = bottom;
        IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(RECT)));
        try {
            Marshal.StructureToPtr(rect, ptr, false);
            SendMessage(h, 0x0214, new IntPtr(edge), ptr);
            return (RECT)Marshal.PtrToStructure(ptr, typeof(RECT));
        } finally {
            Marshal.FreeHGlobal(ptr);
        }
    }
}
'@

[SmokeWin]::EnableDpiAwareness()

$port = 9347
$port2 = 9348
$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("twitch-borderless-smoke-" + [Guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Force -Path $temp | Out-Null
$profileDir = Join-Path $temp 'profile'
$settingsFile = Join-Path $temp 'settings.ini'
$logFile = Join-Path $temp 'app.log'
$logFile2 = Join-Path $temp 'app2.log'

$app = $null
$app2 = $null
$failed = $null
try {
    $arguments = @('--channel', $Channel, '--profile', $profileDir, '--settings', $settingsFile, '--log', $logFile, '--remote-debugging-port', $port)
    $app = Start-Process -FilePath $exePath -ArgumentList $arguments -PassThru
    Write-Host ("Started {0} (PID {1}) on DevTools port {2}" -f (Split-Path -Leaf $exePath), $app.Id, $port)

    # 1. Local DevTools endpoint and Twitch player.
    $null = Wait-Until -TimeoutSeconds 30 -Label 'DevTools endpoint' -Condition {
        $info = Get-TargetInfo -Port $port
        $info.url -like 'https://player.twitch.tv/*'
    }

    $video = Wait-Until -TimeoutSeconds 35 -Label 'Twitch video playback' -Condition {
        $json = Invoke-CdpEval -Port $port -Expression '(() => { const v = document.querySelector("video"); return { href: location.href, hasVideo: !!v, paused: v ? v.paused : null, muted: v ? v.muted : null, volume: v ? v.volume : null, readyState: v ? v.readyState : 0, zone: !!document.getElementById("twitch-borderless-drag-zone"), resizeZones: document.querySelectorAll("#twitch-borderless-resize [data-tb-resize]").length, extFrames: document.querySelectorAll("iframe[src*=ext-twitch\\.tv], .extension-view__iframe").length, extOverlayVisible: (() => { const el = document.querySelector(".extensions-video-overlay-size-container, .disclosure-tool"); return el ? getComputedStyle(el).display !== "none" : false; })() }; })()'
        $state = $json | ConvertFrom-Json
        if ($state.hasVideo -and $state.readyState -ge 2 -and -not $state.paused) { return $state }
        return $null
    }
    if ($video.href -notlike ("https://player.twitch.tv/?channel=" + $Channel + "*")) { throw "Unexpected player URL: $($video.href)" }
    if ($video.href -notmatch 'enableExtensions=false') { throw "Player URL should disable Twitch extensions: $($video.href)" }
    if ($video.muted -ne $false) { throw 'Video is muted.' }
    if (-not $video.zone) { throw 'Injected drag strip is missing.' }
    if ($video.resizeZones -ne 8) { throw 'Injected window resize zones are missing.' }
    if ($video.extFrames -ne 0 -or $video.extOverlayVisible) { throw 'Twitch extension frame/overlay is visible.' }
    Pass ("Player URL disables Twitch extensions and drag strip is present; video readyState={0}, paused={1}, muted={2}, volume={3}" -f $video.readyState, $video.paused, $video.muted, $video.volume)

    # 2. Twitch hover overlay suppressed, custom window controls and the new vertical Following/Chat
    # toggle buttons injected (hidden by default, stacked under the close button).
    $ui = Wait-Until -TimeoutSeconds 10 -Label 'player overlay suppression and window controls' -Condition {
        $json = Invoke-CdpEval -Port $port -Expression '(() => { const top = document.querySelector(".video-player__overlay .top-bar"); const info = document.querySelector(".stream-info-card"); const c = document.getElementById("twitch-borderless-controls"); const t = document.getElementById("twitch-borderless-toggles"); const cs = c ? getComputedStyle(c) : null; const ts = t ? getComputedStyle(t) : null; const rc = function (el) { const r = el.getBoundingClientRect(); return { left: r.left, top: r.top, right: r.right, bottom: r.bottom, width: r.width, height: r.height }; }; const cb = c ? c.querySelector("button[data-tb-action=exit]") : null; const sb = t ? t.querySelector("button[data-tb-toggle=sidebar]") : null; const ch = t ? t.querySelector("button[data-tb-toggle=chat]") : null; const st = function (el) { if (!el) { return null; } const s = getComputedStyle(el); return { bg: s.backgroundColor, border: s.borderTopColor, color: s.color }; }; const lbl = t ? t.querySelector(".tb-label") : null; return { topDisplay: top ? getComputedStyle(top).display : "", infoDisplay: info ? getComputedStyle(info).display : "", controls: !!c, toggles: !!t, opacity: cs ? cs.opacity : "", tOpacity: ts ? ts.opacity : "", buttons: c ? Array.from(c.querySelectorAll("button")).map(function (b) { return b.getAttribute("data-tb-action"); }) : [], toggleButtons: t ? Array.from(t.querySelectorAll("button")).map(function (b) { return b.getAttribute("data-tb-action"); }) : [], labels: t ? Array.from(t.querySelectorAll(".tb-label")).map(function (l) { return l.textContent; }) : [], closeRect: cb ? rc(cb) : null, sidebarRect: sb ? rc(sb) : null, chatRect: ch ? rc(ch) : null, closeStyle: st(cb), toggleStyle: st(ch), labelFont: lbl ? getComputedStyle(lbl).fontFamily : "" }; })()'
        $u = $json | ConvertFrom-Json
        $hidden = ($u.topDisplay -eq 'none') -or ($u.infoDisplay -eq 'none')
        if ($hidden -and $u.controls -and $u.toggles -and $u.buttons -contains 'minimize' -and $u.buttons -contains 'exit') { return $u }
        return $null
    }
    foreach ($st in @($ui.closeStyle, $ui.toggleStyle)) {
        if ($st.bg -ne 'rgb(15, 15, 18)' -or $st.border -ne 'rgb(0, 0, 0)' -or $st.color -ne 'rgb(255, 255, 255)') {
            throw "Window chrome style mismatch (expected #0f0f12 background, black border, white text): $($st | ConvertTo-Json -Compress)"
        }
    }
    if ($ui.labelFont -notmatch 'Segoe UI') { throw "Toggle label font should be Segoe UI, got: $($ui.labelFont)" }
    if ($ui.buttons -contains 'toggle-sidebar' -or $ui.buttons -contains 'toggle-chat') { throw 'Old chat/following buttons are still in the top-right window control row.' }
    if (($ui.toggleButtons -join ',') -ne 'toggle-chat,toggle-sidebar') { throw "Unexpected toggle buttons: $($ui.toggleButtons -join ', ')" }
    if (($ui.labels -join ',') -ne 'CHAT,FOLLOWING') { throw "Unexpected toggle labels: $($ui.labels -join ', ')" }
    if ([Math]::Abs($ui.chatRect.right - $ui.closeRect.right) -gt 3 -or $ui.chatRect.top -lt $ui.closeRect.bottom) {
        throw 'The Chat toggle is not directly under the close button at the top right.'
    }
    if ($ui.sidebarRect.top -lt $ui.chatRect.bottom - 1 -or [Math]::Abs($ui.sidebarRect.right - $ui.chatRect.right) -gt 2) {
        throw 'The Following toggle is not directly under the Chat toggle.'
    }
    if ([double]$ui.opacity -gt 0.01 -or [double]$ui.tOpacity -gt 0.01) { throw 'Window buttons and toggles should start faded out.' }
    Pass ("Twitch top hover overlay is hidden; window buttons ({0}) and toggle pills ({1}) start faded out, toggles stacked under the close button" -f ($ui.buttons -join ', '), ($ui.labels -join ', '))

    # 3. Window buttons and the new toggle pills fade in near the top-right corner and fade out after leaving.
    $vp = (Invoke-CdpEval -Port $port -Expression '({ w: window.innerWidth, h: window.innerHeight })') | ConvertFrom-Json
    $null = Invoke-Cdp -CdpArgs @('move', "$port", "$($vp.w - 40)", '20')
    $null = Wait-Until -TimeoutSeconds 4 -Label 'window buttons and toggles fading in' -Condition {
        $json = Invoke-CdpEval -Port $port -Expression '(() => { const c = document.getElementById("twitch-borderless-controls"); const t = document.getElementById("twitch-borderless-toggles"); const cs = getComputedStyle(c); const ts = getComputedStyle(t); return { opacity: parseFloat(cs.opacity), pe: cs.pointerEvents, tOpacity: parseFloat(ts.opacity), tPe: ts.pointerEvents }; })()'
        $o = $json | ConvertFrom-Json
        ($o.opacity -gt 0.99) -and ($o.pe -eq 'auto') -and ($o.tOpacity -gt 0.99) -and ($o.tPe -eq 'auto')
    }
    $null = Invoke-Cdp -CdpArgs @('move', "$port", "$([int]($vp.w / 2))", "$([int]($vp.h / 2))")
    $null = Wait-Until -TimeoutSeconds 4 -Label 'window buttons and toggles fading out' -Condition {
        $json = Invoke-CdpEval -Port $port -Expression '(() => ({ c: parseFloat(getComputedStyle(document.getElementById("twitch-borderless-controls")).opacity), t: parseFloat(getComputedStyle(document.getElementById("twitch-borderless-toggles")).opacity) }))()'
        $o = $json | ConvertFrom-Json
        ($o.c -lt 0.01) -and ($o.t -lt 0.01)
    }
    Pass 'Window buttons and the Following/Chat toggle pills fade in near the top-right corner and auto-hide after the pointer leaves'

    # 4. Single left-click no longer pauses; drag gesture starts a window move and does not pause.
    $pt = (Invoke-CdpEval -Port $port -Expression '(() => { const r = document.querySelector("video").getBoundingClientRect(); return { x: Math.round(r.x + r.width / 2), y: Math.round(r.y + r.height * 0.45) }; })()') | ConvertFrom-Json
    $null = Invoke-Cdp -CdpArgs @('click', "$port", "$($pt.x)", "$($pt.y)")
    Start-Sleep -Milliseconds 700
    if ((Invoke-CdpEval -Port $port -Expression 'document.querySelector("video").paused') -ne 'false') { throw 'A single left-click unexpectedly paused the video.' }
    if ((Invoke-CdpEval -Port $port -Expression '!!document.getElementById("twitch-borderless-paused")') -ne 'false') { throw 'The removed pause badge is still injected.' }
    $null = Invoke-Cdp -CdpArgs @('drag', "$port", "$($pt.x)", "$($pt.y)", "$($pt.x + 45)", "$($pt.y + 28)")
    $null = Wait-Until -TimeoutSeconds 4 -Label 'drag-start from pressing on the video' -Condition {
        $log = Get-Content $logFile -Raw
        ($log -match 'Command: drag-start') -and ($log -match 'Drag started at \d+,\d+')
    }
    if ((Invoke-CdpEval -Port $port -Expression 'document.querySelector("video").paused') -ne 'false') { throw 'Dragging on the video paused it.' }
    Pass 'Left-click does not pause; pressing the mouse on the video starts a window drag immediately'

    # 5. Borderless native window style (with taskbar minimize box) and size.
    $app.Refresh()
    $hwnd = $app.MainWindowHandle
    if ($hwnd -eq [IntPtr]::Zero) { throw 'Main window handle is zero.' }
    if (-not [SmokeWin]::IsWindowVisible($hwnd)) { throw 'Main window is not visible.' }
    $style = [SmokeWin]::GetWindowLong($hwnd, -16)
    if (($style -band 0x00C00000) -ne 0) { throw 'Window has WS_CAPTION.' }
    if (($style -band 0x00040000) -ne 0) { throw 'Window has WS_THICKFRAME.' }
    if (($style -band 0x00800000) -ne 0) { throw 'Window has WS_BORDER.' }
    if (($style -band 0x00020000) -eq 0) { throw 'Window is missing WS_MINIMIZEBOX (taskbar minimize-on-click).' }
    Pass ("Borderless window style verified (style=0x{0:X8}; no caption/border/frame, WS_MINIMIZEBOX present)" -f $style)

    $startRect = [SmokeWin]::Rect($hwnd)
    $startW = $startRect.Right - $startRect.Left
    $startH = $startRect.Bottom - $startRect.Top
    if ($startW -lt 720 -or $startH -lt 360) { throw "Unexpected window size ${startW}x${startH}." }
    if ([SmokeWin]::FindWindow([uint32]$app.Id, 'Primetime Chat') -ne [IntPtr]::Zero) { throw 'Chat window should be hidden at launch.' }
    Pass ("Window rectangle {0},{1} {2}x{3} (sidebar and chat hidden at launch)" -f $startRect.Left, $startRect.Top, $startW, $startH)

    # 6. Fresh profile: follows are not loaded and sidebar shows the login prompt path.
    $null = Wait-Until -TimeoutSeconds 12 -Label 'followed-channels login check' -Condition {
        (Test-Path $logFile) -and ((Get-Content $logFile -Raw) -match 'Follows: not logged in\.')
    }
    Pass 'Fresh profile: followed-channels sidebar correctly reports not logged in'

    # 7. F8 toggles always-on-top (key event goes through the injected page script).
    $null = Invoke-Cdp -CdpArgs @('key', "$port", 'F8', 'F8', '119')
    Start-Sleep -Milliseconds 500
    if ((Get-Content $settingsFile -Raw) -notmatch '(?m)^topmost=1\s*$') { throw 'F8 did not enable always-on-top.' }
    $null = Invoke-Cdp -CdpArgs @('key', "$port", 'F8', 'F8', '119')
    Start-Sleep -Milliseconds 500
    if ((Get-Content $settingsFile -Raw) -notmatch '(?m)^topmost=0\s*$') { throw 'F8 did not disable always-on-top.' }
    Pass 'F8 toggles always-on-top and saves topmost=1/0'

    # 8. The app starts with the sidebar hidden. The new Following toggle shows it (window widens,
    # video width stays 16:9) and keeps the pill visible with its arrow flipped to the left.
    $sidebarToggleExpr = '(() => { const b = document.querySelector("#twitch-borderless-toggles button[data-tb-toggle=sidebar]"); if (!b) return null; return { cls: b.className, pressed: b.getAttribute("aria-pressed"), arrow: getComputedStyle(b.querySelector("svg.tb-chevron")).transform }; })()'
    $toggleStart = (Invoke-CdpEval -Port $port -Expression $sidebarToggleExpr) | ConvertFrom-Json
    if ($toggleStart.cls -match 'tb-open' -or $toggleStart.arrow -ne 'none') { throw 'Following toggle should start closed with the arrow pointing right.' }
    $widthHiddenStart = [int](Invoke-CdpEval -Port $port -Expression 'window.innerWidth')
    $rectHiddenStart = [SmokeWin]::Rect($hwnd)
    $winWHiddenStart = $rectHiddenStart.Right - $rectHiddenStart.Left
    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-sidebar]').click(); 'clicked'"
    Start-Sleep -Milliseconds 800
    $widthShown = [int](Invoke-CdpEval -Port $port -Expression 'window.innerWidth')
    $rectShown = [SmokeWin]::Rect($hwnd)
    $winWShown = $rectShown.Right - $rectShown.Left
    if (($winWShown - $winWHiddenStart) -lt 150) { throw "Following toggle did not widen the window when showing the sidebar ($winWHiddenStart -> $winWShown)." }
    if ([Math]::Abs($widthShown - $widthHiddenStart) -gt 4) { throw "Showing the sidebar changed the 16:9 video area width (player width $widthHiddenStart -> $widthShown)." }
    if ((Get-Content $settingsFile -Raw) -notmatch '(?m)^sidebar=1\s*$') { throw 'Following toggle did not save sidebar=1.' }
    $toggleOpen = (Invoke-CdpEval -Port $port -Expression $sidebarToggleExpr) | ConvertFrom-Json
    if ($toggleOpen.cls -notmatch 'tb-open' -or $toggleOpen.pressed -ne 'true' -or $toggleOpen.arrow -eq 'none') {
        throw "Following toggle did not stay visible with the left-pointing arrow while the sidebar is open ($($toggleOpen | ConvertTo-Json -Compress))."
    }

    # 8b. Aspect-ratio lock while resizing (simulated WM_SIZING proposals) with the sidebar visible.
    # The windowed sidebar is flush against the video (no gap) and has the same height-dependent
    # width as the docked chat window (clamped 300..640 logical px, default ratio 0.58).
    $dpiScale = [SmokeWin]::GetDpiForWindow($hwnd) / 96.0
    $shownH = $rectShown.Bottom - $rectShown.Top
    $minSide = [int][Math]::Round(300.0 * $dpiScale)
    $maxSide = [int][Math]::Round(640.0 * $dpiScale)
    $sidebarPhysical = [Math]::Max($minSide, [Math]::Min($maxSide, [int][Math]::Round($shownH * 0.58)))
    if ([Math]::Abs(($winWShown - $winWHiddenStart) - $sidebarPhysical) -gt 2) {
        throw ("Showing the sidebar did not widen the window by the chat-sized panel width: delta {0}, expected {1}px" -f ($winWShown - $winWHiddenStart), $sidebarPhysical)
    }
    $rs1 = [SmokeWin]::SimulateSizing($hwnd, 2, 100, 100, 1800, 700)
    $rw1 = $rs1.Right - $rs1.Left
    $rh1 = $rs1.Bottom - $rs1.Top
    $side1 = [Math]::Max($minSide, [Math]::Min($maxSide, [int][Math]::Round($rh1 * 0.58)))
    $videoW1 = $rw1 - $side1
    if ([Math]::Abs($rw1 - 1700) -gt 1 -or [Math]::Abs($videoW1 - [Math]::Round((16.0 / 9.0) * $rh1)) -gt 3) {
        throw "Width-driven resize did not keep 16:9 (got ${rw1}x${rh1}, video ${videoW1}px vs expected $([Math]::Round((16.0 / 9.0) * $rh1))px)."
    }
    # Height-driven edge: proposed 1200x400 -> height 400, width = 16:9 video + sidebar(400).
    $rs2 = [SmokeWin]::SimulateSizing($hwnd, 6, 100, 100, 1300, 500)
    $rw2 = $rs2.Right - $rs2.Left
    $rh2 = $rs2.Bottom - $rs2.Top
    $side2 = [Math]::Max($minSide, [Math]::Min($maxSide, [int][Math]::Round($rh2 * 0.58)))
    $expectedW2 = [int][Math]::Round((16.0 / 9.0) * $rh2) + $side2
    if ([Math]::Abs($rh2 - 400) -gt 1 -or [Math]::Abs($rw2 - $expectedW2) -gt 1) {
        throw "Height-driven resize did not keep 16:9 (got ${rw2}x${rh2}, expected ${expectedW2}x400)."
    }
    Pass ("Aspect-ratio lock verified: 1700x600 proposal -> {0}x{1}; 1200x400 proposal -> {2}x{3} (16:9 video + {4}px flush chat-width sidebar)" -f $rw1, $rh1, $rw2, $rh2, $sidebarPhysical)

    # 8c. The same Following toggle hides the sidebar again; the window narrows while the video
    # area keeps its width, and the arrow flips back to the right.
    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-sidebar]').click(); 'clicked'"
    Start-Sleep -Milliseconds 800
    $widthHidden = [int](Invoke-CdpEval -Port $port -Expression 'window.innerWidth')
    $rectHidden2 = [SmokeWin]::Rect($hwnd)
    $winWHidden = $rectHidden2.Right - $rectHidden2.Left
    if (($winWShown - $winWHidden) -lt 150) { throw "Following toggle did not narrow the window when hiding the sidebar ($winWShown -> $winWHidden)." }
    if ([Math]::Abs($widthHidden - $widthShown) -gt 4) { throw "Hiding the sidebar changed the 16:9 video area width (player width $widthShown -> $widthHidden)." }
    if ((Get-Content $settingsFile -Raw) -notmatch '(?m)^sidebar=0\s*$') { throw 'Following toggle did not save sidebar=0.' }
    $toggleClosed = (Invoke-CdpEval -Port $port -Expression $sidebarToggleExpr) | ConvertFrom-Json
    if ($toggleClosed.cls -match 'tb-open' -or $toggleClosed.arrow -ne 'none') { throw 'Following toggle did not flip back to the right arrow after hiding the sidebar.' }
    Pass ("App starts with sidebar hidden; the new Following toggle shows and hides it (window width {0} -> {1} -> {2}) with the arrow flipping left/right while the 16:9 video area stays {3}px wide" -f $winWHiddenStart, $winWShown, $winWHidden, $widthShown)

    # 8c2. Toggling Following near a screen edge must not move/jump the main window: the
    # window expands/shrinks to the right from its current Left/Top.
    $workArea = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
    $edgeX = $workArea.Right - 1100
    $edgeY = $workArea.Bottom - 400
    [SmokeWin]::SetWindowPos($hwnd, [IntPtr]::Zero, $edgeX, $edgeY, $winWHidden, $startH, 0x0004 -bor 0x0010) | Out-Null
    Start-Sleep -Milliseconds 300
    [SmokeWin]::PostMessage($hwnd, 0x0232, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
    Start-Sleep -Milliseconds 200
    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-sidebar]').click(); 'clicked'"
    $null = Wait-Until -TimeoutSeconds 6 -Label 'sidebar shown near screen edge without moving main window' -Condition {
        $r = [SmokeWin]::Rect($hwnd)
        ($r.Left -eq $edgeX) -and ($r.Top -eq $edgeY) -and ([Math]::Abs(($r.Right - $r.Left) - ($winWHidden + $sidebarPhysical)) -le 2)
    }
    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-sidebar]').click(); 'clicked'"
    $null = Wait-Until -TimeoutSeconds 6 -Label 'sidebar hidden near screen edge without moving main window' -Condition {
        $r = [SmokeWin]::Rect($hwnd)
        ($r.Left -eq $edgeX) -and ($r.Top -eq $edgeY) -and ([Math]::Abs(($r.Right - $r.Left) - $winWHidden) -le 2)
    }
    [SmokeWin]::SetWindowPos($hwnd, [IntPtr]::Zero, $startRect.Left, $startRect.Top, $startW, $startH, 0x0004 -bor 0x0010) | Out-Null
    Start-Sleep -Milliseconds 300
    [SmokeWin]::PostMessage($hwnd, 0x0232, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
    Start-Sleep -Milliseconds 200
    Pass 'Toggling Following near a screen edge expands/shrinks the window to the right without moving the main window'

    # 8d. Same fullscreen rule for Following: open in windowed mode, enter fullscreen (hidden),
    # return to windowed mode (re-enabled).
    $screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-sidebar]').click(); 'clicked'"
    Start-Sleep -Milliseconds 700
    $null = Invoke-Cdp -CdpArgs @('key', "$port", 'F11', 'F11', '122')
    $null = Wait-Until -TimeoutSeconds 6 -Label 'fullscreen hides windowed Following' -Condition {
        $r = [SmokeWin]::Rect($hwnd)
        ([Math]::Abs(($r.Right - $r.Left) - $screen.Width) -le 2) -and ((Get-Content $settingsFile -Raw) -match '(?m)^sidebar=0\s*$')
    }
    $null = Invoke-Cdp -CdpArgs @('key', "$port", 'Escape', 'Escape', '27')
    $null = Wait-Until -TimeoutSeconds 6 -Label 'Following re-enabled after leaving fullscreen' -Condition {
        $r = [SmokeWin]::Rect($hwnd)
        ((Get-Content $settingsFile -Raw) -match '(?m)^sidebar=1\s*$') -and
        ([Math]::Abs(($r.Right - $r.Left) - $winWShown) -le 2) -and ([Math]::Abs(($r.Bottom - $r.Top) - $startH) -le 2)
    }
    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-sidebar]').click(); 'clicked'"
    $null = Wait-Until -TimeoutSeconds 6 -Label 'Following hidden again before double-click test' -Condition {
        $r = [SmokeWin]::Rect($hwnd)
        ((Get-Content $settingsFile -Raw) -match '(?m)^sidebar=0\s*$') -and ([Math]::Abs(($r.Right - $r.Left) - $winWHidden) -le 2)
    }
    Pass 'Following re-enables after returning from fullscreen only when it was open in windowed mode'

    # 9. Double-click on the video toggles fullscreen and back.
    $screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $null = Invoke-Cdp -CdpArgs @('dblclick', "$port", "$($pt.x)", "$($pt.y)")
    $null = Wait-Until -TimeoutSeconds 5 -Label 'fullscreen after double-click' -Condition {
        $r = [SmokeWin]::Rect($hwnd)
        ([Math]::Abs(($r.Right - $r.Left) - $screen.Width) -le 2) -and ([Math]::Abs(($r.Bottom - $r.Top) - $screen.Height) -le 2)
    }
    $fsPoint = (Invoke-CdpEval -Port $port -Expression '(() => { const r = document.querySelector("video").getBoundingClientRect(); return { x: Math.round(r.x + r.width / 2), y: Math.round(r.y + r.height * 0.45) }; })()') | ConvertFrom-Json
    $null = Invoke-Cdp -CdpArgs @('dblclick', "$port", "$($fsPoint.x)", "$($fsPoint.y)")
    $null = Wait-Until -TimeoutSeconds 5 -Label 'windowed mode after second double-click' -Condition {
        $r = [SmokeWin]::Rect($hwnd)
        ([Math]::Abs(($r.Right - $r.Left) - $startW) -le 2) -and ([Math]::Abs(($r.Bottom - $r.Top) - $startH) -le 2) -and ([Math]::Abs($r.Left - $startRect.Left) -le 2) -and ([Math]::Abs($r.Top - $startRect.Top) -le 2)
    }
    Pass ("Double-clicking the video enters fullscreen ({0}x{1}) and a second double-click restores the window" -f $screen.Width, $screen.Height)

    # 10. F11 fullscreen and Escape restore.
    $null = Invoke-Cdp -CdpArgs @('key', "$port", 'F11', 'F11', '122')
    Start-Sleep -Milliseconds 900
    $fullRect = [SmokeWin]::Rect($hwnd)
    $fullW = $fullRect.Right - $fullRect.Left
    $fullH = $fullRect.Bottom - $fullRect.Top
    if ([Math]::Abs($fullW - $screen.Width) -gt 2 -or [Math]::Abs($fullH - $screen.Height) -gt 2) {
        throw ("F11 did not fill the screen: got {0}x{1}, expected {2}x{3}" -f $fullW, $fullH, $screen.Width, $screen.Height)
    }

    # 10b. Typing printable characters while fullscreen opens the compact chat type box at the
    # bottom center (never the chat window) with the typed text. Esc closes it (without triggering
    # Twitch's single-key player shortcuts such as 'm' mute).
    $typeFullExpr = "(async () => { for (const ch of 'hi m') { window.dispatchEvent(new KeyboardEvent('keydown', { key: ch, bubbles: true, cancelable: true })); await new Promise(r => setTimeout(r, 70)); } return 'sent'; })()"
    $null = Invoke-Cdp -CdpArgs @('evalb64filter', "$port", 'player.twitch.tv', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($typeFullExpr))))
    $popupFull = Wait-Until -TimeoutSeconds 8 -Label 'compact type box opened by typing in fullscreen' -Condition {
        $ph = [SmokeWin]::FindWindow([uint32]$app.Id, 'Primetime Twitch Player Chat Input')
        if ($ph -eq [IntPtr]::Zero -or -not [SmokeWin]::IsWindowVisible($ph)) { return $null }
        $ed = [SmokeWin]::FindChildEdit($ph)
        if ($ed -eq [IntPtr]::Zero) { return $null }
        $txt = [SmokeWin]::WindowText($ed)
        if ($txt -ne 'hi m') { return $null }
        return [pscustomobject]@{ Hwnd = $ph; Edit = $ed; Text = $txt; Rect = [SmokeWin]::Rect($ph) }
    }
    if ([SmokeWin]::FindWindow([uint32]$app.Id, 'Primetime Chat') -ne [IntPtr]::Zero) { throw 'Typing in the player opened the chat window instead of only the compact type box.' }
    $stillFull = [SmokeWin]::Rect($hwnd)
    if ([Math]::Abs(($stillFull.Right - $stillFull.Left) - $screen.Width) -gt 2 -or [Math]::Abs(($stillFull.Bottom - $stillFull.Top) - $screen.Height) -gt 2) {
        throw 'Typing in the player left fullscreen (a single-key Twitch shortcut fired).'
    }
    if ((Invoke-CdpEval -Port $port -Expression 'document.querySelector("video").muted') -ne 'false') { throw 'Typing the letter m in the player muted the video.' }
    $popupCx = ($popupFull.Rect.Left + $popupFull.Rect.Right) / 2
    if ([Math]::Abs($popupCx - ($screen.Width / 2)) -gt 8 -or $popupFull.Rect.Top -lt ($screen.Height / 2)) {
        throw ("Chat type box is not centered at the bottom of the screen: {0},{1} {2}x{3}" -f $popupFull.Rect.Left, $popupFull.Rect.Top, ($popupFull.Rect.Right - $popupFull.Rect.Left), ($popupFull.Rect.Bottom - $popupFull.Rect.Top))
    }
    # Clicking outside the type box (e.g. in the video) moves focus away from it. Escape must
    # still cancel and close the box, and the first Escape must not exit fullscreen.
    $escFullExpr = "window.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true })); 'sent'"
    $null = Invoke-Cdp -CdpArgs @('evalb64filter', "$port", 'player.twitch.tv', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($escFullExpr))))
    $null = Wait-Until -TimeoutSeconds 4 -Label 'type box closed by Escape after clicking outside' -Condition { -not [SmokeWin]::IsWindowVisible($popupFull.Hwnd) }
    $stillFull2 = [SmokeWin]::Rect($hwnd)
    if ([Math]::Abs(($stillFull2.Right - $stillFull2.Left) - $screen.Width) -gt 2 -or [Math]::Abs(($stillFull2.Bottom - $stillFull2.Top) - $screen.Height) -gt 2) {
        throw 'Escape while closing the chat type box also exited fullscreen.'
    }
    # Reopen it: the old text must have been cleared, and Escape on the focused box still closes it.
    $null = Invoke-Cdp -CdpArgs @('evalb64filter', "$port", 'player.twitch.tv', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("window.dispatchEvent(new KeyboardEvent('keydown', { key: 'b', bubbles: true, cancelable: true })); 'sent'"))))
    $popupAgain = Wait-Until -TimeoutSeconds 8 -Label 'compact type box reopened cleanly' -Condition {
        $ph = [SmokeWin]::FindWindow([uint32]$app.Id, 'Primetime Twitch Player Chat Input')
        if ($ph -eq [IntPtr]::Zero -or -not [SmokeWin]::IsWindowVisible($ph)) { return $null }
        $ed = [SmokeWin]::FindChildEdit($ph)
        if ($ed -eq [IntPtr]::Zero -or [SmokeWin]::WindowText($ed) -ne 'b') { return $null }
        return [pscustomobject]@{ Hwnd = $ph; Edit = $ed }
    }
    [SmokeWin]::PressKey($popupAgain.Edit, 0x1B)
    $null = Wait-Until -TimeoutSeconds 4 -Label 'type box closed by Escape on the focused edit' -Condition { -not [SmokeWin]::IsWindowVisible($popupAgain.Hwnd) }
    Pass ("Typing in fullscreen opens the compact chat type box at bottom center (screen center x={0}, box {1},{2}) with the typed text; Esc closes it even after clicking outside, without touching the chat window or leaving fullscreen" -f $screen.Width, $popupFull.Rect.Left, $popupFull.Rect.Top)

    # 10c. Fullscreen overlays: Chat pins only the CHAT pill (minimize/close and FOLLOWING fade
    # away), Following pins the chrome as before; Chat/Following are mutually exclusive.
    $toggleStateExpr = '(() => { const t = document.getElementById("twitch-borderless-toggles"); const c = document.getElementById("twitch-borderless-controls"); const sb = t.querySelector("button[data-tb-toggle=sidebar]"); const ch = t.querySelector("button[data-tb-toggle=chat]"); return { tCls: t.className, cCls: c.className, chatCls: ch.className, sbCls: sb.className, cOpacity: parseFloat(getComputedStyle(c).opacity), tOpacity: parseFloat(getComputedStyle(t).opacity), sbOpacity: parseFloat(getComputedStyle(sb).opacity), chatOpacity: parseFloat(getComputedStyle(ch).opacity), sbPe: getComputedStyle(sb).pointerEvents }; })()'
    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-chat]').click(); 'clicked'"
    $chatFs = Wait-Until -TimeoutSeconds 25 -Label 'chat overlay panel in fullscreen' -Condition {
        $h = [SmokeWin]::FindWindow([uint32]$app.Id, 'Primetime Chat')
        if ($h -eq [IntPtr]::Zero -or -not [SmokeWin]::IsWindowVisible($h)) { return $null }
        $r = [SmokeWin]::Rect($h)
        $w = $r.Right - $r.Left
        $hh = $r.Bottom - $r.Top
        if ($w -lt 200 -or $hh -lt 300 -or $r.Left -lt ($screen.Width / 2) -or $r.Right -gt $screen.Width -or $r.Top -lt 20) { return $null }
        $json = Invoke-Cdp -CdpArgs @('evalb64filter', "$port", '/popout/', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes('(() => ({ ok: !!document.getElementById("tb-chat-style"), inputHidden: !document.querySelector(".chat-input") || getComputedStyle(document.querySelector(".chat-input")).display === "none" }))()'))))
        $st = $json | ConvertFrom-Json
        if ($st.ok -and $st.inputHidden) { return [pscustomobject]@{ Hwnd = $h; Rect = $r } }
        return $null
    }
    $overlayState = Wait-Until -TimeoutSeconds 5 -Label 'fullscreen chat chrome fades away' -Condition {
        $st = (Invoke-CdpEval -Port $port -Expression $toggleStateExpr) | ConvertFrom-Json
        if ($st.tCls -match 'tb-pinned' -and $st.tCls -match 'tb-chat-only' -and $st.chatCls -match 'tb-open' -and $st.cCls -notmatch 'tb-pinned' -and $st.cOpacity -lt 0.01 -and $st.sbOpacity -lt 0.01 -and $st.sbPe -eq 'none' -and $st.chatOpacity -gt 0.99 -and $st.tOpacity -gt 0.99) { return $st }
        return $null
    }
    if ($null -eq $overlayState) { throw 'Fullscreen chat overlay should keep the CHAT pill visible while minimize/close and FOLLOWING fade away.' }
    $fullStill = [SmokeWin]::Rect($hwnd)
    if ([Math]::Abs(($fullStill.Right - $fullStill.Left) - $screen.Width) -gt 2 -or [Math]::Abs(($fullStill.Bottom - $fullStill.Top) - $screen.Height) -gt 2) { throw 'Opening the chat overlay changed the fullscreen window size.' }

    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-sidebar]').click(); 'clicked'"
    $state2 = Wait-Until -TimeoutSeconds 8 -Label 'following overlay replaces chat overlay' -Condition {
        if ([SmokeWin]::IsWindowVisible($chatFs.Hwnd) -or (Get-Content $settingsFile -Raw) -notmatch '(?m)^sidebar=1\s*$') { return $null }
        $st = (Invoke-CdpEval -Port $port -Expression $toggleStateExpr) | ConvertFrom-Json
        if ($st.sbCls -match 'tb-open' -and $st.chatCls -notmatch 'tb-open' -and $st.tCls -match 'tb-pinned' -and $st.tCls -notmatch 'tb-chat-only' -and $st.cCls -match 'tb-pinned' -and $st.sbOpacity -gt 0.99) { return $st }
        return $null
    }
    if ($null -eq $state2) { throw 'Following overlay should replace Chat, restore all chrome and keep the buttons pinned.' }

    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-chat]').click(); 'clicked'"
    $state3 = Wait-Until -TimeoutSeconds 8 -Label 'chat overlay replaces following overlay' -Condition {
        if (-not [SmokeWin]::IsWindowVisible($chatFs.Hwnd)) { return $null }
        $st = (Invoke-CdpEval -Port $port -Expression $toggleStateExpr) | ConvertFrom-Json
        if ($st.chatCls -match 'tb-open' -and $st.sbCls -notmatch 'tb-open' -and $st.tCls -match 'tb-chat-only' -and $st.cCls -notmatch 'tb-pinned') { return $st }
        return $null
    }
    if ($null -eq $state3) { throw 'Chat overlay should close Following and fade the minimize/close/FOLLOWING chrome again.' }

    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-chat]').click(); 'clicked'"
    $null = Wait-Until -TimeoutSeconds 8 -Label 'chat overlay closed by the Chat pill' -Condition { -not [SmokeWin]::IsWindowVisible($chatFs.Hwnd) }
    $state4 = (Invoke-CdpEval -Port $port -Expression $toggleStateExpr) | ConvertFrom-Json
    if ($state4.tCls -match 'tb-pinned' -or $state4.tCls -match 'tb-chat-only' -or $state4.cCls -match 'tb-pinned') { throw 'Chrome should unpin when no fullscreen overlay is open.' }
    Pass ("Fullscreen overlays work: fixed chat panel {0},{1} {2}x{3} over the video; in fullscreen chat only the CHAT pill stays pinned while minimize/close and FOLLOWING fade away; mutually exclusive with the Following overlay" -f $chatFs.Rect.Left, $chatFs.Rect.Top, ($chatFs.Rect.Right - $chatFs.Rect.Left), ($chatFs.Rect.Bottom - $chatFs.Rect.Top))

    $null = Invoke-Cdp -CdpArgs @('key', "$port", 'Escape', 'Escape', '27')
    Start-Sleep -Milliseconds 900
    $backRect = [SmokeWin]::Rect($hwnd)
    $backW = $backRect.Right - $backRect.Left
    $backH = $backRect.Bottom - $backRect.Top
    if ([Math]::Abs($backW - $startW) -gt 2 -or [Math]::Abs($backH - $startH) -gt 2 -or [Math]::Abs($backRect.Left - $startRect.Left) -gt 2 -or [Math]::Abs($backRect.Top - $startRect.Top) -gt 2) {
        throw ("Escape did not restore the window: got {0},{1} {2}x{3}" -f $backRect.Left, $backRect.Top, $backW, $backH)
    }
    Pass ("F11 makes the window cover {0}x{1} and Escape restores the previous rectangle" -f $screen.Width, $screen.Height)

    # 11. Injected minimize button minimizes the native window.
    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-controls button[data-tb-action=minimize]').click(); 'clicked'"
    $null = Wait-Until -TimeoutSeconds 5 -Label 'window minimized by minimize button' -Condition { [SmokeWin]::IsIconic($hwnd) }
    [SmokeWin]::ShowWindow($hwnd, 9) | Out-Null
    $null = Wait-Until -TimeoutSeconds 5 -Label 'window restored after minimize test' -Condition { -not [SmokeWin]::IsIconic($hwnd) }
    Start-Sleep -Milliseconds 500
    Pass 'Minimize button minimizes the window (restored again for the remaining checks)'

    # 11b. Manual chat window: opened only with the new Chat toggle button. It has no custom
    # header, the Twitch chat header and input box are hidden, and the message list fills it.
    $chatToggleClickExpr = "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-chat]').click(); 'clicked'"
    $chatToggleStateExpr = '(() => { const b = document.querySelector("#twitch-borderless-toggles button[data-tb-toggle=chat]"); if (!b) return null; return { cls: b.className, pressed: b.getAttribute("aria-pressed"), arrow: getComputedStyle(b.querySelector("svg.tb-chevron")).transform }; })()'
    $chatPageStateExpr = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes('(() => { const h = document.querySelector(".stream-chat-header"); const inp = document.querySelector(".chat-input"); const sc = document.querySelector("[data-a-target=chat-scroller]"); const s = document.getElementById("tb-chat-style"); const r = sc ? sc.getBoundingClientRect() : null; const ir = inp ? inp.getBoundingClientRect() : null; return { styleInjected: !!s, headerHidden: !h || getComputedStyle(h).display === "none", inputHidden: !inp || getComputedStyle(inp).display === "none" || (ir && ir.height === 0), scrollerTop: r ? Math.round(r.top) : -1, scrollerHeight: r ? Math.round(r.height) : 0, innerHeight: innerHeight, bodyLength: document.body.innerText.length, msgCount: document.querySelectorAll("[data-a-target=chat-line-message]").length }; })()'))
    $null = Invoke-CdpEval -Port $port -Expression $chatToggleClickExpr
    $chatInfo = Wait-Until -TimeoutSeconds 20 -Label 'chat window and Twitch chat page' -Condition {
        $target = Invoke-Cdp -CdpArgs @('target', "$port", '/popout/') | ConvertFrom-Json
        if ($target.url -notlike ("https://www.twitch.tv/popout/" + $Channel + "/chat*")) { return $null }
        $chatHwnd = [SmokeWin]::FindWindow([uint32]$app.Id, 'Primetime Chat')
        if ($chatHwnd -eq [IntPtr]::Zero -or -not [SmokeWin]::IsWindowVisible($chatHwnd)) { return $null }
        $chatStyle = [SmokeWin]::GetWindowLong($chatHwnd, -16)
        if (($chatStyle -band 0x00C00000) -ne 0 -or ($chatStyle -band 0x00040000) -ne 0) { throw 'Chat window has a caption or resize frame.' }
        $json = Invoke-Cdp -CdpArgs @('evalb64filter', "$port", '/popout/', $chatPageStateExpr)
        $state = $json | ConvertFrom-Json
        if ($state.styleInjected -and $state.headerHidden -and $state.inputHidden -and $state.bodyLength -gt 0 -and $state.scrollerTop -le 1 -and ($state.scrollerHeight -ge ($state.innerHeight - 2))) {
            return [pscustomobject]@{ Url = $target.url; Hwnd = $chatHwnd; Style = $chatStyle; State = $state }
        }
        return $null
    }
    $chatToggleOpen = (Invoke-CdpEval -Port $port -Expression $chatToggleStateExpr) | ConvertFrom-Json
    if ($chatToggleOpen.cls -notmatch 'tb-open' -or $chatToggleOpen.pressed -ne 'true' -or $chatToggleOpen.arrow -eq 'none') {
        throw 'Chat toggle did not stay visible with the left-pointing arrow while the chat window is open.'
    }
    Pass ("Chat window opened with the new Chat toggle: borderless (style=0x{0:X8}), Twitch header and input box hidden, message list fills the window ({1}px of {2}px)" -f $chatInfo.Style, $chatInfo.State.scrollerHeight, $chatInfo.State.innerHeight)

    # Hide chat without closing: the native window becomes invisible, the toggle is saved and
    # flipped back, and the WebView2 chat page stays alive so it is already connected when shown again.
    $null = Invoke-CdpEval -Port $port -Expression $chatToggleClickExpr
    $null = Wait-Until -TimeoutSeconds 8 -Label 'chat hidden without closing' -Condition {
        (-not [SmokeWin]::IsWindowVisible($chatInfo.Hwnd)) -and ((Get-Content $logFile -Raw) -match 'Chat hidden\.') -and ((Get-Content $settingsFile -Raw) -match '(?m)^chatopen=0\s*$')
    }
    $chatToggleClosed = (Invoke-CdpEval -Port $port -Expression $chatToggleStateExpr) | ConvertFrom-Json
    if ($chatToggleClosed.cls -match 'tb-open' -or $chatToggleClosed.arrow -ne 'none') { throw 'Chat toggle did not flip back to the right arrow after hiding chat.' }
    $targetWhileHidden = Invoke-Cdp -CdpArgs @('target', "$port", '/popout/') | ConvertFrom-Json
    if ($targetWhileHidden.url -notlike ("https://www.twitch.tv/popout/" + $Channel + "/chat*")) { throw 'Chat page target disappeared while hidden.' }
    Pass 'Chat window hides without closing, flips its toggle arrow back, and keeps its WebView2 chat page alive'

    # Show the hidden chat again with the same Chat toggle button: instant, no navigation/reload.
    $navBeforeShow = ([regex]::Matches((Get-Content $logFile -Raw), 'Chat navigate:')).Count
    $null = Invoke-CdpEval -Port $port -Expression $chatToggleClickExpr
    $null = Wait-Until -TimeoutSeconds 8 -Label 'chat shown again with the Chat toggle' -Condition {
        ([SmokeWin]::IsWindowVisible($chatInfo.Hwnd)) -and ((Get-Content $settingsFile -Raw) -match '(?m)^chatopen=1\s*$')
    }
    Start-Sleep -Milliseconds 1200
    $navAfterShow = ([regex]::Matches((Get-Content $logFile -Raw), 'Chat navigate:')).Count
    if ($navAfterShow -ne $navBeforeShow) { throw "Showing hidden chat reloaded/reconnected it ($navBeforeShow -> $navAfterShow navigations)." }
    Pass 'Showing the hidden chat window with the Chat toggle is instant: no navigation or reconnect was triggered'

    # Hide it again.
    $null = Invoke-CdpEval -Port $port -Expression $chatToggleClickExpr
    $null = Wait-Until -TimeoutSeconds 8 -Label 'chat hidden again' -Condition {
        (-not [SmokeWin]::IsWindowVisible($chatInfo.Hwnd)) -and ((Get-Content $settingsFile -Raw) -match '(?m)^chatopen=0\s*$')
    }

    # 11c. Windowed typing only opens/feeds the compact type box (chat window stays hidden).
    # Enter submits and closes it; on this fresh (not logged in) profile the send is skipped.
    $typeWindowedExpr = "(async () => { for (const ch of 'test123') { window.dispatchEvent(new KeyboardEvent('keydown', { key: ch, bubbles: true, cancelable: true })); await new Promise(r => setTimeout(r, 50)); } return 'sent'; })()"
    $null = Invoke-Cdp -CdpArgs @('evalb64filter', "$port", 'player.twitch.tv', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($typeWindowedExpr))))
    $popupWin = Wait-Until -TimeoutSeconds 8 -Label 'compact type box opened by typing in windowed player' -Condition {
        $ph = [SmokeWin]::FindWindow([uint32]$app.Id, 'Primetime Twitch Player Chat Input')
        if ($ph -eq [IntPtr]::Zero -or -not [SmokeWin]::IsWindowVisible($ph)) { return $null }
        $ed = [SmokeWin]::FindChildEdit($ph)
        if ($ed -eq [IntPtr]::Zero) { return $null }
        $txt = [SmokeWin]::WindowText($ed)
        if ($txt -ne 'test123') { return $null }
        return [pscustomobject]@{ Hwnd = $ph; Edit = $ed; Text = $txt; Rect = [SmokeWin]::Rect($ph) }
    }
    if ([SmokeWin]::IsWindowVisible($chatInfo.Hwnd)) { throw 'Typing in windowed mode opened the chat window instead of only the type box.' }
    if ((Get-Content $settingsFile -Raw) -match '(?m)^chatopen=1\s*$') { throw 'Typing in the player should not change chatopen to 1.' }
    $winCx = ($popupWin.Rect.Left + $popupWin.Rect.Right) / 2
    $liveMainRect = [SmokeWin]::Rect($hwnd)
    $mainCx = (($liveMainRect.Left + $liveMainRect.Right) / 2)
    if ([Math]::Abs($winCx - $mainCx) -gt 8) { throw ("Windowed chat type box is not centered under the video: box center {0}, window center {1}, box {2},{3} {4}x{5}, main {6},{7} {8}x{9}" -f $winCx, $mainCx, $popupWin.Rect.Left, $popupWin.Rect.Top, ($popupWin.Rect.Right - $popupWin.Rect.Left), ($popupWin.Rect.Bottom - $popupWin.Rect.Top), $liveMainRect.Left, $liveMainRect.Top, ($liveMainRect.Right - $liveMainRect.Left), ($liveMainRect.Bottom - $liveMainRect.Top)) }
    [SmokeWin]::PressKey($popupWin.Edit, 0x0D)
    $null = Wait-Until -TimeoutSeconds 5 -Label 'type box closed by Enter' -Condition {
        (-not [SmokeWin]::IsWindowVisible($popupWin.Hwnd)) -and ((Get-Content $logFile -Raw) -match 'Chat send skipped: not logged in\.')
    }
    if ([SmokeWin]::IsWindowVisible($chatInfo.Hwnd)) { throw 'Pressing Enter in the type box opened the chat window.' }
    Pass 'Typing in the windowed player opens the compact bottom-center type box only; Enter submits and closes it (fresh profile: send skipped, chat window untouched)'

    # 12. Login page opens in the app and is interactive; then return to the player.
    $null = Invoke-Cdp -CdpArgs @('evalb64filter', "$port", 'player.twitch.tv', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("window.chrome.webview.postMessage('tb:login'); 'sent'"))))
    $loginState = Wait-Until -TimeoutSeconds 20 -Label 'Twitch login page' -Condition {
        $target = Invoke-Cdp -CdpArgs @('target', "$port", 'twitch.tv/login') | ConvertFrom-Json
        if ($target.url -notlike 'https://www.twitch.tv/login*') { return $null }
        $json = Invoke-Cdp -CdpArgs @('evalb64filter', "$port", 'twitch.tv/login', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes('(() => { const u = document.querySelector("#login-username"); const b = Array.from(document.querySelectorAll("button")).find(x => (x.innerText || "").trim() === "Continue"); return { url: location.href, usernameVisible: !!(u && u.offsetParent !== null), continueButton: !!b }; })()'))))
        $state = $json | ConvertFrom-Json
        if ($state.usernameVisible -and $state.continueButton) { return $state }
        return $null
    }
    Pass ("Login page is open and interactive inside the app ({0}); user can type username, password and email code" -f $loginState.url)

    $null = Invoke-Cdp -CdpArgs @('evalb64filter', "$port", 'twitch.tv/login', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("window.chrome.webview.postMessage('tb:player'); 'sent'"))))
    $null = Wait-Until -TimeoutSeconds 25 -Label 'player after login page' -Condition {
        $target = Invoke-Cdp -CdpArgs @('target', "$port", 'player.twitch.tv') | ConvertFrom-Json
        if ($target.url -notlike ("https://player.twitch.tv/?channel=" + $Channel + "*")) { return $null }
        $json = Invoke-Cdp -CdpArgs @('evalb64filter', "$port", 'player.twitch.tv', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes('(() => { const v = document.querySelector("video"); return { hasVideo: !!v, readyState: v ? v.readyState : 0 }; })()'))))
        $state = $json | ConvertFrom-Json
        if ($state.hasVideo -and $state.readyState -ge 2) { return $state }
        return $null
    }
    Pass 'Back to player returns to the Twitch player and video is ready again'

    # 13. Windowed chat docks to the right edge of the video window: same height, attached right,
    # follows moves, scales width with height, hides automatically when entering fullscreen.
    $dockBefore = [SmokeWin]::Rect($hwnd)
    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-chat]').click(); 'clicked'"
    $dockChatHwnd = Wait-Until -TimeoutSeconds 8 -Label 'docked chat shown' -Condition {
        $h = [SmokeWin]::FindWindow([uint32]$app.Id, 'Primetime Chat')
        if ($h -ne [IntPtr]::Zero -and [SmokeWin]::IsWindowVisible($h)) { return $h }
        return $null
    }
    Start-Sleep -Milliseconds 400
    $dockRect1 = [SmokeWin]::Rect([IntPtr]$dockChatHwnd)
    $dockW1 = $dockRect1.Right - $dockRect1.Left
    $dockH1 = $dockRect1.Bottom - $dockRect1.Top
    $mainW1 = $dockBefore.Right - $dockBefore.Left
    $mainH1 = $dockBefore.Bottom - $dockBefore.Top
    $dpiScale = [SmokeWin]::GetDpiForWindow($hwnd) / 96.0
    $dockGap = [int][Math]::Round(8.0 * $dpiScale)
    if ([Math]::Abs($dockRect1.Left - ($dockBefore.Right + $dockGap)) -gt 2 -or [Math]::Abs($dockRect1.Top - $dockBefore.Top) -gt 2 -or [Math]::Abs($dockH1 - $mainH1) -gt 2) {
        throw ("Windowed chat is not docked to the right edge with the same height and small gap: chat {0},{1} {2}x{3}, main {4},{5} {6}x{7}, expected left {8}" -f $dockRect1.Left, $dockRect1.Top, $dockW1, $dockH1, $dockBefore.Left, $dockBefore.Top, $mainW1, $mainH1, ($dockBefore.Right + $dockGap))
    }

    $persistMainX = $dockBefore.Left + 36
    $persistMainY = $dockBefore.Top + 24
    $mainNowW = 1280
    $mainNowH = 720
    [SmokeWin]::SetWindowPos($hwnd, [IntPtr]::Zero, $persistMainX, $persistMainY, $mainNowW, $mainNowH, 0x0004 -bor 0x0010) | Out-Null
    Start-Sleep -Milliseconds 400
    $dockRect2 = [SmokeWin]::Rect([IntPtr]$dockChatHwnd)
    $dockW2 = $dockRect2.Right - $dockRect2.Left
    $dockH2 = $dockRect2.Bottom - $dockRect2.Top
    if ([Math]::Abs($dockRect2.Left - ($persistMainX + $mainNowW + $dockGap)) -gt 2 -or [Math]::Abs($dockRect2.Top - $persistMainY) -gt 2 -or
        [Math]::Abs($dockH2 - $mainNowH) -gt 2 -or $dockW2 -le ($dockW1 + 20)) {
        throw ("Docked chat did not follow/resize with the video window: chat {0},{1} {2}x{3} (was width {4})" -f $dockRect2.Left, $dockRect2.Top, $dockW2, $dockH2, $dockW1)
    }
    [SmokeWin]::PostMessage($hwnd, 0x0232, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
    $null = Wait-Until -TimeoutSeconds 5 -Label 'main window bounds saved after move' -Condition {
        $s = Get-Content $settingsFile -Raw
        ($s -match ("(?m)^x=" + $persistMainX + "\s*$")) -and ($s -match ("(?m)^y=" + $persistMainY + "\s*$")) -and
        ($s -match ("(?m)^width=" + $mainNowW + "\s*$")) -and ($s -match ("(?m)^height=" + $mainNowH + "\s*$"))
    }

    # Dragging the chat window away must snap it back beside the main window when the move ends.
    [SmokeWin]::SetWindowPos([IntPtr]$dockChatHwnd, [IntPtr]::Zero, $persistMainX + 160, $persistMainY + 90, 0, 0, 0x0001 -bor 0x0004 -bor 0x0010) | Out-Null
    Start-Sleep -Milliseconds 150
    [SmokeWin]::PostMessage([IntPtr]$dockChatHwnd, 0x0232, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
    $null = Wait-Until -TimeoutSeconds 6 -Label 'chat snaps back beside main after being dragged' -Condition {
        $cr = [SmokeWin]::Rect([IntPtr]$dockChatHwnd)
        $mr = [SmokeWin]::Rect($hwnd)
        ([Math]::Abs($cr.Left - ($mr.Right + $dockGap)) -le 2) -and ([Math]::Abs($cr.Top - $mr.Top) -le 2) -and
        ([Math]::Abs(($cr.Bottom - $cr.Top) - $mainNowH) -le 2) -and
        ((Get-Content $settingsFile -Raw) -match '(?m)^chatoffsetx=0\s*$') -and ((Get-Content $settingsFile -Raw) -match '(?m)^chatoffsety=0\s*$')
    }

    # Moving the chat while the main window is minimized must not corrupt its docked position;
    # restoring the main window brings the chat back to its original docked place.
    [SmokeWin]::ShowWindow($hwnd, 6) | Out-Null
    $null = Wait-Until -TimeoutSeconds 5 -Label 'main window minimized for chat dock check' -Condition { [SmokeWin]::IsIconic($hwnd) }
    Start-Sleep -Milliseconds 300
    [SmokeWin]::SetWindowPos([IntPtr]$dockChatHwnd, [IntPtr]::Zero, $persistMainX + 200, $persistMainY + 160, 0, 0, 0x0001 -bor 0x0004 -bor 0x0010) | Out-Null
    Start-Sleep -Milliseconds 200
    [SmokeWin]::PostMessage([IntPtr]$dockChatHwnd, 0x0232, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
    Start-Sleep -Milliseconds 300
    [SmokeWin]::ShowWindow($hwnd, 9) | Out-Null
    $null = Wait-Until -TimeoutSeconds 6 -Label 'chat back at original docked place after restoring main window' -Condition {
        $r = [SmokeWin]::Rect([IntPtr]$dockChatHwnd)
        $mr = [SmokeWin]::Rect($hwnd)
        (-not [SmokeWin]::IsIconic($hwnd)) -and [SmokeWin]::IsWindowVisible([IntPtr]$dockChatHwnd) -and
        ([Math]::Abs($r.Left - ($mr.Right + $dockGap)) -le 2) -and ([Math]::Abs($r.Top - $mr.Top) -le 2) -and
        ([Math]::Abs(($r.Bottom - $r.Top) - $mainNowH) -le 2) -and
        ((Get-Content $settingsFile -Raw) -match '(?m)^chatoffsetx=0\s*$') -and ((Get-Content $settingsFile -Raw) -match '(?m)^chatoffsety=0\s*$')
    }

    # Entering fullscreen with windowed chat open hides the chat automatically.
    $null = Invoke-Cdp -CdpArgs @('key', "$port", 'F11', 'F11', '122')
    $null = Wait-Until -TimeoutSeconds 6 -Label 'windowed chat hidden by fullscreen' -Condition {
        $r = [SmokeWin]::Rect($hwnd)
        (-not [SmokeWin]::IsWindowVisible([IntPtr]$dockChatHwnd)) -and
        ([Math]::Abs(($r.Right - $r.Left) - $screen.Width) -le 2) -and
        ((Get-Content $settingsFile -Raw) -match '(?m)^chatopen=0\s*$')
    }
    $null = Invoke-Cdp -CdpArgs @('key', "$port", 'Escape', 'Escape', '27')
    $null = Wait-Until -TimeoutSeconds 6 -Label 'windowed chat restored after leaving fullscreen' -Condition {
        $r = [SmokeWin]::Rect($hwnd)
        $cr = [SmokeWin]::Rect([IntPtr]$dockChatHwnd)
        ([Math]::Abs(($r.Right - $r.Left) - $mainNowW) -le 2) -and ([Math]::Abs(($r.Bottom - $r.Top) - $mainNowH) -le 2) -and
        [SmokeWin]::IsWindowVisible([IntPtr]$dockChatHwnd) -and
        ([Math]::Abs($cr.Left - ($r.Right + $dockGap)) -le 2) -and ([Math]::Abs($cr.Top - $r.Top) -le 2) -and
        ([Math]::Abs(($cr.Bottom - $cr.Top) - $mainNowH) -le 2)
    }

    # If chat was NOT open in windowed mode, opening it only as a fullscreen overlay and then
    # leaving fullscreen should keep it hidden in windowed mode.
    $null = Invoke-CdpEval -Port $port -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-chat]').click(); 'clicked'"
    $null = Wait-Until -TimeoutSeconds 6 -Label 'windowed chat hidden before second fullscreen check' -Condition {
        (-not [SmokeWin]::IsWindowVisible([IntPtr]$dockChatHwnd)) -and ((Get-Content $settingsFile -Raw) -match '(?m)^chatopen=0\s*$')
    }
    $null = Invoke-Cdp -CdpArgs @('key', "$port", 'F11', 'F11', '122')
    $null = Wait-Until -TimeoutSeconds 6 -Label 'fullscreen for chat overlay close check' -Condition {
        $r = [SmokeWin]::Rect($hwnd)
        [Math]::Abs(($r.Right - $r.Left) - $screen.Width) -le 2
    }
    $null = Invoke-Cdp -CdpArgs @('evalb64filter', "$port", 'player.twitch.tv', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-chat]').click(); 'clicked'"))))
    $null = Wait-Until -TimeoutSeconds 6 -Label 'chat overlay open before leaving fullscreen' -Condition { [SmokeWin]::IsWindowVisible([IntPtr]$dockChatHwnd) }
    $null = Invoke-Cdp -CdpArgs @('key', "$port", 'Escape', 'Escape', '27')
    $null = Wait-Until -TimeoutSeconds 6 -Label 'fullscreen exited with chat hidden' -Condition {
        $r = [SmokeWin]::Rect($hwnd)
        (-not [SmokeWin]::IsWindowVisible([IntPtr]$dockChatHwnd)) -and
        ([Math]::Abs(($r.Bottom - $r.Top) - $mainNowH) -le 2) -and
        ((Get-Content $settingsFile -Raw) -match '(?m)^chatopen=0\s*$')
    }
    Pass ("Windowed chat docks to the video window with a small gap (height {0}px, width scaled {1}px -> {2}px on resize), follows moves, snaps back after minimized-window drag, hides entering fullscreen and reopens on return only when it was open before" -f $mainH1, $dockW1, $dockW2)

    # 14. Injected close button exits cleanly and settings persist.
    $null = Invoke-Cdp -CdpArgs @('evalb64filter', "$port", 'player.twitch.tv', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("document.querySelector('#twitch-borderless-controls button[data-tb-action=exit]').click(); 'clicked'"))))
    if (-not $app.WaitForExit(8000)) { throw 'App did not exit after clicking the close button.' }
    $saved = Get-Content $settingsFile -Raw
    if ($saved -notmatch ("(?m)^channel=" + [regex]::Escape($Channel) + "\s*$")) { throw 'channel was not saved.' }
    if ($saved -notmatch '(?m)^width=(\d+)\s*$' -or [int]$Matches[1] -lt 720) { throw 'valid window width was not saved.' }
    if ($saved -notmatch '(?m)^height=(\d+)\s*$' -or [int]$Matches[1] -lt 360) { throw 'valid window height was not saved.' }
    if ($saved -notmatch ("(?m)^x=" + $persistMainX + "\s*$") -or $saved -notmatch ("(?m)^y=" + $persistMainY + "\s*$")) { throw 'moved main window position was not saved.' }
    if ($saved -notmatch '(?m)^sidebar=0\s*$') { throw 'sidebar should be saved as hidden (0).' }
    if ($saved -notmatch '(?m)^chatopen=0\s*$') { throw 'chat should be saved as hidden (0).' }
    if ($saved -notmatch '(?m)^topmost=0\s*$') { throw 'topmost was not saved.' }
    Pass ("Close button exits cleanly; settings saved (channel, bounds, topmost, sidebar, chat):`n{0}" -f ($saved.Trim() -replace "`r`n", ' | '))

    # 15. Relaunch with the same settings: both windows start hidden, the main window returns to
    # its saved rectangle and typing opens the chat popup at its saved position and size.
    Start-Sleep -Milliseconds 1200
    $arguments2 = @('--channel', $Channel, '--profile', $profileDir, '--settings', $settingsFile, '--log', $logFile2, '--remote-debugging-port', $port2)
    $app2 = Start-Process -FilePath $exePath -ArgumentList $arguments2 -PassThru
    $null = Wait-Until -TimeoutSeconds 30 -Label 'relaunch DevTools endpoint' -Condition {
        $info = Get-TargetInfo -Port $port2
        $info.url -like 'https://player.twitch.tv/*'
    }
    $hwnd2 = Wait-Until -TimeoutSeconds 15 -Label 'relaunch main window handle' -Condition {
        $app2.Refresh()
        if ($app2.MainWindowHandle -ne [IntPtr]::Zero) { return $app2.MainWindowHandle }
        return $null
    }
    $restoredMain = [SmokeWin]::Rect($hwnd2)
    $restoredMainW = $restoredMain.Right - $restoredMain.Left
    $restoredMainH = $restoredMain.Bottom - $restoredMain.Top
    if ([Math]::Abs($restoredMain.Left - $persistMainX) -gt 2 -or [Math]::Abs($restoredMain.Top - $persistMainY) -gt 2 -or
        [Math]::Abs($restoredMainW - $mainNowW) -gt 2 -or [Math]::Abs($restoredMainH - $mainNowH) -gt 2) {
        throw ("Relaunch did not restore the main window: got {0},{1} {2}x{3}, expected {4},{5} {6}x{7}" -f $restoredMain.Left, $restoredMain.Top, $restoredMainW, $restoredMainH, $persistMainX, $persistMainY, $mainNowW, $mainNowH)
    }
    if ([SmokeWin]::FindWindow([uint32]$app2.Id, 'Primetime Chat') -ne [IntPtr]::Zero) {
        throw 'Chat window should start hidden after relaunch.'
    }
    $null = Wait-Until -TimeoutSeconds 35 -Label 'relaunch Twitch player ready' -Condition {
        $json = Invoke-CdpEval -Port $port2 -Expression '(() => { const v = document.querySelector("video"); return { hasVideo: !!v, readyState: v ? v.readyState : 0, zone: !!document.getElementById("twitch-borderless-drag-zone") }; })()'
        $st = $json | ConvertFrom-Json
        if ($st.hasVideo -and $st.readyState -ge 1 -and $st.zone) { return $st }
        return $null
    }
    $typeZExpr = "window.dispatchEvent(new KeyboardEvent('keydown', { key: 'z', bubbles: true, cancelable: true })); 'sent'"
    $null = Invoke-Cdp -CdpArgs @('evalb64filter', "$port2", 'player.twitch.tv', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($typeZExpr))))
    $popup2 = Wait-Until -TimeoutSeconds 8 -Label 'compact type box after relaunch' -Condition {
        $ph = [SmokeWin]::FindWindow([uint32]$app2.Id, 'Primetime Twitch Player Chat Input')
        if ($ph -eq [IntPtr]::Zero -or -not [SmokeWin]::IsWindowVisible($ph)) { return $null }
        $ed = [SmokeWin]::FindChildEdit($ph)
        if ($ed -eq [IntPtr]::Zero) { return $null }
        if ([SmokeWin]::WindowText($ed) -ne 'z') { return $null }
        return [pscustomobject]@{ Hwnd = $ph; Edit = $ed }
    }
    if ([SmokeWin]::FindWindow([uint32]$app2.Id, 'Primetime Chat') -ne [IntPtr]::Zero) { throw 'Typing after relaunch should not open the chat window.' }
    [SmokeWin]::PressKey($popup2.Edit, 0x1B)
    $null = Wait-Until -TimeoutSeconds 4 -Label 'type box closed after relaunch' -Condition { -not [SmokeWin]::IsWindowVisible($popup2.Hwnd) }
    $null = Invoke-CdpEval -Port $port2 -Expression "document.querySelector('#twitch-borderless-toggles button[data-tb-action=toggle-chat]').click(); 'clicked'"
    $chat2Hwnd = Wait-Until -TimeoutSeconds 30 -Label 'chat window opened with the Chat toggle after relaunch' -Condition {
        $h = [SmokeWin]::FindWindow([uint32]$app2.Id, 'Primetime Chat')
        if ($h -ne [IntPtr]::Zero -and [SmokeWin]::IsWindowVisible($h)) { return $h }
        return $null
    }
    $restoredChat = [SmokeWin]::Rect([IntPtr]$chat2Hwnd)
    $restoredChatW = $restoredChat.Right - $restoredChat.Left
    $restoredChatH = $restoredChat.Bottom - $restoredChat.Top
    $dpiScale = [SmokeWin]::GetDpiForWindow($hwnd2) / 96.0
    $dockGap2 = [int][Math]::Round(8.0 * $dpiScale)
    $expectedDockW = [Math]::Max([int][Math]::Round(300.0 * $dpiScale), [int][Math]::Round($restoredMainH * 0.58))
    if ([Math]::Abs($restoredChat.Left - ($restoredMain.Right + $dockGap2)) -gt 2 -or [Math]::Abs($restoredChat.Top - $restoredMain.Top) -gt 2 -or
        [Math]::Abs($restoredChatH - $restoredMainH) -gt 2 -or [Math]::Abs($restoredChatW - $expectedDockW) -gt 3) {
        throw ("Relaunch did not dock the chat to the restored main window: chat {0},{1} {2}x{3}, expected right of main {4},{5} with height {6}, width {7} and gap {8}" -f $restoredChat.Left, $restoredChat.Top, $restoredChatW, $restoredChatH, $restoredMain.Right, $restoredMain.Top, $restoredMainH, $expectedDockW, $dockGap2)
    }
    Pass ("Relaunch restores the main window ({0},{1} {2}x{3}); typing opens only the compact type box, and the Chat toggle docks the chat to the right edge at the same height ({4},{5} {6}x{7}); both start hidden" -f $restoredMain.Left, $restoredMain.Top, $restoredMainW, $restoredMainH, $restoredChat.Left, $restoredChat.Top, $restoredChatW, $restoredChatH)
    $null = Invoke-Cdp -CdpArgs @('evalb64filter', "$port2", 'player.twitch.tv', ([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("document.querySelector('#twitch-borderless-controls button[data-tb-action=exit]').click(); 'clicked'"))))
    if (-not $app2.WaitForExit(8000)) { throw 'Relaunched app did not exit after clicking the close button.' }

    Write-Host "`nAll smoke checks passed." -ForegroundColor Green
}
catch {
    $failed = $_
    Write-Host ("`nSMOKE TEST FAILED: " + $_.Exception.Message) -ForegroundColor Red
    if (Test-Path $logFile) {
        Write-Host "--- app log (tail) ---" -ForegroundColor DarkYellow
        Get-Content $logFile | Select-Object -Last 25 | ForEach-Object { Write-Host $_ }
    }
}
finally {
    if ($app -and -not $app.HasExited) {
        try { Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue } catch { }
    }
    if ($app2 -and -not $app2.HasExited) {
        try { Stop-Process -Id $app2.Id -Force -ErrorAction SilentlyContinue } catch { }
    }
    Start-Sleep -Milliseconds 400
    try { Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue } catch { }
}
if ($failed) { exit 1 }
