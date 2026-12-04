// Nookpad widgets for time and weather: calendar, next up, prayer times, pomodoro, focus history, stopwatch, quick timer,
// forecast and air quality. panel.js builds a widget with NookpadWidgets.make(type); the computer's settings (place, units,
// prayer method, pomodoro lengths) arrive through configure(). Weather and air quality come straight from Open-Meteo on the
// phone (no key, last data kept offline); the calendar comes from the agent, which reads the ICS addresses.
(function () {
  'use strict';
  var I = window.NookpadI18n || null;
  var tr = I ? I.tr : function (t) { return t; };
  var loc = function () { return I ? I.locale() : 'en-GB'; };
  var el = function (tag, cls, text) { var e = document.createElement(tag); if (cls) e.className = cls; if (text != null) e.textContent = text; return e; };
  var ctx = { api: null, toast: function () {} };
  var S = { place: null, units: 'c', prayer: 'jakim', pomodoroWork: 25, pomodoroShort: 5, pomodoroLong: 15, calendars: [], shortcuts: [], html: '', zones: [] };
  var live = [];   // the widgets on screen: { type, root, refresh(), tick() }

  function store(key, value) {
    try { if (value === undefined) return JSON.parse(localStorage.getItem(key) || 'null'); localStorage.setItem(key, JSON.stringify(value)); } catch (_) {}
    return null;
  }
  var pad = function (n) { return String(n).padStart(2, '0'); };
  var dayKey = function (d) { return d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate()); };
  var clock = function (d) { return d.toLocaleTimeString(loc(), { hour: '2-digit', minute: '2-digit' }); };
  function span(ms) {   // 4h 12m, 12m, 45s
    var s = Math.max(0, Math.round(ms / 1000)), h = Math.floor(s / 3600), m = Math.floor(s % 3600 / 60);
    return h ? h + 'h ' + m + 'm' : m ? m + 'm' : s + 's';
  }
  function mmss(ms) { var s = Math.max(0, Math.ceil(ms / 1000)); return pad(Math.floor(s / 60)) + ':' + pad(s % 60); }

  // a short beep, three times; the audio context is made on the first tap, which is when a phone allows it
  var audio = null;
  function unlockAudio() { try { if (!audio) audio = new (window.AudioContext || window.webkitAudioContext)(); if (audio.state === 'suspended') audio.resume(); } catch (_) {} }
  function beep() {
    try { if (navigator.vibrate) navigator.vibrate([200, 100, 200]); } catch (_) {}
    if (!audio) return;
    for (var i = 0; i < 3; i++) {
      var o = audio.createOscillator(), g = audio.createGain(), t = audio.currentTime + i * 0.35;
      o.frequency.value = 880; g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(0.25, t + 0.02); g.gain.exponentialRampToValueAtTime(0.0001, t + 0.28);
      o.connect(g); g.connect(audio.destination); o.start(t); o.stop(t + 0.3);
    }
  }
  document.addEventListener('pointerdown', unlockAudio, { once: false, passive: true });

  function shell(type, title) {
    var root = el('div', 'wgt wgt-' + type);
    if (title) root.appendChild(el('div', 'w-title', tr(title)));
    return root;
  }
  var needPlace = function () { return el('div', 'w-hint', tr('Set a place in the dashboard: Widget settings')); };
  function button(text, cls, fn) { var b = el('button', cls || '', tr(text)); b.type = 'button'; b.onclick = function (e) { e.stopPropagation(); unlockAudio(); fn(); }; return b; }

  // ---------------------------------------------------------------- weather (Open-Meteo)
  var WX = { data: null, air: null, at: 0, airAt: 0, busy: false };
  var CODES = [[0, '☀️', 'Clear'], [1, '🌤️', 'Mostly clear'], [2, '⛅', 'Partly cloudy'], [3, '☁️', 'Overcast'], [45, '🌫️', 'Fog'], [48, '🌫️', 'Fog'], [51, '🌦️', 'Drizzle'], [57, '🌦️', 'Drizzle'],
    [61, '🌧️', 'Rain'], [67, '🌧️', 'Rain'], [71, '❄️', 'Snow'], [77, '❄️', 'Snow'], [80, '🌧️', 'Showers'], [82, '🌧️', 'Showers'], [85, '❄️', 'Snow'], [86, '❄️', 'Snow'], [95, '⛈️', 'Thunderstorm']];
  function code(c) { var r = CODES[0]; CODES.forEach(function (x) { if (c >= x[0]) r = x; }); return r; }
  var temp = function (v) { return v == null ? '–' : Math.round(v) + '°'; };

  function wxKey() { return S.place ? S.place.lat + ',' + S.place.lon + ',' + S.units : ''; }
  function loadWx(force) {
    var key = wxKey(); if (!key || WX.busy) return;
    var saved = store('nookpad-wx');
    if (saved && saved.key === key && !WX.data) { WX.data = saved.data; WX.at = saved.at; WX.air = saved.air; WX.airAt = saved.airAt || 0; refreshType(['forecast', 'air']); }
    var wantF = live.some(function (w) { return w.type === 'forecast'; }), wantA = live.some(function (w) { return w.type === 'air'; });
    var now = Date.now(), jobs = [];
    var base = '?latitude=' + S.place.lat + '&longitude=' + S.place.lon + '&timezone=auto';
    if (wantF && (force || now - WX.at > 15 * 60000 || WX.key !== key)) jobs.push(fetch('https://api.open-meteo.com/v1/forecast' + base +
      '&current=temperature_2m,apparent_temperature,weather_code,is_day&hourly=temperature_2m,weather_code&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&forecast_days=7' +
      (S.units === 'f' ? '&temperature_unit=fahrenheit' : '')).then(function (r) { if (!r.ok) throw 0; return r.json(); }).then(function (d) { WX.data = d; WX.at = Date.now(); }));
    if (wantA && (force || now - WX.airAt > 15 * 60000 || WX.key !== key)) jobs.push(fetch('https://air-quality-api.open-meteo.com/v1/air-quality' + base +
      '&current=european_aqi,pm10,pm2_5,nitrogen_dioxide,ozone').then(function (r) { if (!r.ok) throw 0; return r.json(); }).then(function (d) { WX.air = d; WX.airAt = Date.now(); }));
    if (!jobs.length) return;
    WX.busy = true;
    Promise.all(jobs.map(function (j) { return j.catch(function () {}); })).then(function () {
      WX.busy = false; WX.key = key;
      store('nookpad-wx', { key: key, data: WX.data, at: WX.at, air: WX.air, airAt: WX.airAt });
      refreshType(['forecast', 'air']);
    });
  }

  function makeForecast() {
    var root = shell('forecast'), w = { type: 'forecast', root: root };
    w.refresh = function () {
      root.replaceChildren();
      if (!S.place) { root.appendChild(needPlace()); return; }
      var d = WX.data; if (!d) { root.appendChild(el('div', 'w-hint', tr('Loading…'))); return; }
      var cur = d.current || {}, c = code(cur.weather_code);
      var head = el('div', 'fc-head');
      head.appendChild(el('span', 'fc-ico', c[1]));
      var big = el('span', 'fc-temp', temp(cur.temperature_2m)); head.appendChild(big);
      var side = el('span', 'fc-side'); side.appendChild(el('b', null, tr(c[2]))); side.appendChild(el('small', null, S.place.name + ' · ' + tr('feels like') + ' ' + temp(cur.apparent_temperature))); head.appendChild(side);
      root.appendChild(head);
      var h = d.hourly || {}, hourly = el('div', 'fc-hourly'), now = Date.now();
      (h.time || []).forEach(function (t, i) {
        var at = new Date(t); if (at.getTime() < now - 30 * 60000 || hourly.children.length >= 12) return;
        var cell = el('div', 'fc-h'); cell.appendChild(el('small', null, at.toLocaleTimeString(loc(), { hour: 'numeric' })));
        cell.appendChild(el('span', null, code(h.weather_code[i])[1])); cell.appendChild(el('b', null, temp(h.temperature_2m[i]))); hourly.appendChild(cell);
      });
      root.appendChild(hourly);
      var daily = el('div', 'fc-daily'), dd = d.daily || {};
      (dd.time || []).forEach(function (t, i) {
        var row = el('div', 'fc-d'), day = new Date(t + 'T12:00');
        row.appendChild(el('span', 'fc-dn', i === 0 ? tr('Today') : day.toLocaleDateString(loc(), { weekday: 'short' })));
        row.appendChild(el('span', 'fc-di', code(dd.weather_code[i])[1]));
        var rain = dd.precipitation_probability_max && dd.precipitation_probability_max[i];
        row.appendChild(el('small', 'fc-dr', rain ? rain + '%' : ''));
        row.appendChild(el('span', 'fc-dt', temp(dd.temperature_2m_max[i]) + ' / ' + temp(dd.temperature_2m_min[i])));
        daily.appendChild(row);
      });
      root.appendChild(daily);
    };
    return w;
  }

  var AQI = [[20, 'Good', '#4ade80'], [40, 'Fair', '#a3e635'], [60, 'Moderate', '#facc15'], [80, 'Poor', '#fb923c'], [100, 'Very poor', '#f87171'], [1e9, 'Extremely poor', '#c084fc']];
  function makeAir() {
    var root = shell('air', 'Air quality'), w = { type: 'air', root: root };
    w.refresh = function () {
      root.replaceChildren(); root.appendChild(el('div', 'w-title', tr('Air quality')));
      if (!S.place) { root.appendChild(needPlace()); return; }
      var c = WX.air && WX.air.current; if (!c) { root.appendChild(el('div', 'w-hint', tr('Loading…'))); return; }
      var band = AQI.filter(function (b) { return c.european_aqi <= b[0]; })[0] || AQI[AQI.length - 1];
      var main = el('div', 'air-main'); var n = el('span', 'air-n', c.european_aqi == null ? '–' : String(Math.round(c.european_aqi))); n.style.color = band[2];
      main.appendChild(n); var lab = el('span', 'air-l'); lab.appendChild(el('b', null, tr(band[1]))); lab.appendChild(el('small', null, tr('European AQI') + ' · ' + S.place.name)); main.appendChild(lab);
      root.appendChild(main);
      var bar = el('div', 'air-bar'), fill = el('i'); fill.style.width = Math.min(100, (c.european_aqi || 0)) + '%'; fill.style.background = band[2]; bar.appendChild(fill); root.appendChild(bar);
      var grid = el('div', 'air-grid');
      [['PM2.5', c.pm2_5], ['PM10', c.pm10], ['O₃', c.ozone], ['NO₂', c.nitrogen_dioxide]].forEach(function (p) {
        var cell = el('div', 'air-c'); cell.appendChild(el('small', null, p[0])); cell.appendChild(el('b', null, p[1] == null ? '–' : Math.round(p[1]) + ' µg/m³')); grid.appendChild(cell);
      });
      root.appendChild(grid);
    };
    return w;
  }

  // ---------------------------------------------------------------- calendar and next up (the agent reads the ICS addresses)
  var CAL = { events: [], errors: [], configured: 0, at: 0, busy: false, ok: false };
  function loadCal(force) {
    if (!ctx.api || CAL.busy || !live.some(function (w) { return w.type === 'calendar' || w.type === 'nextup' || w.type === 'agenda'; })) return;
    if (!force && Date.now() - CAL.at < 120000) return;
    CAL.busy = true;
    ctx.api('/calendar', 'GET', 25000).then(function (d) {
      CAL.events = (d.events || []).map(function (e) { return { title: e.title, start: new Date(e.start), end: new Date(e.end), allDay: e.allDay, calendar: e.calendar, location: e.location }; });
      CAL.errors = d.errors || []; CAL.configured = d.configured || 0; CAL.at = Date.now(); CAL.ok = true; store('nookpad-cal', { at: CAL.at, events: d.events, errors: CAL.errors, configured: CAL.configured });
    }, function () { CAL.at = Date.now() - 90000; }).then(function () { CAL.busy = false; refreshType(['calendar', 'nextup', 'agenda']); });
  }
  (function restoreCal() {
    var s = store('nookpad-cal'); if (!s || !s.events) return;
    CAL.events = s.events.map(function (e) { return { title: e.title, start: new Date(e.start), end: new Date(e.end), allDay: e.allDay, calendar: e.calendar, location: e.location }; });
    CAL.errors = s.errors || []; CAL.configured = s.configured || 0; CAL.ok = true;
  })();
  var sameDay = function (a, b) { return a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate(); };
  function onDay(e, day) { var s = new Date(day.getFullYear(), day.getMonth(), day.getDate()), n = new Date(s.getTime() + 86400000); return e.start < n && (e.end > s || sameDay(e.start, day)); }
  function calHint(root) {
    if (!CAL.configured) { root.appendChild(el('div', 'w-hint', tr('Add a calendar address in the dashboard: Widget settings'))); return true; }
    return false;
  }

  function makeCalendar() {
    var root = shell('calendar'), w = { type: 'calendar', root: root }, shown = new Date(), picked = new Date();
    shown = new Date(shown.getFullYear(), shown.getMonth(), 1);
    var lastDay = dayKey(new Date());
    w.tick = function () { var k = dayKey(new Date()); if (k !== lastDay) { lastDay = k; shown = new Date(); shown = new Date(shown.getFullYear(), shown.getMonth(), 1); picked = new Date(); w.refresh(); } };
    w.refresh = function () {
      root.replaceChildren();
      var head = el('div', 'cal-head');
      head.appendChild(button('‹', 'cal-nav', function () { shown = new Date(shown.getFullYear(), shown.getMonth() - 1, 1); w.refresh(); }));
      var t = el('b', 'cal-title', shown.toLocaleDateString(loc(), { month: 'long', year: 'numeric' })); t.onclick = function () { shown = new Date(); shown = new Date(shown.getFullYear(), shown.getMonth(), 1); picked = new Date(); w.refresh(); };
      head.appendChild(t); head.appendChild(button('›', 'cal-nav', function () { shown = new Date(shown.getFullYear(), shown.getMonth() + 1, 1); w.refresh(); }));
      root.appendChild(head);
      var grid = el('div', 'cal-grid'), monday = new Date(2024, 0, 1);   // 1 Jan 2024 was a Monday
      for (var i = 0; i < 7; i++) grid.appendChild(el('small', 'cal-wd', new Date(monday.getTime() + i * 86400000).toLocaleDateString(loc(), { weekday: 'narrow' })));
      var first = new Date(shown.getFullYear(), shown.getMonth(), 1), lead = (first.getDay() + 6) % 7, today = new Date();
      for (var c = 0; c < lead; c++) grid.appendChild(el('span', 'cal-blank'));
      var days = new Date(shown.getFullYear(), shown.getMonth() + 1, 0).getDate();
      for (var d = 1; d <= days; d++) {
        (function (day) {
          var date = new Date(shown.getFullYear(), shown.getMonth(), day), has = CAL.events.some(function (e) { return onDay(e, date); });
          var cell = el('button', 'cal-d' + (sameDay(date, today) ? ' today' : '') + (sameDay(date, picked) ? ' picked' : '') + (has ? ' has' : ''), String(day)); cell.type = 'button';
          cell.onclick = function (e) { e.stopPropagation(); picked = date; w.refresh(); };
          grid.appendChild(cell);
        })(d);
      }
      root.appendChild(grid);
      var list = el('div', 'cal-list');
      if (!calHint(list)) {
        var evs = CAL.events.filter(function (e) { return onDay(e, picked); });
        list.appendChild(el('small', 'cal-lh', picked.toLocaleDateString(loc(), { weekday: 'long', day: 'numeric', month: 'short' })));
        if (!evs.length) list.appendChild(el('div', 'cal-none', tr('Nothing on this day')));
        evs.slice(0, 6).forEach(function (e) {
          var row = el('div', 'cal-e'); row.appendChild(el('small', null, e.allDay ? tr('All day') : clock(e.start))); row.appendChild(el('span', null, e.title)); list.appendChild(row);
        });
      }
      root.appendChild(list);
    };
    return w;
  }

  function makeNextUp() {
    var root = shell('nextup', 'Next up'), w = { type: 'nextup', root: root };
    w.tick = function () { if (Math.floor(Date.now() / 30000) !== w.last) w.refresh(); };
    w.refresh = function () {
      w.last = Math.floor(Date.now() / 30000);
      root.replaceChildren(); root.appendChild(el('div', 'w-title', tr('Next up')));
      if (calHint(root)) return;
      var now = new Date(), upcoming = CAL.events.filter(function (e) { return e.end > now && !(e.allDay && e.start < now && e.end - now < 1); })
        .sort(function (a, b) { return (a.start < now ? 0 : 1) - (b.start < now ? 0 : 1) || a.start - b.start; }).slice(0, 4);
      if (!upcoming.length) { root.appendChild(el('div', 'w-hint', CAL.errors.length ? CAL.errors[0] : tr('Nothing coming up'))); return; }
      var e0 = upcoming[0], when = e0.start <= now ? tr('now') : tr('in') + ' ' + span(e0.start - now);
      var main = el('div', 'nu-main'); main.appendChild(el('span', 'nu-when', when)); main.appendChild(el('b', 'nu-title', e0.title));
      main.appendChild(el('small', null, (e0.allDay ? tr('All day') : clock(e0.start) + ' – ' + clock(e0.end)) + (e0.location ? ' · ' + e0.location : ''))); root.appendChild(main);
      var more = el('div', 'nu-more');
      upcoming.slice(1).forEach(function (e) {
        var r = el('div', 'nu-r'); var day = sameDay(e.start, now) ? '' : e.start.toLocaleDateString(loc(), { weekday: 'short' }) + ' ';
        r.appendChild(el('small', null, e.allDay ? day + tr('All day') : day + clock(e.start))); r.appendChild(el('span', null, e.title)); more.appendChild(r);
      });
      root.appendChild(more);
    };
    return w;
  }

  // ---------------------------------------------------------------- prayer times (computed here, no internet)
  var RAD = Math.PI / 180, sin = function (d) { return Math.sin(d * RAD); }, cos = function (d) { return Math.cos(d * RAD); }, tan = function (d) { return Math.tan(d * RAD); };
  var asin = function (x) { return Math.asin(x) / RAD; }, acos = function (x) { return Math.acos(x) / RAD; }, atan2 = function (y, x) { return Math.atan2(y, x) / RAD; };
  var fix = function (a, n) { a = a - n * Math.floor(a / n); return a < 0 ? a + n : a; };
  var METHODS = { jakim: { fajr: 20, isha: 18, dhuhr: 1, maghrib: 1 }, mwl: { fajr: 18, isha: 17, dhuhr: 0, maghrib: 0 }, isna: { fajr: 15, isha: 15, dhuhr: 0, maghrib: 0 },
    egypt: { fajr: 19.5, isha: 17.5, dhuhr: 0, maghrib: 0 }, karachi: { fajr: 18, isha: 18, dhuhr: 0, maghrib: 0 }, makkah: { fajr: 18.5, ishaMin: 90, dhuhr: 0, maghrib: 0 } };
  function julian(y, m, d) { if (m <= 2) { y -= 1; m += 12; } var A = Math.floor(y / 100), B = 2 - A + Math.floor(A / 4); return Math.floor(365.25 * (y + 4716)) + Math.floor(30.6001 * (m + 1)) + d + B - 1524.5; }
  function sun(jd) {
    var D = jd - 2451545.0, g = fix(357.529 + 0.98560028 * D, 360), q = fix(280.459 + 0.98564736 * D, 360), L = fix(q + 1.915 * sin(g) + 0.020 * sin(2 * g), 360);
    var e = 23.439 - 0.00000036 * D, RA = fix(atan2(cos(e) * sin(L), cos(L)) / 15, 24);
    return { decl: asin(sin(e) * sin(L)), eqt: q / 15 - RA };
  }
  // the six times of one day as Dates; null when the sun does not rise or set far enough (high latitudes)
  function prayerDay(date, place, method) {
    var m = METHODS[method] || METHODS.jakim, lat = place.lat, lng = place.lon, tz = -date.getTimezoneOffset() / 60;
    var jd = julian(date.getFullYear(), date.getMonth() + 1, date.getDate()) - lng / 360;
    var noon = function (t) { return fix(12 - sun(jd + t).eqt, 24); };
    var angle = function (a, t, ccw) { var d = sun(jd + t).decl, x = (-sin(a) - sin(d) * sin(lat)) / (cos(d) * cos(lat)); return x < -1 || x > 1 ? NaN : noon(t) + (ccw ? -1 : 1) * acos(x) / 15; };
    var asr = function (t) { var d = sun(jd + t).decl; return angle(-Math.atan(1 / (1 + tan(Math.abs(lat - d)))) / RAD, t, false); };
    var t = { fajr: 5, sunrise: 6, dhuhr: 12, asr: 13, sunset: 18, isha: 18 };
    for (var i = 0; i < 2; i++) {
      t = { fajr: angle(m.fajr, t.fajr / 24, true), sunrise: angle(0.833, t.sunrise / 24, true), dhuhr: noon(t.dhuhr / 24) + m.dhuhr / 60, asr: asr(t.asr / 24),
        sunset: angle(0.833, t.sunset / 24, false), isha: m.ishaMin ? 0 : angle(m.isha, t.isha / 24, false) };
    }
    var maghrib = t.sunset + m.maghrib / 60; if (m.ishaMin) t.isha = maghrib + m.ishaMin / 60;
    var base = new Date(date.getFullYear(), date.getMonth(), date.getDate()), shift = tz - lng / 15;
    var at = function (h) { return isNaN(h) ? null : new Date(base.getTime() + Math.round((fix(h + shift, 24)) * 3600000)); };
    return { fajr: at(t.fajr), sunrise: at(t.sunrise), dhuhr: at(t.dhuhr), asr: at(t.asr), maghrib: at(maghrib), isha: at(t.isha) };
  }
  var PRAYERS = [['fajr', 'Fajr'], ['sunrise', 'Sunrise'], ['dhuhr', 'Dhuhr'], ['asr', 'Asr'], ['maghrib', 'Maghrib'], ['isha', 'Isha']];
  function makePrayer() {
    var root = shell('prayer'), w = { type: 'prayer', root: root }, built = '';
    w.tick = function () { w.refresh(true); };
    w.refresh = function (soft) {
      var now = new Date();
      if (!S.place) { if (built !== 'x') { root.replaceChildren(el('div', 'w-title', tr('Prayer times')), needPlace()); built = 'x'; } return; }
      var today = prayerDay(now, S.place, S.prayer);
      var list = PRAYERS.filter(function (p) { return today[p[0]]; }).map(function (p) { return { id: p[0], name: p[1], at: today[p[0]] }; });
      var next = list.filter(function (p) { return p.at > now; })[0], tomorrow = false;
      if (!next) { var tm = prayerDay(new Date(now.getTime() + 86400000), S.place, S.prayer); if (tm.fajr) { next = { id: 'fajr', name: 'Fajr', at: tm.fajr }; tomorrow = true; } }
      var key = dayKey(now) + (next ? next.id + tomorrow : '') + S.prayer + S.place.name + (I ? I.getLang() : '');
      if (soft && key === built) { var cd = root.querySelector('.pr-cd'); if (cd && next) cd.textContent = span(next.at - now); return; }
      built = key; root.replaceChildren(el('div', 'w-title', tr('Prayer times') + ' · ' + S.place.name));
      if (next) {
        var main = el('div', 'pr-main'); main.appendChild(el('small', null, tr('Next') + ' · ' + tr(next.name))); main.appendChild(el('b', 'pr-time', clock(next.at)));
        var c = el('span', 'pr-in'); c.appendChild(document.createTextNode(tr('in') + ' ')); c.appendChild(el('span', 'pr-cd', span(next.at - now))); main.appendChild(c); root.appendChild(main);
      }
      var rows = el('div', 'pr-list');
      list.forEach(function (p) {
        var r = el('div', 'pr-r' + (next && !tomorrow && p.id === next.id ? ' next' : '') + (p.at <= now ? ' past' : '')); r.appendChild(el('span', null, tr(p.name))); r.appendChild(el('b', null, clock(p.at))); rows.appendChild(r);
      });
      root.appendChild(rows);
    };
    return w;
  }

  // ---------------------------------------------------------------- pomodoro and focus history
  var FOCUS_KEY = 'nookpad-focus', POMO_KEY = 'nookpad-pomo';
  function logFocus(minutes) {
    var log = store(FOCUS_KEY) || []; log.push({ d: dayKey(new Date()), m: minutes, t: Date.now() });
    store(FOCUS_KEY, log.filter(function (x) { return Date.now() - x.t < 120 * 86400000; }));
    refreshType(['focus']);
  }
  var phaseMs = function (p) { return (p === 'work' ? S.pomodoroWork : p === 'short' ? S.pomodoroShort : S.pomodoroLong) * 60000; };
  function pomoState() { var s = store(POMO_KEY); return s && s.phase ? s : { phase: 'work', running: false, left: phaseMs('work'), endAt: 0, cycle: 0 }; }

  function makePomodoro() {
    var root = shell('pomodoro'), w = { type: 'pomodoro', root: root };
    var ring = el('div', 'po-ring'), svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg'); svg.setAttribute('viewBox', '0 0 100 100');
    var track = document.createElementNS(svg.namespaceURI, 'circle'), arc = document.createElementNS(svg.namespaceURI, 'circle');
    [track, arc].forEach(function (c) { c.setAttribute('cx', 50); c.setAttribute('cy', 50); c.setAttribute('r', 44); c.setAttribute('fill', 'none'); c.setAttribute('stroke-width', 7); });
    track.setAttribute('class', 'po-track'); arc.setAttribute('class', 'po-arc'); arc.setAttribute('stroke-linecap', 'round'); arc.setAttribute('transform', 'rotate(-90 50 50)');
    var C = 2 * Math.PI * 44; arc.setAttribute('stroke-dasharray', C); svg.appendChild(track); svg.appendChild(arc); ring.appendChild(svg);
    var mid = el('div', 'po-mid'), time = el('b', 'po-time', '25:00'), phase = el('small', 'po-phase'); mid.appendChild(time); mid.appendChild(phase); ring.appendChild(mid);
    var dots = el('div', 'po-dots'), ctl = el('div', 'po-ctl');
    var go = button('Start', 'primary', function () {
      var s = pomoState(); if (s.running) { s.left = Math.max(0, s.endAt - Date.now()); s.running = false; } else { s.endAt = Date.now() + s.left; s.running = true; }
      store(POMO_KEY, s); w.refresh();
    });
    var skip = button('Skip', '', function () { advance(pomoState(), false); w.refresh(); });
    var reset = button('Reset', '', function () { store(POMO_KEY, { phase: 'work', running: false, left: phaseMs('work'), endAt: 0, cycle: 0 }); w.refresh(); });
    ctl.appendChild(go); ctl.appendChild(skip); ctl.appendChild(reset);
    root.appendChild(ring); root.appendChild(dots); root.appendChild(ctl);
    function advance(s, finished) {   // the next phase waits to be started
      if (s.phase === 'work') { if (finished) logFocus(Math.round(phaseMs('work') / 60000)); s.cycle = (s.cycle || 0) + 1; s.phase = s.cycle % 4 === 0 ? 'long' : 'short'; }
      else s.phase = 'work';
      s.running = false; s.left = phaseMs(s.phase); s.endAt = 0; store(POMO_KEY, s);
    }
    w.tick = function () {
      var s = pomoState();
      if (s.running && Date.now() >= s.endAt) { beep(); ctx.toast(tr(s.phase === 'work' ? 'Focus session done. Take a break.' : 'Break over. Back to focus.')); advance(s, true); w.refresh(); return; }
      var left = s.running ? s.endAt - Date.now() : s.left, total = phaseMs(s.phase);
      time.textContent = mmss(left); arc.setAttribute('stroke-dashoffset', C * (1 - Math.max(0, Math.min(1, left / total))));
    };
    w.refresh = function () {
      var s = pomoState(); phase.textContent = tr(s.phase === 'work' ? 'Focus' : s.phase === 'short' ? 'Short break' : 'Long break');
      root.dataset.phase = s.phase; root.classList.toggle('running', !!s.running); go.textContent = tr(s.running ? 'Pause' : 'Start');
      dots.replaceChildren(); for (var i = 0; i < 4; i++) dots.appendChild(el('i', i < (s.cycle || 0) % 4 || (s.phase === 'long') ? 'on' : ''));
      w.tick();
    };
    return w;
  }

  function makeFocus() {
    var root = shell('focus', 'Focus history'), w = { type: 'focus', root: root };
    w.refresh = function () {
      root.replaceChildren(); root.appendChild(el('div', 'w-title', tr('Focus history')));
      var log = store(FOCUS_KEY) || [], per = {}; log.forEach(function (x) { per[x.d] = (per[x.d] || 0) + x.m; });
      var now = new Date(), today = per[dayKey(now)] || 0, sessions = log.filter(function (x) { return x.d === dayKey(now); }).length, week = 0, streak = 0;
      var days = []; for (var i = 6; i >= 0; i--) { var d = new Date(now.getFullYear(), now.getMonth(), now.getDate() - i); days.push({ d: d, m: per[dayKey(d)] || 0 }); week += per[dayKey(d)] || 0; }
      for (var j = per[dayKey(now)] ? 0 : 1; ; j++) { var dd = new Date(now.getFullYear(), now.getMonth(), now.getDate() - j); if (per[dayKey(dd)]) streak++; else break; }   // today may still be empty
      var hm = function (m) { return m >= 60 ? Math.floor(m / 60) + 'h ' + (m % 60) + 'm' : m + 'm'; };
      var main = el('div', 'fo-main'); main.appendChild(el('b', 'fo-n', hm(today))); main.appendChild(el('small', null, tr('today') + ' · ' + sessions + ' ' + tr(sessions === 1 ? 'session' : 'sessions'))); root.appendChild(main);
      var max = Math.max.apply(null, days.map(function (x) { return x.m; }).concat([30])), bars = el('div', 'fo-bars');
      days.forEach(function (x, i) { var b = el('div', 'fo-b' + (i === 6 ? ' today' : '')), f = el('i'); f.style.height = Math.round(100 * x.m / max) + '%'; b.title = hm(x.m); b.appendChild(f); b.appendChild(el('small', null, x.d.toLocaleDateString(loc(), { weekday: 'narrow' }))); bars.appendChild(b); });
      root.appendChild(bars);
      var foot = el('div', 'fo-foot'); foot.appendChild(el('small', null, tr('7 days') + ' · ' + hm(week))); foot.appendChild(el('small', null, tr('Streak') + ' · ' + streak + ' ' + tr(streak === 1 ? 'day' : 'days'))); root.appendChild(foot);
    };
    return w;
  }

  // ---------------------------------------------------------------- stopwatch and quick timer
  var SW_KEY = 'nookpad-sw', QT_KEY = 'nookpad-qt';
  function makeStopwatch() {
    var root = shell('stopwatch', 'Stopwatch'), w = { type: 'stopwatch', root: root };
    var time = el('b', 'sw-time', '00:00.0'), ctl = el('div', 'sw-ctl'), laps = el('div', 'sw-laps');
    var st = function () { return store(SW_KEY) || { running: false, startAt: 0, acc: 0, laps: [] }; };
    var elapsed = function (s) { return s.acc + (s.running ? Date.now() - s.startAt : 0); };
    var go = button('Start', 'primary', function () { var s = st(); if (s.running) { s.acc = elapsed(s); s.running = false; } else { s.startAt = Date.now(); s.running = true; } store(SW_KEY, s); w.refresh(); });
    var lap = button('Lap', '', function () { var s = st(); if (!s.running) return; s.laps.push(elapsed(s)); store(SW_KEY, s); w.refresh(); });
    var reset = button('Reset', '', function () { store(SW_KEY, { running: false, startAt: 0, acc: 0, laps: [] }); w.refresh(); });
    ctl.appendChild(go); ctl.appendChild(lap); ctl.appendChild(reset); root.appendChild(time); root.appendChild(ctl); root.appendChild(laps);
    var fmt = function (ms) { var t = Math.floor(ms / 100), s = Math.floor(t / 10), m = Math.floor(s / 60); return (m >= 60 ? Math.floor(m / 60) + ':' + pad(m % 60) : pad(m)) + ':' + pad(s % 60) + '.' + (t % 10); };
    w.tick = function () { time.textContent = fmt(elapsed(st())); };
    w.refresh = function () {
      var s = st(); go.textContent = tr(s.running ? 'Stop' : 'Start'); root.classList.toggle('running', s.running); laps.replaceChildren();
      s.laps.slice().reverse().slice(0, 5).forEach(function (l, i, a) { var n = s.laps.length - i, prev = s.laps[n - 2] || 0, r = el('div', 'sw-l'); r.appendChild(el('small', null, '#' + n)); r.appendChild(el('span', null, '+' + fmt(l - prev))); r.appendChild(el('b', null, fmt(l))); laps.appendChild(r); });
      w.tick();
    };
    return w;
  }

  function makeTimer() {
    var root = shell('timer', 'Quick timer'), w = { type: 'timer', root: root };
    var time = el('b', 'qt-time', '05:00'), bar = el('div', 'qt-bar'), fill = el('i'), presets = el('div', 'qt-presets'), ctl = el('div', 'qt-ctl');
    bar.appendChild(fill);
    var st = function () { return store(QT_KEY) || { running: false, total: 300000, left: 300000, endAt: 0 }; };
    var set = function (min) { store(QT_KEY, { running: false, total: min * 60000, left: min * 60000, endAt: 0 }); w.refresh(); };
    [1, 5, 10, 15, 30, 60].forEach(function (m) { var b = el('button', 'qt-p', m + 'm'); b.type = 'button'; b.onclick = function (e) { e.stopPropagation(); unlockAudio(); set(m); }; presets.appendChild(b); });
    var go = button('Start', 'primary', function () { var s = st(); if (s.running) { s.left = Math.max(0, s.endAt - Date.now()); s.running = false; } else { if (s.left <= 0) s.left = s.total; s.endAt = Date.now() + s.left; s.running = true; } store(QT_KEY, s); w.refresh(); });
    var plus = button('+1m', '', function () { var s = st(); if (s.running) s.endAt += 60000; else s.left += 60000; s.total += 60000; store(QT_KEY, s); w.refresh(); });
    var reset = button('Reset', '', function () { var s = st(); s.running = false; s.left = s.total; store(QT_KEY, s); w.refresh(); });
    ctl.appendChild(go); ctl.appendChild(plus); ctl.appendChild(reset);
    root.appendChild(time); root.appendChild(bar); root.appendChild(presets); root.appendChild(ctl);
    w.tick = function () {
      var s = st();
      if (s.running && Date.now() >= s.endAt) { s.running = false; s.left = 0; store(QT_KEY, s); beep(); ctx.toast(tr('Timer finished')); w.refresh(); root.classList.add('done'); setTimeout(function () { root.classList.remove('done'); }, 4000); return; }
      var left = s.running ? s.endAt - Date.now() : s.left; time.textContent = mmss(left); fill.style.width = Math.max(0, Math.min(100, 100 * left / s.total)) + '%';
    };
    w.refresh = function () { var s = st(); go.textContent = tr(s.running ? 'Pause' : 'Start'); root.classList.toggle('running', s.running); w.tick(); };
    return w;
  }

  // ---------------------------------------------------------------- computer tools (the agent answers: processes, volume, batteries, on air, shortcuts)
  // each one asks its own path every few seconds while the page is visible; "unsupported" is said once, plainly
  function feed(w, path, every, fn) {
    var last = 0, busy = false, prev = w.tick;
    w.tick = function () {
      if (prev) prev();
      if (busy || !ctx.api || Date.now() - last < every || (w.root.offsetParent === null && last)) return;
      busy = true; last = Date.now();
      ctx.api(path, 'GET', 9000).then(function (d) { w.data = d; w.err = null; }, function () { w.err = true; })
        .then(function () { busy = false; w.refresh(); });
    };
    w.reload = function () { last = 0; };
    w.bodyOf = function (title) { // the common head: clears, adds the title, and says when it cannot show
      root_reset(w, title);
      if (w.err && !w.data) { w.root.appendChild(el('div', 'w-hint', tr('No connection to the computer'))); return false; }
      if (!w.data) { w.root.appendChild(el('div', 'w-hint', tr('Loading…'))); return false; }
      if (w.data.supported === false) { w.root.appendChild(el('div', 'w-hint', tr('Works on macOS for now'))); return false; }
      return true;
    };
  }
  function root_reset(w, title) { w.root.replaceChildren(); w.root.appendChild(el('div', 'w-title', tr(title))); }
  function post(path) { return ctx.api(path, 'POST', 9000).then(function (d) { if (d && d.ok === false) ctx.toast(tr(d.error || 'Failed')); return d; }, function () { ctx.toast(tr('No connection to the computer')); }); }

  function makeProcesses() {
    var root = shell('processes', 'Processes'), w = { type: 'processes', root: root }, armed = null, armTimer = 0;
    feed(w, '/processes', 4000);
    w.refresh = function () {
      if (!w.bodyOf('Processes')) return;
      var list = el('div', 'pr-list');
      (w.data.items || []).forEach(function (p) {
        var row = el('div', 'ps-row'); row.appendChild(el('span', 'ps-name', p.name));
        row.appendChild(el('small', 'ps-cpu', p.cpu.toFixed(1) + '%')); row.appendChild(el('small', 'ps-mem', p.memMb >= 1024 ? (p.memMb / 1024).toFixed(1) + ' GB' : p.memMb + ' MB'));
        if (!p.protected) {
          var b = el('button', 'ps-end' + (armed === p.pid ? ' armed' : ''), tr(armed === p.pid ? 'Sure?' : 'End')); b.type = 'button';
          b.onclick = function (e) {
            e.stopPropagation();
            if (armed !== p.pid) { armed = p.pid; clearTimeout(armTimer); armTimer = setTimeout(function () { armed = null; w.refresh(); }, 3000); w.refresh(); return; }
            armed = null; post('/processes/end?pid=' + p.pid).then(function () { w.reload(); });
          };
          row.appendChild(b);
        } else row.appendChild(el('small', 'ps-lock', '🔒'));
        list.appendChild(row);
      });
      root.appendChild(list);
    };
    return w;
  }

  function makeVolume() {
    var root = shell('volume', 'Volume'), w = { type: 'volume', root: root }, dragging = false, sendT = 0;
    feed(w, '/volume', 3000);
    w.refresh = function () {
      if (dragging) return;
      if (!w.bodyOf('Volume')) return;
      var d = w.data, big = el('b', 'vo-n', d.muted ? tr('Muted') : d.level + '%'); root.appendChild(big);
      var r = el('input', 'vo-range'); r.type = 'range'; r.min = 0; r.max = 100; r.value = d.level; r.style.setProperty('--p', d.level + '%');
      r.oninput = function () { dragging = true; big.textContent = r.value + '%'; r.style.setProperty('--p', r.value + '%'); clearTimeout(sendT); sendT = setTimeout(function () { post('/volume/set?level=' + r.value + '&muted=false'); }, 120); };
      r.onchange = function () { clearTimeout(sendT); post('/volume/set?level=' + r.value + '&muted=false').then(function () { dragging = false; w.reload(); }); };
      r.onpointerdown = function (e) { e.stopPropagation(); }; r.onclick = function (e) { e.stopPropagation(); };
      root.appendChild(r);
      root.appendChild(button(d.muted ? 'Unmute' : 'Mute', d.muted ? 'primary' : '', function () { post('/volume/set?muted=' + (!d.muted)).then(function () { w.reload(); }); }));
    };
    return w;
  }

  function makeBatteries() {
    var root = shell('batteries', 'Batteries'), w = { type: 'batteries', root: root };
    feed(w, '/batteries', 30000);
    w.refresh = function () {
      if (!w.bodyOf('Batteries')) return;
      if (!(w.data.items || []).length) { root.appendChild(el('div', 'w-hint', tr('No batteries found'))); return; }
      var list = el('div', 'ba-list');
      w.data.items.forEach(function (b) {
        var row = el('div', 'ba-row' + (b.percent <= 20 ? ' low' : '')); row.appendChild(el('span', 'ba-name', (b.kind === 'mac' ? '💻 ' : '') + b.name));
        var bar = el('div', 'ba-bar'), f = el('i'); f.style.width = b.percent + '%'; bar.appendChild(f); row.appendChild(bar);
        row.appendChild(el('b', 'ba-pct', b.percent + '%' + (b.charging ? ' ⚡' : ''))); list.appendChild(row);
      });
      root.appendChild(list);
    };
    return w;
  }

  function makeOnAir() {
    var root = shell('onair', 'On air'), w = { type: 'onair', root: root };
    feed(w, '/onair', 2500);
    w.refresh = function () {
      if (!w.bodyOf('On air')) return;
      var d = w.data, on = d.mic || d.camera; root.classList.toggle('live', on);
      var big = el('b', 'oa-big', tr(on ? 'ON AIR' : 'Off air')); root.appendChild(big);
      var chips = el('div', 'oa-chips');
      [['🎙', 'Microphone', d.mic], ['📷', 'Camera', d.camera]].forEach(function (c) { var x = el('span', 'oa-chip' + (c[2] ? ' on' : ''), c[0] + ' ' + tr(c[1])); chips.appendChild(x); });
      root.appendChild(chips);
    };
    return w;
  }

  function shortcutGrid(w, list, empty) {
    var grid = el('div', 'sc-grid');
    if (!list.length) { w.root.appendChild(el('div', 'w-hint', tr(empty))); return; }
    list.forEach(function (x) {
      var b = el('button', 'sc-btn sc-' + x.s.kind); b.type = 'button'; b.appendChild(el('span', 'sc-ic', x.s.icon || ICON[x.s.kind] || '▶')); b.appendChild(el('b', null, x.s.label)); if (x.s.color) b.style.setProperty('--key', x.s.color);
      b.onclick = function (e) { e.stopPropagation(); b.classList.add('hit'); setTimeout(function () { b.classList.remove('hit'); }, 300); post('/shortcuts/run?index=' + x.i); };
      grid.appendChild(b);
    });
    w.root.appendChild(grid);
  }
  var ICON = { app: '🚀', url: '🌐', media: '🎵', volume: '🔊', keys: '⌨️', system: '🌙' };
  function makeShortcuts() {
    var root = shell('shortcuts', 'Shortcuts'), w = { type: 'shortcuts', root: root };
    w.refresh = function () { root_reset(w, 'Shortcuts'); shortcutGrid(w, S.shortcuts.map(function (s, i) { return { s: s, i: i }; }), 'Add shortcuts in the dashboard: Widget settings'); };
    return w;
  }
  function makeAppConsole() {
    var root = shell('appconsole', 'App console'), w = { type: 'appconsole', root: root };
    feed(w, '/frontmost', 2500);
    w.refresh = function () {
      if (!w.bodyOf('App console')) return;
      var app = w.data.app || '', mine = S.shortcuts.map(function (s, i) { return { s: s, i: i }; }).filter(function (x) { return x.s.app && app && x.s.app.toLowerCase() === app.toLowerCase(); });
      root.appendChild(el('b', 'ac-app', app || '–'));
      shortcutGrid(w, mine, 'No shortcuts for this app. Give a shortcut an app name in the dashboard.');
    };
    return w;
  }

  function makeDeck() {
    var root = shell('deck', 'Control deck'), w = { type: 'deck', root: root };
    var grid = el('div', 'sc-grid');
    [['🔇', 'Emergency mute', 'emergency', 'danger'], ['🎙', 'Mics off', 'micsoff', ''], ['🎤', 'Mics on', 'micson', ''], ['🌙', 'Sleep display', 'sleepdisplay', '']].forEach(function (d) {
      var b = el('button', 'sc-btn ' + d[3]); b.type = 'button'; b.appendChild(el('span', 'sc-ic', d[0])); b.appendChild(el('b', null, tr(d[1])));
      b.onclick = function (e) { e.stopPropagation(); b.classList.add('hit'); setTimeout(function () { b.classList.remove('hit'); }, 300); post('/deck/' + d[2]).then(function (r) { if (r && r.ok) ctx.toast(tr(d[1]) + ' ✓'); }); };
      grid.appendChild(b);
    });
    root.appendChild(grid);
    w.refresh = function () {};
    return w;
  }
  // a page of the person's own HTML, in a sandbox: it can run script and draw, but it is a stranger to the panel (no cookies, no storage,
  // no access to the agent or the phone key) and cannot navigate the panel away
  function makeHtml() {
    var root = shell('html', ''), w = { type: 'html', root: root }, frame = null, shownHtml = null;
    w.refresh = function () {
      if (shownHtml === S.html && frame) return;
      shownHtml = S.html; root.replaceChildren();
      if (!S.html) { root.appendChild(el('div', 'w-hint', tr('Add your HTML in the dashboard: Widget settings'))); frame = null; return; }
      frame = el('iframe', 'html-frame'); frame.title = tr('Custom HTML'); frame.setAttribute('sandbox', 'allow-scripts');
      frame.setAttribute('referrerpolicy', 'no-referrer');
      frame.srcdoc = '<!doctype html><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta http-equiv="Content-Security-Policy" content="default-src \'none\'; script-src \'unsafe-inline\'; style-src \'unsafe-inline\'; img-src data: https:; media-src data: https:; font-src data: https:">' +
        '<style>html,body{margin:0;height:100%;background:transparent;color:#fff;font:14px -apple-system,system-ui,sans-serif}</style>' + S.html;
      root.appendChild(frame);
    };
    return w;
  }

  function makeMic() {
    var root = shell('mic', 'Microphone'), w = { type: 'mic', root: root }, inUse = false, lastUse = 0, busy = false;
    feed(w, '/mic', 2000);
    var base = w.tick;
    w.tick = function () {   // the same ticker also asks whether an app is listening, every few seconds
      base();
      if (!busy && ctx.api && Date.now() - lastUse > 3000 && w.data && w.data.supported !== false) {
        busy = true; lastUse = Date.now();
        ctx.api('/onair', 'GET', 6000).then(function (d) { var now = !!(d && d.mic); if (now !== inUse) { inUse = now; w.refresh(); } }, function () {}).then(function () { busy = false; });
      }
    };
    w.refresh = function () {
      if (!w.bodyOf('Microphone')) return;
      var muted = w.data.muted; root.classList.toggle('muted', muted);
      var b = el('button', 'mi-btn' + (muted ? ' off' : '')); b.type = 'button';
      b.appendChild(el('span', 'mi-ic', muted ? '🔇' : '🎙')); b.appendChild(el('b', null, tr(muted ? 'Muted' : 'Live')));
      b.onclick = function (e) { e.stopPropagation(); post('/mic/set?muted=' + (!muted)).then(function (r) { if (r && r.supported) { w.data = r; w.refresh(); } w.reload(); }); };
      root.appendChild(b);
      root.appendChild(el('small', 'mi-note', muted ? tr('Every app hears silence') : inUse ? tr('An app is using the microphone') : tr('No app is using it')));
    };
    return w;
  }

  // ---------------------------------------------------------------- clocks, quote, checklist, note, counter, time progress (all on the phone)
  function makeClock() {
    var root = shell('clock', ''), w = { type: 'clock', root: root }, t = el('b', 'cl-time'), d = el('small', 'cl-date'), lastT = '', lastD = '';
    root.appendChild(t); root.appendChild(d);
    w.tick = function () {
      var n = new Date(), a = n.toLocaleTimeString(loc(), { hour: '2-digit', minute: '2-digit', second: '2-digit' }), b = n.toLocaleDateString(loc(), { weekday: 'long', day: 'numeric', month: 'long' });
      if (a !== lastT) { lastT = a; t.textContent = a; } if (b !== lastD) { lastD = b; d.textContent = b; }
    };
    w.refresh = function () { lastT = lastD = ''; w.tick(); };
    return w;
  }

  function makeWorldClock() {
    var root = shell('worldclock', 'World clock'), w = { type: 'worldclock', root: root }, last = '';
    w.tick = function () {
      var n = new Date(), key = n.getMinutes() + ':' + S.zones.length; if (key === last) return; last = key;
      var title = root.firstChild; root.replaceChildren(title);
      if (!S.zones.length) { root.appendChild(el('div', 'w-hint', tr('Add cities in the dashboard: Widget settings'))); return; }
      var list = el('div', 'wc-list'); root.appendChild(list);
      S.zones.forEach(function (z) {
        var row = el('div', 'wc-row'), time = '', day = '';
        try {
          time = n.toLocaleTimeString(loc(), { hour: '2-digit', minute: '2-digit', timeZone: z.tz });
          var there = n.toLocaleDateString('en-CA', { timeZone: z.tz }), here = n.toLocaleDateString('en-CA');
          day = there === here ? tr('Today') : there > here ? tr('Tomorrow') : tr('Yesterday');
        } catch (_) { time = '–'; }
        row.appendChild(el('span', 'wc-name', z.name)); row.appendChild(el('small', null, day)); row.appendChild(el('b', null, time)); list.appendChild(row);
      });
    };
    w.refresh = function () { last = ''; w.tick(); };
    return w;
  }

  function makeAnalog() {
    var root = shell('analog', ''), w = { type: 'analog', root: root }, NS = 'http://www.w3.org/2000/svg';
    var svg = document.createElementNS(NS, 'svg'); svg.setAttribute('viewBox', '0 0 100 100'); svg.setAttribute('class', 'an-face');
    var face = document.createElementNS(NS, 'circle'); face.setAttribute('cx', 50); face.setAttribute('cy', 50); face.setAttribute('r', 46); face.setAttribute('class', 'an-ring'); svg.appendChild(face);
    for (var i = 0; i < 12; i++) { var a = i * Math.PI / 6, m = document.createElementNS(NS, 'line'), r1 = i % 3 ? 41 : 38; m.setAttribute('x1', 50 + r1 * Math.sin(a)); m.setAttribute('y1', 50 - r1 * Math.cos(a)); m.setAttribute('x2', 50 + 44 * Math.sin(a)); m.setAttribute('y2', 50 - 44 * Math.cos(a)); m.setAttribute('class', 'an-tick'); svg.appendChild(m); }
    function hand(cls, len) { var l = document.createElementNS(NS, 'line'); l.setAttribute('x1', 50); l.setAttribute('y1', 50); l.setAttribute('x2', 50); l.setAttribute('y2', 50 - len); l.setAttribute('class', cls); svg.appendChild(l); return l; }
    var hh = hand('an-h', 24), mh = hand('an-m', 34), sh = hand('an-s', 38);
    root.appendChild(svg);
    w.tick = function () {
      var n = new Date(), s = n.getSeconds() + n.getMilliseconds() / 1000, m = n.getMinutes() + s / 60, h = n.getHours() % 12 + m / 60;
      hh.setAttribute('transform', 'rotate(' + h * 30 + ' 50 50)'); mh.setAttribute('transform', 'rotate(' + m * 6 + ' 50 50)'); sh.setAttribute('transform', 'rotate(' + s * 6 + ' 50 50)');
    };
    w.refresh = w.tick;
    return w;
  }

  var QUOTES = [
    ['The secret of getting ahead is getting started.', 'Mark Twain'], ['Well done is better than well said.', 'Benjamin Franklin'], ['What we do every day matters more than what we do once in a while.', 'Gretchen Rubin'],
    ['Simplicity is the ultimate sophistication.', 'Leonardo da Vinci'], ['It always seems impossible until it is done.', 'Nelson Mandela'], ['Small steps, every day.', ''],
    ['The best way out is always through.', 'Robert Frost'], ['Do what you can, with what you have, where you are.', 'Theodore Roosevelt'], ['You do not rise to the level of your goals; you fall to the level of your systems.', 'James Clear'],
    ['Quality is not an act, it is a habit.', 'Aristotle'], ['Stay hungry, stay foolish.', 'Stewart Brand'], ['Make it work, make it right, make it fast.', 'Kent Beck'],
    ['The journey of a thousand miles begins with a single step.', 'Lao Tzu'], ['Energy and persistence conquer all things.', 'Benjamin Franklin'], ['Focus on being productive instead of busy.', 'Tim Ferriss'],
    ['A little progress each day adds up to big results.', ''], ['Action is the foundational key to all success.', 'Pablo Picasso'], ['Rest is not idleness.', 'John Lubbock'],
    ['Done is better than perfect.', 'Sheryl Sandberg'], ['The only way to do great work is to love what you do.', 'Steve Jobs'], ['Patience is bitter, but its fruit is sweet.', 'Aristotle'],
    ['Slow is smooth, smooth is fast.', ''], ['Begin anywhere.', 'John Cage'], ['Courage is grace under pressure.', 'Ernest Hemingway'], ['Perfection is achieved when there is nothing left to take away.', 'Antoine de Saint-Exupéry'],
    ['First, solve the problem. Then, write the code.', 'John Johnson'], ['Whatever you are, be a good one.', 'Abraham Lincoln'], ['Every day is a new beginning.', ''], ['Think big, start small.', ''], ['Breathe. You have got this.', '']
  ];
  function makeQuote() {
    var root = shell('quote', ''), w = { type: 'quote', root: root }, q = el('p', 'qu-text'), by = el('small', 'qu-by'), shownDay = '';
    root.appendChild(q); root.appendChild(by);
    w.tick = function () {
      var k = dayKey(new Date()); if (k === shownDay) return; shownDay = k;
      var n = new Date(), idx = (n.getFullYear() * 372 + n.getMonth() * 31 + n.getDate()) % QUOTES.length;
      q.textContent = '“' + QUOTES[idx][0] + '”'; by.textContent = QUOTES[idx][1] ? '— ' + QUOTES[idx][1] : '';
    };
    w.refresh = function () { shownDay = ''; w.tick(); };
    return w;
  }

  var CK_KEY = 'nookpad-checklist';
  function makeChecklist() {
    var root = shell('checklist', 'Checklist'), w = { type: 'checklist', root: root };
    var items = function () { return store(CK_KEY) || []; };
    var add = el('input', 'ck-add'); add.type = 'text'; add.maxLength = 80; add.placeholder = tr('Add a task…'); add.setAttribute('aria-label', tr('Add a task…'));
    var list = el('div', 'ck-list'), foot = el('div', 'sw-ctl');
    add.onkeydown = function (e) { if (e.key === 'Enter' && add.value.trim()) { var a = items(); a.push({ t: add.value.trim(), d: false }); store(CK_KEY, a.slice(-60)); add.value = ''; w.refresh(); } };
    ['pointerdown', 'click'].forEach(function (t) { add.addEventListener(t, function (e) { e.stopPropagation(); }); });
    foot.appendChild(button('Clear done', '', function () { store(CK_KEY, items().filter(function (x) { return !x.d; })); w.refresh(); }));
    root.appendChild(add); root.appendChild(list); root.appendChild(foot);
    w.refresh = function () {
      var a = items(); list.replaceChildren();
      if (!a.length) list.appendChild(el('div', 'w-hint', tr('Nothing to do')));
      a.forEach(function (x, i) {
        var row = el('label', 'ck-row' + (x.d ? ' done' : '')), c = el('input'); c.type = 'checkbox'; c.checked = x.d;
        c.onchange = function () { var b = items(); if (b[i]) { b[i].d = c.checked; store(CK_KEY, b); w.refresh(); } };
        row.appendChild(c); row.appendChild(el('span', null, x.t)); list.appendChild(row);
      });
    };
    return w;
  }

  var NOTE_KEY = 'nookpad-note';
  function makeNote() {
    var root = shell('note', 'Note'), w = { type: 'note', root: root };
    var ta = el('textarea', 'no-text'); ta.maxLength = 2000; ta.placeholder = tr('Write a note…'); ta.setAttribute('aria-label', tr('Note')); ta.value = store(NOTE_KEY) || '';
    ta.oninput = function () { store(NOTE_KEY, ta.value); };
    ['pointerdown', 'click'].forEach(function (t) { ta.addEventListener(t, function (e) { e.stopPropagation(); }); });
    root.appendChild(ta); w.refresh = function () { if (document.activeElement !== ta) ta.value = store(NOTE_KEY) || ''; };
    return w;
  }

  var CN_KEY = 'nookpad-counter';
  function makeCounter() {
    var root = shell('counter', 'Counter'), w = { type: 'counter', root: root };
    var n = el('b', 'cn-n'), row = el('div', 'sw-ctl'), val = function () { return +store(CN_KEY) || 0; };
    function set(v) { store(CN_KEY, v); w.refresh(); }
    row.appendChild(button('−', '', function () { set(val() - 1); })); row.appendChild(button('+', 'primary', function () { set(val() + 1); })); row.appendChild(button('Reset', '', function () { set(0); }));
    root.appendChild(n); root.appendChild(row); w.refresh = function () { n.textContent = String(val()); };
    return w;
  }

  function makeProgress() {
    var root = shell('progress', 'Time progress'), w = { type: 'progress', root: root }, rows = [], last = -1;
    [['Day', 'day'], ['Week', 'week'], ['Month', 'month'], ['Year', 'year']].forEach(function (p) {
      var row = el('div', 'pg-row'), bar = el('div', 'pg-bar'), f = el('i'); bar.appendChild(f); var pct = el('b');
      row.appendChild(el('span', null, tr(p[0]))); row.appendChild(bar); row.appendChild(pct); root.appendChild(row); rows.push({ k: p[1], f: f, pct: pct });
    });
    w.tick = function () {
      var m = Math.floor(Date.now() / 30000); if (m === last) return; last = m;
      var n = new Date(), y = n.getFullYear(), mo = n.getMonth(), d = n.getDate(), sod = new Date(y, mo, d), dow = (n.getDay() + 6) % 7;
      var v = { day: (n - sod) / 86400000, week: (dow + (n - sod) / 86400000) / 7, month: ((d - 1) + (n - sod) / 86400000) / new Date(y, mo + 1, 0).getDate(), year: (n - new Date(y, 0, 1)) / (new Date(y + 1, 0, 1) - new Date(y, 0, 1)) };
      rows.forEach(function (r) { var p = Math.round(v[r.k] * 100); r.f.style.width = p + '%'; r.pct.textContent = p + '%'; });
    };
    w.refresh = function () { last = -1; w.tick(); };
    return w;
  }

  // ---------------------------------------------------------------- phone features: next alarm and dictation (the Android app only)
  function droid() { return window.Android && window.__nookpadKey ? window.Android : null; }
  function makeAlarm() {
    var root = shell('alarm', 'Next alarm'), w = { type: 'alarm', root: root }, at = undefined, read = 0;
    var big = el('b', 'al-time'), sub = el('small', 'al-sub'), ctl = el('div', 'sw-ctl');
    ctl.appendChild(button('Open alarms', '', function () { var a = droid(); if (a && a.openAlarms) a.openAlarms(window.__nookpadKey, false); }));
    ctl.appendChild(button('New alarm', '', function () { var a = droid(); if (a && a.openAlarms) a.openAlarms(window.__nookpadKey, true); }));
    root.appendChild(big); root.appendChild(sub); root.appendChild(ctl);
    w.tick = function () {
      var a = droid();
      if (!a || !a.nextAlarm) { big.textContent = '–'; sub.textContent = tr('Works in the Android app'); ctl.hidden = true; return; }
      if (Date.now() - read > 15000) { read = Date.now(); try { var d = JSON.parse(a.nextAlarm(window.__nookpadKey)); at = d && d.at ? d.at : null; } catch (_) { at = null; } }
      ctl.hidden = false;
      if (!at) { big.textContent = '–'; sub.textContent = tr('No alarm set'); return; }
      var t = new Date(at), left = at - Date.now();
      big.textContent = clock(t);
      sub.textContent = (sameDay(t, new Date()) ? tr('Today') : t.toLocaleDateString(loc(), { weekday: 'long' })) + ' · ' + tr('in') + ' ' + span(Math.max(0, left));
    };
    w.refresh = function () { read = 0; w.tick(); };
    return w;
  }

  var speaking = null;   // the Dictation widget that is listening: its id and the callbacks the app sends to
  window.onAndroidSpeech = function (kind, text, id) { if (speaking && speaking.id === id) speaking.on(kind, text); };
  function makeDictation() {
    var root = shell('dictation', 'Dictation'), w = { type: 'dictation', root: root }, listening = false, heard = '';
    var mic = el('button', 'di-mic'); mic.type = 'button'; mic.textContent = '🎙';
    var out = el('div', 'di-text'), ctl = el('div', 'sw-ctl'), auto = store('nookpad-dict-auto') === true;
    var autoBtn = button(auto ? 'Auto-type: on' : 'Auto-type: off', '', function () { auto = !auto; store('nookpad-dict-auto', auto); autoBtn.textContent = tr(auto ? 'Auto-type: on' : 'Auto-type: off'); });
    var typeBtn = button('Type on computer', 'primary', function () { sendText(); }), clearBtn = button('Clear text', '', function () { heard = ''; paint(); });
    ctl.appendChild(typeBtn); ctl.appendChild(clearBtn); ctl.appendChild(autoBtn);
    root.appendChild(mic); root.appendChild(out); root.appendChild(ctl);
    function paint() { out.textContent = heard || tr(listening ? 'Listening…' : 'Tap the microphone and speak'); typeBtn.disabled = !heard; root.classList.toggle('live', listening); }
    function sendText() { if (!heard) return; var t = heard; post('/type?text=' + encodeURIComponent(t)).then(function (r) { if (r && r.ok) { ctx.toast(tr('Typed on the computer')); heard = ''; paint(); } }); }
    mic.onclick = function (e) {
      e.stopPropagation(); var a = droid(); if (!a || !a.listen) return;
      if (listening) { try { a.stopListening(window.__nookpadKey, speaking.id); } catch (_) {} return; }
      var id = a.listen(window.__nookpadKey, loc(), false);
      speaking = { id: id, on: function (kind, text) {
        if (kind === 'partial') { heard = text; paint(); }
        else if (kind === 'final') { heard = text || heard; listening = false; paint(); if (auto && heard) sendText(); }
        else if (kind === 'error') { listening = false; if (text !== 'cancelled' && text !== '7' && text !== '6') ctx.toast(tr('Could not listen') + (text ? ' (' + text + ')' : '')); paint(); }
        else if (kind === 'end') { listening = false; paint(); }
      } };
      listening = true; heard = ''; paint();
    };
    w.refresh = function () {
      var a = droid(), ok = !!(a && a.canListen && a.canListen(window.__nookpadKey));
      mic.disabled = !ok; ctl.hidden = !ok;
      if (!ok) { out.textContent = tr('Works in the Android app'); return; }
      paint();
    };
    return w;
  }

  // ---------------------------------------------------------------- phase 2: sky, gauges, feeds, pushed values
  var NSV = 'http://www.w3.org/2000/svg';
  function svgEl(tag, attrs) { var e = document.createElementNS(NSV, tag); Object.keys(attrs || {}).forEach(function (k) { e.setAttribute(k, attrs[k]); }); return e; }
  // a ring: percent 0-100, big text inside, a colour class (ok / warn / bad)
  function ringEl(pct, text, sub) {
    var box = el('div', 'rg'), svg = svgEl('svg', { viewBox: '0 0 100 100', 'class': 'rg-svg' }), C = 2 * Math.PI * 42;
    svg.appendChild(svgEl('circle', { cx: 50, cy: 50, r: 42, 'class': 'rg-bg' }));
    var arc = svgEl('circle', { cx: 50, cy: 50, r: 42, 'class': 'rg-arc', transform: 'rotate(-90 50 50)', 'stroke-dasharray': C, 'stroke-dashoffset': C * (1 - Math.max(0, Math.min(100, pct || 0)) / 100) });
    svg.appendChild(arc); box.appendChild(svg);
    var mid = el('div', 'rg-mid'); mid.appendChild(el('b', null, text)); if (sub) mid.appendChild(el('small', null, sub)); box.appendChild(mid);
    box.classList.add(pct >= 90 ? 'bad' : pct >= 75 ? 'warn' : 'ok');
    return box;
  }
  // public data the phone fetches itself (like Open-Meteo); the last answer is kept for when it is offline
  var EXT = {};
  function ext(url, ttl) {
    var c = EXT[url]; if (c && Date.now() - c.at < ttl) return Promise.resolve(c.data);
    if (c && c.p) return c.p;
    var saved = store('nookpad-x:' + url); c = EXT[url] = c || { at: 0, data: saved && saved.data };
    c.p = fetch(url).then(function (r) { if (!r.ok) throw 0; return r.json(); }).then(function (d) { c.data = d; c.at = Date.now(); store('nookpad-x:' + url, { data: d }); c.p = null; return d; },
      function () { c.p = null; c.at = Date.now() - ttl + 60000; if (c.data) return c.data; throw 0; });
    return c.p;
  }
  function pulled(w, url, ttl, ok) {   // a widget fed by ext(): draws what it has, refreshes when the minute is up
    var last = 0, busy = false;
    w.tick = function () {
      if (busy || Date.now() - last < ttl || (w.root.offsetParent === null && last)) return;
      busy = true; last = Date.now();
      Promise.resolve(typeof url === 'function' ? url() : ext(url, ttl)).then(function (d) { w.data = d; w.err = !d; }, function () { w.err = true; })
        .then(function () { busy = false; w.refresh(); });
    };
    w.reload = function () { last = 0; };
  }
  var hint = function (w, text) { w.root.appendChild(el('div', 'w-hint', tr(text))); };
  var agoText = function (at) { var s = Math.round((Date.now() - at) / 1000); return s < 60 ? tr('now') : s < 3600 ? Math.round(s / 60) + 'm' : s < 86400 ? Math.round(s / 3600) + 'h' : Math.round(s / 86400) + 'd'; };

  function makeSun() {
    var root = shell('sun', 'Sun'), w = { type: 'sun', root: root }, last = '';
    w.tick = function () {
      var k = S.place ? Math.floor(Date.now() / 60000) + S.place.lat + S.place.lon : ''; if (k === last) return; last = k; w.refresh();
    };
    w.refresh = function () {
      root.replaceChildren(); root.appendChild(el('div', 'w-title', tr('Sun')));
      if (!S.place) { root.appendChild(needPlace()); return; }
      var now = new Date(), d = prayerDay(now, S.place, 'jakim'), up = d.sunrise, down = d.maghrib;
      if (!up || !down) { hint(w, 'No sunrise or sunset today'); return; }
      var pct = Math.max(0, Math.min(100, (now - up) / (down - up) * 100)), day = now >= up && now <= down;
      var arc = el('div', 'su-arc'), dot = el('i', 'su-dot'); dot.style.left = pct + '%'; dot.style.bottom = Math.sin(pct / 100 * Math.PI) * 100 + '%'; dot.hidden = !day;
      arc.appendChild(dot); root.appendChild(arc);
      var row = el('div', 'su-row');
      [['🌅', tr('Sunrise'), clock(up)], ['🌇', tr('Sunset'), clock(down)]].forEach(function (x) { var c = el('div', 'su-c'); c.appendChild(el('span', null, x[0])); c.appendChild(el('small', null, x[1])); c.appendChild(el('b', null, x[2])); row.appendChild(c); });
      root.appendChild(row);
      root.appendChild(el('small', 'su-len', tr('Daylight') + ' ' + span(down - up) + ' · ' + (day ? tr('sets in') + ' ' + span(down - now) : now < up ? tr('rises in') + ' ' + span(up - now) : tr('rose') + ' ' + clock(up))));
    };
    return w;
  }

  // the moon: days since a known new moon (6 Jan 2000, 18:14 UTC) over the 29.53-day cycle
  function moonNow(date) {
    var age = ((date.getTime() - Date.UTC(2000, 0, 6, 18, 14)) / 86400000) % 29.530588853; if (age < 0) age += 29.530588853;
    var names = [['🌑', 'New moon'], ['🌒', 'Waxing crescent'], ['🌓', 'First quarter'], ['🌔', 'Waxing gibbous'], ['🌕', 'Full moon'], ['🌖', 'Waning gibbous'], ['🌗', 'Last quarter'], ['🌘', 'Waning crescent']];
    var i = Math.floor((age / 29.530588853 * 8) + 0.5) % 8, lit = (1 - Math.cos(age / 29.530588853 * 2 * Math.PI)) / 2 * 100;
    return { emoji: names[i][0], name: names[i][1], lit: Math.round(lit), age: age, toFull: (14.765 - age + 29.53) % 29.53, toNew: (29.53 - age) % 29.53 };
  }
  function makeMoon() {
    var root = shell('moon', 'Moon'), w = { type: 'moon', root: root }, last = '';
    w.tick = function () { var k = dayKey(new Date()); if (k !== last) { last = k; w.refresh(); } };
    w.refresh = function () {
      root.replaceChildren(); root.appendChild(el('div', 'w-title', tr('Moon')));
      var m = moonNow(new Date()); last = dayKey(new Date());
      root.appendChild(el('div', 'mo-face', m.emoji)); root.appendChild(el('b', 'mo-name', tr(m.name)));
      root.appendChild(el('small', 'mo-sub', m.lit + '% ' + tr('lit') + ' · ' + tr('full moon in') + ' ' + Math.round(m.toFull) + ' ' + tr('days')));
    };
    return w;
  }

  var HOURS_EN = ['twelve', 'one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight', 'nine', 'ten', 'eleven'];
  var HOURS_MS = ['dua belas', 'satu', 'dua', 'tiga', 'empat', 'lima', 'enam', 'tujuh', 'lapan', 'sembilan', 'sepuluh', 'sebelas'];
  function wordTime(n) {
    var ms = loc().indexOf('ms') === 0, m = n.getMinutes(), h = n.getHours() % 12, r = Math.round(m / 5) * 5, H = ms ? HOURS_MS : HOURS_EN;
    if (r === 60) { r = 0; h = (h + 1) % 12; }
    var next = H[(h + 1) % 12], cur = H[h];
    if (ms) {
      if (r === 0) return 'Pukul ' + cur; if (r === 30) return 'Pukul ' + cur + ' setengah'; if (r === 15) return 'Pukul ' + cur + ' suku';
      if (r === 45) return 'Pukul ' + next + ' kurang suku'; return r < 30 ? 'Pukul ' + cur + ' lebih ' + r + ' minit' : 'Pukul ' + next + ' kurang ' + (60 - r) + ' minit';
    }
    var words = { 5: 'five past', 10: 'ten past', 15: 'quarter past', 20: 'twenty past', 25: 'twenty-five past', 30: 'half past', 35: 'twenty-five to', 40: 'twenty to', 45: 'quarter to', 50: 'ten to', 55: 'five to' };
    return r === 0 ? 'It’s ' + cur + ' o’clock' : 'It’s ' + words[r] + ' ' + (r > 30 ? next : cur);
  }
  function makeWordClock() {
    var root = shell('wordclock', ''), w = { type: 'wordclock', root: root }, t = el('b', 'wd-t'), last = '';
    root.appendChild(t);
    w.tick = function () { var s = wordTime(new Date()); if (s !== last) { last = s; t.textContent = s; } };
    w.refresh = function () { last = ''; w.tick(); };
    return w;
  }

  // box breathing is 4 · 4 · 4 · 4; this one is 4 in, 4 hold, 6 out, which is the gentler pattern for winding down
  function makeBreathe() {
    var root = shell('breathe', 'Breathe'), w = { type: 'breathe', root: root }, on = false, t0 = 0;
    var orb = el('div', 'br-orb'), label = el('b', 'br-l', ''), go = button('Start', 'primary', function () { on = !on; t0 = Date.now(); go.textContent = tr(on ? 'Stop' : 'Start'); orb.style.transform = ''; if (!on) label.textContent = ''; });
    root.appendChild(orb); root.appendChild(label); root.appendChild(go);
    w.tick = function () {
      if (!on) return;
      var t = ((Date.now() - t0) / 1000) % 14, scale, text;
      if (t < 4) { scale = 0.55 + 0.45 * t / 4; text = 'Breathe in'; } else if (t < 8) { scale = 1; text = 'Hold'; } else { scale = 1 - 0.45 * (t - 8) / 6; text = 'Breathe out'; }
      orb.style.transform = 'scale(' + scale.toFixed(3) + ')'; if (label.dataset.k !== text) { label.dataset.k = text; label.textContent = tr(text); }
    };
    w.refresh = function () { go.textContent = tr(on ? 'Stop' : 'Start'); };
    return w;
  }

  function makeBattery() {
    var root = shell('battery', 'This phone'), w = { type: 'battery', root: root }, last = 0, info = null;
    w.tick = function () {
      if (Date.now() - last < 20000) return; last = Date.now();
      var a = droid(), d = null;
      try { if (a && a.battery) d = JSON.parse(a.battery(window.__nookpadKey)); } catch (_) {}
      if (d && typeof d.level === 'number') { info = d; w.refresh(); }
      else if (navigator.getBattery) navigator.getBattery().then(function (b) { info = { level: Math.round(b.level * 100), plugged: b.charging }; w.refresh(); }, function () {});
    };
    w.refresh = function () {
      root.replaceChildren(); root.appendChild(el('div', 'w-title', tr('This phone')));
      if (!info) { hint(w, 'Not available here'); return; }
      var ring = ringEl(info.level, info.level + '%', info.plugged ? tr('Charging') + ' ⚡' : tr('On battery'));
      ring.classList.remove('warn', 'bad', 'ok'); ring.classList.add(info.level <= 20 && !info.plugged ? 'bad' : 'ok'); root.appendChild(ring);
      if (typeof info.temp === 'number' && info.temp > 0) root.appendChild(el('small', 'bt-temp', info.temp.toFixed(1) + '°C'));
    };
    return w;
  }

  var GAUGES = { cpu: 'CPU', gpu: 'GPU', ram: 'RAM', net: 'Network' };
  function makeGauge(o) {
    var stat = GAUGES[o.stat] ? o.stat : 'cpu', root = shell('gauge', ''), w = { type: 'gauge', root: root };
    feed(w, '/state', 2000);
    w.refresh = function () {
      root.replaceChildren();
      var p = w.data && w.data.pc;
      if (!p) { hint(w, w.err ? 'No connection to the computer' : 'Loading…'); return; }
      var pct = null, text = '–', sub = '';
      if (stat === 'cpu') { pct = p.cpuPercent; text = pct == null ? '–' : Math.round(pct) + '%'; sub = 'CPU'; }
      else if (stat === 'gpu') { pct = p.gpuPercent; text = pct == null ? '–' : Math.round(pct) + '%'; sub = 'GPU'; }
      else if (stat === 'ram') { pct = p.memTotal ? 100 * p.memUsed / p.memTotal : null; text = pct == null ? '–' : Math.round(pct) + '%'; sub = 'RAM'; }
      else { var down = (p.netDownPerSec || 0) / 1048576; pct = Math.min(100, down * 10); text = down >= 1 ? down.toFixed(1) : (down * 1024).toFixed(0); sub = down >= 1 ? 'MB/s ↓' : 'KB/s ↓'; }
      root.appendChild(ringEl(pct || 0, text, sub));
    };
    return w;
  }

  function makeQuotaRing(o) {
    var kind = o.kind === 'weekly' ? 'weekly' : 'session', root = shell('quotaring', ''), w = { type: 'quotaring', root: root };
    feed(w, '/ai', 30000);
    w.refresh = function () {
      root.replaceChildren();
      var c = w.data && w.data.claude, l = c && (c.limits || []).filter(function (x) { return x.kind === kind; })[0];
      if (!w.data) { hint(w, w.err ? 'No connection to the computer' : 'Loading…'); return; }
      if (!l) { hint(w, 'No Claude usage found'); return; }
      var pct = Math.max(0, Math.min(100, l.percent || 0)), left = l.resetsAt ? new Date(l.resetsAt) - Date.now() : 0;
      root.appendChild(ringEl(pct, Math.round(pct) + '%', tr(kind === 'weekly' ? 'Weekly' : '5-hour')));
      if (left > 0) root.appendChild(el('small', 'qr-reset', tr('resets in') + ' ' + span(left)));
    };
    return w;
  }

  function makeTopProcs(o) {
    var by = o.by === 'mem' ? 'mem' : 'cpu', root = shell('topprocs', by === 'mem' ? 'Top by memory' : 'Top by CPU'), w = { type: 'topprocs', root: root };
    feed(w, '/processes', 4000);
    w.refresh = function () {
      if (!w.bodyOf(by === 'mem' ? 'Top by memory' : 'Top by CPU')) return;
      var items = (w.data.items || []).slice().sort(function (a, b) { return by === 'mem' ? b.memMb - a.memMb : b.cpu - a.cpu; }).slice(0, 5);
      var max = Math.max.apply(null, items.map(function (p) { return by === 'mem' ? p.memMb : p.cpu; }).concat([1])), list = el('div', 'tp-list');
      items.forEach(function (p) {
        var v = by === 'mem' ? p.memMb : p.cpu, row = el('div', 'tp-row'), bar = el('div', 'tp-bar'), f = el('i'); f.style.width = Math.max(4, v / max * 100) + '%'; bar.appendChild(f);
        row.appendChild(el('span', 'tp-name', p.name)); row.appendChild(bar);
        row.appendChild(el('small', null, by === 'mem' ? (p.memMb >= 1024 ? (p.memMb / 1024).toFixed(1) + ' GB' : Math.round(p.memMb) + ' MB') : p.cpu.toFixed(1) + '%')); list.appendChild(row);
      });
      root.appendChild(list);
    };
    return w;
  }

  function makeAgenda() {
    var root = shell('agenda', 'Agenda'), w = { type: 'agenda', root: root };
    w.tick = function () { if (Math.floor(Date.now() / 30000) !== w.last) w.refresh(); };
    w.refresh = function () {
      w.last = Math.floor(Date.now() / 30000);
      root.replaceChildren(); root.appendChild(el('div', 'w-title', tr('Agenda')));
      if (calHint(root)) return;
      var now = new Date(), end = new Date(now.getFullYear(), now.getMonth(), now.getDate() + 2);
      var list = CAL.events.filter(function (e) { return e.end > now && e.start < end; }).sort(function (a, b) { return a.start - b.start; }).slice(0, 8);
      if (!list.length) { hint(w, 'Nothing today or tomorrow'); return; }
      var box = el('div', 'ag-list'), lastDay = '';
      list.forEach(function (e) {
        var dk = dayKey(e.start < now ? now : e.start);
        if (dk !== lastDay) { lastDay = dk; box.appendChild(el('small', 'ag-day', sameDay(e.start < now ? now : e.start, now) ? tr('Today') : tr('Tomorrow'))); }
        var row = el('div', 'ag-row' + (e.start <= now ? ' now' : '')); row.appendChild(el('b', 'ag-t', e.allDay ? tr('All day') : clock(e.start)));
        var t = el('div', 'ag-e'); t.appendChild(el('span', null, e.title)); if (e.location) t.appendChild(el('small', null, e.location)); row.appendChild(t); box.appendChild(row);
      });
      root.appendChild(box);
    };
    return w;
  }

  function makePush(o) {
    var name = (o.name || '').trim(), root = shell('push', name || 'Pushed values'), w = { type: 'push', root: root };
    feed(w, '/pushed', 5000);
    w.refresh = function () {
      if (!w.bodyOf(name || 'Pushed values')) return;
      var vals = w.data.values || [];
      if (name) {
        var v = vals.filter(function (x) { return x.name.toLowerCase() === name.toLowerCase(); })[0];
        if (!v) { hint(w, 'Nothing pushed yet'); return; }
        root.appendChild(el('b', 'pu-big', v.value)); root.appendChild(el('small', null, agoText(v.at)));
        return;
      }
      if (!vals.length) { hint(w, 'Nothing pushed yet'); return; }
      var list = el('div', 'pu-list');
      vals.slice(0, 8).forEach(function (v) { var r = el('div', 'pu-row'); r.appendChild(el('span', null, v.name)); r.appendChild(el('b', null, v.value)); r.appendChild(el('small', null, agoText(v.at))); list.appendChild(r); });
      root.appendChild(list);
    };
    return w;
  }

  function makeInbox() {
    var root = shell('inbox', 'Inbox'), w = { type: 'inbox', root: root };
    feed(w, '/pushed', 5000);
    w.refresh = function () {
      if (!w.bodyOf('Inbox')) return;
      var items = (w.data.inbox || []).slice().reverse().slice(0, 8);
      if (!items.length) { hint(w, 'No notices yet'); return; }
      var list = el('div', 'ib-list');
      items.forEach(function (n) { var r = el('div', 'ib-row'); r.appendChild(el('span', null, n.text)); r.appendChild(el('small', null, agoText(n.at))); list.appendChild(r); });
      root.appendChild(list);
    };
    return w;
  }

  function makeRules() {
    var root = shell('rules', 'Rules'), w = { type: 'rules', root: root };
    feed(w, '/live', 3000);
    w.refresh = function () {
      if (!w.bodyOf('Rules')) return;
      var rules = w.data.rules || [];
      if (!rules.length) { hint(w, 'No rules yet. Add them in the dashboard.'); return; }
      var list = el('div', 'ru-list');
      rules.slice(0, 8).forEach(function (r) {
        var row = el('div', 'ru-row' + (r.active ? ' on' : '')); row.appendChild(el('i', 'ru-dot'));
        row.appendChild(el('span', null, r.name || tr('Rule') + ' ' + (r.index + 1))); row.appendChild(el('small', null, r.active ? tr('active') : tr('idle'))); list.appendChild(row);
      });
      root.appendChild(list);
    };
    return w;
  }

  function sparkEl(vals) {
    var svg = svgEl('svg', { viewBox: '0 0 100 30', 'class': 'sp', preserveAspectRatio: 'none' });
    if (vals.length < 2) return svg;
    var lo = Math.min.apply(null, vals), hi = Math.max.apply(null, vals), span_ = hi - lo || 1;
    svg.appendChild(svgEl('polyline', { points: vals.map(function (v, i) { return (i / (vals.length - 1) * 100).toFixed(1) + ',' + (28 - (v - lo) / span_ * 26).toFixed(1); }).join(' '), 'class': 'sp-line' }));
    return svg;
  }
  function makeExchange(o) {
    var pair = /^[A-Za-z]{3}\/[A-Za-z]{3}$/.test(o.pair || '') ? o.pair.toUpperCase() : 'USD/MYR', from = pair.slice(0, 3), to = pair.slice(4);
    var root = shell('exchange', pair), w = { type: 'exchange', root: root };
    var iso = function (d) { return d.toISOString().slice(0, 10); }, now = new Date();
    pulled(w, function () { return ext('https://api.frankfurter.dev/v1/' + iso(new Date(now.getTime() - 9 * 86400000)) + '..?base=' + from + '&symbols=' + to, 30 * 60000); }, 30 * 60000);
    w.refresh = function () {
      root.replaceChildren(); root.appendChild(el('div', 'w-title', pair));
      if (!w.data || !w.data.rates) { hint(w, w.err ? 'No data. Check the connection.' : 'Loading…'); return; }
      var days = Object.keys(w.data.rates).sort(), vals = days.map(function (d) { return w.data.rates[d][to]; }).filter(function (v) { return typeof v === 'number'; });
      if (!vals.length) { hint(w, 'No data for this pair'); return; }
      var last = vals[vals.length - 1], prev = vals.length > 1 ? vals[vals.length - 2] : last, ch = prev ? (last - prev) / prev * 100 : 0;
      root.appendChild(el('b', 'fx-rate', last.toFixed(last < 10 ? 4 : 2)));
      root.appendChild(el('small', 'fx-ch ' + (ch >= 0 ? 'up' : 'down'), (ch >= 0 ? '▲ ' : '▼ ') + Math.abs(ch).toFixed(2) + '%'));
      root.appendChild(sparkEl(vals));
    };
    return w;
  }

  function makeCrypto(o) {
    var coin = /^[a-z0-9-]{2,30}$/i.test(o.coin || '') ? o.coin.toLowerCase() : 'bitcoin', root = shell('crypto', coin), w = { type: 'crypto', root: root };
    pulled(w, 'https://api.coingecko.com/api/v3/simple/price?ids=' + coin + '&vs_currencies=usd&include_24hr_change=true', 5 * 60000);
    w.refresh = function () {
      root.replaceChildren(); root.appendChild(el('div', 'w-title', coin.charAt(0).toUpperCase() + coin.slice(1)));
      var d = w.data && w.data[coin];
      if (!d) { hint(w, w.err ? 'No data. Check the connection.' : w.data ? 'No such coin' : 'Loading…'); return; }
      var p = d.usd;
      root.appendChild(el('b', 'fx-rate', '$' + (p >= 100 ? Math.round(p).toLocaleString(loc()) : p.toPrecision(4))));
      var ch = d.usd_24h_change || 0;
      root.appendChild(el('small', 'fx-ch ' + (ch >= 0 ? 'up' : 'down'), (ch >= 0 ? '▲ ' : '▼ ') + Math.abs(ch).toFixed(2) + '% · 24h'));
    };
    return w;
  }

  function makeHackerNews() {
    var root = shell('hackernews', 'Hacker News'), w = { type: 'hackernews', root: root };
    pulled(w, function () {
      return ext('https://hacker-news.firebaseio.com/v0/topstories.json', 10 * 60000).then(function (ids) {
        return Promise.all(ids.slice(0, 6).map(function (id) { return ext('https://hacker-news.firebaseio.com/v0/item/' + id + '.json', 10 * 60000); }));
      });
    }, 10 * 60000);
    w.refresh = function () {
      root.replaceChildren(); root.appendChild(el('div', 'w-title', 'Hacker News'));
      var items = Array.isArray(w.data) ? w.data : null;
      if (!items) { hint(w, w.err ? 'No data. Check the connection.' : 'Loading…'); return; }
      var list = el('div', 'hn-list');
      items.filter(Boolean).forEach(function (it, i) { var r = el('div', 'hn-row'); r.appendChild(el('b', null, String(i + 1))); var t = el('div'); t.appendChild(el('span', null, it.title)); t.appendChild(el('small', null, '▲ ' + (it.score || 0) + ' · ' + (it.descendants || 0) + ' 💬')); r.appendChild(t); list.appendChild(r); });
      root.appendChild(list);
    };
    return w;
  }

  // ---------------------------------------------------------------- registry
  var MAKERS = { calendar: makeCalendar, nextup: makeNextUp, prayer: makePrayer, pomodoro: makePomodoro, focus: makeFocus, stopwatch: makeStopwatch, timer: makeTimer, forecast: makeForecast, air: makeAir,
    processes: makeProcesses, volume: makeVolume, batteries: makeBatteries, onair: makeOnAir, shortcuts: makeShortcuts, appconsole: makeAppConsole, deck: makeDeck, html: makeHtml, alarm: makeAlarm, dictation: makeDictation, mic: makeMic,
    clock: makeClock, worldclock: makeWorldClock, analog: makeAnalog, quote: makeQuote, checklist: makeChecklist, note: makeNote, counter: makeCounter, progress: makeProgress,
    sun: makeSun, moon: makeMoon, wordclock: makeWordClock, breathe: makeBreathe, battery: makeBattery, gauge: makeGauge, quotaring: makeQuotaRing, topprocs: makeTopProcs, agenda: makeAgenda,
    push: makePush, inbox: makeInbox, rules: makeRules, exchange: makeExchange, crypto: makeCrypto, hackernews: makeHackerNews };
  function refreshType(types) { live.forEach(function (w) { if (types.indexOf(w.type) >= 0) w.refresh(); }); }
  function make(type, options) { var w = MAKERS[type](options || {}); live.push(w); return w.root; }
  function reset() { live = []; }
  function start() { live.forEach(function (w) { w.refresh(); }); loadWx(); loadCal(); }
  function configure(s) {
    s = s || {};
    S = { place: s.place && typeof s.place.lat === 'number' ? s.place : null, units: s.units === 'f' ? 'f' : 'c', prayer: s.prayer || 'jakim',
      pomodoroWork: s.pomodoroWork || 25, pomodoroShort: s.pomodoroShort || 5, pomodoroLong: s.pomodoroLong || 15, calendars: s.calendars || [], shortcuts: s.shortcuts || [], html: typeof s.html === 'string' ? s.html : '', zones: s.zones || [] };
    WX.key = null; CAL.at = 0;
    live.forEach(function (w) { w.refresh(); }); loadWx(true); loadCal(true);
  }
  setInterval(function () { if (!document.hidden) live.forEach(function (w) { if (w.tick) w.tick(); }); }, 250);
  setInterval(function () { if (!document.hidden) { loadWx(); loadCal(); } }, 60000);
  document.addEventListener('visibilitychange', function () { if (!document.hidden) { loadWx(); loadCal(); live.forEach(function (w) { if (w.tick) w.tick(); }); } });

  window.NookpadWidgets = {
    TYPES: Object.keys(MAKERS), init: function (c) { ctx = c; }, make: make, reset: reset, start: start, configure: configure,
    prayerDay: prayerDay, METHODS: METHODS
  };
})();
