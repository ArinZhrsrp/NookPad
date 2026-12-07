const { test, expect } = require('@playwright/test');

// 頁面很多時，底部選單列是一個轉輪：目前頁面在中間並顯示名稱，兩旁的頁面只有圖示，太遠的頁面藏起來；側邊欄則是可捲動的直欄。
// With many pages the bottom page bar is a wheel: the current page in the middle with its name, the pages beside it
// showing only their icon, the ones too far out hidden; the side bar is a column that scrolls instead.
const DEFAULT_PAGES = Array.from({ length: 11 }, (_, i) => ({ id: 'p' + i, title: 'Page ' + (i + 1), icon: '★', widgets: [] }));

async function load(page, size, display = {}, pages = DEFAULT_PAGES) {
  await page.setViewportSize(size);
  await page.emulateMedia({ reducedMotion: 'reduce' }); // no opening spin of the wheel
  await page.goto('/panel/style.css');
  await page.evaluate(([pages, display]) => {
    localStorage.clear();
    localStorage.setItem('pb-demo-config', JSON.stringify({ night: { enabled: false }, shortcuts: [], pages,
      display: { idleReturnSec: 0, pageBar: 'bar', ...display } }));
  }, [pages, display]);
  await page.goto('/panel/');
  await expect(page.locator('#pager .page')).toHaveCount(pages.length);
  await expect(page.locator('#dots')).toHaveClass(/pagebar/); // the bar is on (pageBar: 'bar')
}

const visibleNames = (page) => page.locator('#dots .dot .dot-nm:visible').count();
/** Each page's place on the wheel (0 = the middle, negative = to the left), or null when it is out of sight. */
const places = (page) => page.locator('#dots .dot').evaluateAll((d) => d.map((x) => (x.dataset.hid ? null : +x.dataset.k)));
const activeDot = (page) => page.locator('#dots i').evaluateAll((d) => d.findIndex((x) => x.classList.contains('on')));

test('a narrow screen with many pages: the wheel names only the current page and hides the far ones', async ({ page }) => {
  await load(page, { width: 750, height: 360 });
  await expect(page.locator('#dots')).not.toHaveClass(/pb-vertical/);
  expect(await visibleNames(page)).toBe(1);
  await expect(page.locator('#dots .dot.on .dot-nm')).toHaveText('Page 1');
  const at = await places(page);
  expect(at[0]).toBe(0);
  const shown = at.filter((k) => k !== null);
  expect(shown.length).toBeLessThan(DEFAULT_PAGES.length);        // some are out of sight...
  expect(shown.filter((k) => k < 0).length).toBe(shown.filter((k) => k > 0).length); // ...as many either side
  expect(at[DEFAULT_PAGES.length - 1]).toBe(-1);                   // no ends: the last page sits just before the first
  // the bar stays on the screen
  const bar = await page.locator('#dots').boundingBox();
  expect(bar.x).toBeGreaterThanOrEqual(0);
  expect(bar.x + bar.width).toBeLessThanOrEqual(750);
  // a page out of sight cannot be tapped
  const far = at.findIndex((k) => k === null);
  await expect(page.locator('#dots .dot').nth(far)).toHaveCSS('pointer-events', 'none');
});

test('the wheel turns with the page: the new current page moves to the middle', async ({ page }) => {
  await load(page, { width: 1600, height: 900 });
  await page.keyboard.press('ArrowRight');
  await page.keyboard.press('ArrowRight');
  await expect.poll(() => activeDot(page)).toBe(2);
  await expect.poll(async () => (await places(page))[2]).toBe(0);
  await expect(page.locator('#dots .dot.on .dot-nm')).toHaveText('Page 3');
  await expect(page.locator('#dots .dot.on .dot-ct')).toHaveText('3/11');
  expect(await visibleNames(page)).toBe(1);
  const at = await places(page);
  expect(at[1]).toBe(-1);
  expect(at[3]).toBe(1);
});

test('the side bar is a column that scrolls: every page, none turned away, the current one in view', async ({ page }) => {
  await load(page, { width: 750, height: 360 }, { pageBarSide: 'left' });
  await expect(page.locator('#dots')).toHaveClass(/pb-vertical/);
  await expect(page.locator('#dots')).toHaveClass(/pb-scroll/); // 11 pages do not fit 360 px
  expect((await places(page)).every((k) => Number.isNaN(k))).toBe(true); // no place on a wheel
  expect(await visibleNames(page)).toBe(1);
  for (let i = 0; i < 9; i++) await page.keyboard.press('ArrowRight');
  await expect.poll(() => activeDot(page)).toBe(9);
  const inView = () => page.evaluate(() => {
    const b = document.getElementById('dots').getBoundingClientRect(), d = document.querySelector('#dots .dot.on').getBoundingClientRect();
    return d.top >= b.top && d.bottom <= b.bottom;
  });
  await expect.poll(inView).toBe(true);
});

// 沒有圖示的頁面不能被隱藏名稱（否則按鈕變空白）。
// A page without an icon keeps its name on the wheel (otherwise its button goes blank).
test('a page without an icon keeps its name on the wheel', async ({ page }) => {
  const pages = DEFAULT_PAGES.map((p, i) => (i === 1 ? { ...p, icon: '' } : p));
  await load(page, { width: 750, height: 360 }, {}, pages);
  await expect(page.locator('#dots .dot').nth(1).locator('.dot-nm')).toBeVisible();
  expect(await visibleNames(page)).toBe(2); // 目前頁 + 無圖示頁 / the current page + the icon-less one
});
