/*
 * PROPRIETARY & CONFIDENTIAL — Copyright (c) 2026 IM Creative, New Delhi, India.
 * IM Creative AirDroid-Style Mobile & iPhone Remote Dashboard Core Engine (v8.7.0)
 */
(function (global) {
  'use strict';

  const RTDB_URL = 'https://ultra-pc-diagnostic-studio-default-rtdb.asia-southeast1.firebasedatabase.app';

  const AIRDROID_APPS = [
    { id: 'diagnose', icon: '⚡', label: 'Full Diagnose', hi: 'फुल जांच', color: '#10b981' },
    { id: 'mirror',   icon: '📺', label: 'Screen Mirror', hi: 'स्क्रीन मिरर', color: '#2563eb' },
    { id: 'control',  icon: '🎮', label: 'Remote Control', hi: 'रिमोट कंट्रोल', color: '#6366f1' },
    { id: 'files',    icon: '📁', label: 'Files', hi: 'फाइल्स', color: '#f59e0b' },
    { id: 'photos',   icon: '🖼️', label: 'Photos', hi: 'फोटो', color: '#ec4899' },
    { id: 'videos',   icon: '🎬', label: 'Videos', hi: 'वीडियो', color: '#ef4444' },
    { id: 'music',    icon: '🎵', label: 'Music', hi: 'म्यूजिक', color: '#8b5cf6' },
    { id: 'apps',     icon: '📦', label: 'Apps', hi: 'ऐप्स', color: '#0ea5e9' },
    { id: 'contacts', icon: '👥', label: 'Contacts', hi: 'कॉन्टैक्ट्स', color: '#14b8a6' },
    { id: 'calls',    icon: '📞', label: 'Call Logs', hi: 'कॉल लॉग', color: '#22c55e' },
    { id: 'sms',      icon: '💬', label: 'Messages', hi: 'मैसेज (SMS)', color: '#3b82f6' },
    { id: 'camera',   icon: '📷', label: 'Camera', hi: 'रिमोट कैमरा', color: '#f97316' },
    { id: 'find',     icon: '📍', label: 'Find Phone', hi: 'फोन खोजें', color: '#dc2626' },
    { id: 'sensors',  icon: '🧭', label: 'Sensors', hi: 'सेंसर', color: '#06b6d4' },
    { id: 'tickets',  icon: '🎫', label: 'Support', hi: 'सपोर्ट', color: '#d97706' }
  ];

  function getRtdb() {
    try { return firebase.app().database(RTDB_URL); } catch (e) { return firebase.database(); }
  }

  function esc(s) {
    return String(s == null ? '' : s)
      .replace(/&/g, '&amp;').replace(/</g, '&lt;')
      .replace(/>/g, '&gt;').replace(/"/g, '&quot;');
  }

  function fmtBytes(b) {
    const n = Number(b || 0);
    if (n >= 1073741824) return (n / 1073741824).toFixed(2) + ' GB';
    if (n >= 1048576) return (n / 1048576).toFixed(2) + ' MB';
    if (n >= 1024) return (n / 1024).toFixed(1) + ' KB';
    return n + ' B';
  }

  function fmtDur(sec) {
    const s = Math.max(0, parseInt(sec || 0, 10));
    const m = Math.floor(s / 60), r = s % 60;
    return m + ':' + String(r).padStart(2, '0');
  }

  function isDeviceOnline(dev, pres) {
    const p = pres || {};
    const hb = Number(p.heartbeatMs || (dev && dev.clientHeartbeatMs) || 0);
    if (p.online === false) return false;
    return hb > 0 && (Date.now() - hb) <= 45000;
  }

  function createEngine(opts) {
    const state = {
      activeApp: 'diagnose',
      deviceId: '',
      device: null,
      presence: null,
      responses: {},
      mirror: null,
      lastCmd: null,
      curFilePath: '',
      includeSystemApps: false,
      appFilter: '',
      contactFilter: '',
      refs: [],
      lang: localStorage.getItem('imc_lang') || 'en'
    };

    const logFn = opts.onLog || function () {};
    const toastFn = opts.onToast || function () {};
    const getLicKey = opts.getLicenseKey || function (dev) { return (dev && dev.licenseKey) || ''; };
    const requestedBy = opts.requestedBy || 'USER';

    function clearListeners() {
      state.refs.forEach(r => { try { r.off(); } catch (e) {} });
      state.refs = [];
    }

    function attachDevice(deviceId, devObj, presObj) {
      clearListeners();
      state.deviceId = deviceId || '';
      state.device = devObj || null;
      state.presence = presObj || null;
      state.responses = {};
      state.mirror = null;
      state.lastCmd = null;
      state.curFilePath = '';
      if (!deviceId) {
        renderWorkspace();
        return;
      }
      const db = getRtdb();
      const rDev = db.ref('mobile_devices/' + deviceId);
      const rPres = db.ref('mobile_presence/' + deviceId);
      const rResp = db.ref('mobile_responses/' + deviceId);
      const rCmd = db.ref('mobile_commands/' + deviceId);
      const rMir = db.ref('mobile_mirror/' + deviceId);

      rDev.on('value', s => { state.device = s.val() || state.device; renderDeviceBanner(); if (state.activeApp === 'diagnose') renderWorkspace(); });
      rPres.on('value', s => { state.presence = s.val() || null; renderDeviceBanner(); });
      rResp.on('value', s => { state.responses = s.val() || {}; renderWorkspace(); });
      rCmd.on('value', s => {
        const v = s.val();
        if (v && (!state.lastCmd || state.lastCmd.cmdId !== v.cmdId || state.lastCmd.status !== v.status)) {
          logFn('[' + (v.status || 'CMD') + '] ' + (v.action || '') + (v.summary ? (' — ' + v.summary) : ''));
        }
        state.lastCmd = v || null;
        renderCmdStatus();
      });
      rMir.on('value', s => {
        state.mirror = s.val() || null;
        if (state.activeApp === 'mirror') renderMirrorOnly();
      });

      state.refs.push(rDev, rPres, rResp, rCmd, rMir);
      renderAppDock();
      renderDeviceBanner();
      renderWorkspace();
    }

    function sendCommand(action, params) {
      if (!state.deviceId) {
        toastFn('Pehle koi Android Mobile ya iPhone select karein.');
        return Promise.resolve(false);
      }
      const isIos = String((state.device && state.device.osPlatform) || '').toLowerCase() === 'ios';
      const iosUnsupported = ['LIST_FILES', 'DOWNLOAD_FILE', 'LIST_PHOTOS', 'LIST_VIDEOS', 'LIST_MUSIC', 'LIST_APPS', 'LAUNCH_APP', 'LIST_CONTACTS', 'LIST_CALLS', 'LIST_SMS', 'SEND_SMS', 'CAPTURE_CAMERA', 'TOGGLE_TORCH', 'REMOTE_NAV', 'SCREEN_MIRROR_START', 'SET_RINGER'];
      if (isIos && iosUnsupported.includes(action)) {
        toastFn('Apple iOS security rules ki wajah se yeh background remote action sirf Android APK me chalta hai. iPhone par Safari Companion Diagnostics & GPS/Upload use karein.');
        return Promise.resolve(false);
      }
      const licKey = getLicKey(state.device);
      if (!licKey && requestedBy !== 'ADMIN') {
        toastFn('Active License Key required.');
        return Promise.resolve(false);
      }
      const cmdId = 'MCMD-' + Date.now() + '-' + Math.random().toString(36).slice(2, 6);
      const payload = {
        cmdId: cmdId,
        action: action,
        params: params || {},
        status: 'PENDING',
        requestedBy: requestedBy,
        requestedAt: new Date().toLocaleString(),
        licenseKey: licKey || (state.device && state.device.licenseKey) || ''
      };
      logFn('[SEND] ' + action + ' -> ' + (state.device ? state.device.deviceName : state.deviceId));
      return getRtdb().ref('mobile_commands/' + state.deviceId).set(payload)
        .then(() => { toastFn('⚡ Command sent: ' + action); return true; })
        .catch(err => { toastFn('Error: ' + err.message); logFn('[ERR] ' + err.message); return false; });
    }

    function selectApp(appId) {
      state.activeApp = appId;
      renderAppDock();
      renderWorkspace();
      if (!state.deviceId) return;
      const isIos = String((state.device && state.device.osPlatform) || '').toLowerCase() === 'ios';
      if (isIos) return;
      if (appId === 'files' && !state.responses.files) sendCommand('LIST_FILES', { path: state.curFilePath || '' });
      else if (appId === 'photos' && !state.responses.photos) sendCommand('LIST_PHOTOS', { limit: 24 });
      else if (appId === 'videos' && !state.responses.videos) sendCommand('LIST_VIDEOS', { limit: 40 });
      else if (appId === 'music' && !state.responses.music) sendCommand('LIST_MUSIC', { limit: 50 });
      else if (appId === 'apps' && !state.responses.apps) sendCommand('LIST_APPS', { includeSystem: state.includeSystemApps });
      else if (appId === 'contacts' && !state.responses.contacts) sendCommand('LIST_CONTACTS', { limit: 120 });
      else if (appId === 'calls' && !state.responses.calls) sendCommand('LIST_CALLS', { limit: 60 });
      else if (appId === 'sms' && !state.responses.sms) sendCommand('LIST_SMS', { limit: 50 });
      else if (appId === 'sensors' && !state.responses.sensors) sendCommand('GET_SENSORS', {});
    }

    function renderAppDock() {
      const dock = document.getElementById('adAppDock');
      if (!dock) return;
      const hi = state.lang === 'hi';
      dock.innerHTML = AIRDROID_APPS.map(a =>
        '<button type="button" class="ad-icon-tile' + (state.activeApp === a.id ? ' active' : '') + '" data-ad-app="' + a.id + '">'
          + '<span class="ad-ico" style="background:' + a.color + '20;border-color:' + a.color + '66;">' + a.icon + '</span>'
          + '<span>' + esc(hi ? a.hi : a.label) + '</span>'
        + '</button>'
      ).join('');
      dock.querySelectorAll('[data-ad-app]').forEach(btn => {
        btn.onclick = () => selectApp(btn.getAttribute('data-ad-app'));
      });
    }

    function renderDeviceBanner() {
      const box = document.getElementById('adDeviceBanner');
      if (!box) return;
      if (!state.deviceId || !state.device) {
        box.innerHTML = '<div style="font-size:12.5px;color:var(--muted);">No mobile device selected yet.</div>';
        return;
      }
      const d = state.device;
      const p = state.presence || {};
      const online = isDeviceOnline(d, p);
      const batPct = p.batteryPct != null ? p.batteryPct : (d.battery && d.battery.levelPct != null ? d.battery.levelPct : '--');
      const tempC = p.tempC != null ? p.tempC : (d.battery && d.battery.tempC != null ? d.battery.tempC : '--');
      const netType = p.networkType || (d.network && d.network.type) || 'Unknown';
      const scr = (p.screenOn === false || d.screenOn === false) ? 'Screen OFF (BG Active)' : 'Screen ON';
      const isIos = String(d.osPlatform || '').toLowerCase() === 'ios';
      const platBadge = isIos
        ? '<span class="badge b-ios">🍎 iPhone / iOS</span>'
        : '<span class="badge b-and">🤖 Android</span>';
      box.innerHTML =
        '<div style="display:flex;align-items:center;justify-content:space-between;gap:10px;flex-wrap:wrap;">'
          + '<div>'
            + '<div style="display:flex;align-items:center;gap:7px;flex-wrap:wrap;">'
              + '<strong style="font-size:15px;">' + esc(d.deviceName || state.deviceId) + '</strong>'
              + platBadge
              + '<span class="on-pill ' + (online ? 'on-live' : 'on-off') + '">' + (online ? '● ONLINE' : '○ OFFLINE') + '</span>'
            + '</div>'
            + '<div style="font-size:11.3px;color:var(--muted);margin-top:3px;">'
              + 'ID: <code>' + esc(state.deviceId) + '</code> &bull; ' + esc(d.osName || d.osPlatform || '')
              + ' &bull; 🔋 <strong>' + esc(batPct) + '%</strong> (' + esc(tempC) + '°C)'
              + ' &bull; 📶 <strong>' + esc(netType) + '</strong> &bull; ' + esc(scr)
            + '</div>'
          + '</div>'
          + '<div style="display:flex;gap:7px;flex-wrap:wrap;">'
            + '<button type="button" class="mini-btn mb-green" id="adBtnQuickDiag">⚡ Run Full Diagnose</button>'
            + '<button type="button" class="mini-btn mb-blue" id="adBtnQuickPing">🔔 Ring / Ping</button>'
          + '</div>'
        + '</div>';
      const b1 = document.getElementById('adBtnQuickDiag');
      if (b1) b1.onclick = () => sendCommand('FULL_DIAGNOSE', {});
      const b2 = document.getElementById('adBtnQuickPing');
      if (b2) b2.onclick = () => sendCommand('SHOW_ALERT', { message: 'IM Creative Mobile Dashboard Connected!' });
    }

    function renderCmdStatus() {
      const el = document.getElementById('adCmdStatus');
      if (!el) return;
      if (!state.lastCmd) { el.textContent = 'Tunnel Ready — pick any AirDroid module below.'; return; }
      const c = state.lastCmd;
      el.textContent = '[' + (c.status || 'CMD') + '] ' + (c.action || '') + (c.summary ? (' — ' + c.summary) : '') + (c.completedAt ? (' (' + c.completedAt + ')') : '');
    }

    function renderMirrorOnly() {
      const img = document.getElementById('adMirrorImg');
      const meta = document.getElementById('adMirrorMeta');
      if (!img) return;
      if (state.mirror && state.mirror.frameB64) {
        img.src = 'data:image/jpeg;base64,' + state.mirror.frameB64;
        img.style.display = 'block';
        if (meta) meta.textContent = 'Live Frame: ' + (state.mirror.updatedAt || 'Just now') + ' (' + (state.mirror.width || '') + 'x' + (state.mirror.height || '') + ')';
      }
    }

    function triggerDownloadB64(filename, b64, mime) {
      try {
        const bin = atob(b64);
        const bytes = new Uint8Array(bin.length);
        for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
        const blob = new Blob([bytes], { type: mime || 'application/octet-stream' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url; a.download = filename || 'download.bin'; a.click();
        setTimeout(() => URL.revokeObjectURL(url), 4000);
      } catch (e) { toastFn('Download decode error: ' + e.message); }
    }

    function renderWorkspace() {
      const ws = document.getElementById('adWorkspace');
      if (!ws) return;
      if (!state.deviceId) {
        ws.innerHTML = '<div class="ad-empty">Select a connected Android Mobile or iPhone to launch the full AirDroid Remote &amp; Diagnostic Studio.</div>';
        return;
      }
      const d = state.device || {};
      const r = state.responses || {};
      const app = state.activeApp;

      if (app === 'diagnose') {
        const b = d.battery || {}, m = d.memory || {}, n = d.network || {}, c = d.cameras || {}, p = d.permissions || {};
        const permChip = (ok, lbl) => '<span class="perm-pill ' + (ok ? 'ok' : 'no') + '">' + (ok ? '✓ ' : '✗ ') + lbl + '</span>';
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>⚡ Full Mobile Health &amp; Hardware Diagnose</h3>'
          + '<button type="button" class="mini-btn mb-green" id="btnDiagNow">🔄 Re-Run Full Diagnose</button></div>'
          + '<div class="ad-stat-grid">'
            + '<div class="ad-stat"><small>Overall Health</small><strong>' + esc(d.status || 'HEALTHY') + '</strong></div>'
            + '<div class="ad-stat"><small>Battery</small><strong>' + esc(b.levelPct != null ? b.levelPct + '%' : '--') + ' (' + esc(b.health || 'OK') + ')</strong></div>'
            + '<div class="ad-stat"><small>Battery Temp / Volt</small><strong>' + esc(b.tempC != null ? b.tempC + '°C' : '--') + ' • ' + esc(b.voltageMv || '--') + ' mV</strong></div>'
            + '<div class="ad-stat"><small>RAM Memory</small><strong>' + esc(m.ramUsedPct != null ? m.ramUsedPct + '% Used' : '--') + ' (' + esc(m.totalRamGb || '--') + ' GB)</strong></div>'
            + '<div class="ad-stat"><small>Internal Storage</small><strong>' + esc(m.freeStorageGb != null ? m.freeStorageGb + ' / ' + m.totalStorageGb + ' GB Free' : '--') + '</strong></div>'
            + '<div class="ad-stat"><small>Network &amp; Ping</small><strong>' + esc(d.networkSummary || n.type || '--') + '</strong></div>'
            + '<div class="ad-stat"><small>OS &amp; Processor</small><strong>' + esc(d.osName || '--') + '</strong></div>'
            + '<div class="ad-stat"><small>Cameras &amp; Display</small><strong>Back ' + esc(c.backCount || 0) + ' • Front ' + esc(c.frontCount || 0) + ' • ' + esc(d.display || '--') + '</strong></div>'
          + '</div>'
          + '<div class="ad-sub-card"><strong>Granted Remote Permissions Matrix:</strong><div class="perm-grid">'
            + permChip(p.backgroundRunning, 'Background Service')
            + permChip(p.batteryUnrestricted, 'Unrestricted Battery')
            + permChip(p.allFiles, 'All Files Access')
            + permChip(p.media, 'Photos/Videos/Audio')
            + permChip(p.camera, 'Camera')
            + permChip(p.microphone, 'Microphone')
            + permChip(p.location, 'GPS Location')
            + permChip(p.contacts, 'Contacts')
            + permChip(p.calls, 'Call Logs')
            + permChip(p.sms, 'SMS')
            + permChip(p.mirrorReady, 'Screen Mirror')
            + permChip(p.accessibilityEnabled, 'Remote Control Nav')
          + '</div></div>'
          + '<div style="font-size:11.5px;color:var(--muted);margin-top:8px;">Last Synced: <strong>' + esc(d.lastSync || '-') + '</strong> &bull; CPU: ' + esc(d.cpu || '-') + ' &bull; Serial/Anchor: <code>' + esc(d.serialNo || '-') + '</code></div>';
        document.getElementById('btnDiagNow').onclick = () => sendCommand('FULL_DIAGNOSE', {});
        return;
      }

      if (app === 'mirror') {
        const hasF = state.mirror && state.mirror.frameB64;
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>📺 Live Screen Mirroring</h3>'
          + '<div style="display:flex;gap:6px;flex-wrap:wrap;">'
            + '<button type="button" class="mini-btn mb-green" id="btnMirStart">▶ Start Live Mirror</button>'
            + '<button type="button" class="mini-btn mb-blue" id="btnMirFrame">📸 Refresh Frame</button>'
            + '<button type="button" class="mini-btn mb-red" id="btnMirStop">⏸ Pause</button>'
          + '</div></div>'
          + '<div class="ad-sub-card" style="text-align:center;">'
            + '<div id="adMirrorMeta" style="font-size:11.5px;color:var(--muted);margin-bottom:8px;">' + (hasF ? ('Live Frame: ' + esc(state.mirror.updatedAt || '')) : 'Tap "Enable Live Screen Mirror" once inside the IMC Mobile App on Android, then click Start Live Mirror.') + '</div>'
            + '<img id="adMirrorImg" src="' + (hasF ? ('data:image/jpeg;base64,' + state.mirror.frameB64) : '') + '" style="max-width:300px;width:100%;border-radius:16px;border:2px solid var(--border);margin:0 auto;' + (hasF ? 'display:block;' : 'display:none;') + '" alt="Live Phone Screen" />'
            + (hasF ? '<div style="margin-top:10px;"><button type="button" class="mini-btn mb-soft" id="btnMirDl">⬇ Save Screenshot</button></div>' : '')
          + '</div>';
        document.getElementById('btnMirStart').onclick = () => sendCommand('SCREEN_MIRROR_START', {});
        document.getElementById('btnMirFrame').onclick = () => sendCommand('SCREEN_MIRROR_FRAME', {});
        document.getElementById('btnMirStop').onclick = () => sendCommand('SCREEN_MIRROR_STOP', {});
        const dl = document.getElementById('btnMirDl');
        if (dl) dl.onclick = () => triggerDownloadB64('phone_screen_' + Date.now() + '.jpg', state.mirror.frameB64, 'image/jpeg');
        return;
      }

      if (app === 'control') {
        const clipTxt = (r.clipboard && r.clipboard.text != null) ? r.clipboard.text : '';
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>🎮 AirDroid Remote Control &amp; Clipboard</h3></div>'
          + '<div class="ad-ctrl-grid">'
            + '<div class="ad-sub-card"><strong>Remote Navigation Buttons</strong><small style="display:block;color:var(--muted);margin-bottom:8px;">Requires optional IM Creative Remote Control Accessibility</small>'
              + '<div class="ad-btn-row">'
                + '<button type="button" class="mini-btn mb-blue" data-nav="back">◀ Back</button>'
                + '<button type="button" class="mini-btn mb-blue" data-nav="home">● Home</button>'
                + '<button type="button" class="mini-btn mb-blue" data-nav="recents">▢ Recents</button>'
                + '<button type="button" class="mini-btn mb-soft" data-nav="notifications">🔔 Notif Bar</button>'
                + '<button type="button" class="mini-btn mb-soft" data-nav="quick_settings">⚙ Quick Set</button>'
                + '<button type="button" class="mini-btn mb-red" data-nav="lock">🔒 Lock Screen</button>'
              + '</div></div>'
            + '<div class="ad-sub-card"><strong>Ringer, Flash &amp; Hardware Tests</strong>'
              + '<div class="ad-btn-row" style="margin-top:8px;">'
                + '<button type="button" class="mini-btn mb-green" id="cRingNorm">🔊 Normal</button>'
                + '<button type="button" class="mini-btn mb-amber" id="cRingVib">📳 Vibrate</button>'
                + '<button type="button" class="mini-btn mb-soft" id="cRingSil">🔇 Silent</button>'
                + '<button type="button" class="mini-btn mb-amber" id="cTorchOn">🔦 Flash ON</button>'
                + '<button type="button" class="mini-btn mb-soft" id="cTorchOff">🔦 Flash OFF</button>'
                + '<button type="button" class="mini-btn mb-blue" id="cSpk">🎵 Test Speaker</button>'
                + '<button type="button" class="mini-btn mb-blue" id="cEar">📞 Test Earpiece</button>'
                + '<button type="button" class="mini-btn mb-green" id="cVib">📳 Pulse Vibrate</button>'
              + '</div></div>'
            + '<div class="ad-sub-card"><strong>Send Screen Toast Alert &amp; Open URL</strong>'
              + '<div style="display:flex;gap:6px;margin-top:8px;"><input id="cAlertInp" class="inp" placeholder="Message to show on phone screen..." /><button type="button" class="mini-btn mb-green" id="cSendAlert">Show Alert</button></div>'
              + '<div style="display:flex;gap:6px;margin-top:7px;"><input id="cUrlInp" class="inp" placeholder="https://www.imcreative.co.in" /><button type="button" class="mini-btn mb-blue" id="cOpenUrl">Open URL</button></div>'
            + '</div>'
            + '<div class="ad-sub-card"><strong>Two-Way Clipboard Sync</strong>'
              + '<div style="display:flex;gap:6px;margin-top:8px;"><input id="cClipInp" class="inp" value="' + esc(clipTxt) + '" placeholder="Clipboard text..." /><button type="button" class="mini-btn mb-blue" id="cClipGet">Read</button><button type="button" class="mini-btn mb-green" id="cClipSet">Copy to Phone</button></div>'
            + '</div>'
          + '</div>';
        ws.querySelectorAll('[data-nav]').forEach(b => b.onclick = () => sendCommand('REMOTE_NAV', { key: b.getAttribute('data-nav') }));
        document.getElementById('cRingNorm').onclick = () => sendCommand('SET_RINGER', { mode: 'normal' });
        document.getElementById('cRingVib').onclick = () => sendCommand('SET_RINGER', { mode: 'vibrate' });
        document.getElementById('cRingSil').onclick = () => sendCommand('SET_RINGER', { mode: 'silent' });
        document.getElementById('cTorchOn').onclick = () => sendCommand('TOGGLE_TORCH', { on: true });
        document.getElementById('cTorchOff').onclick = () => sendCommand('TOGGLE_TORCH', { on: false });
        document.getElementById('cSpk').onclick = () => sendCommand('PLAY_AUDIO_TEST', { mode: 'speaker' });
        document.getElementById('cEar').onclick = () => sendCommand('PLAY_AUDIO_TEST', { mode: 'earpiece' });
        document.getElementById('cVib').onclick = () => sendCommand('VIBRATE', {});
        document.getElementById('cSendAlert').onclick = () => sendCommand('SHOW_ALERT', { message: document.getElementById('cAlertInp').value || 'IM Creative Remote Ping' });
        document.getElementById('cOpenUrl').onclick = () => sendCommand('OPEN_URL', { url: document.getElementById('cUrlInp').value || 'https://www.imcreative.co.in' });
        document.getElementById('cClipGet').onclick = () => sendCommand('GET_CLIPBOARD', {});
        document.getElementById('cClipSet').onclick = () => sendCommand('SET_CLIPBOARD', { text: document.getElementById('cClipInp').value || '' });
        return;
      }

      if (app === 'files') {
        const fd = r.files || {};
        const items = Array.isArray(fd.items) ? fd.items : [];
        const dlRes = r.file_download;
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>📁 Phone Files Manager &amp; Transfer</h3>'
          + '<div style="display:flex;gap:6px;flex-wrap:wrap;">'
            + '<button type="button" class="mini-btn mb-soft" id="fRootBtn">🏠 Internal Storage</button>'
            + '<button type="button" class="mini-btn mb-soft" id="fUpBtn">⬆ Up Folder</button>'
            + '<button type="button" class="mini-btn mb-blue" id="fRefBtn">🔄 Refresh</button>'
          + '</div></div>'
          + '<div class="ad-sub-card" style="margin-bottom:10px;">'
            + '<div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;justify-content:space-between;">'
              + '<span style="font-size:11.5px;">Path: <code>' + esc(fd.path || '/storage/emulated/0') + '</code></span>'
              + '<div style="display:flex;gap:6px;align-items:center;"><input type="file" id="fPushInput" style="font-size:11px;max-width:210px;" /><button type="button" class="mini-btn mb-green" id="fPushBtn">⬆ Send File to Phone</button></div>'
            + '</div>'
            + (dlRes && dlRes.ok && dlRes.contentB64 ? ('<div style="margin-top:8px;padding:7px 10px;border-radius:9px;background:rgba(16,185,129,0.14);display:flex;justify-content:space-between;align-items:center;"><span>Ready to save: <strong>' + esc(dlRes.name) + '</strong> (' + fmtBytes(dlRes.size) + ')</span><button type="button" class="mini-btn mb-green" id="fSavePcBtn">⬇ Save to PC</button></div>') : '')
            + (fd.error ? ('<div style="color:#dc2626;font-size:12px;margin-top:6px;">' + esc(fd.error) + '</div>') : '')
          + '</div>'
          + '<div class="tbl-wrap"><table><thead><tr><th>Name</th><th>Size</th><th>Modified</th><th>Action</th></tr></thead><tbody>'
          + (items.length ? items.map(it =>
              '<tr><td>' + (it.isDir ? '📂 ' : '📄 ') + '<strong>' + esc(it.name) + '</strong></td><td>' + (it.isDir ? 'Folder' : fmtBytes(it.size)) + '</td><td>' + esc(it.modified || '') + '</td>'
              + '<td>' + (it.isDir ? ('<button type="button" class="mini-btn mb-blue" data-fdir="' + esc(it.path) + '">Open</button>') : ('<button type="button" class="mini-btn mb-green" data-fdl="' + esc(it.path) + '">Download</button>')) + '</td></tr>'
            ).join('') : '<tr><td colspan="4" style="text-align:center;color:var(--muted);padding:18px;">Click Refresh to load phone files (ensure All Files Access is granted).</td></tr>')
          + '</tbody></table></div>';
        document.getElementById('fRootBtn').onclick = () => { state.curFilePath = fd.rootPath || ''; sendCommand('LIST_FILES', { path: state.curFilePath }); };
        document.getElementById('fUpBtn').onclick = () => { state.curFilePath = fd.parentPath || ''; sendCommand('LIST_FILES', { path: state.curFilePath }); };
        document.getElementById('fRefBtn').onclick = () => sendCommand('LIST_FILES', { path: state.curFilePath || fd.path || '' });
        ws.querySelectorAll('[data-fdir]').forEach(b => b.onclick = () => { state.curFilePath = b.getAttribute('data-fdir'); sendCommand('LIST_FILES', { path: state.curFilePath }); });
        ws.querySelectorAll('[data-fdl]').forEach(b => b.onclick = () => sendCommand('DOWNLOAD_FILE', { path: b.getAttribute('data-fdl') }));
        const sv = document.getElementById('fSavePcBtn');
        if (sv) sv.onclick = () => triggerDownloadB64(dlRes.name, dlRes.contentB64);
        document.getElementById('fPushBtn').onclick = () => {
          const fi = document.getElementById('fPushInput');
          const file = fi && fi.files && fi.files[0];
          if (!file) return toastFn('Select a file (max 1.5 MB) to send to phone.');
          if (file.size > 1500 * 1024) return toastFn('Please pick a file under 1.5 MB for instant cloud transfer.');
          const reader = new FileReader();
          reader.onload = () => {
            const b64 = String(reader.result || '').split(',')[1] || '';
            sendCommand('PUSH_FILE', { fileName: file.name, contentB64: b64 });
          };
          reader.readAsDataURL(file);
        };
        return;
      }

      if (app === 'photos') {
        const pd = r.photos || {};
        const items = Array.isArray(pd.items) ? pd.items : [];
        const full = r.photo_full;
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>🖼️ Phone Photos Gallery (' + items.length + ')</h3>'
          + '<button type="button" class="mini-btn mb-blue" id="pRefBtn">🔄 Refresh Photos</button></div>'
          + (pd.error ? ('<div class="ad-sub-card" style="color:#dc2626;">' + esc(pd.error) + '</div>') : '')
          + (full && full.ok && full.imageB64 ? ('<div class="ad-sub-card" style="text-align:center;margin-bottom:10px;"><img src="data:image/jpeg;base64,' + full.imageB64 + '" style="max-width:100%;max-height:300px;border-radius:12px;" /><div style="margin-top:8px;"><button type="button" class="mini-btn mb-green" id="pDlFull">⬇ Download HD Photo</button></div></div>') : '')
          + '<div class="ad-photo-grid">'
          + (items.length ? items.map(it =>
              '<div class="ad-photo-card" data-pid="' + esc(it.id) + '">'
                + (it.thumbB64 ? ('<img src="data:image/jpeg;base64,' + it.thumbB64 + '" alt="' + esc(it.name) + '" />') : '<div style="height:95px;display:flex;align-items:center;justify-content:center;">🖼️</div>')
                + '<small>' + esc(it.name) + '</small>'
              + '</div>'
            ).join('') : '<div style="grid-column:1/-1;text-align:center;color:var(--muted);padding:20px;">Click Refresh Photos to load phone gallery.</div>')
          + '</div>';
        document.getElementById('pRefBtn').onclick = () => sendCommand('LIST_PHOTOS', { limit: 24 });
        ws.querySelectorAll('[data-pid]').forEach(el => el.onclick = () => sendCommand('GET_PHOTO', { id: Number(el.getAttribute('data-pid')) }));
        const df = document.getElementById('pDlFull');
        if (df) df.onclick = () => triggerDownloadB64('photo_' + (full.id || Date.now()) + '.jpg', full.imageB64, 'image/jpeg');
        return;
      }

      if (app === 'videos') {
        const vd = r.videos || {};
        const items = Array.isArray(vd.items) ? vd.items : [];
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>🎬 Phone Videos (' + items.length + ')</h3><button type="button" class="mini-btn mb-blue" id="vRefBtn">🔄 Refresh</button></div>'
          + (vd.error ? ('<div class="ad-sub-card" style="color:#dc2626;">' + esc(vd.error) + '</div>') : '')
          + '<div class="tbl-wrap"><table><thead><tr><th>Video Name</th><th>Duration</th><th>Size</th><th>Date</th></tr></thead><tbody>'
          + (items.length ? items.map(it => '<tr><td>🎬 <strong>' + esc(it.name) + '</strong></td><td>' + fmtDur(it.durationSec) + '</td><td>' + fmtBytes(it.size) + '</td><td>' + esc(it.date) + '</td></tr>').join('')
            : '<tr><td colspan="4" style="text-align:center;color:var(--muted);padding:18px;">Click Refresh to list phone videos.</td></tr>')
          + '</tbody></table></div>';
        document.getElementById('vRefBtn').onclick = () => sendCommand('LIST_VIDEOS', { limit: 40 });
        return;
      }

      if (app === 'music') {
        const md = r.music || {};
        const items = Array.isArray(md.items) ? md.items : [];
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>🎵 Music &amp; Ringtones (' + items.length + ')</h3><button type="button" class="mini-btn mb-blue" id="mRefBtn">🔄 Refresh</button></div>'
          + (md.error ? ('<div class="ad-sub-card" style="color:#dc2626;">' + esc(md.error) + '</div>') : '')
          + '<div class="tbl-wrap"><table><thead><tr><th>Title</th><th>Artist</th><th>Type</th><th>Duration</th><th>Size</th></tr></thead><tbody>'
          + (items.length ? items.map(it => '<tr><td>🎵 <strong>' + esc(it.title) + '</strong></td><td>' + esc(it.artist || '-') + '</td><td>' + (it.isRingtone ? '<span class="badge b-warn">Ringtone</span>' : 'Audio') + '</td><td>' + fmtDur(it.durationSec) + '</td><td>' + fmtBytes(it.size) + '</td></tr>').join('')
            : '<tr><td colspan="5" style="text-align:center;color:var(--muted);padding:18px;">Click Refresh to list audio &amp; ringtones.</td></tr>')
          + '</tbody></table></div>';
        document.getElementById('mRefBtn').onclick = () => sendCommand('LIST_MUSIC', { limit: 50 });
        return;
      }

      if (app === 'apps') {
        const ad = r.apps || {};
        const allItems = Array.isArray(ad.items) ? ad.items : [];
        const q = (state.appFilter || '').toLowerCase();
        const items = allItems.filter(it => !q || (it.name + ' ' + it.packageName).toLowerCase().includes(q));
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>📦 Installed Apps (' + items.length + ')</h3>'
          + '<div style="display:flex;gap:6px;flex-wrap:wrap;align-items:center;">'
            + '<input id="appSrch" class="inp" style="width:170px;padding:5px 8px;" value="' + esc(state.appFilter) + '" placeholder="Search apps..." />'
            + '<label style="font-size:11.5px;display:flex;align-items:center;gap:4px;"><input type="checkbox" id="chkSysApps"' + (state.includeSystemApps ? ' checked' : '') + '/> System</label>'
            + '<button type="button" class="mini-btn mb-blue" id="aRefBtn">🔄 Refresh</button>'
          + '</div></div>'
          + '<div class="tbl-wrap"><table><thead><tr><th>App Name</th><th>Package ID</th><th>Version</th><th>Action</th></tr></thead><tbody>'
          + (items.length ? items.map(it => '<tr><td><strong>' + esc(it.name) + '</strong></td><td style="font-family:Consolas,monospace;font-size:11px;">' + esc(it.packageName) + '</td><td>' + esc(it.version || '-') + '</td><td><button type="button" class="mini-btn mb-green" data-launch="' + esc(it.packageName) + '">▶ Open</button></td></tr>').join('')
            : '<tr><td colspan="4" style="text-align:center;color:var(--muted);padding:18px;">Click Refresh to list installed apps.</td></tr>')
          + '</tbody></table></div>';
        document.getElementById('appSrch').oninput = e => { state.appFilter = e.target.value; renderWorkspace(); };
        document.getElementById('chkSysApps').onchange = e => { state.includeSystemApps = e.target.checked; sendCommand('LIST_APPS', { includeSystem: state.includeSystemApps }); };
        document.getElementById('aRefBtn').onclick = () => sendCommand('LIST_APPS', { includeSystem: state.includeSystemApps });
        ws.querySelectorAll('[data-launch]').forEach(b => b.onclick = () => sendCommand('LAUNCH_APP', { packageName: b.getAttribute('data-launch') }));
        return;
      }

      if (app === 'contacts') {
        const cd = r.contacts || {};
        const all = Array.isArray(cd.items) ? cd.items : [];
        const q = (state.contactFilter || '').toLowerCase();
        const items = all.filter(it => !q || (it.name + ' ' + it.phone).toLowerCase().includes(q));
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>👥 Phone Contacts (' + items.length + ')</h3>'
          + '<div style="display:flex;gap:6px;"><input id="cSrch" class="inp" style="width:180px;padding:5px 8px;" value="' + esc(state.contactFilter) + '" placeholder="Search name/number..." /><button type="button" class="mini-btn mb-blue" id="ctRefBtn">🔄 Refresh</button></div></div>'
          + (cd.error ? ('<div class="ad-sub-card" style="color:#dc2626;">' + esc(cd.error) + '</div>') : '')
          + '<div class="tbl-wrap"><table><thead><tr><th>Name</th><th>Phone Number</th><th>Quick Action</th></tr></thead><tbody>'
          + (items.length ? items.map(it => '<tr><td><strong>' + esc(it.name) + '</strong></td><td style="font-family:Consolas,monospace;">' + esc(it.phone) + '</td><td><button type="button" class="mini-btn mb-blue" data-smsnum="' + esc(it.phone) + '">💬 SMS</button></td></tr>').join('')
            : '<tr><td colspan="3" style="text-align:center;color:var(--muted);padding:18px;">Click Refresh to load phone contacts.</td></tr>')
          + '</tbody></table></div>';
        document.getElementById('cSrch').oninput = e => { state.contactFilter = e.target.value; renderWorkspace(); };
        document.getElementById('ctRefBtn').onclick = () => sendCommand('LIST_CONTACTS', { limit: 120 });
        ws.querySelectorAll('[data-smsnum]').forEach(b => b.onclick = () => {
          state.prefillSmsNum = b.getAttribute('data-smsnum');
          selectApp('sms');
        });
        return;
      }

      if (app === 'calls') {
        const cl = r.calls || {};
        const items = Array.isArray(cl.items) ? cl.items : [];
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>📞 Call History (' + items.length + ')</h3><button type="button" class="mini-btn mb-blue" id="clRefBtn">🔄 Refresh</button></div>'
          + (cl.error ? ('<div class="ad-sub-card" style="color:#dc2626;">' + esc(cl.error) + '</div>') : '')
          + '<div class="tbl-wrap"><table><thead><tr><th>Type</th><th>Name / Number</th><th>Duration</th><th>Date &amp; Time</th></tr></thead><tbody>'
          + (items.length ? items.map(it => {
              const cls = it.type === 'Missed' ? 'b-crit' : (it.type === 'Outgoing' ? 'b-warn' : 'b-ok');
              return '<tr><td><span class="badge ' + cls + '">' + esc(it.type) + '</span></td><td><strong>' + esc(it.name || it.number) + '</strong><span class="sub">' + esc(it.number) + '</span></td><td>' + fmtDur(it.durationSec) + '</td><td>' + esc(it.date) + '</td></tr>';
            }).join('') : '<tr><td colspan="4" style="text-align:center;color:var(--muted);padding:18px;">Click Refresh to load call logs.</td></tr>')
          + '</tbody></table></div>';
        document.getElementById('clRefBtn').onclick = () => sendCommand('LIST_CALLS', { limit: 60 });
        return;
      }

      if (app === 'sms') {
        const sd = r.sms || {};
        const items = Array.isArray(sd.items) ? sd.items : [];
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>💬 SMS Messages (' + items.length + ')</h3><button type="button" class="mini-btn mb-blue" id="smsRefBtn">🔄 Refresh Inbox</button></div>'
          + '<div class="ad-sub-card" style="margin-bottom:10px;"><strong>Send New SMS from Phone</strong>'
            + '<div style="display:flex;gap:6px;flex-wrap:wrap;margin-top:7px;">'
              + '<input id="smsNumInp" class="inp" style="max-width:190px;" value="' + esc(state.prefillSmsNum || '') + '" placeholder="+91XXXXXXXXXX" />'
              + '<input id="smsBodyInp" class="inp" style="flex:1;min-width:200px;" placeholder="Type SMS message..." />'
              + '<button type="button" class="mini-btn mb-green" id="smsSendBtn">➤ Send SMS</button>'
            + '</div></div>'
          + (sd.error ? ('<div class="ad-sub-card" style="color:#dc2626;">' + esc(sd.error) + '</div>') : '')
          + '<div class="tbl-wrap"><table><thead><tr><th>Box</th><th>From / To</th><th>Message</th><th>Date</th></tr></thead><tbody>'
          + (items.length ? items.map(it => '<tr><td><span class="badge ' + (it.type === 'Sent' ? 'b-ok' : 'b-warn') + '">' + esc(it.type) + '</span></td><td><strong>' + esc(it.address) + '</strong></td><td class="wrap-col">' + esc(it.body) + '</td><td>' + esc(it.date) + '</td></tr>').join('')
            : '<tr><td colspan="4" style="text-align:center;color:var(--muted);padding:18px;">Click Refresh Inbox to load messages.</td></tr>')
          + '</tbody></table></div>';
        document.getElementById('smsRefBtn').onclick = () => sendCommand('LIST_SMS', { limit: 50 });
        document.getElementById('smsSendBtn').onclick = () => {
          const num = document.getElementById('smsNumInp').value.trim();
          const msg = document.getElementById('smsBodyInp').value.trim();
          if (!num || !msg) return toastFn('Enter phone number and message.');
          sendCommand('SEND_SMS', { number: num, message: msg });
        };
        return;
      }

      if (app === 'camera') {
        const cm = r.camera || {};
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>📷 Remote Camera Snapshot</h3>'
          + '<div style="display:flex;gap:6px;flex-wrap:wrap;">'
            + '<button type="button" class="mini-btn mb-green" id="camBack">📷 Back Camera</button>'
            + '<button type="button" class="mini-btn mb-blue" id="camFront">🤳 Front Camera</button>'
            + '<button type="button" class="mini-btn mb-amber" id="camFlashOn">🔦 Flash ON</button>'
            + '<button type="button" class="mini-btn mb-soft" id="camFlashOff">Flash OFF</button>'
          + '</div></div>'
          + '<div class="ad-sub-card" style="text-align:center;">'
            + (cm.error ? ('<div style="color:#dc2626;margin-bottom:8px;">' + esc(cm.error) + '</div>') : '')
            + (cm.ok && cm.imageB64
              ? ('<div style="font-size:11.5px;color:var(--muted);margin-bottom:8px;">' + esc(cm.facing || 'Camera') + ' • Captured: ' + esc(cm.capturedAt || '') + '</div>'
                 + '<img src="data:image/jpeg;base64,' + cm.imageB64 + '" style="max-width:100%;max-height:360px;border-radius:14px;border:2px solid var(--border);" />'
                 + '<div style="margin-top:9px;"><button type="button" class="mini-btn mb-green" id="camDlBtn">⬇ Save Snapshot</button></div>')
              : '<div style="padding:28px;color:var(--muted);">Click Back Camera or Front Camera above to take a live remote snapshot.</div>')
          + '</div>';
        document.getElementById('camBack').onclick = () => sendCommand('CAPTURE_CAMERA', { facing: 'back' });
        document.getElementById('camFront').onclick = () => sendCommand('CAPTURE_CAMERA', { facing: 'front' });
        document.getElementById('camFlashOn').onclick = () => sendCommand('TOGGLE_TORCH', { on: true });
        document.getElementById('camFlashOff').onclick = () => sendCommand('TOGGLE_TORCH', { on: false });
        const dl = document.getElementById('camDlBtn');
        if (dl) dl.onclick = () => triggerDownloadB64('camera_' + Date.now() + '.jpg', cm.imageB64, 'image/jpeg');
        return;
      }

      if (app === 'find') {
        const loc = r.location || d.location || {};
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>📍 Find Phone — GPS &amp; Loud Alarm</h3>'
          + '<div style="display:flex;gap:6px;flex-wrap:wrap;">'
            + '<button type="button" class="mini-btn mb-blue" id="fnLoc">📍 Locate Phone GPS</button>'
            + '<button type="button" class="mini-btn mb-red" id="fnRing">🚨 Ring Loud Alarm</button>'
            + '<button type="button" class="mini-btn mb-soft" id="fnStop">🔇 Stop Alarm</button>'
          + '</div></div>'
          + '<div class="ad-sub-card">'
            + (loc.error ? ('<div style="color:#dc2626;margin-bottom:8px;">' + esc(loc.error) + '</div>') : '')
            + (loc.lat != null
              ? ('<div style="font-size:13px;margin-bottom:8px;"><strong>Coordinates:</strong> ' + esc(loc.lat) + ', ' + esc(loc.lon) + ' (±' + esc(loc.accuracyM || '?') + 'm) &bull; Updated: ' + esc(loc.updatedAt || '') + '</div>'
                 + '<a class="mini-btn mb-green" style="text-decoration:none;display:inline-block;padding:8px 14px;" href="' + esc(loc.mapsUrl || ('https://www.google.com/maps?q=' + loc.lat + ',' + loc.lon)) + '" target="_blank" rel="noopener">🗺️ Open Exact Location in Google Maps</a>')
              : '<div style="color:var(--muted);padding:14px 0;">Click "Locate Phone GPS" to fetch live coordinates or "Ring Loud Alarm" to find a misplaced phone even on silent.</div>')
          + '</div>';
        document.getElementById('fnLoc').onclick = () => sendCommand('FIND_PHONE_LOCATION', {});
        document.getElementById('fnRing').onclick = () => sendCommand('FIND_PHONE_RING', { stop: false });
        document.getElementById('fnStop').onclick = () => sendCommand('FIND_PHONE_RING', { stop: true });
        return;
      }

      if (app === 'sensors') {
        const sn = r.sensors || d.sensors || {};
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>🧭 Live Hardware Sensors</h3><button type="button" class="mini-btn mb-blue" id="snRef">🔄 Refresh Sensors</button></div>'
          + '<div class="ad-stat-grid">'
            + '<div class="ad-stat"><small>Accelerometer</small><strong>' + esc(sn.accel || '--') + '</strong></div>'
            + '<div class="ad-stat"><small>Gyroscope</small><strong>' + esc(sn.gyro || '--') + '</strong></div>'
            + '<div class="ad-stat"><small>Light Sensor</small><strong>' + esc(sn.lightLux != null && sn.lightLux >= 0 ? sn.lightLux + ' lux' : '--') + '</strong></div>'
            + '<div class="ad-stat"><small>Proximity</small><strong>' + esc(sn.proximityCm != null && sn.proximityCm >= 0 ? sn.proximityCm + ' cm' : '--') + '</strong></div>'
            + '<div class="ad-stat"><small>Total Hardware Sensors</small><strong>' + esc(sn.totalSensors || '--') + '</strong></div>'
          + '</div>';
        document.getElementById('snRef').onclick = () => sendCommand('GET_SENSORS', {});
        return;
      }

      if (app === 'tickets') {
        ws.innerHTML =
          '<div class="ad-mod-head"><h3>🎫 Mobile Support Ticket Desk</h3></div>'
          + '<div class="ad-sub-card">'
            + '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;margin-bottom:8px;">'
              + '<input id="mtName" class="inp" value="' + esc(d.clientName || '') + '" placeholder="Client Name" />'
              + '<input id="mtPhone" class="inp" placeholder="WhatsApp / Mobile Number" />'
            + '</div>'
            + '<textarea id="mtProb" class="inp" rows="3" placeholder="Describe mobile / iPhone issue..."></textarea>'
            + '<div style="margin-top:8px;display:flex;gap:8px;flex-wrap:wrap;">'
              + '<button type="button" class="mini-btn mb-green" style="padding:8px 14px;" id="mtSend">📩 Submit Support Ticket</button>'
              + '<a class="mini-btn mb-blue" style="text-decoration:none;padding:8px 14px;" href="https://wa.me/919315844017" target="_blank" rel="noopener">💬 WhatsApp +91-9315844017</a>'
            + '</div>'
          + '</div>';
        document.getElementById('mtSend').onclick = () => {
          const prob = document.getElementById('mtProb').value.trim();
          if (!prob) return toastFn('Please describe the issue.');
          const tid = 'TKT-' + new Date().toISOString().replace(/[-:T]/g, '').slice(0, 14);
          const licKey = getLicKey(d);
          getRtdb().ref('support_tickets/' + tid).set({
            id: tid,
            licenseKey: licKey || '',
            clientName: document.getElementById('mtName').value.trim() || d.clientName || 'Mobile Client',
            pcName: d.deviceName || state.deviceId,
            pcId: state.deviceId,
            pcType: d.deviceType || 'Android Mobile',
            osPlatform: d.osPlatform || 'Android',
            make: d.make || '',
            model: d.model || '',
            serialNo: d.serialNo || '',
            contact: document.getElementById('mtPhone').value.trim(),
            problem: prob,
            status: 'OPEN',
            priority: 'MEDIUM',
            createdAt: new Date().toLocaleString()
          }).then(() => {
            document.getElementById('mtProb').value = '';
            toastFn('✅ Ticket submitted: ' + tid);
            logFn('[TICKET] Submitted ' + tid);
          }).catch(e => toastFn('Error: ' + e.message));
        };
      }
    }

    return {
      attachDevice,
      selectApp,
      sendCommand,
      isDeviceOnline,
      setLang: l => { state.lang = l; renderAppDock(); },
      renderAppDock
    };
  }

  global.ImcAirDroid = {
    RTDB_URL,
    AIRDROID_APPS,
    getRtdb,
    esc,
    isDeviceOnline,
    createEngine
  };
})(window);
