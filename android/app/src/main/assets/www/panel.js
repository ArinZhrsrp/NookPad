// Nookpad panel. Runs inside the phone app's web view (Android and iOS share these files). Requests go to
// /agent/api/…, which the app forwards to the paired computer with its key; the X-Nookpad-Panel header below is what
// the app's proxy requires before it forwards a request. Android POSTs carry no body, so every argument goes in the query string.
(function () {
  'use strict';
  var PANEL_HEADERS = { 'X-Nookpad-Panel': '1' };
  var web = window.NookpadWeb || null;
  var I = window.NookpadI18n || null;
  var tr = I ? I.tr : function (t) { return t; };
  var $ = function (id) { return document.getElementById(id); };
  var el = function (tag, cls, text) { var e = document.createElement(tag); if (cls) e.className = cls; if (text != null) e.textContent = text; return e; };

  // ---------------------------------------------------------------- talking to the agent
  var lastOk = 0, failures = 0;
  function api(path, method, timeoutMs) {
    var ctl = typeof AbortController === 'function' ? new AbortController() : null;
    var timer = setTimeout(function () { if (ctl) ctl.abort(); }, timeoutMs || 6000);
    // in a phone's browser (web.js) the panel sends the phone key itself; inside the apps, the app adds it
    if (web && !web.paired()) return Promise.reject(new Error('not paired'));
    return fetch('/agent/api' + path, { method: method || 'GET', headers: web ? web.headers() : PANEL_HEADERS, cache: 'no-store', signal: ctl ? ctl.signal : undefined })
      .then(function (r) {
        if (web && (r.status === 401 || r.status === 403)) web.refused();
        if (!r.ok) throw new Error(r.status === 503 ? 'offline' : 'HTTP ' + r.status);
        lastOk = Date.now(); failures = 0; showConn();
        return r.json();
      })
      .catch(function (e) { failures++; showConn(); throw e; })
      .finally(function () { clearTimeout(timer); });
  }
  function showConn() {
    var c = $('conn'), t = $('connText');
    if (Date.now() - lastOk < 6000) { c.className = 'conn ok'; t.textContent = state && state.name ? state.name : tr('Bersambung'); }
    else if (failures > 2) { c.className = 'conn bad'; t.textContent = canPair() ? tr('Tak bersambung · tekan untuk pair') : tr('Tak bersambung dengan komputer'); }
    else { c.className = 'conn'; t.textContent = tr('Menyambung…'); }
    if (canPair()) c.classList.add('tappable');
  }
  // Android: the connection pill opens pairing with a PIN (iOS has it in the app's ⋯ menu)
  function canPair() { return !!(window.Android && window.Android.pairPin); }
  if (canPair()) {
    $('conn').addEventListener('click', function () { try { window.Android.pairPin(window.__nookpadKey); } catch (_) {} });
  }
  var toastTimer;
  function toast(msg) { var t = $('toast'); t.textContent = tr(msg); t.hidden = false; clearTimeout(toastTimer); toastTimer = setTimeout(function () { t.hidden = true; }, 3500); }
  function haptic() { try { if (window.Android && window.Android.haptic) window.Android.haptic(window.__nookpadKey); } catch (_) {} }

  // ---------------------------------------------------------------- layout: pages and their widgets
  // The pages, their widgets and the look come from the computer (Settings › Rupa panel). The last one is kept here, so
  // the panel draws at once; a newer one replaces it while the panel is open. In the editor's preview (?preview=1) the
  // layout comes from the editor instead, unsaved.
  var PREVIEW = /[?&]preview=1/.test(location.search);
  var WIDGETS = {
    cpu: { kind: 'small', label: 'CPU' }, gpu: { kind: 'small', label: 'GPU' }, ram: { kind: 'small', label: 'RAM' },
    net: { kind: 'small', label: 'Rangkaian' }, music: { kind: 'music' },
    windows: { kind: 'fill' }, tabs: { kind: 'fill' }, claude: { kind: 'fill' },
    // time and weather (widgets.js)
    calendar: { kind: 'ext' }, nextup: { kind: 'ext' }, prayer: { kind: 'ext' }, pomodoro: { kind: 'ext' }, focus: { kind: 'ext' },
    stopwatch: { kind: 'ext' }, timer: { kind: 'ext' }, forecast: { kind: 'ext' }, air: { kind: 'ext' },
    // computer tools (widgets.js)
    processes: { kind: 'ext' }, volume: { kind: 'ext' }, batteries: { kind: 'ext' }, onair: { kind: 'ext' }, shortcuts: { kind: 'ext' }, appconsole: { kind: 'ext' }, deck: { kind: 'ext' }, html: { kind: 'ext' }, alarm: { kind: 'ext' }, dictation: { kind: 'ext' }, mic: { kind: 'ext' },
    clock: { kind: 'ext' }, worldclock: { kind: 'ext' }, analog: { kind: 'ext' }, quote: { kind: 'ext' }, checklist: { kind: 'ext' }, note: { kind: 'ext' }, counter: { kind: 'ext' }, progress: { kind: 'ext' },
    sun: { kind: 'ext' }, moon: { kind: 'ext' }, wordclock: { kind: 'ext' }, breathe: { kind: 'ext' }, battery: { kind: 'ext' }, gauge: { kind: 'ext' }, quotaring: { kind: 'ext' }, topprocs: { kind: 'ext' }, agenda: { kind: 'ext' },
    push: { kind: 'ext' }, inbox: { kind: 'ext' }, rules: { kind: 'ext' }, exchange: { kind: 'ext' }, crypto: { kind: 'ext' }, hackernews: { kind: 'ext' }
  };
  var NW = window.NookpadWidgets || null;
  if (NW) NW.init({ api: api, toast: toast });
  var W = function (type, x, y, w, h) { return { type: type, x: x, y: y, w: w, h: h }; };
  var DEFAULT_LAYOUT = {
    pages: [{ title: 'PC', shown: true, widgets: [W('cpu', 0, 0, 3, 3), W('gpu', 3, 0, 3, 3), W('ram', 0, 3, 3, 3), W('net', 3, 3, 3, 3), W('music', 6, 0, 6, 6)] },
      { title: 'Windows', shown: true, widgets: [W('windows', 0, 0, 12, 6)] },
      { title: 'Tabs', shown: true, widgets: [W('tabs', 0, 0, 12, 6)] },
      { title: 'AI', shown: true, widgets: [W('claude', 0, 0, 12, 6)] }],
    style: {}
  };
  var layout = DEFAULT_LAYOUT, layoutV = null;
  if (!PREVIEW) try { var keep = JSON.parse(localStorage.getItem('nookpad-layout') || 'null'); if (keep && keep.layout && keep.layout.pages) { layout = keep.layout; layoutV = keep.v; } } catch (_) {}

  var pages = [], shown = [], pager = $('pager'), current = 0;
  function pageHas(i, type) { var p = shown[i]; return !!(p && p.widgets.some(function (w) { return w.type === type; })); }

  function meterEl(id) {
    var m = el('div', 'meter'); m.id = 'm-' + id;
    m.appendChild(el('span', 'm-label', tr(WIDGETS[id].label))); m.appendChild(el('span', 'm-value', '—')); m.appendChild(el('span', 'm-sub'));
    if (id !== 'net') { var bar = el('div', 'm-bar'); bar.appendChild(el('i')); m.appendChild(bar); }
    return m;
  }
  function playerEl() {
    var p = el('div', 'player'); p.id = 'player';
    p.innerHTML = '<div class="art" id="art"><span>♪</span></div><div class="track"><span class="source" id="source">' + tr('Muzik') + '</span>' +
      '<span class="title" id="title">' + tr('Tiada yang dimainkan') + '</span><span class="artist" id="artist"></span>' +
      '<div class="progress"><i id="progress"></i></div><div class="times"><span id="pos">0:00</span><span id="dur">0:00</span></div>' +
      '<div class="controls"><button type="button" id="prev" aria-label="' + tr('Lagu sebelum') + '">⏮</button>' +
      '<button type="button" id="play" class="big" aria-label="' + tr('Main atau jeda') + '">▶</button>' +
      '<button type="button" id="next" aria-label="' + tr('Lagu seterusnya') + '">⏭</button></div></div>';
    p.querySelector('#play').onclick = function () { mediaCommand('playpause'); };
    p.querySelector('#prev').onclick = function () { mediaCommand('previous'); };
    p.querySelector('#next').onclick = function () { mediaCommand('next'); };
    return p;
  }
  function fillEl(id) {
    var f = el('div', 'fill fill-' + id), box = el('div', { windows: 'cols', tabs: 'cards', claude: 'ai' }[id]);
    box.id = { windows: 'cols', tabs: 'cards', claude: 'ai' }[id];
    f.appendChild(box);
    if (id !== 'claude') arrows(box);
    return f;
  }
  // a page is a 12 × 6 grid, as in the dashboard's editor; each widget sits in its own cells
  function pageEl(p) {
    var sec = el('section', 'page'); sec.dataset.title = p.title; sec.setAttribute('aria-label', p.title);
    var ws = (p.widgets || []).filter(function (w) { return w && WIDGETS[w.type]; });
    if (!ws.length) { sec.appendChild(el('div', 'empty', tr('Page ni kosong. Tambah widget di dashboard komputer.'))); return sec; }
    var grid = el('div', 'grid');
    ws.forEach(function (w) {
      var cell = el('div', 'cell cell-' + w.type);
      cell.style.gridColumn = (w.x + 1) + ' / span ' + w.w;
      cell.style.gridRow = (w.y + 1) + ' / span ' + w.h;
      var kind = WIDGETS[w.type].kind;
      cell.appendChild(kind === 'small' ? meterEl(w.type) : kind === 'music' ? playerEl() : kind === 'ext' ? (NW ? NW.make(w.type, w.options) : el('div')) : fillEl(w.type));
      grid.appendChild(cell);
    });
    sec.appendChild(grid);
    return sec;
  }

  function build(next) {
    if (I) { I.setLang(next && next.language || 'en'); if (!PREVIEW) I.remember(); }   // the computer's choice (or the phone's own, on auto)
    layout = next && next.pages && next.pages.length && typeof next.pages[0].widgets[0] !== 'string' ? next : DEFAULT_LAYOUT;
    arrowUpdates = []; winKey = tabKey = aiKey = ''; artKey = null;
    if (NW) NW.reset();
    pager.replaceChildren(); $('dots').replaceChildren();
    shown = layout.pages.filter(function (p) { return p.shown !== false; });
    if (!shown.length) shown = layout.pages.slice(0, 1);
    pages = shown.map(function (p, i) {
      var sec = pageEl(p); pager.appendChild(sec);
      var b = el('button', null, p.title); b.type = 'button';
      b.onclick = function () { pager.scrollTo({ top: i * pager.clientHeight, behavior: 'smooth' }); };
      $('dots').appendChild(b);
      return sec;
    });
    applyStyle(layout.style || {});
    if (current >= pages.length) current = 0;
    pager.scrollTop = current * pager.clientHeight;
    if (state) applyState(state);
    renderWindows(); renderTabs(); renderAi();
    if (NW) NW.configure(layout.settings);
    navConfigure();
    markPage(); clock(); showConn();
  }

  // ---------------------------------------------------------------- look: material, corners, colours, background
  var HEX = /^#[0-9a-f]{6}$/i;
  function rgba(hex, a) { var n = parseInt(hex.slice(1), 16); return 'rgba(' + (n >> 16) + ', ' + ((n >> 8) & 255) + ', ' + (n & 255) + ', ' + a + ')'; }
  function applyStyle(s) {
    var r = document.documentElement.style, radius = typeof s.radius === 'number' ? Math.max(0, Math.min(32, s.radius)) : 16;
    r.setProperty('--radius', radius + 'px'); r.setProperty('--radius-in', Math.min(radius, 12) + 'px');
    ['accent', 'cpu', 'gpu', 'ram', 'net'].forEach(function (k) { if (HEX.test(s[k] || '')) r.setProperty('--' + k, s[k]); else r.removeProperty('--' + k); });
    if (HEX.test(s.accent || '')) r.setProperty('--accent-dim', rgba(s.accent, .24)); else r.removeProperty('--accent-dim');
    document.body.dataset.material = s.material || 'glass';
    var veil = 'linear-gradient(180deg, rgba(16, 16, 40, .30), rgba(16, 16, 40, .55))';
    var c1 = HEX.test(s.bgColor || '') ? s.bgColor : '#2a2c4a', c2 = HEX.test(s.bgColor2 || '') ? s.bgColor2 : '#6a3d7a';
    document.body.style.background =
      s.background === 'solid' ? c1
      : s.background === 'gradient' ? 'linear-gradient(160deg, ' + c1 + ', ' + c2 + ')'
      : s.background === 'custom' && s.bgImage ? veil + ', url("' + s.bgImage + '") center / cover no-repeat, ' + c1
      : '';
  }

  // the computer's layout: asked with the version held, so the whole of it comes only when it changed
  function loadLayout() {
    if (PREVIEW) return;
    api('/panel-layout' + (layoutV ? '?have=' + encodeURIComponent(layoutV) : ''), 'GET', 15000).then(function (d) {
      if (!d || !d.layout || d.v === layoutV) return;
      layoutV = d.v;
      try { localStorage.setItem('nookpad-layout', JSON.stringify({ v: d.v, layout: d.layout })); } catch (_) {}
      build(d.layout);
    }, function () {});
  }
  setInterval(function () { if (!document.hidden) loadLayout(); }, 20000);

  // ---------------------------------------------------------------- rules, notices and permission prompts (agent: /live)
  // notices and page switches come from the rules set in the dashboard; an approval card is a Claude Code permission prompt
  // the computer is waiting on. A preview in the dashboard never answers or switches anything.
  var liveSeen = null, liveActive = {}, apprBox = null, apprTimer = 0;
  function goToPage(title) {
    var i = -1; shown.forEach(function (p, k) { if (i < 0 && p.title === title) i = k; });
    if (i >= 0) pager.scrollTo({ top: i * pager.clientHeight, behavior: 'smooth' });
  }
  function showApprovals(list) {
    if (!list.length) { if (apprBox) { apprBox.remove(); apprBox = null; } return; }
    var a = list[0];
    if (apprBox && apprBox.dataset.id === a.id) return;
    if (apprBox) apprBox.remove();
    apprBox = document.createElement('div'); apprBox.className = 'appr'; apprBox.dataset.id = a.id; apprBox.setAttribute('role', 'alertdialog');
    var h = document.createElement('b'); h.textContent = tr('Claude wants to use') + ' ' + a.tool;
    var d = document.createElement('p'); d.textContent = a.summary;
    var left = document.createElement('small'), row = document.createElement('div'); row.className = 'appr-btns';
    var end = a.at + a.seconds * 1000;
    function answer(allow) { api('/approvals/answer?id=' + encodeURIComponent(a.id) + '&allow=' + allow, 'POST').catch(function () {}); apprBox.remove(); apprBox = null; clearInterval(apprTimer); }
    var no = document.createElement('button'), yes = document.createElement('button');
    no.type = yes.type = 'button'; no.textContent = tr('Deny'); yes.textContent = tr('Allow'); yes.className = 'primary';
    no.onclick = function () { answer(false); }; yes.onclick = function () { answer(true); };
    row.appendChild(no); row.appendChild(yes); apprBox.appendChild(h); apprBox.appendChild(d); apprBox.appendChild(left); apprBox.appendChild(row);
    document.body.appendChild(apprBox);
    clearInterval(apprTimer);
    apprTimer = setInterval(function () { var s = Math.max(0, Math.round((end - Date.now()) / 1000)); left.textContent = s + 's'; if (!s && apprBox) { apprBox.remove(); apprBox = null; clearInterval(apprTimer); } }, 500);
  }
  function pollLive() {
    api('/live').then(function (d) {
      var notices = d.notices || [], top = notices.reduce(function (m, n) { return Math.max(m, n.id); }, 0);
      if (liveSeen === null) liveSeen = top;                       // what was already there when the panel opened is old news
      else notices.forEach(function (n) { if (n.id > liveSeen) { liveSeen = n.id; toast(n.text); } });
      (d.rules || []).forEach(function (r) {
        var was = liveActive[r.index]; liveActive[r.index] = r.active;
        if (r.active && was === false && r.do === 'page') goToPage(r.doValue);
        if (was === undefined) liveActive[r.index] = r.active;
      });
      showApprovals(d.approvals || []);
    }).catch(function () {});
  }
  if (!PREVIEW) setInterval(function () { if (!document.hidden) pollLive(); }, 2000);

  if (PREVIEW) window.addEventListener('message', function (e) {
    if (e.origin !== location.origin || !e.data || e.data.nookpad !== 'layout') return;
    if (e.data.layout) build(e.data.layout);
    if (typeof e.data.page === 'number') { current = Math.max(0, Math.min(pages.length - 1, e.data.page)); pager.scrollTop = current * pager.clientHeight; markPage(); }
  });

  function markPage() {
    current = Math.max(0, Math.min(pages.length - 1, Math.round(pager.scrollTop / Math.max(1, pager.clientHeight))));
    Array.prototype.forEach.call($('dots').children, function (b, i) { if (i === current) b.setAttribute('aria-current', 'page'); else b.removeAttribute('aria-current'); });
    if (!PREVIEW) try { localStorage.setItem('nookpad-page', String(current)); } catch (_) {}
    refreshVisible();
  }
  var scrollTimer;
  pager.addEventListener('scroll', function () { clearTimeout(scrollTimer); scrollTimer = setTimeout(markPage, 120); });
  window.addEventListener('resize', function () { pager.scrollTop = current * pager.clientHeight; arrowUpdates.forEach(function (u) { u(); }); });
  try { var saved = parseInt(localStorage.getItem('nookpad-page') || '0', 10); if (!PREVIEW && saved > 0) current = saved; } catch (_) {}

  function clock() { var d = new Date(); $('clock').textContent = d.toLocaleTimeString(I ? I.locale() : [], { hour: '2-digit', minute: '2-digit' }); }
  clock(); setInterval(clock, 10000);

  // ---------------------------------------------------------------- PC page
  var state = null, stateAt = 0, streaming = false;
  var fmtBytes = function (b) { return b >= 1073741824 ? (b / 1073741824).toFixed(1) + ' GB' : (b / 1048576).toFixed(0) + ' MB'; };
  var fmtRate = function (b) { return b >= 1048576 ? (b / 1048576).toFixed(1) + ' MB/s' : b >= 1024 ? (b / 1024).toFixed(0) + ' KB/s' : b + ' B/s'; };
  var fmtTime = function (ms) { var s = Math.max(0, Math.floor(ms / 1000)); return Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0'); };
  function meter(id, pct, valueHtml, sub) {
    var m = $(id); if (!m) return;
    m.querySelector('.m-value').innerHTML = valueHtml;
    m.querySelector('.m-sub').textContent = sub || '';
    var bar = m.querySelector('.m-bar i'); if (bar) bar.style.width = (pct == null ? 0 : Math.min(100, pct)) + '%';
  }
  var artKey = null;
  function applyState(s) {
    state = s; stateAt = Date.now(); lastOk = Date.now(); failures = 0; showConn();
    var p = s.pc || {};
    meter('m-cpu', p.cpuPercent, p.cpuPercent == null ? '—' : Math.round(p.cpuPercent) + '<small>%</small>', p.cpu);
    meter('m-gpu', p.gpuPercent, p.gpuPercent == null ? '—' : Math.round(p.gpuPercent) + '<small>%</small>', p.gpuPercent == null ? tr('Tiada bacaan') : (p.gpu || ''));
    var memPct = p.memTotal ? 100 * p.memUsed / p.memTotal : null;
    meter('m-ram', memPct, memPct == null ? '—' : Math.round(memPct) + '<small>%</small>', p.memTotal ? fmtBytes(p.memUsed) + ' / ' + fmtBytes(p.memTotal) : '');
    meter('m-net', null, '↓ ' + fmtRate(p.netDownPerSec || 0).replace(' ', '<small> ') + '</small>', '↑ ' + fmtRate(p.netUpPerSec || 0));
    applyMedia(s.media || {});
  }
  var media = {};
  function applyMedia(m) {
    media = m;
    var has = !!m.title;
    if (!$('player')) return;
    $('source').textContent = has ? (m.app || tr('Muzik')) : tr('Muzik');
    $('title').textContent = has ? m.title : tr('Tiada yang dimainkan');
    $('artist').textContent = has ? [m.artist, m.album].filter(Boolean).join(' · ') : tr('Mainkan lagu di komputer');
    $('play').textContent = m.playing ? '⏸' : '▶';
    $('play').setAttribute('aria-label', m.playing ? tr('Jeda') : tr('Main'));
    if (m.artKey !== artKey) {
      artKey = m.artKey;
      var art = $('art');
      if (artKey && web) {
        // an image cannot carry the phone key: fetch it with the key and show it from memory
        var want = artKey;
        fetch('/agent/api/art?k=' + encodeURIComponent(want), { headers: web.headers() })
          .then(function (r) { if (!r.ok) throw new Error(); return r.blob(); })
          .then(function (b) { if (artKey !== want) return; var old = art.dataset.blob; if (old) URL.revokeObjectURL(old); art.dataset.blob = URL.createObjectURL(b); art.style.backgroundImage = 'url("' + art.dataset.blob + '")'; art.classList.add('has'); })
          .catch(function () { art.style.backgroundImage = ''; art.classList.remove('has'); });
      }
      else if (artKey) { art.style.backgroundImage = 'url("/agent/api/art?k=' + encodeURIComponent(artKey) + '")'; art.classList.add('has'); }
      else { art.style.backgroundImage = ''; art.classList.remove('has'); }
    }
    tickProgress();
  }
  function tickProgress() {
    if (!$('progress')) return;
    var m = media, pos = m.positionMs || 0;
    if (m.playing && stateAt) pos += Date.now() - stateAt;
    pos = Math.min(pos, m.durationMs || pos);
    $('progress').style.width = m.durationMs ? (100 * pos / m.durationMs) + '%' : '0';
    $('pos').textContent = fmtTime(pos); $('dur').textContent = fmtTime(m.durationMs || 0);
  }
  setInterval(tickProgress, 1000);
  function mediaCommand(action) {
    haptic();
    api('/media/' + action, 'POST').then(function (r) { if (r && r.ok === false) toast(r.error || tr('Tak dapat')); setTimeout(pollState, 400); })
      .catch(function () { toast(tr('Tak dapat hantar arahan ke komputer')); });
  }

  // Android pushes a state every second through its stream; elsewhere (iOS) the panel asks for it
  window.onAgentStream = function (event, data) {
    if (event === 'open') { streaming = true; return; }
    if (event === 'close') { streaming = false; return; }
    if (event !== 'state') return;
    try { applyState(JSON.parse(data)); } catch (_) {}
  };
  var polling = false;
  function pollState() {
    if (polling) return; polling = true;
    api('/state').then(applyState, function () {}).finally(function () { polling = false; });
  }
  setInterval(function () { if (!document.hidden && !(streaming && Date.now() - stateAt < 3000)) pollState(); }, 1500);
  pollState();

  // ---------------------------------------------------------------- Windows page
  var short = function (n) { return n.length > 18 ? n.slice(0, 17) + '…' : n; };
  // the button points where the other monitor stands on the desk
  function towards(from, to) {
    var dx = (to.x + to.w / 2) - (from.x + from.w / 2), dy = (to.y + to.h / 2) - (from.y + from.h / 2);
    if (Math.abs(dx) >= Math.abs(dy)) return dx < 0 ? '← ' + short(to.name) : short(to.name) + ' →';
    return (dy < 0 ? '↑ ' : '↓ ') + short(to.name);
  }
  var winData = null, winKey = '', moving = false;
  var STATE = { minimized: 'minimize', hidden: 'hide', away: 'desktop lain' };
  function loadWindows() { return api('/windows').then(function (d) { winData = d; renderWindows(); }, function () {}); }
  function renderWindows() {
    var key = JSON.stringify([winData, moving]); if (key === winKey) return; winKey = key;
    var box = $('cols'); if (!box) return;
    var tops = {}; Array.prototype.forEach.call(box.querySelectorAll('.col'), function (c) { var l = c.querySelector('.list'); if (l) tops[c.dataset.id] = l.scrollTop; });
    box.replaceChildren();
    var d = winData;
    if (!d) { box.appendChild(el('div', 'empty', tr('Memuatkan…'))); return; }
    if (!d.available) { box.appendChild(el('div', 'empty', tr(d.error || 'Tak tersedia'))); return; }
    var displays = d.displays || [];
    // with one monitor the list still shows, to bring a window to the front; the move buttons need a second monitor
    if (!displays.length) { box.appendChild(el('div', 'empty', tr('Tiada monitor dijumpai.'))); return; }
    // one monitor: its windows fill the width as tiles, several to a row, instead of one long list
    box.classList.toggle('single', displays.length === 1);
    displays.forEach(function (disp) {
      var col = el('div', 'col'); col.dataset.id = disp.id;
      var head = el('div', 'col-head'); head.appendChild(el('b', null, disp.name)); head.appendChild(el('small', null, disp.w + '×' + disp.h)); col.appendChild(head);
      if (d.error) col.appendChild(el('div', 'notice', tr(d.error)));
      var list = el('div', 'list');
      // the windows showing first, then the ones that are not (minimized, hidden app, an app on another desktop)
      var mine = (d.windows || []).filter(function (w) { return w.display === disp.id; });
      var wins = mine.filter(function (w) { return !w.state; }), rest = mine.filter(function (w) { return w.state; });
      if (!wins.length) list.appendChild(el('div', 'empty', tr('Tiada window')));
      if (rest.length) { wins = wins.concat([null], rest); }
      wins.forEach(function (w) {
        if (!w) { list.appendChild(el('div', 'win-sep', tr('Tak nampak di skrin'))); return; }
        var row = el('div', 'win' + (w.state ? ' away' : '')), info = el('span', 'win-info');
        var name = el('span', 'win-app', w.app);
        if (w.state) name.appendChild(el('em', 'win-state', tr(STATE[w.state] || w.state)));
        info.appendChild(name); if (w.title) info.appendChild(el('span', 'win-title', w.title));
        var acts = el('span', 'win-acts');
        // a window that is not showing is only brought back (a tap); moving it needs it on screen first
        if (!w.state) displays.filter(function (o) { return o.id !== disp.id; }).forEach(function (o) {
          var b = el('button', null, towards(disp, o)); b.type = 'button'; b.disabled = moving;
          b.onclick = function (e) { e.stopPropagation(); moveWindow(w, o); };
          acts.appendChild(b);
        });
        // ✕ quits the window's app; the first tap only asks (Keluar app?), so a stray tap closes nothing
        var x = el('button', 'x', '✕'); x.type = 'button'; x.setAttribute('aria-label', tr('Keluar ') + w.app);
        x.onclick = function (e) { e.stopPropagation(); armClose(w, x, acts); };
        acts.appendChild(x);
        // a tap on the window itself brings it to the front on its monitor; the buttons move it to another
        row.onclick = function () { raiseWindow(w, row); };
        row.appendChild(info); row.appendChild(acts); list.appendChild(row);
      });
      col.appendChild(list); box.appendChild(col);
      if (tops[disp.id]) list.scrollTop = tops[disp.id];
    });
  }
  function moveWindow(w, display) {
    if (moving) return; moving = true; haptic(); renderWindows();
    api('/windows/move?id=' + encodeURIComponent(w.id) + '&display=' + encodeURIComponent(display.id), 'POST', 15000)
      .then(function (r) { if (r && r.ok === false) toast(r.error || tr('Tak dapat pindah window')); }, function () { toast(tr('Tak dapat pindah window')); })
      .finally(function () { setTimeout(function () { loadWindows().finally(function () { moving = false; renderWindows(); }); }, 400); });
  }

  function raiseWindow(w, row) {
    if (moving) return; haptic(); row.classList.add('raising');
    api('/windows/raise?id=' + encodeURIComponent(w.id), 'POST', 10000)
      .then(function (r) { if (r && r.ok === false) toast(r.error || tr('Tak dapat bawa window ke depan')); }, function () { toast(tr('Tak dapat bawa window ke depan')); })
      .finally(function () { setTimeout(function () { row.classList.remove('raising'); loadWindows(); }, 500); });
  }

  // the ✕ of a window turns into "Keluar app?" for a few seconds; a second tap quits the app
  var armTimer = null, armed = null;
  function disarm() {
    clearTimeout(armTimer);
    if (armed) { if (armed.q.isConnected) armed.q.remove(); if (armed.x.isConnected) armed.x.hidden = false; }
    armed = null;
  }
  function rearm(ms) { clearTimeout(armTimer); armTimer = setTimeout(disarm, ms || 4000); }
  function armClose(w, x, acts) {
    disarm(); haptic();
    var q = el('button', 'x arm quit', tr('Keluar app?')); q.type = 'button';
    q.onclick = function (e) { e.stopPropagation(); quitApp(w, q); };
    x.hidden = true; acts.appendChild(q);
    armed = { x: x, q: q };
    rearm();
  }
  // quits as the app's own Quit does; if it is still open after that (asking to save, or hung) the button turns into
  // "Paksa keluar?", which ends it at once (unsaved work is lost)
  function quitApp(w, q) {
    var force = q.dataset.force === '1';
    haptic(); q.disabled = true; q.textContent = force ? tr('Memaksa…') : tr('Keluar…'); clearTimeout(armTimer);
    api('/windows/quit?id=' + encodeURIComponent(w.id) + (force ? '&force=true' : ''), 'POST', 15000)
      .then(function (r) {
        if (r && r.ok === false) { toast(r.error || tr('Tak dapat keluar app')); disarm(); return; }
        if (r && r.running) {
          q.dataset.force = '1'; q.disabled = false; q.textContent = tr('Paksa keluar?'); rearm(8000);
          toast((r.app || w.app) + tr(' masih terbuka (mungkin tanya nak save di komputer). Tekan Paksa keluar untuk tutup terus.'));
          return;
        }
        toast((r && r.app || w.app) + tr(' dah ditutup')); disarm();
      }, function () { toast(tr('Tak dapat keluar app')); disarm(); })
      .finally(function () { setTimeout(loadWindows, 600); });
  }

  // ---------------------------------------------------------------- Tabs page
  var tabData = null, tabKey = '', showing = null;
  var host = function (u) { try { return new URL(u).hostname.replace(/^www\./, ''); } catch (_) { return ''; } };
  function loadTabs() { return api('/browser-tabs', 'GET', 10000).then(function (d) { tabData = d; renderTabs(); }, function () {}); }
  function renderTabs() {
    var key = JSON.stringify([tabData, showing]); if (key === tabKey) return; tabKey = key;
    var box = $('cards'); if (!box) return;
    var left = box.scrollLeft, tops = {};
    Array.prototype.forEach.call(box.querySelectorAll('.card'), function (c) { var l = c.querySelector('.list'); if (l) tops[c.dataset.id] = l.scrollTop; });
    box.replaceChildren();
    var d = tabData;
    if (!d) { box.appendChild(el('div', 'empty', tr('Memuatkan…'))); return; }
    if (!d.available) { box.appendChild(el('div', 'empty', tr(d.error || 'Tak tersedia'))); return; }
    if (!(d.windows || []).length) { box.appendChild(el('div', 'empty', tr('Tiada window browser dibuka.'))); return; }
    d.windows.forEach(function (w, n) {
      var card = el('div', 'card'); card.dataset.id = w.id;
      var head = el('div', 'card-head');
      head.appendChild(el('b', null, w.browser + ' · Window ' + (n + 1)));
      head.appendChild(el('small', null, [w.displayName, w.minimized ? tr('minimize') : null, w.tabs.length + tr(' tab', w.tabs.length)].filter(Boolean).join(' · ')));
      card.appendChild(head);
      var list = el('div', 'list');
      w.tabs.forEach(function (t) {
        var row = el('div', 'tab' + (t.active ? ' active' : '')), info = el('span', 'tab-info');
        info.appendChild(el('span', 'tab-title', t.title || t.url)); info.appendChild(el('span', 'tab-host', host(t.url)));
        var x = el('button', 'x', '✕'); x.type = 'button'; x.setAttribute('aria-label', tr('Tutup tab ') + (t.title || t.url));
        x.onclick = function (e) { e.stopPropagation(); closeTab(w, t, row); };
        row.appendChild(info); row.appendChild(x);
        if (showing === t.id) row.style.opacity = '.5';
        row.onclick = function () { showTab(w, t); };
        list.appendChild(row);
      });
      card.appendChild(list); box.appendChild(card);
      if (tops[w.id]) list.scrollTop = tops[w.id];
    });
    box.scrollLeft = left;
  }
  function showTab(w, t) {
    if (showing) return; showing = t.id; haptic(); renderTabs();
    var q = 'browser=' + encodeURIComponent(w.browser) + '&window=' + encodeURIComponent(w.id) + '&tab=' + encodeURIComponent(t.id);
    api('/browser-tabs/activate?' + q, 'POST', 10000)
      .then(function (r) { if (r && r.ok === false) toast(r.error || tr('Tak dapat buka tab')); }, function () { toast(tr('Tak dapat buka tab')); })
      .finally(function () { setTimeout(function () { loadTabs().finally(function () { showing = null; renderTabs(); }); }, 300); });
  }

  // a tab closes at once (the browser can bring it back with ⌘⇧T); its row fades until the list comes back without it
  function closeTab(w, t, row) {
    haptic(); row.classList.add('closing');
    var q = 'browser=' + encodeURIComponent(w.browser) + '&window=' + encodeURIComponent(w.id) + '&tab=' + encodeURIComponent(t.id);
    api('/browser-tabs/close?' + q, 'POST', 10000)
      .then(function (r) { if (r && r.ok === false) { row.classList.remove('closing'); toast(r.error || tr('Tak dapat tutup tab')); } },
        function () { row.classList.remove('closing'); toast(tr('Tak dapat tutup tab')); })
      .finally(function () { setTimeout(loadTabs, 300); });
  }

  // only the page on screen asks for its list
  // ---------------------------------------------------------------- AI page (Claude for now)
  var aiData = null, aiKey = '';
  function loadAi() { return api('/ai', 'GET', 20000).then(function (d) { aiData = d; renderAi(); renderAiMini(); }, function () {}); }
  // two small bars beside the clock: the 5-hour session and the week, on every page; a tap goes to the Claude page
  // a limit is named in the panel's language from its kind (the agent's own label is English)
  function limitName(l) { return l.kind === 'session' ? tr('Sesi 5 jam') : l.kind === 'weekly' ? tr('Mingguan') : l.kind === 'weekly_scoped' ? tr('Mingguan · ') + (l.model || 'model') : (l.label || l.kind); }
  function renderAiMini() {
    var box = $('aimini'), c = aiData && aiData.claude, limits = (c && c.limits) || [];
    var pick = function (kind) { return limits.filter(function (l) { return l.kind === kind; })[0]; };
    var parts = [[tr('5j'), pick('session')], [tr('Mgg'), pick('weekly')]].filter(function (p) { return p[1]; });
    box.hidden = !parts.length; box.replaceChildren();
    parts.forEach(function (p) {
      var pct = Math.max(0, Math.min(100, p[1].percent || 0));
      var m = el('span', 'mini' + (pct >= 90 ? ' bad' : pct >= 75 ? ' warn' : ''));
      m.title = limitName(p[1]) + ' · ' + Math.round(pct) + '% · ' + untilText(p[1].resetsAt);
      m.appendChild(el('span', 'mini-l', p[0]));
      var bar = el('span', 'mini-bar'), fill = el('i'); fill.style.width = pct + '%'; bar.appendChild(fill); m.appendChild(bar);
      m.appendChild(el('span', 'mini-v', Math.round(pct) + '%'));
      box.appendChild(m);
    });
  }
  $('aimini').addEventListener('click', function () {
    var i = shown.findIndex(function (p) { return p.widgets.some(function (w) { return w.type === 'claude'; }); });
    if (i >= 0) pager.scrollTo({ top: i * pager.clientHeight, behavior: 'smooth' });
  });
  function untilText(iso) {
    if (!iso) return '';
    var t = new Date(iso), ms = t - Date.now();
    if (ms <= 0) return tr('Reset sekarang');
    var m = Math.round(ms / 60000), h = Math.floor(m / 60);
    if (h >= 24) return tr('Reset ') + t.toLocaleString(I ? I.locale() : [], { weekday: 'short', hour: '2-digit', minute: '2-digit' });
    return tr('Reset dalam ') + (h ? h + (I && I.getLang() === 'en' ? 'h ' : 'j ') : '') + (m % 60) + 'm' + tr(' · pukul ') + t.toLocaleTimeString(I ? I.locale() : [], { hour: '2-digit', minute: '2-digit' });
  }
  function renderAi() {
    var c = aiData && aiData.claude;
    var key = JSON.stringify([c, Math.floor(Date.now() / 60000), I && I.getLang()]); if (key === aiKey) return; aiKey = key;
    var box = $('ai'); if (!box) return; box.replaceChildren();
    if (!c) { box.appendChild(el('div', 'empty', tr('Memuatkan…'))); return; }
    var head = el('div', 'ai-head'); head.appendChild(el('b', null, 'Claude')); if (c.plan) head.appendChild(el('small', null, c.plan));
    box.appendChild(head);
    if (c.error) box.appendChild(el('div', 'notice', tr(c.error)));
    var limits = c.limits || [];
    if (!limits.length) { if (!c.error) box.appendChild(el('div', 'empty', tr('Tiada had dilaporkan.'))); return; }
    var grid = el('div', 'ai-grid');
    limits.forEach(function (l) {
      var pct = Math.max(0, Math.min(100, l.percent || 0));
      var m = el('div', 'meter' + (pct >= 90 ? ' bad' : pct >= 75 ? ' warn' : ''));
      m.appendChild(el('span', 'm-label', limitName(l)));
      var v = el('span', 'm-value', String(Math.round(pct))); v.appendChild(el('small', null, '%')); m.appendChild(v);
      m.appendChild(el('span', 'm-sub', untilText(l.resetsAt)));
      var bar = el('div', 'm-bar'), fill = el('i'); fill.style.width = pct + '%'; bar.appendChild(fill); m.appendChild(bar);
      grid.appendChild(m);
    });
    box.appendChild(grid);
    var foot = [c.extra != null ? tr('Extra usage hidup · ') + Math.round(c.extra) + '%' : null, c.checkedAt ? tr('Disemak ') + new Date(c.checkedAt).toLocaleTimeString(I ? I.locale() : [], { hour: '2-digit', minute: '2-digit' }) : null].filter(Boolean).join(' · ');
    if (foot) box.appendChild(el('div', 'ai-foot', foot));
  }

  function refreshVisible() {
    if (document.hidden) return;
    if (pageHas(current, 'windows') && !moving) loadWindows();
    if (pageHas(current, 'tabs') && !showing) loadTabs();
    if (pageHas(current, 'claude')) loadAi();
  }
  setInterval(function () { if (!document.hidden && pageHas(current, 'windows') && !moving) loadWindows(); }, 3000);
  setInterval(function () { if (!document.hidden && pageHas(current, 'tabs') && !showing) loadTabs(); }, 5000);
  setInterval(function () { if (!document.hidden) loadAi(); }, 60000);   // the top bar shows it on every page
  document.addEventListener('visibilitychange', function () { if (!document.hidden) { pollState(); refreshVisible(); loadLayout(); } });
  // ‹ › on a page that scrolls sideways (monitors, browser windows); each is enabled only while there is more that way
  var arrowUpdates = [];
  function arrows(box) {
    var prev = el('button', 'arrow prev', '‹'), next = el('button', 'arrow next', '›');
    prev.type = next.type = 'button'; prev.setAttribute('aria-label', tr('Ke kiri')); next.setAttribute('aria-label', tr('Ke kanan'));
    function update() {
      var max = box.scrollWidth - box.clientWidth;
      prev.disabled = box.scrollLeft <= 1;
      next.disabled = box.scrollLeft >= max - 1;
    }
    function go(dir) { box.scrollBy({ left: dir * box.clientWidth * 0.8, behavior: 'smooth' }); }
    prev.onclick = function () { go(-1); }; next.onclick = function () { go(1); };
    box.parentNode.appendChild(prev); box.parentNode.appendChild(next);
    box.addEventListener('scroll', update, { passive: true });
    arrowUpdates.push(update);
    if (window.ResizeObserver) new ResizeObserver(update).observe(box);
    new MutationObserver(update).observe(box, { childList: true, subtree: true });
    update();
  }
  build(layout);

  // ---------------------------------------------------------------- moving by itself: auto switch, back to the first page, overview, standby
  // all of it is set in the dashboard (Widget settings > Panel); a preview never moves or sleeps. Android's volume keys flip pages
  // and Back returns to the first page (the app calls onAndroidKey / onAndroidBack).
  var nav = { autoSwitch: 0, idleHome: 0, standby: 0 }, lastTouch = Date.now(), lastSwitch = Date.now(), standbyOn = false;
  function pageTo(i) { if (!pages.length) return; i = (i + pages.length) % pages.length; pager.scrollTo({ top: i * pager.clientHeight, behavior: 'smooth' }); }
  function wake() { lastTouch = Date.now(); if (standbyOn) { standbyOn = false; $('standby').hidden = true; } }
  ['pointerdown', 'touchstart', 'keydown', 'wheel'].forEach(function (t) { document.addEventListener(t, wake, { passive: true, capture: true }); });
  function overview(open) {
    var box = $('overview'); box.hidden = !open; if (!open) return;
    box.replaceChildren();
    var h = el('b', 'ov-title', tr('All pages')); box.appendChild(h);
    var grid = el('div', 'ov-grid');
    shown.forEach(function (p, i) {
      var b = el('button', 'ov-card' + (i === current ? ' on' : '')); b.type = 'button';
      b.appendChild(el('b', null, p.title)); b.appendChild(el('small', null, p.widgets.length + ' ' + tr(p.widgets.length === 1 ? 'widget' : 'widgets')));
      b.onclick = function () { overview(false); current = i; pager.scrollTop = i * pager.clientHeight; markPage(); }; grid.appendChild(b);
    });
    box.appendChild(grid);
    var close = el('button', 'ov-close', tr('Close')); close.type = 'button'; close.onclick = function () { overview(false); }; box.appendChild(close);
  }
  $('overBtn').onclick = function () { overview(true); };
  function navConfigure() {
    var n = (layout.settings && layout.settings.nav) || {};
    nav = { autoSwitch: PREVIEW ? 0 : n.autoSwitch | 0, idleHome: PREVIEW ? 0 : n.idleHome | 0, standby: PREVIEW ? 0 : n.standby | 0 };
    $('overBtn').hidden = pages.length < 2; lastSwitch = Date.now(); wake();
    if (!nav.autoSwitch) $('navcount').hidden = true;
  }
  window.onAndroidKey = function (k) { wake(); if (!$('overview').hidden) overview(false); pageTo(current + (k === 'prev' ? -1 : 1)); };
  window.onAndroidBack = function () { wake(); if (!$('overview').hidden) { overview(false); return; } if (current !== 0) pageTo(0); };
  setInterval(function () {
    if (document.hidden || PREVIEW) return;
    var now = Date.now(), idle = now - lastTouch;
    if (nav.standby && !standbyOn && idle >= nav.standby * 60000) {
      standbyOn = true; var s = $('standby'); s.hidden = false; $('standbyHint').textContent = tr('Touch to wake');
    }
    if (standbyOn) { $('standbyClock').textContent = new Date().toLocaleTimeString(I ? I.locale() : [], { hour: '2-digit', minute: '2-digit' }); return; }
    if (nav.idleHome && current !== 0 && idle >= nav.idleHome * 1000) { pageTo(0); lastTouch = now; }
    if (nav.autoSwitch && pages.length > 1) {
      var due = Math.max(lastSwitch, lastTouch) + nav.autoSwitch * 1000, left = Math.ceil((due - now) / 1000), c = $('navcount');
      if (left <= 0) { lastSwitch = now; pageTo(current + 1); left = nav.autoSwitch; }
      c.hidden = false; c.textContent = '⏭ ' + Math.max(0, left) + 's';
    }
  }, 1000);
  if (PREVIEW) try { parent.postMessage({ nookpad: 'ready' }, location.origin); } catch (_) {}
  loadLayout();
  // the other pages have their lists ready before the first swipe, instead of filling in after it
  setTimeout(function () { loadWindows(); loadTabs(); loadAi(); }, 800);
})();
