// The panel as a Home Screen web app on an iPhone: the panel is landscape only and Safari cannot hold the screen
// sideways, so while the phone stands upright a note asks to turn it, with no way to keep it upright.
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

test('an old portrait or automatic setting still asks to turn, and there is no way to keep it upright', async ({ page }) => {
  for (const orientation of ['portrait', 'auto']) {
    await open(page, { orientation }, { width: 390, height: 844 });
    const hint = page.locator('#rotateHint');
    await expect(hint).toBeVisible();
    await expect(hint.getByRole('button')).toHaveCount(0);
  }
});

test('no note outside the web app', async ({ browser }) => {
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
