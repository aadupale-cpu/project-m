import Phaser from 'phaser';
import type { ContentRegistry } from '../core/contentLoader';
import type { CreatureInstance, PartDef } from '../core/types';
import {
  drawCrestPart,
  drawEyesPart,
  drawLimbsPart,
  drawMantlePart,
  drawMawPart,
  drawTailPart,
} from './creatureParts';
import {
  applySelOutAndLighting,
  createPixelGrid,
  drawLine,
  fillEllipse,
  fillRect,
  gridToCanvas,
  hexToRgb,
  mixRgb,
  registerGridTexture,
  shadeRgb,
  type PixelGrid,
  type Rgb,
} from './pixelDraw';

export type CreaturePose = 'idle' | 'stance' | 'attack' | 'cast';

const POSES: readonly CreaturePose[] = ['idle', 'stance', 'attack', 'cast'];

function drawChibiBody(
  grid: PixelGrid,
  rig: string,
  baseRgb: Rgb,
  cx: number,
  cy: number,
  bob: number,
): void {
  const belly = mixRgb(baseRgb, [248, 242, 224], 0.72);
  const dark = shadeRgb(baseRgb, 0.84);
  const by = cy + bob;

  // Chibi ears/horns framing the rounded silhouette
  fillEllipse(grid, cx - 10, by - 12, 4.5, 6, dark);
  fillEllipse(grid, cx + 8, by - 12, 4.5, 6, dark);

  if (rig === 'chibi_cube_husk') {
    fillRect(grid, cx - 15, by - 12, 29, 25, baseRgb);
    fillRect(grid, cx - 10, by - 2, 18, 12, belly);
    return;
  }
  const rx = rig === 'chibi_plump_bud' ? 16 : 15;
  const ry = rig === 'chibi_round_fin' ? 13 : 14;
  fillEllipse(grid, cx, by, rx, ry, baseRgb);
  fillEllipse(grid, cx - 1, by + 5, rx * 0.62, ry * 0.48, belly);
}

function drawPoseVfx(
  grid: PixelGrid,
  pose: CreaturePose,
  accent: Rgb,
  cx: number,
  cy: number,
): void {
  if (pose === 'attack') {
    drawLine(grid, cx - 22, cy - 10, cx - 27, cy + 8, [255, 245, 200], 2);
    drawLine(grid, cx - 19, cy - 5, cx - 24, cy + 10, accent, 1.5);
    return;
  }
  if (pose === 'cast') {
    fillRect(grid, cx - 18, cy - 20, 2, 2, [255, 232, 128]);
    fillRect(grid, cx + 16, cy - 18, 2, 2, accent);
    fillRect(grid, cx - 16, cy + 8, 2, 2, [255, 232, 128]);
    fillRect(grid, cx + 15, cy + 10, 2, 2, accent);
  }
}

function resolvePart(
  registry: ContentRegistry,
  partId: string,
): PartDef | undefined {
  return registry.partsById.get(partId);
}

export function renderCreatureGrid(
  creature: CreatureInstance,
  registry: ContentRegistry,
  pose: CreaturePose,
): PixelGrid {
  const grid = createPixelGrid(64);
  const frame = registry.framesById.get(creature.genome.frameId);
  const classDef = frame ? registry.classesById.get(frame.class) : undefined;
  const baseRgb = hexToRgb(creature.genome.palette || classDef?.colorHex || '#7dcfa6');

  const bob = pose === 'cast' ? -3 : pose === 'stance' ? 1 : 0;
  const lungeX = pose === 'attack' ? 4 : pose === 'stance' ? 1 : 0;
  const cx = 32 - lungeX;
  const cy = 35;

  const tail = resolvePart(registry, creature.genome.parts.tail);
  const mantle = resolvePart(registry, creature.genome.parts.mantle);
  const limbs = resolvePart(registry, creature.genome.parts.limbs);
  const crest = resolvePart(registry, creature.genome.parts.crest);
  const eyes = resolvePart(registry, creature.genome.parts.eyes);
  const maw = resolvePart(registry, creature.genome.parts.maw);

  if (tail) drawTailPart(grid, tail, cx, cy, bob);
  if (mantle) drawMantlePart(grid, mantle, cx, cy, bob);
  drawChibiBody(grid, frame?.rig ?? 'chibi_round_fin', baseRgb, cx, cy, bob);
  if (limbs) drawLimbsPart(grid, limbs, cx, cy, lungeX);
  if (crest) drawCrestPart(grid, crest, cx, cy, bob);
  if (eyes) drawEyesPart(grid, eyes, cx, cy, bob);
  if (maw) drawMawPart(grid, maw, cx, cy, bob, pose === 'attack' || pose === 'cast');

  applySelOutAndLighting(grid);
  drawPoseVfx(grid, pose, hexToRgb(classDef?.colorHex ?? '#f2b84b'), cx, cy);
  return grid;
}

export function getGenomeSignature(creature: CreatureInstance): string {
  const p = creature.genome.parts;
  return [
    creature.genome.frameId,
    p.crest,
    p.eyes,
    p.maw,
    p.mantle,
    p.limbs,
    p.tail,
  ].join('|');
}

export function ensureCreatureTextures(
  scene: Phaser.Scene,
  creature: CreatureInstance,
  registry: ContentRegistry,
): Record<CreaturePose, string> {
  const sig = getGenomeSignature(creature);
  const out = {} as Record<CreaturePose, string>;
  for (const pose of POSES) {
    const key = `creature:${sig}:${pose}`;
    registerGridTexture(scene, key, renderCreatureGrid(creature, registry, pose));
    out[pose] = key;
  }
  return out;
}

export function renderCreaturePortraitUrl(
  creature: CreatureInstance,
  registry: ContentRegistry,
): string {
  const grid = renderCreatureGrid(creature, registry, 'stance');
  return gridToCanvas(grid).toDataURL();
}
