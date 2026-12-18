(function () {
  'use strict';
  if (window.__ptpAndroidInstalled) { return; }
  window.__ptpAndroidInstalled = true;

  var STYLE_ID = 'ptp-android-style';

  function setImportant(el, name, value) {
    try { el.style.setProperty(name, value, 'important'); } catch (err) { }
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

  function installStyle() {
    if (document.getElementById(STYLE_ID)) { return; }
    var style = document.createElement('style');
    style.id = STYLE_ID;
    style.textContent =
      'html,body{margin:0!important;padding:0!important;width:100%!important;height:100%!important;overflow:hidden!important;background:#000!important;}' +
      '*{-webkit-user-select:none!important;user-select:none!important;-webkit-touch-callout:none!important;}' +
      '::-webkit-scrollbar{width:0!important;height:0!important;display:none!important;}' +
      'video{background:#000!important;}' +
      '.video-player__overlay .top-bar{display:none!important;}' +
      '.video-player__overlay .stream-info-card{display:none!important;}' +
      '[data-a-target="player-info-title"],[data-a-target="player-info-game-name"],[data-a-target="player-stream-info-social-panel"],[data-a-target="follow-button"],[data-a-target="gift-button"],[data-a-target="subscribe-button"]{display:none!important;}' +
      '.extensions-video-overlay-size-container,.extension-view__iframe,iframe[src*="ext-twitch.tv"],.video-player__extensions,[class*="extension-view"],[class*="extensions-"]{display:none!important;visibility:hidden!important;pointer-events:none!important;}' +
      '.disclosure-tool,[data-a-target="paid-promotion"],.consent-banner,[data-a-target="consent-banner"]{display:none!important;}' +
      '[data-a-target*="prime" i],[data-a-target*="crown" i],[aria-label*="Prime Gaming" i],[role="tooltip"]{display:none!important;}' +
      '.player-controls,[data-a-target="player-controls"]{background:transparent!important;background-image:none!important;box-shadow:none!important;}' +
      '[data-a-target="ax-overlay"],.video-player__overlay > div:has([data-a-target="ax-overlay"]){display:none!important;pointer-events:none!important;}' +
      '[data-a-target="player-controls"] [data-a-target="player-fullscreen-button"],' +
      '[data-a-target="player-controls"] [data-a-target="player-clip-button"],' +
      '[data-a-target="player-controls"] [data-a-target="player-theatre-mode-button"],' +
      '[data-a-target="player-controls"] [data-a-target="player-mini-player-button"],' +
      '[data-a-target="player-controls"] button[aria-label="Watch on Twitch"],' +
      '[data-a-target="player-controls"] button[aria-label*="Clip" i],' +
      '[data-a-target="player-controls"] button[aria-label*="Fullscreen" i],' +
      '[data-a-target="player-controls"] button[aria-label*="Theatre" i],' +
      '[data-a-target="player-controls"] button[aria-label*="Theater" i],' +
      '[data-a-target="player-controls"] button[aria-label*="Picture-in-Picture" i],' +
      '[data-a-target="player-controls"] button[aria-label*="Mini Player" i]{display:none!important;pointer-events:none!important;}';
    (document.head || document.documentElement).appendChild(style);
  }

  function disableExtensions() {
    try {
      hideAll('iframe[src*="ext-twitch.tv"], .extension-view__iframe, iframe[src*="ads.twitch.tv"], iframe[src*="imasdk.googleapis.com"], iframe[src*="amazon-adsystem"], .extensions-video-overlay-size-container, .video-player__extensions, .disclosure-tool, .consent-banner, [data-a-target="consent-banner"], [data-a-target="paid-promotion"]');

      var frames = document.querySelectorAll('iframe[src*="ext-twitch.tv"], .extension-view__iframe');
      for (var i = 0; i < frames.length; i++) {
        var frame = frames[i];
        if (frame && frame.parentNode) { frame.parentNode.removeChild(frame); }
      }

      var buttons = document.querySelectorAll('button, [role="button"]');
      for (var j = 0; j < buttons.length; j++) {
        var b = buttons[j];
        var label = ((b.getAttribute && (b.getAttribute('aria-label') || b.getAttribute('title'))) || '') + ' ' + (b.innerText || '');
        if (/includes paid promotion|prime gaming|prime benefits|claim prime/i.test(label)) {
          setImportant(b, 'display', 'none');
          setImportant(b, 'pointer-events', 'none');
        }
      }

      var ax = document.querySelectorAll('[data-a-target="ax-overlay"]');
      for (var a = 0; a < ax.length; a++) {
        var wrap = ax[a].parentElement;
        if (wrap) {
          setImportant(wrap, 'display', 'none');
          setImportant(wrap, 'pointer-events', 'none');
        }
      }

      var controlRoots = document.querySelectorAll('[data-a-target="player-controls"], .player-controls');
      for (var c = 0; c < controlRoots.length; c++) {
        var ctrls = controlRoots[c].querySelectorAll('button, a, [role="button"]');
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

  function tryAutoPlay() {
    if (window.__ptpPlayStarted) { return; }
    try {
      var v = document.querySelector('video');
      if (!v) { return; }
      try { if (v.muted) { v.muted = false; } } catch (e) { }
      if (!v.paused || v.currentTime > 0.2) {
        window.__ptpPlayStarted = true;
        return;
      }
      var p = v.play();
      if (p && p.catch) { p.catch(function () { }); }
    } catch (err) { }
  }

  function loop() {
    try {
      if (!document.getElementById(STYLE_ID)) { installStyle(); }
      disableExtensions();
      if (!window.__ptpPlayStarted) { tryAutoPlay(); }
    } catch (err) { }
  }

  try { document.addEventListener('contextmenu', function (e) { e.preventDefault(); }, true); } catch (err) { }

  var tries = 0;
  var warm = setInterval(function () {
    loop();
    tries++;
    if (tries > 20 || window.__ptpPlayStarted) { clearInterval(warm); }
  }, 600);

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', loop);
  } else {
    loop();
  }
  setInterval(loop, 900);
})();
