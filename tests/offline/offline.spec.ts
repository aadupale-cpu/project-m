import { expect, test } from '@playwright/test';

const ORIGIN = 'http://127.0.0.1:4173';

test('loads, battles, and persists saves completely offline with zero external requests', async ({
  context,
  page,
}) => {
  const externalRequests: string[] = [];
  const errors: string[] = [];

  page.on('request', (req) => {
    const url = req.url();
    if (url.startsWith('http://') || url.startsWith('https://')) {
      if (!url.startsWith(ORIGIN)) {
        externalRequests.push(url);
      }
    }
  });
  page.on('pageerror', (err) => errors.push(err.message));
  page.on('console', (msg) => {
    if (msg.type() === 'error') errors.push(msg.text());
  });

  await page.goto(ORIGIN, { waitUntil: 'networkidle' });

  const manifestStatus = await page.evaluate(async () => {
    const link = document.querySelector('link[rel="manifest"]')?.getAttribute('href');
    if (!link) return 0;
    const res = await fetch(link);
    return res.status;
  });
  expect(manifestStatus).toBe(200);

  const swReady = await page.evaluate(async () => {
    if (!('serviceWorker' in navigator)) return false;
    const reg = await navigator.serviceWorker.ready;
    return Boolean(reg.active);
  });
  expect(swReady).toBe(true);

  const hasController = await page.evaluate(() => Boolean(navigator.serviceWorker.controller));
  if (!hasController) {
    await page.reload({ waitUntil: 'networkidle' });
  }

  const cacheCount = await page.evaluate(async () => (await caches.keys()).length);
  expect(cacheCount).toBeGreaterThan(0);

  await page.getByTestId('btn-new-game').click();
  await expect(page.getByTestId('btn-continue')).toBeEnabled();

  await context.setOffline(true);

  // Offline reload 1: verify save + launch a full 2.5D battle offline
  await page.reload({ waitUntil: 'load' });
  await expect(page.locator('#game-stage canvas')).toBeVisible();
  const continueBtn = page.getByTestId('btn-continue');
  await expect(continueBtn).toBeEnabled();
  await continueBtn.click();
  await expect(page.getByTestId('status-note')).toContainText('Day 1');

  await page.getByTestId('btn-battle').click();
  await page.getByTestId('pick-frame_tide').click();
  await page.getByTestId('pick-frame_ember').click();
  await page.getByTestId('pick-frame_stone').click();
  await page.getByTestId('ai-easy').click();
  await page.getByTestId('btn-start-battle').click();
  await expect(page.getByTestId('battle-hud')).toBeVisible();

  await page.getByTestId('btn-speed').click();
  await page.getByTestId('btn-speed').click();
  await page.locator('[data-testid^="hand-card-"]:not([disabled])').first().click();
  await page.locator('[data-testid^="target-btn-"]').first().click();
  await page.getByTestId('btn-resolve').click();
  await expect(page.getByTestId('battle-round')).toContainText('Round 2', { timeout: 10000 });
  await page.getByTestId('btn-battle-quit').click();

  // Offline reload 2: confirm app shell + save still intact
  await page.reload({ waitUntil: 'load' });
  await expect(page.locator('#game-stage canvas')).toBeVisible();
  await expect(page.getByTestId('btn-continue')).toBeEnabled();

  expect(externalRequests).toEqual([]);
  expect(errors).toEqual([]);
});
