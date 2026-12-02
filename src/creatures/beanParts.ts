import type { PartDef } from '../core/types';
import {
  drawLine,
  fillEllipse,
  fillRect,
  fillTriangle,
  hexToRgb,
  mixRgb,
  shadeRgb,
  type PixelGrid,
  type Rgb,
} from '../game/pixelDraw';
import type { ElementalLut, NeoPixelPose } from './schema';

const INK: Rgb = [28, 28, 40];
const WHITE: Rgb = [252, 250, 246];
const CRIMSON: Rgb = [218, 56, 72];
const GOLD: Rgb = [252, 212, 92];
const BLUSH: Rgb = [244, 134, 138];

export function drawBeanBaseBody(
  grid: PixelGrid,
  rig: string,
  lut: ElementalLut,
  cx: number,
  cy: number,
  pose: NeoPixelPose,
): void {
  const isCast = pose === 'cast';
  const squat = pose === 'ready' ? 2 : isCast ? -2 : 0;
  const rx = isCast ? 14 : rig === 'chibi_plump_bud' ? 19 : 18;
  const ry = isCast ? 14.5 : rig === 'chibi_round_fin' ? 11.5 : 12;
  const by = cy + squat;

  // Chubby cat/beast ears rising from the horizontal bean-loaf silhouette
  fillTriangle(grid, cx - 12, by - 7, cx - 15, by - 18, cx - 4, by - 10, lut.midtone);
  fillTriangle(grid, cx + 4, by - 10, cx + 13, by - 18, cx + 11, by - 6, lut.deepShadow);
  fillTriangle(grid, cx - 11, by - 8, cx - 13, by - 15, cx - 6, by - 10, lut.highlight);

  if (rig === 'chibi_cube_husk') {
    fillRect(grid, cx - 17, by - 10, 34, 21, lut.midtone);
    fillRect(grid, cx - 13, by + 2, 22, 8, lut.belly);
    return;
  }
  fillEllipse(grid, cx, by, rx, ry, lut.midtone);
  fillEllipse(grid, cx - 4, by - 4, rx * 0.62, ry * 0.45, lut.highlight);
  fillEllipse(grid, cx + 4, by + 5, rx * 0.58, ry * 0.42, lut.deepShadow);
  fillEllipse(grid, cx - 2, by + 5, rx * 0.54, ry * 0.44, lut.belly);
}

export function drawBeanEyes(
  grid: PixelGrid,
  part: PartDef | undefined,
  cx: number,
  cy: number,
  pose: NeoPixelPose,
): void {
  const by = cy + (pose === 'ready' ? -1 : pose === 'cast' ? -4 : -2);
  const lx = cx - 8;
  const rx = cx + 2;

  if (pose === 'attack') {
    fillEllipse(grid, lx, by, 3.5, 3.5, WHITE);
    fillEllipse(grid, rx, by, 3.5, 3.5, WHITE);
    fillRect(grid, lx - 1, by - 1, 2, 2, INK);
    fillRect(grid, rx - 1, by - 1, 2, 2, INK);
  } else {
    const h = pose === 'ready' ? 2.5 : 3.2;
    fillEllipse(grid, lx, by, 2.8, h, INK);
    fillEllipse(grid, rx, by, 2.8, h, INK);
    if (pose === 'cast') {
      fillRect(grid, lx - 1, by - 1, 2, 2, GOLD);
      fillRect(grid, rx - 1, by - 1, 2, 2, GOLD);
    } else {
      fillRect(grid, lx - 1.5, by - 2, 1.5, 1.5, WHITE);
      fillRect(grid, rx - 1.5, by - 2, 1.5, 1.5, WHITE);
    }
  }

  const shape = part?.art.shape ?? '';
  if (shape === 'third_eye_brow' || shape === 'cinder_sockets') {
    fillEllipse(grid, cx - 3, by - 6, 3, 2.2, CRIMSON);
    fillRect(grid, cx - 3, by - 7, 1, 2, INK);
    return;
  }
  if (shape === 'stitched_pearls') {
    drawLine(grid, lx - 3, by + 5, rx + 3, by + 3, CRIMSON, 1.2);
    return;
  }
  fillEllipse(grid, lx - 4, by + 3, 2.2, 1.4, BLUSH);
  fillEllipse(grid, rx + 4, by + 3, 2.2, 1.4, BLUSH);
}

