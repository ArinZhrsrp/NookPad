// After the agent updates itself (Update now, or automatically), Settings loads the new page on its own, but only once
// nothing is left unsaved.
const { test, expect } = require('@playwright/test');

async function open(page) {
  await page.goto('/settings/#general');
  await page.evaluate(() => {
    const real = window.fetch;
    window.__version = null;
    window.fetch = async (input, init) => {
      const r = await real(input, init);
      if (!String(input).endsWith('/api/info') || !window.__version) return r;
      const d = await r.json();
      d.version = window.__version;
      return new Response(JSON.stringify(d), { headers: { 'Content-Type': 'application/json' } });
    };
    sessionStorage.setItem('loads', String(+(sessionStorage.getItem('loads') || 0) + 1));
  });
}

test('Settings reloads itself when the agent comes back as a new version', async ({ page }) => {
  await open(page);
  await page.evaluate(() => loadInfo());
  expect(await page.evaluate(() => sessionStorage.getItem('loads'))).toBe('1');
  const nav = page.waitForEvent('framenavigated');
  await page.evaluate(() => { window.__version = '99.0.0'; loadInfo(); });
  await nav;
  await expect(page.locator('#ver')).toBeVisible();
  expect(await page.evaluate(() => window.__version)).toBeUndefined(); // a fresh page
});

test('an unsaved change keeps the old page until it is saved', async ({ page }) => {
  await open(page);
  await page.evaluate(() => { cfg.display = { ...(cfg.display || {}), theme: 'midnight' }; changed(); });
  await expect(page.locator('#save')).toBeEnabled();
  await page.evaluate(async () => { window.__version = '99.0.0'; await loadInfo(); });
  expect(await page.evaluate(() => window.__version)).toBe('99.0.0'); // still the same page
  await expect(page.locator('#ver')).toHaveText('v99.0.0');
});
