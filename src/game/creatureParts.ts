import type { PartDef } from '../core/types';
import {
  drawLine,
  fillEllipse,
  fillRect,
  fillTriangle,
  hexToRgb,
  shadeRgb,
  type PixelGrid,
  type Rgb,
} from './pixelDraw';

const INK: Rgb = [32, 34, 46];
const CRIMSON: Rgb = [220, 52, 68];
const BONE: Rgb = [245, 238, 218];
const GOLD: Rgb = [244, 192, 78];

export function partColor(part: PartDef, fallback: Rgb): Rgb {
  return part.art.accent ? hexToRgb(part.art.accent) : fallback;
}

export function drawTailPart(
  grid: PixelGrid,
  part: PartDef,
  cx: number,
  cy: number,
  bob: number,
): void {
  const c = partColor(part, [242, 184, 75]);
  const shape = part.art.shape;
  const tx = cx + 17;
  const ty = cy + 3 + bob;
  if (shape === 'fuse_wick') {
    drawLine(grid, cx + 10, ty + 2, tx + 4, ty - 6, INK, 2);
    fillEllipse(grid, tx + 4, ty - 7, 4, 4, [255, 118, 64]);
    fillEllipse(grid, tx + 4, ty - 8, 2, 2, GOLD);
    return;
  }
  if (shape === 'censer_mace' || shape === 'suture_cord') {
    drawLine(grid, cx + 9, ty + 3, tx + 3, ty + 1, INK, 2);
    fillEllipse(grid, tx + 4, ty + 1, 4.5, 4.5, c);
    fillEllipse(grid, tx + 4, ty + 1, 2, 2, CRIMSON);
    return;
  }
  if (shape === 'quill_fan' || shape === 'spine_fin') {
    fillTriangle(grid, cx + 8, ty, tx + 7, ty - 9, tx + 3, ty + 4, c);
    fillTriangle(grid, cx + 9, ty + 2, tx + 8, ty - 1, tx + 2, ty + 7, shadeRgb(c, 0.85));
    return;
  }
  fillEllipse(grid, tx, ty, 6, 5, c);
  fillEllipse(grid, tx + 2, ty - 2, 3, 3, BONE);
}

export function drawMantlePart(
  grid: PixelGrid,
  part: PartDef,
  cx: number,
  cy: number,
  bob: number,
): void {
  const c = partColor(part, [142, 198, 165]);
  const shape = part.art.shape;
  const my = cy - 4 + bob;
  if (shape === 'grafted_bastion' || shape === 'salted_shell') {
    fillEllipse(grid, cx + 5, my, 12, 10, shadeRgb(c, 0.82));
    fillEllipse(grid, cx + 4, my - 2, 9, 7, c);
    drawLine(grid, cx, my - 6, cx + 9, my + 2, BONE, 1.5);
    return;
  }
  if (shape === 'wing_cape' || shape === 'tattered_shroud') {
    fillTriangle(grid, cx + 2, my - 6, cx + 19, my - 11, cx + 13, my + 8, c);
    fillTriangle(grid, cx - 8, my - 4, cx - 18, my - 8, cx - 12, my + 6, shadeRgb(c, 0.85));
    return;
  }
  fillEllipse(grid, cx + 4, my + 1, 11, 8, c);
  drawLine(grid, cx - 2, my - 3, cx + 9, my + 3, CRIMSON, 1.2);
}

