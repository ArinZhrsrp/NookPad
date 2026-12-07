// The page bar (Settings › Display › Page navigation): the dots shown as buttons with each page's icon and name,
// always (with its own strip of the screen, at the bottom or down a side) or while the dots are being used. At the
// bottom the bar is a wheel (main.js centreDot); down a side it is a column that scrolls.
const { test, expect } = require('@playwright/test');

const PAGES = ['Home', 'Music', 'Stats', 'Games', 'Agenda'].map((title, i) => ({ id: 'p' + i, title, icon: '★',
  widgets: [{ id: 'n' + i, type: 'note', x: 0, y: 0, w: 12, h: 6, options: { text: title } }] }));

// still = reduced motion: the wheel skips its opening spin, which would move the pages while they are tapped
async function show(page, display, clock = false, still = false) {
  await page.setViewportSize({ width: 800, height: 400 });
  if (clock) await page.clock.install();
  if (still) await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/panel/style.css');
  await page.evaluate(({ pages, display }) => {
    localStorage.clear();
    localStorage.setItem('pb-demo-config', JSON.stringify({ night: { enabled: false }, rules: [], shortcuts: [], pages,
      display: { idleReturnSec: 0, minDwellSec: 0, switchCountdownSec: 0, ...display } }));
  }, { pages: PAGES, display });
  await page.goto('/panel/');
  await expect(page.locator('#dots .dot')).toHaveCount(PAGES.length);
  await expect(page.locator('body')).not.toHaveClass(/night/); // the default night hours apply until the stored settings do
}
const activeDot = (page) => page.locator('#dots i').evaluateAll((d) => d.findIndex((x) => x.classList.contains('on')));
const pagerBox = (page) => page.evaluate(() => { const p = document.getElementById('pager'); return { w: p.clientWidth, h: p.clientHeight, left: p.getBoundingClientRect().left, scroll: p.scrollLeft }; });

// The bottom bar is a wheel: the current page in the middle with its name, its neighbours beside it, the far pages out
// of sight (a tap goes only to a page that is shown). It has no ends: the last page sits just before the first.
const dotCentre = (page, i) => page.evaluate((i) => {
  const d = document.querySelectorAll('#dots .dot')[i].getBoundingClientRect(), b = document.getElementById('dots').getBoundingClientRect();
  return Math.round(d.left + d.width / 2 - (b.left + b.width / 2));
}, i);
const shownOnWheel = (page) => page.locator('#dots .dot').evaluateAll((d) => d.map((x, i) => (x.dataset.hid ? -1 : i)).filter((i) => i >= 0));

test('always shown at the bottom: a wheel with the current page in the middle, and the pages keep clear of it', async ({ page }) => {
  await show(page, { pageBar: 'bar' }, false, true);
  await expect(page.locator('#dots')).toHaveClass(/\bpagebar\b/);
  await expect(page.locator('#dots')).not.toHaveClass(/\bpb-vertical\b/);
  const box = await pagerBox(page);
  expect(box.h).toBe(400 - 52);
  const bar = await page.locator('#dots').boundingBox();
  expect(Math.round(bar.y)).toBeGreaterThanOrEqual(box.h - 1);
  // the current page: in the middle, with its name and where it stands among them all
  await expect.poll(async () => Math.abs(await dotCentre(page, 0))).toBeLessThanOrEqual(1);
  await expect(page.locator('#dots .dot.on .dot-nm')).toHaveText('Home');
  await expect(page.locator('#dots .dot.on .dot-ct')).toHaveText('1/5');
  await expect(page.locator('#dots .dot.on .dot-nm')).toBeVisible();
  await expect(page.locator('#dots .dot').nth(1).locator('.dot-nm')).toBeHidden(); // the others show only their icon
  // its neighbours either side (the last page just before the first), the far ones out of sight
  expect(await shownOnWheel(page)).toEqual([0, 1, 4]);
  expect(await dotCentre(page, 1)).toBeGreaterThan(0);
  expect(await dotCentre(page, 4)).toBeLessThan(0);
  // a tap on the page before the first goes round to the last, which then turns to the middle
  await page.locator('#dots .dot').nth(4).click();
  await expect.poll(() => activeDot(page)).toBe(4);
  await expect.poll(async () => Math.abs(await dotCentre(page, 4))).toBeLessThanOrEqual(1);
  await expect(page.locator('#dots .dot.on .dot-nm')).toHaveText('Agenda');
  expect(await shownOnWheel(page)).toEqual([0, 3, 4]);
  expect(await dotCentre(page, 0)).toBeGreaterThan(0);
  await page.locator('#dots .dot').nth(3).click();
  await expect.poll(() => activeDot(page)).toBe(3);
});

