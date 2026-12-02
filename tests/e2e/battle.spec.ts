import { expect, test, type Page } from '@playwright/test';

const VIEWPORTS = [
  { name: 'desktop', width: 1280, height: 720 },
  { name: 'phone', width: 390, height: 844 },
];

async function pickSquadAndStart(
  page: Page,
  frames: readonly string[],
  tier: 'easy' | 'normal' | 'hard',
): Promise<void> {
  for (const frame of frames) {
    await page.getByTestId(`pick-${frame}`).click();
  }
  await page.getByTestId(`ai-${tier}`).click();
  await page.getByTestId('btn-start-battle').click();
  await expect(page.getByTestId('battle-hud')).toBeVisible();
}

async function playHandAndResolve(page: Page): Promise<void> {
  for (let attempt = 0; attempt < 6; attempt++) {
    const cards = page.locator('[data-testid^="hand-card-"]:not([disabled])');
    const count = await cards.count();
    if (count === 0) break;
    await cards.first().click();
    const targetBtn = page.locator('[data-testid^="target-btn-"]').first();
    if ((await targetBtn.count()) > 0) {
      await targetBtn.click();
    } else {
      break;
    }
  }
  await page.getByTestId('btn-resolve').click();
}

for (const vp of VIEWPORTS) {
  test(`playtest script A on ${vp.name} (${vp.width}x${vp.height})`, async ({ page }) => {
    test.setTimeout(120000);
    const errors: string[] = [];
    page.on('pageerror', (err) => errors.push(err.message));
    page.on('console', (msg) => {
      if (msg.type() === 'error') errors.push(msg.text());
    });

    await page.setViewportSize({ width: vp.width, height: vp.height });
    await page.goto('/');

    // 1. Open Team Select and verify 6 starter creatures
    await page.getByTestId('btn-battle').click();
    await expect(page.getByTestId('team-select')).toBeVisible();
    await expect(page.locator('[data-testid^="pick-frame_"]')).toHaveCount(6);

    // 2. Pick 3 creatures, win a battle on Easy (using 3x speed + undo check)
    await pickSquadAndStart(page, ['frame_tide', 'frame_ember', 'frame_stone'], 'easy');

    // Verify 30+ fps on phone viewport during active 2.5D BattleScene
    if (vp.name === 'phone') {
      const fps = await page.evaluate(
        () =>
          new Promise<number>((resolve) => {
            const times: number[] = [];
            const tick = (t: number) => {
              times.push(t);
              if (times.length >= 25) {
                const span = (times[times.length - 1] ?? t) - (times[0] ?? t);
                resolve(span > 0 ? ((times.length - 1) * 1000) / span : 60);
                return;
              }
              requestAnimationFrame(tick);
            };
            requestAnimationFrame(tick);
          }),
      );
      expect(fps).toBeGreaterThanOrEqual(30);
    }

    // Set speed to 3x and test card preview + undo + grid toggle
    await page.getByTestId('btn-speed').click();
    await page.getByTestId('btn-speed').click();
    await expect(page.getByTestId('btn-speed')).toContainText('3x');

    await page.getByTestId('btn-grid').click();
    await page.getByTestId('btn-grid').click();

    await page.locator('[data-testid^="hand-card-"]:not([disabled])').first().click();
    await expect(page.getByTestId('damage-preview')).not.toBeEmpty();
    await page.locator('[data-testid^="target-btn-"]').first().click();
    await expect(page.getByTestId('btn-undo')).toBeEnabled();
    await page.getByTestId('btn-undo').click();

    // Check tap targets >= 44px on battle HUD controls
    for (const tid of ['btn-speed', 'btn-grid', 'btn-battle-quit', 'btn-undo', 'btn-resolve']) {
      const box = await page.getByTestId(tid).boundingBox();
      expect(box?.width ?? 0).toBeGreaterThanOrEqual(44);
      expect(box?.height ?? 0).toBeGreaterThanOrEqual(44);
    }

    // Play out rounds until Victory
    for (let r = 0; r < 24; r++) {
      await expect
        .poll(async () =>
          (await page.getByTestId('battle-result').isVisible()) ||
          (await page.getByTestId('btn-resolve').isEnabled()),
        )
        .toBe(true);
      if (await page.getByTestId('battle-result').isVisible()) break;
      await playHandAndResolve(page);
    }
    await expect(page.getByTestId('battle-result')).toBeVisible();
    await expect(page.getByTestId('result-title')).toHaveText('Victory!');

    // 3. Switch team and lose a battle on Hard
    await page.getByTestId('btn-switch-team').click();
    await pickSquadAndStart(page, ['frame_gale', 'frame_bloom', 'frame_umbra'], 'hard');

    if (!(await page.getByTestId('btn-speed').innerText()).includes('3x')) {
      await page.getByTestId('btn-speed').click();
      await page.getByTestId('btn-speed').click();
    }

    for (let r = 0; r < 24; r++) {
      await expect
        .poll(async () =>
          (await page.getByTestId('battle-result').isVisible()) ||
          (await page.getByTestId('btn-resolve').isEnabled()),
        )
        .toBe(true);
      if (await page.getByTestId('battle-result').isVisible()) break;
      await page.getByTestId('btn-resolve').click();
    }
    await expect(page.getByTestId('battle-result')).toBeVisible();
    await expect(page.getByTestId('result-title')).toHaveText('Defeated');

    // 4. Retry -> confirm fresh Round 1 -> Quit to Title
    await page.getByTestId('btn-retry').click();
    await expect(page.getByTestId('battle-round')).toContainText('Round 1');
    await page.getByTestId('btn-battle-quit').click();
    await expect(page.getByTestId('btn-battle')).toBeVisible();

    expect(errors).toEqual([]);
  });
}
