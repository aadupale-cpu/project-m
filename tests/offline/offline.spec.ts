import { expect, test } from '@playwright/test';

const ORIGIN = 'http://127.0.0.1:4173';

test('loads and runs completely offline after first load with zero external requests', async ({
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

  await page.reload({ waitUntil: 'load' });
  await expect(page.locator('#game-stage canvas')).toBeVisible();
  const continueBtn = page.getByTestId('btn-continue');
  await expect(continueBtn).toBeEnabled();
  await continueBtn.click();
  await expect(page.getByTestId('status-note')).toContainText('Day 1');

  await page.reload({ waitUntil: 'load' });
  await expect(page.locator('#game-stage canvas')).toBeVisible();
  await expect(page.getByTestId('btn-continue')).toBeEnabled();

  expect(externalRequests).toEqual([]);
  expect(errors).toEqual([]);
});
