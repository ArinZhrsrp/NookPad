import { PREVIEW, h, profileState, refreshProfiles, tp, useProfile } from '../main.js';
import { W } from '../registry.js';

// ---------------------------------------------------------------- Profiles
// The profiles made on the computer ("Work", "Game"...) as buttons; tapping one switches the panel to it, with its own
// pages, shortcuts, look and wallpaper. The one in use is marked. The same list as in the all-pages view.

W.profiles = {
  needs: ['profiles'],
  create(box, { o }) {
    const draw = () => {
      // a title only when one is set: a one-row widget gives all its height to the buttons
      const title = o.title ? h('div', 'w-title', o.title) : null;
      const { list, busy } = profileState();
      const items = PREVIEW ? [{ id: 'default', name: 'Default' }, { id: 'work', name: 'Work' }, { id: 'game', name: 'Game' }] : list?.items || [];
      const active = PREVIEW ? 'default' : list?.active;
      if (!items.length) { box.replaceChildren(...[title, h('div', 'empty', tp('Loading…'))].filter(Boolean)); return; }
      const grid = h('div', 'prof-grid', ...items.map((p) => {
        const b = h('button', 'prof-btn' + (p.id === active ? ' on' : ''), p.name);
        b.type = 'button';
        b.disabled = busy;
        if (p.id === active) b.setAttribute('aria-current', 'true');
        b.addEventListener('click', () => { if (!PREVIEW) useProfile(p); });
        return b;
      }));
      box.replaceChildren(...[title, grid].filter(Boolean));
    };
    draw();
    refreshProfiles();
    return { update: draw };
  },
};
