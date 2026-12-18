using System;
using System.Net;

namespace TwitchBorderless
{
    internal static class PageAssets
    {
        public const string HelpText =
            "Primetime Twitch Player - keyboard shortcuts\r\n\r\n" +
            "F11        Toggle fullscreen\r\n" +
            "F8          Toggle always on top\r\n" +
            "F9          Show/hide following sidebar\r\n" +
            "F10        Refresh followed channels\r\n" +
            "F7          Show/hide chat window\r\n" +
            "F5          Reload\r\n" +
            "Ctrl+K    Change channel\r\n" +
            "Ctrl+L    Log in to Twitch\r\n" +
            "Ctrl+B    Back to player\r\n" +
            "Ctrl+M    Minimize\r\n" +
            "Ctrl+Q    Exit\r\n" +
            "F1          This help\r\n\r\n" +
            "Mouse / typing\r\n" +
            "Double-click the video to toggle fullscreen.\r\n" +
            "Hold the left mouse button on the video and drag to move the window.\r\n" +
            "Hover near the top-right corner for the following, chat, minimize and close buttons.\r\n" +
            "Type anywhere in the player to open the chat type box; press Enter to send and Esc to close.\r\n" +
            "Drag the thin strip at the top edge to move the window from anywhere.\r\n" +
            "Drag any window edge or corner to resize it.\r\n" +
            "Right-click for the menu (Shift+right-click keeps the page's own menu).\r\n" +
            "The separate chat window shows chat messages, has its own type box at the bottom, and snaps back beside the video if dragged.\r\n" +
            "Hiding the chat (F7 or the chat toggle button) keeps it connected in the background so it reopens instantly.\r\n" +
            "Toggling chat or Following does not steal keyboard focus from the video; you can type immediately.\r\n\r\n" +
            "Clicking the video no longer pauses it; use the player's pause button in the bottom controls.\r\n" +
            "Use the following toggle button at the top right (or F9) to show or hide the Following sidebar.\r\n" +
            "The sidebar lists channels you follow after you log in to Twitch. Twitch login is kept in a private profile on this PC.\r\n" +
            "The app never stores your password.";

