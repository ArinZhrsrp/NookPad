// The iPhone web app opens agent/Nookpad.Agent/webapp-shell.html: a landscape frame around the panel, turned a
// quarter while the phone stands upright, so the panel is always laid out sideways and taps still land on what they hit.
const { test, expect } = require('@playwright/test');
const fs = require('fs');
const path = require('path');

const SHELL = fs.readFileSync(path.join(__dirname, '..', '..', 'agent', 'Nookpad.Agent', 'webapp-shell.html'), 'utf8')
  .replace('src="/index.html"', 'src="/panel/"');

async function open(page, size) {
  await page.setViewportSize(size);
  await page.route('**/webapp-shell', (r) => r.fulfill({ contentType: 'text/html', body: SHELL }));
  await page.goto('/webapp-shell');
  const frame = page.frame({ url: /\/panel\/$/ });
  await frame.waitForSelector('.page');
  return frame;
}

test('upright, the panel gets a landscape screen and the frame is turned', async ({ page }) => {
  const frame = await open(page, { width: 390, height: 844 });
  await expect(page.locator('html')).toHaveClass(/turned/);
  const [w, h] = await frame.evaluate(() => [innerWidth, innerHeight]);
  expect(w).toBe(844);
  expect(h).toBe(390);
});

test('sideways, the frame is not turned and fills the screen', async ({ page }) => {
  const frame = await open(page, { width: 844, height: 390 });
  await expect(page.locator('html')).not.toHaveClass(/turned/);
  expect(await frame.evaluate(() => [innerWidth, innerHeight])).toEqual([844, 390]);
});

test('a tap on the turned screen reaches the element drawn under it', async ({ page }) => {
  const frame = await open(page, { width: 390, height: 844 });
  // a point in the panel's own (landscape) coordinates, and where the turned frame draws it on the upright screen
  const local = { x: 600, y: 120 };
  await frame.evaluate(({ x, y }) => {
    const dot = document.createElement('div');
    dot.id = 'probe';
    Object.assign(dot.style, { position: 'fixed', left: `${x - 20}px`, top: `${y - 20}px`, width: '40px', height: '40px', zIndex: 999 });
    dot.addEventListener('pointerdown', (e) => { window.probeHit = [e.clientX, e.clientY]; });
    document.body.append(dot);
  }, local);
  await page.mouse.click(390 - local.y, local.x);
  const hit = await frame.evaluate(() => window.probeHit);
  expect(hit).toBeTruthy();
  expect(Math.abs(hit[0] - local.x)).toBeLessThan(2);
  expect(Math.abs(hit[1] - local.y)).toBeLessThan(2);
});

test('turning the phone sideways and back keeps the panel landscape', async ({ page }) => {
  const frame = await open(page, { width: 390, height: 844 });
  await page.setViewportSize({ width: 844, height: 390 });
  await expect(page.locator('html')).not.toHaveClass(/turned/);
  await page.setViewportSize({ width: 390, height: 844 });
  await expect(page.locator('html')).toHaveClass(/turned/);
  await expect.poll(() => frame.evaluate(() => innerWidth > innerHeight)).toBe(true);
});

test('the frame covers the whole screen, upright and sideways', async ({ page }) => {
  await open(page, { width: 390, height: 844 });
  const box = await page.locator('#panel').boundingBox();
  expect(box).toEqual({ x: 0, y: 0, width: 390, height: 844 });
  await page.setViewportSize({ width: 844, height: 390 });
  await expect.poll(() => page.locator('#panel').boundingBox()).toEqual({ x: 0, y: 0, width: 844, height: 390 });
});

test('upright, the panel keeps its cards clear of the status bar and the home indicator', async ({ page }) => {
  const frame = await open(page, { width: 390, height: 844 });
  // Chromium has no safe areas: give the shell's probe an iPhone's (status bar 59, home indicator 34)
  await page.evaluate(() => {
    document.getElementById('insets').style.padding = '59px 0px 34px 0px';
    dispatchEvent(new Event('resize'));
  });
  const sa = () => frame.evaluate(() => ['top', 'right', 'bottom', 'left']
    .map((s) => document.documentElement.style.getPropertyValue('--sa-' + s)));
  // turned, the frame's left edge lies along the status bar and its right edge along the home indicator
  await expect.poll(sa).toEqual(['0px', '34px', '0px', '59px']);
  const pad = await frame.evaluate(() => { const s = getComputedStyle(document.querySelector('.page')); return [s.paddingLeft, s.paddingRight]; });
  expect(pad).toEqual(['59px', '34px']);
  // a frame loaded again gets them too
  await frame.evaluate(() => location.reload());
  const again = page.frame({ url: /\/panel\/$/ });
  await again.waitForSelector('.page');
  await expect.poll(() => again.evaluate(() => document.documentElement.style.getPropertyValue('--sa-left'))).toBe('59px');
});
