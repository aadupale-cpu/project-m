import { expect, test } from '@playwright/test';

const VIEWPORTS = [
  { name: 'desktop', width: 1280, height: 720 },
  { name: 'phone', width: 390, height: 844 },
];

for (const vp of VIEWPORTS) {
  test(`title screen works on ${vp.name} (${vp.width}x${vp.height})`, async ({ page }) => {
    const errors: string[] = [];
    page.on('pageerror', (err) => errors.push(err.message));
    page.on('console', (msg) => {
      if (msg.type() === 'error') errors.push(msg.text());
    });

    await page.setViewportSize({ width: vp.width, height: vp.height });
    await page.goto('/');

    const canvas = page.locator('#game-stage canvas');
    await expect(canvas).toBeVisible();
    const canvasBox = await canvas.boundingBox();
    expect(canvasBox).not.toBeNull();
    expect(canvasBox?.width ?? 0).toBeGreaterThan(300);
    expect(canvasBox?.height ?? 0).toBeGreaterThan(300);

    const newBtn = page.getByTestId('btn-new-game');
    const continueBtn = page.getByTestId('btn-continue');
    const settingsBtn = page.getByTestId('btn-settings');

    await expect(newBtn).toBeVisible();
    await expect(continueBtn).toBeDisabled();
    await expect(settingsBtn).toBeVisible();

    for (const btn of [newBtn, continueBtn, settingsBtn]) {
      const box = await btn.boundingBox();
      expect(box?.width ?? 0).toBeGreaterThanOrEqual(44);
      expect(box?.height ?? 0).toBeGreaterThanOrEqual(44);
    }

    await newBtn.click();
    await expect(continueBtn).toBeEnabled();
    await expect(page.getByTestId('status-note')).toContainText('saved locally');

    await settingsBtn.click();
    const modal = page.getByTestId('settings-modal');
    await expect(modal).toBeVisible();
    await page.getByTestId('toggle-reduced-motion').click();
    await expect(page.locator('html')).toHaveAttribute('data-reduced-motion', 'true');

    await page.keyboard.press('Escape');
    await expect(modal).toBeHidden();
    expect(errors).toEqual([]);
  });
}
