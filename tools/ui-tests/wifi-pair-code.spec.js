const { test, expect } = require('@playwright/test');

// Settings › Phone › Wi-Fi & Tailscale › Pair a phone over Wi-Fi: next to the QR code, the six-digit code for the app's
// Enter code, with the addresses to type and the check code the phone must show.
test('the Wi-Fi pairing dialog shows the six-digit code, the address and the check code', async ({ page }) => {
  await page.goto('/settings/#general');
  await page.locator('#lanPair').click();
  const modal = page.locator('#modal');
  await expect(modal).toBeVisible();
  await expect(modal.locator('h3')).toContainText('DEMO-PC');
  await expect(modal.locator('img[alt]')).toHaveCount(2); // the app download and the pairing link: unchanged
  await expect(modal).toContainText('Or, in the Nookpad app, tap Enter code');
  await expect(page.locator('#pairCode')).toHaveText('305 718');
  await expect(modal).toContainText("Type this code and the computer's address: 192.168.1.20, 100.101.102.103. The phone then shows a check code: pair only if it is DE40 0001.");
  await expect(modal.locator('.pair-code')).toContainText(/Expires in 4:5\d/);
  await modal.locator('.pair-code').getByRole('button', { name: 'New code' }).click();
  await expect(page.locator('#pairCode')).toHaveText('305 718');
  await page.locator('#modalClose').click();
  await expect(modal).toBeHidden();
});

test('wrong guesses that used up the code are shown, and the QR code stays', async ({ page }) => {
  await page.goto('/settings/#general');
  await page.evaluate(() => { window.__demoPairCodeLocked = true; });
  await page.locator('#lanPair').click();
  const modal = page.locator('#modal');
  await expect(modal.locator('.pair-code')).toContainText('Too many wrong tries. Click New code.');
  await expect(page.locator('#pairCode')).toHaveClass(/expired/);
  await expect(modal).toContainText(/Expires in 4:5\d/); // the QR code's countdown
});

test('the code part of the dialog speaks the settings language', async ({ page }) => {
  await page.goto('/settings/#general');
  await page.evaluate(() => { NookpadI18n.setLang('de'); NookpadI18n.applyDom(); });
  await page.locator('#lanPair').click();
  const modal = page.locator('#modal');
  await expect(modal).toContainText('Oder in der Nookpad-App auf Code eingeben tippen');
  await expect(modal).toContainText('Prüfcode');
  await expect(modal.locator('.pair-code')).toContainText('Neuer Code');
});
