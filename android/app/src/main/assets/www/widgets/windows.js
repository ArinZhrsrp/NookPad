import { api, h, tp, toast, haptic } from '../main.js';
import { W } from '../registry.js';
import { every } from './helpers.js';

// ---------------------------------------------------------------- Windows by monitor
// One column per monitor, in the order the monitors are arranged on the desk (left to right), with the windows open on
// it front to back, then the ones that are not showing (minimized, a hidden app, an app on another desktop). A tap on a
// window brings it to the front where it is; each showing window has a button for every other monitor that moves it
// there; ✕ quits the window's app after a second tap. The agent does the work: macOS through Accessibility, Windows
// through the window manager. With one monitor the windows fill the width as tiles.

const short = (name) => (name.length > 18 ? name.slice(0, 17) + '…' : name);
const STATE = { minimized: 'minimized', hidden: 'hidden', away: 'other desktop' };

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
    let data = null, failed = false, lastKey = '', busy = false, raising = null;
    // the ✕ of one window at a time asks first: armed is its id, force once the app did not quit, quitting while it runs
    let armed = null, force = false, quitting = false, armTimer = null;
    const load = () => api('/windows', 'GET', 6000).then((r) => { data = r; failed = false; }, () => { failed = true; });
    const redraw = () => { lastKey = ''; render(); };
    const disarm = () => { clearTimeout(armTimer); armed = null; force = false; quitting = false; redraw(); };
    const rearm = (ms) => { clearTimeout(armTimer); armTimer = setTimeout(disarm, ms); };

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

    const raiseWindow = async (win) => {
      if (busy || raising) return;
      raising = win.id; haptic(); redraw();
      const label = win.title || win.app;
      try {
        const r = await api(`/windows/raise?id=${encodeURIComponent(win.id)}`, 'POST', 10000);
        if (r && r.ok === false) toast(r.error || tp('Could not bring {name} forward').replace('{name}', label), 'err');
      } catch (e) { toast(tp('Could not bring {name} forward').replace('{name}', label) + ' (' + e.message + ')', 'err'); }
      setTimeout(async () => { await load(); raising = null; redraw(); }, 500);
    };

    const arm = (win) => { haptic(); armed = win.id; force = false; quitting = false; rearm(4000); redraw(); };

    // quits as the app's own Quit does; if it is still open after that (asking to save, or hung) the button turns into
    // "Force quit?", which ends it at once (unsaved work is lost)
    const quitApp = async (win) => {
      if (quitting) return;
      haptic(); quitting = true; clearTimeout(armTimer); redraw();
      try {
        const r = await api(`/windows/quit?id=${encodeURIComponent(win.id)}${force ? '&force=true' : ''}`, 'POST', 15000);
        const name = (r && r.app) || win.app;
        if (r && r.ok === false) { toast(r.error || tp('Could not quit {name}').replace('{name}', name), 'err'); disarm(); }
        else if (r && r.running) {
          force = true; quitting = false; rearm(8000); redraw();
          toast(tp('{name} is still open (it may be asking to save on the computer). Tap Force quit to end it.').replace('{name}', name), 'warn', '', 6);
        } else { toast(tp('{name} quit').replace('{name}', name), 'ok'); disarm(); }
      } catch (e) { toast(tp('Could not quit {name}').replace('{name}', win.app) + ' (' + e.message + ')', 'err'); disarm(); }
      setTimeout(async () => { await load(); render(); }, 600);
    };

    const chip = (label, onclick, cls = 'mw-chip') => {
      const b = h('button', cls, label); b.type = 'button'; b.disabled = busy;
      b.onclick = (e) => { e.stopPropagation(); onclick(); };
      return b;
    };

    const row = (w, d, others) => {
      const name = h('b', 'mw-app', w.app);
      if (w.state) name.append(' ', h('em', 'mw-state', tp(STATE[w.state] || w.state)));
      // a window that is not showing is only brought back (a tap); moving it needs it on screen first
      const moves = w.state ? [] : others.map((x) => chip(towards(d, x), () => moveWindow(w, x)));
      let close;
      if (armed === w.id) {
        close = chip(quitting ? tp(force ? 'Forcing…' : 'Quitting…') : tp(force ? 'Force quit?' : 'Quit app?'), () => quitApp(w), 'mw-chip mw-quit');
        close.disabled = quitting;
      } else {
        close = chip('✕', () => arm(w), 'mw-chip mw-x');
        close.setAttribute('aria-label', tp('Quit {name}').replace('{name}', w.app));
      }
      const el = h('div', 'mw-win' + (w.state ? ' mw-away' : '') + (raising === w.id ? ' mw-raising' : ''),
        h('span', 'mw-info', name, w.title ? h('small', 'mw-title', w.title) : null),
        h('span', 'mw-actions', ...moves, close));
      el.onclick = () => raiseWindow(w);
      return el;
    };

    const render = () => {
      const key = JSON.stringify([data, failed, busy, raising, armed, force, quitting]);
      if (key === lastKey) return;
      lastKey = key;
      const title = h('div', 'w-title', o.title || tp('Windows by monitor'));
      if (!data) { box.replaceChildren(title, h('div', 'empty', tp(failed ? 'Unavailable' : 'Loading…'))); return; }
      if (!data.available) { box.replaceChildren(title, h('div', 'empty', data.error || tp('Unavailable'))); return; }
      const displays = data.displays || [];
      if (!displays.length) { box.replaceChildren(title, h('div', 'empty', tp('No monitors found'))); return; }
      const columns = displays.map((d) => {
        const others = displays.filter((x) => x.id !== d.id);
        const mine = (data.windows || []).filter((w) => w.display === d.id);
        const showing = mine.filter((w) => !w.state), rest = mine.filter((w) => w.state);
        const rows = showing.map((w) => row(w, d, others));
        if (rest.length) rows.push(h('div', 'mw-sep', tp('Not on screen')), ...rest.map((w) => row(w, d, others)));
        const col = h('div', 'mw-col',
          h('div', 'mw-display', h('b', null, d.name), d.main ? h('small', null, tp('main')) : null, h('small', null, `${d.w}×${d.h}`)),
          showing.length ? null : h('div', 'mw-empty', tp('No windows')),
          rows.length ? h('div', 'mw-list', ...rows) : null);
        col.dataset.display = d.id;
        return col;
      });
      // the list is drawn again when a window opens, closes or changes its title: keep where each column was scrolled to
      const tops = new Map([...box.querySelectorAll('.mw-col')].map((c) => [c.dataset.display, c.querySelector('.mw-list')?.scrollTop || 0]));
      const rowTop = box.querySelector('.mw-cols')?.scrollTop || 0;
      const cols = h('div', 'mw-cols' + (displays.length === 1 ? ' mw-single' : ''), ...columns);
      // replaceChildren writes a null as the text "null", so a missing note is left out
      box.replaceChildren(...[title, data.error ? h('div', 'st-error', data.error) : null, cols].filter(Boolean));
      cols.scrollTop = rowTop;
      for (const c of cols.querySelectorAll('.mw-col')) { const t = tops.get(c.dataset.display); if (t) c.querySelector('.mw-list').scrollTop = t; }
    };

    const tick = every(3000, async () => { if (!busy && !quitting) { await load(); render(); } });
    return { update: () => { tick(); render(); } };
  },
};