        public const string InjectedScript = @"
(function () {
  'use strict';
  if (window.__twitchBorderlessInstalled) { return; }
  window.__twitchBorderlessInstalled = true;

  var ZONE_ID = 'twitch-borderless-drag-zone';
  var STYLE_ID = 'twitch-borderless-style';
  var CONTROLS_ID = 'twitch-borderless-controls';
  var TOGGLES_ID = 'twitch-borderless-toggles';
  var RESIZE_ID = 'twitch-borderless-resize';

  var controlsHideTimer = null;

  function post(message) {
    try { window.chrome.webview.postMessage('tb:' + message); } catch (err) { }
  }

  // Screen position of a pointer event in physical pixels, so the native window move starts
  // from the exact mouse-down point even when the display is scaled (for example 125%).
  function dragScreenPoint(e) {
    var dpr = window.devicePixelRatio || 1;
    return Math.round((e.screenX || 0) * dpr) + ',' + Math.round((e.screenY || 0) * dpr);
  }

  function isEditable(target) {
    try {
      if (!target || !target.tagName) { return false; }
      var tag = target.tagName.toUpperCase();
      return tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || target.isContentEditable === true;
    } catch (err) { return false; }
  }

  function installStyle() {
    if (document.getElementById(STYLE_ID)) { return; }
    var style = document.createElement('style');
    style.id = STYLE_ID;
    style.textContent =
      '#' + ZONE_ID + '{position:fixed!important;top:0!important;left:0!important;right:0!important;width:100%!important;height:14px!important;margin:0!important;padding:0!important;border:0!important;background:transparent!important;z-index:2147483646!important;cursor:move!important;touch-action:none!important;user-select:none!important;-webkit-user-select:none!important;display:block!important;visibility:visible!important;opacity:1!important;pointer-events:auto!important;box-sizing:border-box!important;}' +
      '#' + ZONE_ID + '::after{content:\'\';position:absolute;left:50%;top:4px;width:46px;height:4px;margin-left:-23px;border-radius:999px;background:rgba(255,255,255,0.82);box-shadow:0 1px 4px rgba(0,0,0,0.6);opacity:0;transition:opacity 120ms ease;pointer-events:none;}' +
      '#' + ZONE_ID + ':hover::after{opacity:1;}' +
      '#' + CONTROLS_ID + '{position:fixed!important;top:8px!important;right:10px!important;z-index:2147483647!important;display:flex!important;gap:4px!important;align-items:center!important;opacity:0!important;visibility:visible!important;pointer-events:none!important;transition:opacity 200ms ease!important;}' +
      '#' + CONTROLS_ID + '.tb-visible{opacity:1!important;pointer-events:auto!important;}' +
      '#' + CONTROLS_ID + ' button{appearance:none!important;-webkit-appearance:none!important;box-sizing:border-box!important;width:30px!important;height:26px!important;min-width:0!important;min-height:0!important;display:inline-flex!important;align-items:center!important;justify-content:center!important;border-radius:7px!important;background:#000000!important;border:1px solid rgba(255,255,255,0.24)!important;color:#f3f3f7!important;cursor:pointer!important;padding:0!important;margin:0!important;line-height:0!important;font:inherit!important;box-shadow:0 2px 8px rgba(0,0,0,0.35)!important;text-shadow:none!important;transition:background 120ms ease,color 120ms ease!important;}' +
      '#' + CONTROLS_ID + ' button:hover{background:#000000!important;border-color:rgba(255,255,255,0.42)!important;color:#ffffff!important;}' +
      '#' + CONTROLS_ID + ' button[data-tb-action=""exit""]:hover{background:rgba(180,45,60,0.95)!important;border-color:rgba(180,45,60,0.95)!important;}' +
      '#' + CONTROLS_ID + ' svg{width:12px!important;height:12px!important;display:block!important;pointer-events:none!important;}' +
      '#' + TOGGLES_ID + '{position:fixed!important;top:42px!important;right:10px!important;z-index:2147483647!important;display:flex!important;flex-direction:column!important;gap:6px!important;align-items:flex-end!important;opacity:0!important;visibility:visible!important;pointer-events:none!important;transition:opacity 200ms ease!important;}' +
      '#' + TOGGLES_ID + '.tb-visible{opacity:1!important;pointer-events:auto!important;}' +
      '#' + CONTROLS_ID + '.tb-pinned,#' + TOGGLES_ID + '.tb-pinned{opacity:1!important;pointer-events:auto!important;}' +
      '#' + TOGGLES_ID + ' button{position:relative!important;appearance:none!important;-webkit-appearance:none!important;box-sizing:border-box!important;width:28px!important;height:126px!important;min-width:0!important;min-height:0!important;display:block!important;border-radius:9px!important;background:#000000!important;border:1px solid rgba(255,255,255,0.24)!important;color:#d4d4de!important;cursor:pointer!important;padding:0!important;margin:0!important;line-height:1!important;font:inherit!important;box-shadow:0 2px 8px rgba(0,0,0,0.35)!important;text-shadow:none!important;transition:background 120ms ease,border-color 120ms ease,color 120ms ease!important;}' +
      '#' + TOGGLES_ID + ' button[data-tb-action=""toggle-chat""]{height:104px!important;}' +
      '#' + TOGGLES_ID + ' button:hover{background:#000000!important;border-color:rgba(255,255,255,0.42)!important;color:#ffffff!important;}' +
      '#' + TOGGLES_ID + ' button.tb-open{background:#000000!important;border-color:rgba(255,255,255,0.46)!important;color:#ffffff!important;}' +
      '#' + TOGGLES_ID + ' svg.tb-chevron{position:absolute!important;top:9px!important;left:50%!important;width:12px!important;height:12px!important;margin-left:-6px!important;display:block!important;transition:transform 160ms ease!important;pointer-events:none!important;}' +
      '#' + TOGGLES_ID + ' button.tb-open svg.tb-chevron{transform:rotate(180deg)!important;}' +
      '#' + TOGGLES_ID + ' .tb-label{position:absolute!important;top:26px!important;bottom:8px!important;left:0!important;right:0!important;display:flex!important;align-items:center!important;justify-content:center!important;writing-mode:vertical-rl!important;font:700 10px/1 sans-serif!important;letter-spacing:0.4px!important;text-transform:uppercase!important;pointer-events:none!important;}' +
      '.video-player__overlay .top-bar{display:none!important;}' +
      '.video-player__overlay .stream-info-card{display:none!important;}' +
      '[data-a-target=""player-info-title""],[data-a-target=""player-info-game-name""],[data-a-target=""player-stream-info-social-panel""],[data-a-target=""follow-button""],[data-a-target=""gift-button""],[data-a-target=""subscribe-button""]{display:none!important;}' +
      '.extensions-video-overlay-size-container,.extension-view__iframe,iframe[src*=""ext-twitch.tv""],.video-player__extensions,[class*=""extension-view""],[class*=""extensions-""]{display:none!important;visibility:hidden!important;pointer-events:none!important;}' +
      '.disclosure-tool,[data-a-target=""paid-promotion""],.consent-banner,[data-a-target=""consent-banner""]{display:none!important;}' +
      '[data-a-target*=""prime"" i],[data-a-target*=""crown"" i],[aria-label*=""Prime Gaming"" i],[role=""tooltip""]{display:none!important;}' +
      // Clean player bottom area: remove Twitch's fading gradient/bar behind the controls and
      // the ad/promo overlay (the bottom-left Music Kit card, ax-overlay). Keep only the
      // play/pause, mute/volume and settings controls; hide Clip, fullscreen, Twitch logo, etc.
      '.player-controls,[data-a-target=""player-controls""]{background:transparent!important;background-image:none!important;box-shadow:none!important;}' +
      '[data-a-target=""ax-overlay""],.video-player__overlay > div:has([data-a-target=""ax-overlay""]){display:none!important;pointer-events:none!important;}' +
      '[data-a-target=""player-controls""] [data-a-target=""player-fullscreen-button""],' +
      '[data-a-target=""player-controls""] [data-a-target=""player-clip-button""],' +
      '[data-a-target=""player-controls""] [data-a-target=""player-theatre-mode-button""],' +
      '[data-a-target=""player-controls""] [data-a-target=""player-mini-player-button""],' +
      '[data-a-target=""player-controls""] button[aria-label=""Watch on Twitch""],' +
      '[data-a-target=""player-controls""] button[aria-label*=""Clip"" i],' +
      '[data-a-target=""player-controls""] button[aria-label*=""Fullscreen"" i],' +
      '[data-a-target=""player-controls""] button[aria-label*=""Theatre"" i],' +
      '[data-a-target=""player-controls""] button[aria-label*=""Theater"" i],' +
      '[data-a-target=""player-controls""] button[aria-label*=""Picture-in-Picture"" i],' +
      '[data-a-target=""player-controls""] button[aria-label*=""Mini Player"" i]{display:none!important;pointer-events:none!important;}' +
      '.tb-forcing-quality [data-a-target=""player-settings-menu""]{opacity:0!important;pointer-events:none!important;}';
    (document.head || document.documentElement).appendChild(style);
  }

  function setImportant(el, name, value) {
    try { el.style.setProperty(name, value, 'important'); } catch (err) { }
  }

  function installZone() {
    var root = document.documentElement;
    if (!root) { return null; }
    var zone = document.getElementById(ZONE_ID);
    if (zone) { return zone; }

    zone = document.createElement('div');
    zone.id = ZONE_ID;
    zone.setAttribute('aria-hidden', 'true');
    setImportant(zone, 'position', 'fixed');
    setImportant(zone, 'top', '0');
    setImportant(zone, 'left', '0');
    setImportant(zone, 'right', '0');
    setImportant(zone, 'width', '100%');
    setImportant(zone, 'height', '14px');
    setImportant(zone, 'margin', '0');
    setImportant(zone, 'padding', '0');
    setImportant(zone, 'border', '0');
    setImportant(zone, 'background', 'transparent');
    setImportant(zone, 'z-index', '2147483646');
    setImportant(zone, 'cursor', 'move');
    setImportant(zone, 'touch-action', 'none');
    setImportant(zone, 'user-select', 'none');
    setImportant(zone, '-webkit-user-select', 'none');
    setImportant(zone, 'display', 'block');
    setImportant(zone, 'visibility', 'visible');
    setImportant(zone, 'opacity', '1');
    setImportant(zone, 'pointer-events', 'auto');
    setImportant(zone, 'box-sizing', 'border-box');

    var pointerId = null;

    zone.addEventListener('pointerdown', function (e) {
      if (pointerId !== null) { return; }
      if (e.pointerType === 'mouse' && (e.buttons & 1) === 0) { return; }
      if (e.button !== undefined && e.button !== 0) { return; }
      e.preventDefault();
      e.stopPropagation();
      pointerId = e.pointerId;
      try { zone.setPointerCapture(e.pointerId); } catch (err) { }
      post('drag-start:' + dragScreenPoint(e));
    }, true);

    function endDrag(e) {
      if (pointerId === null) { return; }
      var id = pointerId;
      pointerId = null;
      try {
        if (zone.hasPointerCapture && zone.hasPointerCapture(id)) { zone.releasePointerCapture(id); }
      } catch (err) { }
      post('drag-end');
    }

    zone.addEventListener('pointerup', endDrag, true);
    zone.addEventListener('pointercancel', endDrag, true);
    zone.addEventListener('lostpointercapture', endDrag, true);

    zone.addEventListener('dblclick', function (e) {
      e.preventDefault();
      e.stopPropagation();
      post('toggle-fullscreen');
    }, true);

    root.appendChild(zone);
    return zone;
  }

  function makeControlButton(action, label, iconHtml) {
    var btn = document.createElement('button');
    btn.type = 'button';
    btn.setAttribute('data-tb-action', action);
    btn.setAttribute('aria-label', label);
    btn.setAttribute('title', label);
    btn.innerHTML = iconHtml;
    function stop(e) { e.stopPropagation(); }
    btn.addEventListener('pointerdown', stop, true);
    btn.addEventListener('mousedown', stop, true);
    btn.addEventListener('dblclick', stop, true);
    btn.addEventListener('click', function (e) {
      e.preventDefault();
      e.stopPropagation();
      e.stopImmediatePropagation();
      post(action);
    }, true);
    return btn;
  }

  function installControls() {
    var root = document.documentElement;
    if (!root) { return null; }
    var box = document.getElementById(CONTROLS_ID);
    if (box) { return box; }

    box = document.createElement('div');
    box.id = CONTROLS_ID;
    box.setAttribute('data-tb-chrome', '1');
    setImportant(box, 'position', 'fixed');
    setImportant(box, 'top', '8px');
    setImportant(box, 'right', '10px');
    setImportant(box, 'z-index', '2147483647');
    setImportant(box, 'display', 'flex');
    setImportant(box, 'gap', '4px');
    setImportant(box, 'align-items', 'center');

    box.appendChild(makeControlButton('minimize', 'Minimize',
      '<svg viewBox=""0 0 12 12"" aria-hidden=""true""><path d=""M2 6h8"" fill=""none"" stroke=""currentColor"" stroke-width=""1.4"" stroke-linecap=""round""/></svg>'));
    box.appendChild(makeControlButton('exit', 'Close',
      '<svg viewBox=""0 0 12 12"" aria-hidden=""true""><path d=""M2.5 2.5l7 7M9.5 2.5l-7 7"" fill=""none"" stroke=""currentColor"" stroke-width=""1.4"" stroke-linecap=""round""/></svg>'));
    root.appendChild(box);
    return box;
  }

  function makeToggleButton(action, kind, labelText, ariaLabel) {
    var btn = document.createElement('button');
    btn.type = 'button';
    btn.setAttribute('data-tb-action', action);
    btn.setAttribute('data-tb-toggle', kind);
    btn.setAttribute('aria-label', ariaLabel);
    btn.setAttribute('title', ariaLabel);
    btn.setAttribute('aria-pressed', 'false');
    btn.innerHTML = '<svg class=""tb-chevron"" viewBox=""0 0 12 12"" aria-hidden=""true""><path d=""M4.2 2.2 8 6l-3.8 3.8"" fill=""none"" stroke=""currentColor"" stroke-width=""1.5"" stroke-linecap=""round"" stroke-linejoin=""round""/></svg><span class=""tb-label"">' + labelText + '</span>';
    function stop(e) { e.stopPropagation(); }
    btn.addEventListener('pointerdown', stop, true);
    btn.addEventListener('mousedown', stop, true);
    btn.addEventListener('dblclick', stop, true);
    btn.addEventListener('click', function (e) {
      e.preventDefault();
      e.stopPropagation();
      e.stopImmediatePropagation();
      post(action);
    }, true);
    return btn;
  }

  function installToggles() {
    var root = document.documentElement;
    if (!root) { return null; }
    var box = document.getElementById(TOGGLES_ID);
    if (box) { return box; }
    box = document.createElement('div');
    box.id = TOGGLES_ID;
    box.setAttribute('data-tb-chrome', '1');
    box.appendChild(makeToggleButton('toggle-chat', 'chat', 'CHAT', 'Show/hide chat window (F7)'));
    box.appendChild(makeToggleButton('toggle-sidebar', 'sidebar', 'FOLLOWING', 'Show/hide following channels (F9)'));
    root.appendChild(box);
    return box;
  }

  function setToggleState(kind, open) {
    var box = document.getElementById(TOGGLES_ID);
    if (!box) { return; }
    var btn = box.querySelector('button[data-tb-toggle=""' + kind + '""]');
    if (!btn) { return; }
    if (open) { btn.classList.add('tb-open'); }
    else { btn.classList.remove('tb-open'); }
    btn.setAttribute('aria-pressed', open ? 'true' : 'false');
  }
  window.__tbSetToggleState = setToggleState;

  var chromePinned = false;
  var pointerInHotspot = false;

  function setChromeVisible(visible) {
    var ids = [CONTROLS_ID, TOGGLES_ID];
    for (var i = 0; i < ids.length; i++) {
      var el = document.getElementById(ids[i]);
      if (!el) { continue; }
      if (visible) { el.classList.add('tb-visible'); }
      else { el.classList.remove('tb-visible'); }
    }
  }

  function setChromePinned(pinned) {
    chromePinned = !!pinned;
    var ids = [CONTROLS_ID, TOGGLES_ID];
    for (var i = 0; i < ids.length; i++) {
      var el = document.getElementById(ids[i]);
      if (!el) { continue; }
      if (chromePinned) { el.classList.add('tb-pinned'); }
      else { el.classList.remove('tb-pinned'); }
    }
    if (chromePinned) {
      revealControls();
    } else if (!pointerInHotspot) {
      scheduleControlsHide();
    }
  }
  window.__tbSetChromePinned = setChromePinned;

  function revealControls() {
    if (controlsHideTimer) {
      clearTimeout(controlsHideTimer);
      controlsHideTimer = null;
    }
    ensureChromeParent();
    setChromeVisible(true);
  }

  function scheduleControlsHide() {
    if (controlsHideTimer) {
      clearTimeout(controlsHideTimer);
    }
    controlsHideTimer = setTimeout(function () {
      controlsHideTimer = null;
      setChromeVisible(false);
    }, 700);
  }

  function inControlsHotspot(e) {
    var w = window.innerWidth || document.documentElement.clientWidth || 0;
    if (e.clientX >= w - 190 && e.clientY <= 72) { return true; }
    if (e.clientX >= w - 72 && e.clientY <= 320) { return true; }
    return false;
  }

  function isInteractiveTarget(target) {
    if (!target || !target.closest) { return false; }
    if (target.closest('button, a, input, select, textarea, [role=""button""], [role=""slider""], [role=""menuitem""], [role=""menu""], [role=""dialog""], [contenteditable=""true""], [data-a-target=""player-controls""], .extensions-popover, #' + CONTROLS_ID + ', #' + TOGGLES_ID + ', #' + ZONE_ID)) {
      return true;
    }
    return false;
  }

  function isPlayerSurface(target) {
    return !!(target && target.closest && target.closest('.video-player, [data-a-target=""video-player""], [data-test-selector=""video-player__video-container""], [data-a-target=""video-ref""]'));
  }

  // Twitch player extensions and their overlays are disabled (the player URL also sets
  // enableExtensions=false). These guards remove any extension frame/popup that still appears
  // and keep the overlay from swallowing mouse events meant for the window controls.
  function disableExtensions() {
    try {
      var frames = document.querySelectorAll('iframe[src*=""ext-twitch.tv""], .extension-view__iframe');
      for (var i = 0; i < frames.length; i++) {
        var frame = frames[i];
        if (frame && frame.parentNode) {
          frame.parentNode.removeChild(frame);
        }
      }
      hideAll('.extensions-video-overlay-size-container, .video-player__extensions, .disclosure-tool, .consent-banner, [data-a-target=""consent-banner""], [data-a-target=""paid-promotion""]');
      var buttons = document.querySelectorAll('button, [role=""button""]');
      for (var j = 0; j < buttons.length; j++) {
        var b = buttons[j];
        var label = ((b.getAttribute && (b.getAttribute('aria-label') || b.getAttribute('title'))) || '') + ' ' + (b.innerText || '');
        if (/includes paid promotion|prime gaming|prime benefits|claim prime/i.test(label)) {
          setImportant(b, 'display', 'none');
          setImportant(b, 'pointer-events', 'none');
        }
      }
      // Remove Twitch's ad/promo card overlay (the bottom-left Music Kit card lives inside the
      // same wrapper as the ax-overlay element) and any ad iframe/container.
      var ax = document.querySelectorAll('[data-a-target=""ax-overlay""]');
      for (var a = 0; a < ax.length; a++) {
        var wrap = ax[a].parentElement;
        if (wrap) {
          setImportant(wrap, 'display', 'none');
          setImportant(wrap, 'pointer-events', 'none');
        }
      }
      hideAll('iframe[src*=""ads.twitch.tv""], iframe[src*=""imasdk.googleapis.com""], iframe[src*=""amazon-adsystem""]');
      // Keep only play/pause, mute/volume and settings in the bottom control bar. This also
      // catches Clip / fullscreen / theatre / watch-on-Twitch buttons with changing class names.
      var controlRoots = document.querySelectorAll('[data-a-target=""player-controls""], .player-controls');
      for (var c = 0; c < controlRoots.length; c++) {
        var ctrls = controlRoots[c].querySelectorAll('button, a, [role=""button""]');
        for (var k = 0; k < ctrls.length; k++) {
          var el = ctrls[k];
          var dat = (el.getAttribute('data-a-target') || '').toLowerCase();
          var aria = ((el.getAttribute('aria-label') || el.getAttribute('title') || '') + ' ' + (el.innerText || '')).trim();
          var keep = dat === 'player-play-pause-button' || dat === 'player-mute-unmute-button' || dat === 'player-settings-button';
          if (!keep && (/clip|watch on twitch|fullscreen|theatre|theater|picture.in.picture|mini player|watch later|share/i.test(aria)
              || /clip|fullscreen|theatre|theater|mini-player|watch-on-twitch/i.test(dat))) {
            setImportant(el, 'display', 'none');
            setImportant(el, 'pointer-events', 'none');
          }
        }
      }
    } catch (err) { }
  }

  function hideAll(selector) {
    try {
      var els = document.querySelectorAll(selector);
      for (var i = 0; i < els.length; i++) {
        setImportant(els[i], 'display', 'none');
        setImportant(els[i], 'pointer-events', 'none');
      }
    } catch (err) { }
  }

  // When Twitch enters HTML fullscreen (for example via the player's own fullscreen button),
  // only the fullscreen element's subtree is rendered. Move the injected controls/toggles into
  // that element so they stay visible and clickable, and move them back afterwards.
  function ensureChromeParent() {
    try {
      var target = document.fullscreenElement || document.documentElement;
      if (!target) { return; }
      if (target.tagName === 'VIDEO' || target.tagName === 'IFRAME') {
        target = document.documentElement;
      }
      var ids = [ZONE_ID, CONTROLS_ID, TOGGLES_ID, RESIZE_ID];
      for (var i = 0; i < ids.length; i++) {
        var el = document.getElementById(ids[i]);
        if (el && el.parentNode !== target) {
          target.appendChild(el);
        }
      }
    } catch (err) { }
  }

  // The video fills the entire rounded window (no dark grip margin). These invisible edge and
  // corner zones start the native resize loop from the page so the window stays resizable.
  function installResizeZones() {
    var root = document.documentElement;
    if (!root || document.getElementById(RESIZE_ID)) { return; }
    var container = document.createElement('div');
    container.id = RESIZE_ID;
    container.style.cssText = 'position:fixed!important;top:0!important;left:0!important;right:0!important;bottom:0!important;margin:0!important;padding:0!important;border:0!important;background:transparent!important;z-index:2147483646!important;pointer-events:none!important;overflow:hidden!important;';
    var defs = [
      ['n', 'top:0;left:0;right:0;height:6px;cursor:ns-resize;'],
      ['s', 'bottom:0;left:0;right:0;height:6px;cursor:ns-resize;'],
      ['w', 'left:0;top:0;bottom:0;width:6px;cursor:ew-resize;'],
      ['e', 'right:0;top:0;bottom:0;width:6px;cursor:ew-resize;'],
      ['nw', 'left:0;top:0;width:12px;height:12px;cursor:nwse-resize;'],
      ['ne', 'right:0;top:0;width:12px;height:12px;cursor:nesw-resize;'],
      ['sw', 'left:0;bottom:0;width:12px;height:12px;cursor:nesw-resize;'],
      ['se', 'right:0;bottom:0;width:12px;height:12px;cursor:nwse-resize;']
    ];
    for (var i = 0; i < defs.length; i++) {
      var zone = document.createElement('div');
      zone.setAttribute('data-tb-resize', defs[i][0]);
      zone.style.cssText = 'position:absolute!important;' + defs[i][1] + 'margin:0!important;padding:0!important;border:0!important;background:transparent!important;pointer-events:auto!important;touch-action:none!important;user-select:none!important;-webkit-user-select:none!important;';
      (function (dir) {
        zone.addEventListener('pointerdown', function (e) {
          if (e.button !== 0) { return; }
          if (e.pointerType === 'mouse' && (e.buttons & 1) === 0) { return; }
          e.preventDefault();
          e.stopPropagation();
          e.stopImmediatePropagation();
          post('resize-start:' + dir);
        }, true);
      })(defs[i][0]);
      container.appendChild(zone);
    }
    root.appendChild(container);
  }
  window.__tbSetResizeEnabled = function (enabled) {
    try {
      var el = document.getElementById(RESIZE_ID);
      if (el) { el.style.setProperty('display', enabled ? 'block' : 'none', 'important'); }
    } catch (err) { }
  };
  try {
    document.addEventListener('fullscreenchange', ensureChromeParent, true);
    document.addEventListener('webkitfullscreenchange', ensureChromeParent, true);
  } catch (err) { }

  // Reveal the auto-hiding window buttons when the pointer is near the top-right corner.
  window.addEventListener('pointermove', function (e) {
    try {
      var box = document.getElementById(CONTROLS_ID);
      if (!box) { return; }
      pointerInHotspot = inControlsHotspot(e);
      if (pointerInHotspot) {
        revealControls();
      } else if ((box.classList.contains('tb-visible') || chromePinned) && !controlsHideTimer) {
        scheduleControlsHide();
      }
    } catch (err) { }
  }, true);

  // Hold left mouse on the video and drag to move the window. The native host starts tracking
  // the mouse immediately on button-down (anchored at the exact press point), so even quick
  // flicks move the window reliably; the host ignores tiny movements so plain clicks still work.
  window.addEventListener('pointerdown', function (e) {
    try {
      if (e.button !== 0) { return; }
      if (e.pointerType === 'mouse' && (e.buttons & 1) === 0) { return; }
      if (!isPlayerSurface(e.target) || isInteractiveTarget(e.target)) { return; }
      post('drag-start:' + dragScreenPoint(e));
    } catch (err) { }
  }, true);

  window.addEventListener('pointerup', function (e) {
    try {
      if (e.button !== 0) { return; }
      post('drag-end');
    } catch (err) { }
  }, true);

  // Double-click on the video toggles fullscreen. Interactive controls and popups are excluded.
  window.addEventListener('dblclick', function (e) {
    try {
      var t = e.target;
      if (!t || !t.closest) { return; }
      if (!isPlayerSurface(t) || isInteractiveTarget(t)) { return; }
      e.preventDefault();
      e.stopPropagation();
      e.stopImmediatePropagation();
      post('toggle-fullscreen');
    } catch (err) { }
  }, true);

  window.addEventListener('contextmenu', function (e) {
    if (isEditable(e.target)) { return; }
    if (e.shiftKey) { return; }
    e.preventDefault();
    e.stopPropagation();
    post('menu');
  }, true);

  window.addEventListener('keydown', function (e) {
    if (e.defaultPrevented || e.isComposing) { return; }
    var key = e.key || '';
    var ctrl = e.ctrlKey || e.metaKey;
    var alt = e.altKey;
    var editable = isEditable(e.target);
    var command = null;
    var altGr = false;
    try { altGr = !!(e.getModifierState && e.getModifierState('AltGraph')); } catch (err) { }

    // Typing any printable character routes it into the chat input box (opening the chat
    // window when hidden) instead of triggering Twitch's single-key player shortcuts.
    if (((!ctrl && !alt) || altGr) && !editable && key.length === 1) {
      e.preventDefault();
      e.stopPropagation();
      e.stopImmediatePropagation();
      post('type:' + key);
      return;
    }

    if (!ctrl && !alt) {
      if (key === 'F11') { command = 'toggle-fullscreen'; }
      else if (key === 'F8') { command = 'toggle-topmost'; }
      else if (key === 'F9') { command = 'toggle-sidebar'; }
      else if (key === 'F10') { command = 'refresh-follows'; }
      else if (key === 'F7') { command = 'toggle-chat'; }
      else if (key === 'F1') { command = 'help'; }
      else if (key === 'F5') { command = 'reload'; }
      else if (key === 'Escape') { post('escape'); return; }
    } else if (ctrl && !alt && !editable) {
      var lower = key.length === 1 ? key.toLowerCase() : '';
      if (lower === 'k') { command = 'channel'; }
      else if (lower === 'l') { command = 'login'; }
      else if (lower === 'b') { command = 'player'; }
      else if (lower === 'm') { command = 'minimize'; }
      else if (lower === 'q') { command = 'exit'; }
    }

    if (command) {
      e.preventDefault();
      e.stopPropagation();
      if (e.repeat) { return; }
      post(command);
    }
  }, true);

  // Always use Source quality. The embedded player ignores the URL quality parameter, so once
  // the player is ready we open Settings -> Quality and select the option containing (Source),
  // keeping the menu invisible while this runs.
  var qualityPhase = 0;
  var qualityAttempts = 0;
  function closeQualityMenu(settings) {
    try {
      var menu = document.querySelector('[data-a-target=""player-settings-menu""]');
      if (menu && menu.getBoundingClientRect().width > 0) {
        var close = menu.querySelector('button[aria-label=""Close""]') || settings;
        if (close) { close.click(); }
      }
    } catch (err) { }
  }
  function resetQualityAttempt(settings) {
    closeQualityMenu(settings);
    try { document.documentElement.classList.remove('tb-forcing-quality'); } catch (err) { }
    qualityPhase = 0;
    qualityAttempts++;
  }
  function ensureSourceQuality() {
    try {
      if (qualityPhase !== 0 || qualityAttempts > 12) { return; }
      var settings = document.querySelector('[data-a-target=""player-settings-button""]');
      var video = document.querySelector('video');
      if (!settings || !video || video.readyState < 1) { return; }
      qualityPhase = 1;
      try { document.documentElement.classList.add('tb-forcing-quality'); } catch (err) { }
      settings.click();
      setTimeout(function () {
        if (qualityPhase !== 1) { return; }
        var q = document.querySelector('[data-a-target=""player-settings-menu-item-quality""]');
        if (!q) { resetQualityAttempt(settings); return; }
        q.click();
        qualityPhase = 2;
        setTimeout(function () {
          if (qualityPhase !== 2) { return; }
          var opts = document.querySelectorAll('[data-a-target=""player-settings-submenu-quality-option""]');
          var source = null;
          for (var i = 0; i < opts.length; i++) {
            if (/\(source\)/i.test(opts[i].innerText || opts[i].textContent || '')) { source = opts[i]; break; }
          }
          if (!source) { resetQualityAttempt(settings); return; }
          var input = source.querySelector('input');
          if (input) { input.click(); } else { source.click(); }
          setTimeout(function () {
            if (qualityPhase !== 2) { return; }
            closeQualityMenu(settings);
            try { document.documentElement.classList.remove('tb-forcing-quality'); } catch (err) { }
            qualityPhase = 3;
          }, 350);
        }, 350);
      }, 350);
    } catch (err) {
      qualityPhase = 3;
    }
  }

  function boot() {
    try {
      installStyle();
      installZone();
      installControls();
      installToggles();
      installResizeZones();
      disableExtensions();
      ensureChromeParent();
      ensureSourceQuality();
    } catch (err) { }
  }

  try {
    window.addEventListener('pageshow', boot);
  } catch (err) { }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', boot);
  } else {
    boot();
  }

  try {
    setInterval(function () {
      if (!document.documentElement) { return; }
      try {
        if (!document.getElementById(ZONE_ID) || !document.getElementById(CONTROLS_ID) || !document.getElementById(TOGGLES_ID) || !document.getElementById(RESIZE_ID) || !document.getElementById(STYLE_ID)) {
          installStyle();
          installZone();
          installControls();
          installToggles();
          installResizeZones();
        }
        disableExtensions();
        ensureChromeParent();
        ensureSourceQuality();
      } catch (err) { }
    }, 1000);
  } catch (err) { }
})();
";

