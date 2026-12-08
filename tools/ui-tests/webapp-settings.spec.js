const { test, expect } = require('@playwright/test');

// Settings › Phone › Wi-Fi & Tailscale › Add an iPhone or iPad (Safari): the web app needs no app on the phone. The
// dialog walks through trusting the computer's certificate (QR A, the profile), opening the web app and adding it to
// the Home Screen (QR B), and the code typed in the web app itself.
test('the iPhone dialog shows both QR codes, the check code and a code with its countdown', async ({ page }) => {
  await page.goto('/settings/#general');
  const add = page.locator('#webAppAdd');
  await expect(add).toBeEnabled();
  await expect(add).toHaveText('Add an iPhone or iPad (Safari)');
  await add.click();
  const modal = page.locator('#modal');
  await expect(modal).toBeVisible();
  await expect(modal.locator('h3')).toHaveText('Add an iPhone or iPad to DEMO-PC');
  await expect(modal.locator('.pair-qr')).toHaveCount(3);
  await expect(modal.locator('.pair-qr b').first()).toHaveText('1. Trust this computer (once)');
  await expect(modal.locator('img[alt="QR code: certificate profile"]')).toHaveAttribute('src', /^data:image\/svg\+xml;base64,/);
  await expect(modal.locator('img[alt="QR code: Nookpad web app"]')).toHaveAttribute('src', /^data:image\/svg\+xml;base64,/);
  await expect(modal).toContainText('Certificate Trust Settings and turn on Nookpad (DEMO-PC).');
  await expect(page.locator('#webAppCheck')).toHaveText('DE 40 00 01 AB CD');
  await expect(modal.locator('.webapp-code')).toHaveText('482913');
  await expect(modal).toContainText(/Expires in 4:5\d/);
  await expect(modal).toContainText('The iPhone connects to 192.168.1.20, 100.101.102.103 on port 8768.');
  await modal.getByRole('button', { name: 'New code' }).click();
  await expect(modal.locator('.webapp-code')).toHaveText('482913');
  await page.locator('#modalClose').click();
  await expect(modal).toBeHidden();
});

test('the iPhone button waits for Wi-Fi, and says why', async ({ page }) => {
  await page.goto('/settings/#general');
  await expect(page.locator('#webAppAdd')).toBeEnabled();
  await page.evaluate(() => { lanInfo = { ...lanInfo, configured: false, active: false, webActive: false }; renderLanStatus(); });
  await expect(page.locator('#webAppAdd')).toBeDisabled();
  await expect(page.locator('#webAppHint')).toHaveText('Turn on Wi-Fi above, click Save, then Restart to apply at the top.');
  await page.evaluate(() => { lanInfo = { ...lanInfo, configured: true, active: true, webActive: false, webPortProblem: 'in-use' }; renderLanStatus(); });
  await expect(page.locator('#webAppAdd')).toBeDisabled();
  await expect(page.locator('#webAppHint')).toContainText('port 8768 could not be opened');
});

test('the iPhone dialog speaks the settings language', async ({ page }) => {
  await page.goto('/settings/#general');
  await page.evaluate(() => { NookpadI18n.setLang('de'); NookpadI18n.applyDom(); renderLanStatus(); });
  await expect(page.locator('#webAppAdd')).toHaveText('iPhone oder iPad hinzufügen (Safari)');
  await page.locator('#webAppAdd').click();
  await expect(page.locator('#modal h3')).toHaveText('iPhone oder iPad mit DEMO-PC verbinden');
  await expect(page.locator('#modal')).toContainText('Neuer Code');
});