export function drawLimbsPart(
  grid: PixelGrid,
  part: PartDef,
  cx: number,
  cy: number,
  lungeX: number,
): void {
  const c = partColor(part, [125, 207, 166]);
  const shape = part.art.shape;
  const fy = cy + 13;
  fillEllipse(grid, cx - 8, fy, 4.5, 3, shadeRgb(c, 0.8));
  fillEllipse(grid, cx + 6, fy, 4.5, 3, shadeRgb(c, 0.8));

  const handX = cx - 13 - lungeX;
  const handY = cy + 3;
  if (shape === 'bone_cleavers' || shape === 'marrow_spikes') {
    fillTriangle(grid, handX, handY, handX - 7, handY - 5, handX - 3, handY + 5, BONE);
    fillRect(grid, handX - 4, handY, 3, 2, CRIMSON);
    return;
  }
  if (shape === 'needle_talons' || shape === 'maul_knuckles') {
    fillEllipse(grid, handX - 1, handY + 1, 4.5, 4, c);
    drawLine(grid, handX - 4, handY + 1, handX - 7, handY + 4, CRIMSON, 1.5);
    return;
  }
  fillEllipse(grid, handX, handY + 1, 4, 3.5, c);
}

export function drawCrestPart(
  grid: PixelGrid,
  part: PartDef,
  cx: number,
  cy: number,
  bob: number,
): void {
  const c = partColor(part, GOLD);
  const shape = part.art.shape;
  const hy = cy - 16 + bob;
  if (shape === 'cracked_halo') {
    drawLine(grid, cx - 9, hy - 4, cx - 2, hy - 6, GOLD, 2);
    drawLine(grid, cx + 2, hy - 6, cx + 9, hy - 4, GOLD, 2);
    return;
  }
  if (shape === 'sutured_sprout' || shape === 'plumed_spine') {
    fillEllipse(grid, cx - 4, hy - 2, 4, 3, c);
    fillEllipse(grid, cx + 3, hy - 3, 4, 3, c);
    drawLine(grid, cx - 3, hy + 1, cx + 3, hy + 1, CRIMSON, 1.2);
    return;
  }
  if (shape === 'bone_mitre' || shape === 'riveted_horn') {
    fillTriangle(grid, cx - 1, hy - 9, cx - 6, hy + 1, cx + 4, hy + 1, BONE);
    drawLine(grid, cx - 3, hy - 2, cx + 2, hy - 2, CRIMSON, 1);
    return;
  }
  fillTriangle(grid, cx, hy - 8, cx - 5, hy + 1, cx + 5, hy + 1, c);
}

export function drawEyesPart(
  grid: PixelGrid,
  part: PartDef,
  cx: number,
  cy: number,
  bob: number,
): void {
  const shape = part.art.shape;
  const ey = cy - 3 + bob;
  fillEllipse(grid, cx - 7, ey, 3, 3.5, INK);
  fillEllipse(grid, cx + 3, ey, 3, 3.5, INK);
  fillRect(grid, cx - 8, ey - 2, 1.5, 1.5, [255, 255, 255]);
  fillRect(grid, cx + 2, ey - 2, 1.5, 1.5, [255, 255, 255]);

  if (shape === 'third_eye_brow' || shape === 'cinder_sockets') {
    fillEllipse(grid, cx - 2, ey - 6, 3, 2.5, CRIMSON);
    fillRect(grid, cx - 2, ey - 7, 1, 2, INK);
    return;
  }
  if (shape === 'stitched_pearls') {
    drawLine(grid, cx - 10, ey + 5, cx + 6, ey + 2, CRIMSON, 1.2);
    drawLine(grid, cx - 5, ey + 2, cx - 4, ey + 6, INK, 1);
    drawLine(grid, cx + 1, ey + 1, cx + 2, ey + 5, INK, 1);
    return;
  }
  fillEllipse(grid, cx - 11, ey + 3, 2.5, 1.5, [244, 145, 145]);
  fillEllipse(grid, cx + 7, ey + 3, 2.5, 1.5, [244, 145, 145]);
}

export function drawMawPart(
  grid: PixelGrid,
  part: PartDef,
  cx: number,
  cy: number,
  bob: number,
  isAttacking: boolean,
): void {
  const c = partColor(part, BONE);
  const my = cy + 4 + bob;
  const open = isAttacking ? 3 : 1.5;
  fillEllipse(grid, cx - 2, my, 4.5, open, INK);
  fillRect(grid, cx - 4, my - 1, 1.5, 1.5, c);
  fillRect(grid, cx, my - 1, 1.5, 1.5, c);
}