test('always shown on the left: the pages are narrower and still turn one whole page at a time', async ({ page }) => {
  await show(page, { pageBar: 'bar', pageBarSide: 'left' });
  await expect(page.locator('#dots')).toHaveClass(/\bpb-vertical\b/);
  const box = await pagerBox(page);
  expect(box.w).toBe(800 - 58);
  expect(box.left).toBe(58);
  await page.locator('#dots .dot').nth(2).click();
  await expect.poll(() => activeDot(page)).toBe(2);
  await expect.poll(async () => (await pagerBox(page)).scroll).toBe(2 * (800 - 58));
  await page.keyboard.press('ArrowRight');
  await expect.poll(() => activeDot(page)).toBe(3);
});

test('shown when the dots are touched: the first touch opens the bar, it closes again by itself', async ({ page }) => {
  await show(page, { pageBar: 'auto' }, true, true);
  await expect(page.locator('#dots')).not.toHaveClass(/\bpagebar\b/);
  expect((await pagerBox(page)).h).toBe(400);              // nothing is taken from the pages
  await page.locator('#dots .dot').nth(3).click();        // opens the bar, goes nowhere
  await expect(page.locator('#dots')).toHaveClass(/\bpagebar\b/);
  expect(await activeDot(page)).toBe(0);
  await page.locator('#dots .dot').nth(1).click();        // now a page shown on the wheel opens
  await expect.poll(() => activeDot(page)).toBe(1);
  for (let i = 0; i < 6; i++) await page.clock.fastForward(1000);
  await expect(page.locator('#dots')).not.toHaveClass(/\bpagebar\b/);
});

test('the touch that opens the bar presses neither the overview nor the pause button', async ({ page }) => {
  // the bottom wheel has no grid or pause button: a tap on the current page opens the overview
  await show(page, { pageBar: 'auto' }, false, true);
  await page.locator('#dots .dot').first().click();
  await expect(page.locator('#dots')).toHaveClass(/pagebar/);
  await expect(page.locator('#overview')).toBeHidden();
  await expect(page.locator('#dots .page-all')).toBeHidden();
  await expect(page.locator('#dots .page-pause')).toBeHidden();
  await page.locator('#dots .dot.on').click();
  await expect(page.locator('#overview')).toBeVisible();
  // the side bar keeps both buttons, and the touch that opens it presses neither
  await show(page, { pageBar: 'auto', pageBarSide: 'left' });
  await page.locator('#dots .page-all').click();
  await expect(page.locator('#dots')).toHaveClass(/pb-vertical/);
  await expect(page.locator('#overview')).toBeHidden();
  await page.locator('#dots .page-all').click();
  await expect(page.locator('#overview')).toBeVisible();
  await show(page, { pageBar: 'auto', pageBarSide: 'left' });
  await page.locator('#dots .page-pause').click();
  await expect(page.locator('#dots')).toHaveClass(/pb-vertical/);
  await expect(page.locator('#dots')).not.toHaveClass(/\bpaused\b/);
  await page.locator('#dots .page-pause').click();
  await expect(page.locator('#dots')).toHaveClass(/\bpaused\b/);
});

test('a side bar shown by a touch stays centred with the controls at the top', async ({ page }) => {
  await show(page, { pageBar: 'auto', pageBarSide: 'left', controlsTop: true });
  await page.locator('#dots .dot').first().click();
  await expect(page.locator('#dots')).toHaveClass(/pb-vertical/);
  const bar = await page.locator('#dots').boundingBox();
  expect(bar.y).toBeGreaterThanOrEqual(0);
  expect(Math.abs(bar.y + bar.height / 2 - 200)).toBeLessThan(2);
});

test('hidden: no dots on screen, the pages keep the whole screen, and the volume keys and a long press still get around', async ({ page }) => {
  await show(page, { pageBar: 'hidden' });
  await expect(page.locator('#dots')).toBeHidden();
  const box = await pagerBox(page);
  expect(box.h).toBe(400);
  await page.evaluate(() => window.onAndroidKey('next'));
  await expect.poll(() => activeDot(page)).toBe(1);
  // a long press on an empty spot opens the overview of all pages
  const empty = await page.locator('.page').nth(1).boundingBox();
  await page.mouse.move(empty.x + empty.width - 10, empty.y + empty.height - 10);
  await page.mouse.down();
  await expect(page.locator('#overview')).toBeVisible({ timeout: 2000 });
  await page.mouse.up();
});