export function drawBeanMaw(
  grid: PixelGrid,
  part: PartDef | undefined,
  cx: number,
  cy: number,
  pose: NeoPixelPose,
): void {
  const by = cy + (pose === 'ready' ? 4 : pose === 'cast' ? 1 : 3);
  const c = part?.art.accent ? hexToRgb(part.art.accent) : WHITE;
  if (pose === 'idle') {
    drawLine(grid, cx - 5, by, cx - 3, by + 2, INK, 1.2);
    drawLine(grid, cx - 3, by + 2, cx - 1, by, INK, 1.2);
    drawLine(grid, cx - 1, by + 2, cx + 1, by, INK, 1.2);
    return;
  }
  if (pose === 'attack' || pose === 'cast') {
    fillEllipse(grid, cx - 3, by + 1, 4.5, 2.5, INK);
    fillRect(grid, cx - 5, by, 4, 2, c);
    return;
  }
  drawLine(grid, cx - 5, by + 1, cx, by + 1, INK, 1.4);
}

export function drawBeanLimbs(
  grid: PixelGrid,
  part: PartDef | undefined,
  lut: ElementalLut,
  cx: number,
  cy: number,
  pose: NeoPixelPose,
): void {
  const c = part?.art.accent ? mixRgb(lut.midtone, hexToRgb(part.art.accent), 0.35) : lut.midtone;
  const dark = shadeRgb(c, 0.78);
  const fy = cy + (pose === 'cast' ? 10 : 12);

  if (pose === 'cast') {
    fillEllipse(grid, cx - 10, cy - 2, 3.2, 4.2, lut.highlight);
    fillEllipse(grid, cx + 6, cy - 3, 3.2, 4.2, c);
    fillEllipse(grid, cx - 6, fy + 2, 4, 3, dark);
    fillEllipse(grid, cx + 5, fy + 2, 4, 3, dark);
    return;
  }
  // 4 stubby quadruped legs under the horizontal bean-loaf body
  const splay = pose === 'ready' ? 2 : 0;
  const lunge = pose === 'attack' ? 4 : 0;
  fillEllipse(grid, cx - 13 - lunge - splay, fy - 1, 3.8, 3.2, lut.highlight);
  fillEllipse(grid, cx - 4 - lunge, fy + 1, 3.8, 3.2, c);
  fillEllipse(grid, cx + 7 + lunge * 0.6, fy, 3.8, 3.2, dark);
  fillEllipse(grid, cx + 14 + lunge + splay, fy - 1, 3.6, 3, dark);
}

export function drawNeoPixelPoseVfx(
  grid: PixelGrid,
  pose: NeoPixelPose,
  lut: ElementalLut,
  cx: number,
  cy: number,
): void {
  if (pose === 'ready') {
    fillEllipse(grid, cx - 18, cy + 13, 3, 1.5, [196, 188, 166]);
    fillEllipse(grid, cx + 17, cy + 13, 3, 1.5, [196, 188, 166]);
    return;
  }
  if (pose === 'attack') {
    drawLine(grid, cx + 10, cy - 16, cx + 26, cy - 22, [255, 244, 198], 1.5);
    drawLine(grid, cx - 22, cy - 8, cx - 27, cy + 10, WHITE, 2);
    drawLine(grid, cx - 19, cy - 4, cx - 24, cy + 12, lut.vfxAccent, 1.5);
    return;
  }
  if (pose === 'cast') {
    const motes: readonly [number, number, Rgb][] = [
      [-18, -19, GOLD],
      [16, -18, lut.vfxAccent],
      [-20, 4, lut.vfxAccent],
      [18, 6, GOLD],
      [0, -24, WHITE],
    ];
    for (const [dx, dy, col] of motes) {
      fillRect(grid, cx + dx, cy + dy, 2, 2, col);
    }
  }
}
