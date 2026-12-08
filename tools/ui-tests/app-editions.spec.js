const { test, expect } = require('@playwright/test');

// The two Android apps: the standard one (what a browser downloads; Google Play Protect blocks a downloaded app with a
// notification listener) and the full one (installed over USB). Settings › Phone bridge offers the full app to a phone
// with the standard one, and Settings › Phone › Install the app walks through installing on Android and on an iPhone.

async function openBridge(page, { edition = 'standard', usb = true } = {}) {
  await page.addInitScript(([e, u]) => { window.__demoOs = 'macos'; window.__demoAppEdition = e; window.__demoUsb = u; }, [edition, usb]);
  await page.goto('/settings/#s/device/bridge');
  await expect(page.locator('#bridgeCard')).toBeVisible();
}

test('a phone with the standard app is offered the full one for notifications', async ({ page }) => {
  await openBridge(page);
  const note = page.locator('#bridgeFullApp');
  await expect(note).toBeVisible();
  await expect(note).toContainText('Phone notifications need the full app: plug the phone in and click Install the full app.');
  // clipboard sharing does not need the full app: its switch stays
  await expect(page.locator('[data-bind="bridge.clipboard"]')).toBeEnabled();
  const calls = [];
  page.on('request', (r) => { if (r.url().includes('/api/phone/install-full')) calls.push(r.method()); });
  await page.locator('#bridgeInstallFull').click();
  await expect(page.locator('#bridgeInstallFullText')).toHaveText("Installed. Now turn on Show notifications on the Mac on the phone's Phone bridge screen.");
  // the phone now reports the full app: the note goes at the next refresh
  await page.evaluate(() => loadInfo());
  await expect(note).toBeHidden();
});

test('the full app is installed over USB only, and the note says so', async ({ page }) => {
  await openBridge(page, { usb: false });
  await expect(page.locator('#bridgeInstallFull')).toBeDisabled();
  await expect(page.locator('#bridgeInstallFullText')).toHaveText('Plug the phone into this computer with USB debugging on first.');
});

test('a phone with the full app sees no note', async ({ page }) => {
  await openBridge(page, { edition: 'full' });
  await expect(page.locator('#bridgeFullApp')).toBeHidden();
});

test('Install the app has an Android guide and an iPhone / iPad guide, each with its buttons', async ({ page }) => {
  await page.goto('/settings/#s/system/install');
  const card = page.locator('#installCard');
  await expect(card).toBeVisible();
  await expect(card.locator('h4')).toHaveText(['Android', 'iPhone / iPad']);
  const android = page.locator('#installAndroid');
  await expect(android).toContainText('Way 1: over USB (recommended)');
  await expect(android).toContainText('tap Build number 7 times');
  // the download is the standard app of this version, as a QR code and a link
  await expect(page.locator('#installApkQr')).toHaveAttribute('src', /^data:image\/svg\+xml;base64,/);
  await expect(page.locator('#installApkLink')).toHaveText(/\/releases\/download\/v[\d.]+\/Nookpad-[\d.]+\.apk$/);
  await expect(android).toContainText('This is the standard app, which Google Play Protect does not block.');
  await android.locator('summary').click();
  await expect(android).toContainText('The phone only charges');
  // Pair a phone over Wi-Fi opens the same dialog as the Wi-Fi card's button
  await page.locator('#installGuidePair').click();
  await expect(page.locator('#modal')).toBeVisible();
  await expect(page.locator('#pairCode')).toHaveText('305 718');
  await page.locator('#modalClose').click();
  // the iPhone guide's button is the Wi-Fi card's Add an iPhone or iPad
  const ios = page.locator('#installIos');
  await expect(ios).toContainText('Certificate Trust Settings');
  await expect(ios.locator('a[href$="ios/Nookpad/README.md"]')).toBeVisible();
  await expect(page.locator('#installGuideIos')).toBeEnabled();
  await page.locator('#installGuideIos').click();
  await expect(page.locator('#modal h3')).toHaveText('Add an iPhone or iPad to DEMO-PC');
  await page.locator('#modalClose').click();
});

test('the iPhone guide waits for Wi-Fi & Tailscale and says why', async ({ page }) => {
  await page.goto('/settings/#s/system/install');
  await page.evaluate(() => { lanInfo = { ...lanInfo, configured: false, active: false, webActive: false }; renderLanStatus(); });
  await expect(page.locator('#installGuideIos')).toBeDisabled();
  await expect(page.locator('#installGuideIosHint')).toHaveText('Turn on Wi-Fi & Tailscale below, click Save, then Restart to apply at the top.');
});

test('the guide and the Phone bridge note speak the settings language', async ({ page }) => {
  await openBridge(page);
  await page.evaluate(() => { NookpadI18n.setLang('de'); NookpadI18n.applyDom(); });
  await expect(page.locator('#bridgeInstallFull')).toHaveText('Volle App installieren');
  await page.goto('/settings/#s/system/install');
  await page.evaluate(() => { NookpadI18n.setLang('de'); NookpadI18n.applyDom(); });
  await expect(page.locator('#installCard h3')).not.toHaveText('Install the app');
  await expect(page.locator('#installGuideApp')).toHaveText('Telefon-App installieren');
});
