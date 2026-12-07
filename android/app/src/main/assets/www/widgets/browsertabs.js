import { api, h, tp, toast, haptic } from '../main.js';
import { W } from '../registry.js';
import { every } from './helpers.js';

// ---------------------------------------------------------------- Browser tabs
// The open browser windows (Chrome, Edge and Brave on macOS) as cards side by side, in the order their monitors stand on
// the desk, each with its tabs in a list of its own. Cards that do not fit in one row wrap into further rows, reached by
// scrolling up and down; nothing scrolls sideways, so a sideways swipe anywhere turns the panel's page. The active tab of each window is marked; tapping a tab shows it on the
// computer, and its ✕ closes it (the browser can bring it back with ⌘⇧T). Private (incognito) windows are not listed. The agent reads the tabs only while this widget is on screen.

const host = (url) => { try { return new URL(url).hostname.replace(/^www\./, ''); } catch (_) { return ''; } };

W['browser-tabs'] = {
  needs: ['tick'],
  create(box, { o }) {
    let data = null, failed = false, lastKey = '', busy = null;
    // the tabs being closed fade until the list comes back without them
    const closing = new Set();
    const load = () => api('/browser-tabs', 'GET', 10000).then((r) => { data = r; failed = false; }, () => { failed = true; });
    const redraw = () => { lastKey = ''; render(); };
    const show = async (win, tab) => {
      if (busy) return;
      busy = tab.id; haptic(); redraw();
      try {
        const q = `browser=${encodeURIComponent(win.browser)}&window=${encodeURIComponent(win.id)}&tab=${encodeURIComponent(tab.id)}`;
        const r = await api('/browser-tabs/activate?' + q, 'POST', 10000);
        if (r && r.ok === false) toast(r.error || tp('Unavailable'), 'error', tab.title || tp('Tab'), 5);
      } catch (e) { toast((tab.title || tp('Tab')) + ' (' + e.message + ')', 'error'); }
      setTimeout(async () => { await load(); busy = null; redraw(); }, 300);
    };

    const closeTab = async (win, tab) => {
      haptic(); closing.add(tab.id); redraw();
      const label = tab.title || tp('Tab');
      try {
        const q = `browser=${encodeURIComponent(win.browser)}&window=${encodeURIComponent(win.id)}&tab=${encodeURIComponent(tab.id)}`;
        const r = await api('/browser-tabs/close?' + q, 'POST', 10000);
        if (r && r.ok === false) toast(r.error || tp('Could not close the tab'), 'err', label, 5);
      } catch (e) { toast(tp('Could not close the tab') + ' (' + e.message + ')', 'err', label); }
      setTimeout(async () => { await load(); closing.delete(tab.id); redraw(); }, 300);
    };

    const render = () => {
      const key = JSON.stringify([data, failed, busy, [...closing]]);
      if (key === lastKey) return;
      lastKey = key;
      const title = h('div', 'w-title', o.title || tp('Browser tabs'));
      if (!data) { box.replaceChildren(title, h('div', 'empty', tp(failed ? 'Unavailable' : 'Loading…'))); return; }
      if (!data.available) { box.replaceChildren(title, h('div', 'empty', data.error || tp('Unavailable'))); return; }
      const windows = data.windows || [];
      if (!windows.length) { box.replaceChildren(title, h('div', 'empty', tp('No browser windows open'))); return; }
      const groups = windows.map((w, n) => {
        // drawn like the Windows widget: a column per browser window, a row per tab (mw-* classes, shared with windows.js)
        const head = h('div', 'mw-display btab-head',
          h('b', null, `${w.browser} · ${tp('Window')} ${n + 1}`),
          h('small', null, [w.displayName, w.minimized ? tp('minimized') : null, `${w.tabs.length} ${tp('tabs')}`].filter(Boolean).join(' · ')));
        const rows = w.tabs.map((t) => {
          const x = h('button', 'mw-chip mw-x', '✕'); x.type = 'button';
          x.setAttribute('aria-label', tp('Close tab {name}').replace('{name}', t.title || t.url));
          x.disabled = closing.has(t.id);
          x.onclick = (e) => { e.stopPropagation(); closeTab(w, t); };
          const row = h('div', 'mw-win btab-tab' + (t.active ? ' btab-active' : '') + (busy === t.id || closing.has(t.id) ? ' mw-raising' : ''),
            h('div', 'mw-info', h('span', 'mw-app', t.title || t.url), h('span', 'mw-title', host(t.url))), h('div', 'mw-actions', x));
          row.onclick = () => show(w, t);
          return row;
        });
        const card = h('div', 'mw-col btab-window', head, h('div', 'mw-list btab-tabs', ...rows));
        card.dataset.win = w.id;
        return card;
      });
      // the list is drawn again when a title changes (an unread count): keep where each part was scrolled to
      const old = box.querySelector('.btab-list');
      const rowTop = old ? old.scrollTop : 0;
      const tops = new Map([...box.querySelectorAll('.btab-window')].map((c) => [c.dataset.win, c.querySelector('.btab-tabs')?.scrollTop || 0]));
      const list = h('div', 'mw-cols btab-list', ...groups);
      box.replaceChildren(title, list);
      list.scrollTop = rowTop;
      for (const c of list.querySelectorAll('.btab-window')) { const t = tops.get(c.dataset.win); if (t) c.querySelector('.btab-tabs').scrollTop = t; }
    };

    const tick = every(5000, async () => { if (!busy) { await load(); render(); } });
    return { update: () => { tick(); render(); } };
  },
};