        public static string BuildErrorPage(string detail)
        {
            string safeDetail = WebUtility.HtmlEncode(detail ?? string.Empty);
            return "<!doctype html>\r\n" +
                "<html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">\r\n" +
                "<title>Primetime Twitch Player</title>\r\n" +
                "<style>\r\n" +
                "html,body{height:100%;margin:0;background:#0d0d0f;color:#efeff1;font-family:'Segoe UI',system-ui,sans-serif;}\r\n" +
                "body{display:flex;align-items:center;justify-content:center;text-align:center;-webkit-user-select:none;user-select:none;}\r\n" +
                ".box{max-width:560px;padding:32px;}\r\n" +
                ".mark{width:64px;height:64px;margin:0 auto 22px;border-radius:18px;background:#9146ff;display:flex;align-items:center;justify-content:center;box-shadow:0 10px 30px rgba(145,70,255,.28);}\r\n" +
                ".mark svg{width:30px;height:30px;margin-left:4px;}\r\n" +
                "h1{font-size:26px;font-weight:600;margin:0 0 10px;letter-spacing:-.01em;}\r\n" +
                "p{font-size:14px;line-height:1.55;color:#adadb8;margin:0 0 22px;}\r\n" +
                "button{appearance:none;border:0;border-radius:9px;background:#9146ff;color:#fff;font:600 14px 'Segoe UI',sans-serif;padding:11px 22px;cursor:pointer;}\r\n" +
                "button:hover{background:#a970ff;}\r\n" +
                ".hint{margin:20px 0 0;font-size:12px;color:#6f6f78;}\r\n" +
                "code{font-family:Consolas,monospace;color:#c9c9d1;font-size:12px;word-break:break-word;}\r\n" +
                "</style></head>\r\n" +
                "<body><div class=\"box\"><div class=\"mark\"><svg viewBox=\"0 0 24 24\" fill=\"#fff\"><path d=\"M6 3.8v16.4c0 .9 1 1.5 1.8 1L20 12.9c.7-.4.7-1.4 0-1.8L7.8 2.8C7 2.3 6 2.9 6 3.8z\"/></svg></div>\r\n" +
                "<h1>Couldn't load the stream</h1>\r\n" +
                "<p>Primetime Twitch Player couldn't reach Twitch. Check your internet connection and try again.<br><code>" + safeDetail + "</code></p>\r\n" +
                "<button type=\"button\" onclick=\"try{window.chrome.webview.postMessage('tb:retry');}catch(e){location.reload();}\">Try again</button>\r\n" +
                "<p class=\"hint\">F5 retry &nbsp;&middot;&nbsp; Right-click for menu &nbsp;&middot;&nbsp; F1 shortcuts</p></div>\r\n" +
                "<script>\r\n" +
                "if (!window.__twitchBorderlessInstalled) {\r\n" +
                "  window.addEventListener('keydown', function (e) {\r\n" +
                "    if (e.key === 'F5') { e.preventDefault(); try { window.chrome.webview.postMessage('tb:retry'); } catch (err) { } }\r\n" +
                "  });\r\n" +
                "}\r\n" +
                "</script>\r\n" +
                "</body></html>";
        }
    }
}
