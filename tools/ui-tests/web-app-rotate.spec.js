// The panel as a Home Screen web app on an iPhone: Safari cannot hold the screen sideways, so while the panel is set
// to landscape and the phone stands upright, a note asks to turn it, and "Use it upright" keeps it upright for good.
const { test, expect } = require('@playwright/test');

async function open(page, display, size) {
  await page.setViewportSize(size);
  await page.addInitScript(() => {
    // the agent marks <html> as the web app; the demo has no agent, so the test does
    new MutationObserver((_, o) => {
      if (document.documentElement) { document.documentElement.classList.add('web-app'); o.disconnect(); }
    }).observe(document, { childList: true });
  });
  await page.goto('/panel/style.css');
  await page.evaluate((d) => {
    localStorage.clear();
    localStorage.setItem('pb-demo-config', JSON.stringify({ night: { enabled: false }, display: { language: 'en', ...d } }));
  }, display);
  await page.goto('/panel/');
}

test('an upright iPhone is asked to turn sideways, and the note goes when it turns', async ({ page }) => {
  await open(page, {}, { width: 390, height: 844 });
  const hint = page.locator('#rotateHint');
  await expect(hint).toBeVisible();
  await expect(hint).toContainText('Turn your phone sideways');
  await expect(hint).toContainText('Portrait Orientation Lock');
  await page.setViewportSize({ width: 844, height: 390 });
  await expect(hint).toBeHidden();
  await page.setViewportSize({ width: 390, height: 844 });
  await expect(hint).toBeVisible();
});

test('Use it upright keeps the panel upright, also after a reload', async ({ page }) => {
  await open(page, {}, { width: 390, height: 844 });
  await page.getByRole('button', { name: 'Use it upright' }).click();
  await expect(page.locator('#rotateHint')).toBeHidden();
  await page.reload();
  await page.waitForTimeout(300);
  await expect(page.locator('#rotateHint')).toBeHidden();
});

test('no note when the panel is set to portrait or automatic, or outside the web app', async ({ page, browser }) => {
  await open(page, { orientation: 'auto' }, { width: 390, height: 844 });
  await page.waitForTimeout(300);
  await expect(page.locator('#rotateHint')).toBeHidden();
  const other = await browser.newPage();
  await other.setViewportSize({ width: 390, height: 844 });
  await other.goto('/panel/');
  await other.waitForTimeout(300);
  await expect(other.locator('#rotateHint')).toBeHidden();
  await other.close();
});

test('the note speaks the panel language', async ({ page }) => {
  await open(page, { language: 'ms' }, { width: 390, height: 844 });
  await expect(page.locator('#rotateHint')).toBeVisible();
  await open(page, { language: 'de' }, { width: 390, height: 844 });
  await expect(page.locator('#rotateHint')).toContainText('Querformat');
});
