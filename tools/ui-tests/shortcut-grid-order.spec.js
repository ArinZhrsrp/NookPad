// A Shortcut grid with some keys picked shows them in the order of the Shortcuts list, so a reorder there shows on
// every grid, not only on the ones that show all keys.
const { test, expect } = require('@playwright/test');

test('the picked keys follow the order of the Shortcuts list, not the order they were picked in', async ({ page }) => {
  await page.addInitScript((config) => localStorage.setItem('pb-demo-config', config), JSON.stringify({
    night: { enabled: false }, rules: [],
    shortcuts: ['a', 'b', 'c', 'd'].map((id) => ({ id, label: id.toUpperCase(), icon: '⌨️', cmd: 'builtin:keys' })),
    pages: [{ id: 'grid-order', title: 'Keys', widgets: [{ id: 'g', type: 'shortcuts', x: 0, y: 0, w: 12, h: 6, options: { columns: 4, ids: ['c', 'a', 'd'] } }] }],
  }));
  await page.goto('/panel/');
  await expect(page.locator('[data-id="grid-order"] .w-shortcuts .k-label')).toHaveText(['A', 'C', 'D']);
});
