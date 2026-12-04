import { api, h, tp, toast, haptic } from '../main.js';
import { W } from '../registry.js';
import { every } from './helpers.js';

// ---------------------------------------------------------------- Windows by monitor
// One column per monitor, in the order the monitors are arranged on the desk (left to right), with the windows open on
// it front to back. Each window has a button for every other monitor that moves it there. The agent does the moving:
// macOS through Accessibility, Windows through the window manager.

const short = (name) => (name.length > 18 ? name.slice(0, 17) + '…' : name);

// The button points where the other monitor stands on the desk: "← Left monitor", "Right monitor →", "↑ Above",
// "↓ Below", by the side its centre is furthest towards.
function towards(from, to) {
  const dx = (to.x + to.w / 2) - (from.x + from.w / 2), dy = (to.y + to.h / 2) - (from.y + from.h / 2);
  const name = short(to.name);
  if (Math.abs(dx) >= Math.abs(dy)) return dx < 0 ? '← ' + name : name + ' →';
  return dy < 0 ? '↑ ' + name : '↓ ' + name;
}

W['monitor-windows'] = {
  needs: ['tick'],
  create(box, { o }) {
    let data = null, failed = false, lastKey = '', busy = false;
    const load = () => api('/windows', 'GET', 6000).then((r) => { data = r; failed = false; }, () => { failed = true; });
    const redraw = () => { lastKey = ''; render(); };
    const moveWindow = async (win, display) => {
      if (busy) return;
      busy = true; haptic(); redraw();
      const label = win.title || win.app;
      try {
        const r = await api(`/windows/move?id=${encodeURIComponent(win.id)}&display=${encodeURIComponent(display.id)}`, 'POST', 15000);
        if (r && r.ok === false) toast(r.error || tp('Could not move {name}').replace('{name}', label), 'error', tp('Could not move {name}').replace('{name}', label), 5);
      } catch (e) { toast(tp('Could not move {name}').replace('{name}', label) + ' (' + e.message + ')', 'error'); }
      // the window has moved a moment later: read again
      setTimeout(async () => { await load(); busy = false; redraw(); }, 450);
    };

    const chip = (label, onclick) => {
      const b = h('button', 'mw-chip', label); b.type = 'button'; b.disabled = busy;
      b.onclick = (e) => { e.stopPropagation(); onclick(); };
      return b;
    };

    const render = () => {
      const key = JSON.stringify([data, failed, busy]);
      if (key === lastKey) return;
      lastKey = key;
      const title = h('div', 'w-title', o.title || tp('Windows by monitor'));
      if (!data) { box.replaceChildren(title, h('div', 'empty', tp(failed ? 'Unavailable' : 'Loading…'))); return; }
      if (!data.available) { box.replaceChildren(title, h('div', 'empty', data.error || tp('Unavailable'))); return; }
      const displays = data.displays || [];
      if (displays.length < 2) {
        box.replaceChildren(title, h('div', 'empty', tp('Connect a second monitor to move windows between them')));
        return;
      }
      const columns = displays.map((d) => {
        const others = displays.filter((x) => x.id !== d.id);
        const rows = (data.windows || []).filter((w) => w.display === d.id).map((w) => h('div', 'mw-win',
          h('span', 'mw-info', h('b', 'mw-app', w.app), w.title ? h('small', 'mw-title', w.title) : null),
          h('span', 'mw-actions', ...others.map((x) => chip(towards(d, x), () => moveWindow(w, x))))));
        const col = h('div', 'mw-col',
          h('div', 'mw-display', h('b', null, d.name), d.main ? h('small', null, tp('main')) : null, h('small', null, `${d.w}×${d.h}`)),
          rows.length ? h('div', 'mw-list', ...rows) : h('div', 'mw-empty', tp('No windows')));
        col.dataset.display = d.id;
        return col;
      });
      // the list is drawn again when a window opens, closes or changes its title: keep where each column was scrolled to
      const tops = new Map([...box.querySelectorAll('.mw-col')].map((c) => [c.dataset.display, c.querySelector('.mw-list')?.scrollTop || 0]));
      const left = box.querySelector('.mw-cols')?.scrollLeft || 0;
      const cols = h('div', 'mw-cols', ...columns);
      // replaceChildren writes a null as the text "null", so a missing note is left out
      box.replaceChildren(...[title, data.error ? h('div', 'st-error', data.error) : null, cols].filter(Boolean));
      cols.scrollLeft = left;
      for (const c of cols.querySelectorAll('.mw-col')) { const t = tops.get(c.dataset.display); if (t) c.querySelector('.mw-list').scrollTop = t; }
    };

    const tick = every(3000, async () => { if (!busy) { await load(); render(); } });
    return { update: () => { tick(); render(); } };
  },
};
