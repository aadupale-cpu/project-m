import type { ContentRegistry } from '../core/contentLoader';
import type { CreatureInstance, PartDef } from '../core/types';
import {
  drawCrestPart,
  drawMantlePart,
  drawTailPart,
} from '../game/creatureParts';
import {
  applySelOutAndLighting,
  createPixelGrid,
  gridToCanvas,
  setPixel,
  type PixelGrid,
  type Rgb,
} from '../game/pixelDraw';
import {
  drawBeanBaseBody,
  drawBeanEyes,
  drawBeanLimbs,
  drawBeanMaw,
  drawNeoPixelPoseVfx,
} from './beanParts';
import {
  CLASS_PALETTE_LUTS,
  FACING_Z_ORDER,
  NEOPIXEL_POSES,
  applyPaletteLut,
  type AssembledCreatureSheet,
  type ElementalLut,
  type IsoFacing,
  type NeoPixelPose,
  type TraitLayerSlot,
} from './schema';

function mirrorGridHorizontal(grid: PixelGrid): PixelGrid {
  const out = createPixelGrid(grid.size);
  for (let y = 0; y < grid.size; y++) {
    for (let x = 0; x < grid.size; x++) {
      const idx = (y * grid.size + x) * 4;
      const a = grid.data[idx + 3] ?? 0;
      if (a === 0) continue;
      const col: Rgb = [grid.data[idx] ?? 0, grid.data[idx + 1] ?? 0, grid.data[idx + 2] ?? 0];
      setPixel(out, grid.size - 1 - x, y, col, a);
    }
  }
  return out;
}

export function bakeNormalMap(grid: PixelGrid): PixelGrid {
  const { size, data } = grid;
  const out = createPixelGrid(size);
  const alphaAt = (x: number, y: number): number =>
    x >= 0 && y >= 0 && x < size && y < size && (data[(y * size + x) * 4 + 3] ?? 0) > 0 ? 1 : 0;

  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const idx = (y * size + x) * 4;
      const a = data[idx + 3] ?? 0;
      if (a === 0) continue;
      const gx = alphaAt(x + 1, y) - alphaAt(x - 1, y);
      const gy = alphaAt(x, y + 1) - alphaAt(x, y - 1);
      const cxBias = (x / size - 0.5) * 0.7;
      const cyBias = (y / size - 0.5) * 0.7;
      const nx = Math.max(-1, Math.min(1, -gx * 0.45 + cxBias));
      const ny = Math.max(-1, Math.min(1, -gy * 0.45 + cyBias));
      const nz = Math.sqrt(Math.max(0.1, 1 - nx * nx * 0.5 - ny * ny * 0.5));
      setPixel(out, x, y, [Math.round(128 + nx * 127), Math.round(128 + ny * 127), Math.round(128 + nz * 127)], a);
    }
  }
  return out;
}

interface LayerDrawContext {
  readonly grid: PixelGrid;
  readonly rig: string;
  readonly lut: ElementalLut;
  readonly pose: NeoPixelPose;
  readonly cx: number;
  readonly cy: number;
  readonly bob: number;
  readonly parts: Readonly<Record<string, PartDef | undefined>>;
}

function drawSlotLayer(slot: TraitLayerSlot, ctx: LayerDrawContext): void {
  const { grid, rig, lut, pose, cx, cy, bob, parts } = ctx;
  if (slot === 'base_body') {
    drawBeanBaseBody(grid, rig, lut, cx, cy, pose);
    applyPaletteLut(grid, lut);
    return;
  }
  if (slot === 'tail' && parts.tail) return drawTailPart(grid, parts.tail, cx, cy, bob);
  if (slot === 'mantle' && parts.mantle) return drawMantlePart(grid, parts.mantle, cx, cy, bob);
  if (slot === 'limbs') return drawBeanLimbs(grid, parts.limbs, lut, cx, cy, pose);
  if (slot === 'crest' && parts.crest) return drawCrestPart(grid, parts.crest, cx, cy, bob);
  if (slot === 'eyes') return drawBeanEyes(grid, parts.eyes, cx, cy, pose);
  if (slot === 'maw') return drawBeanMaw(grid, parts.maw, cx, cy, pose);
}

export function renderPoseFrame(
  creature: CreatureInstance,
  registry: ContentRegistry,
  pose: NeoPixelPose,
  facing: IsoFacing = 'front-left',
): { grid: PixelGrid; lut: ElementalLut } {
  const grid = createPixelGrid(64);
  const frame = registry.framesById.get(creature.genome.frameId);
  const lut = CLASS_PALETTE_LUTS[frame?.class ?? 'tide'];
  const bob = pose === 'cast' ? -3 : pose === 'ready' ? 1 : 0;
  const lunge = pose === 'attack' ? 4 : pose === 'ready' ? 1 : 0;
  const cx = 33 - lunge;
  const cy = 36;

  const ctx: LayerDrawContext = {
    grid,
    rig: frame?.rig ?? 'chibi_round_fin',
    lut,
    pose,
    cx,
    cy,
    bob,
    parts: {
      tail: registry.partsById.get(creature.genome.parts.tail),
      mantle: registry.partsById.get(creature.genome.parts.mantle),
      limbs: registry.partsById.get(creature.genome.parts.limbs),
      crest: registry.partsById.get(creature.genome.parts.crest),
      eyes: registry.partsById.get(creature.genome.parts.eyes),
      maw: registry.partsById.get(creature.genome.parts.maw),
    },
  };

  for (const slot of FACING_Z_ORDER[facing]) {
    drawSlotLayer(slot, ctx);
  }
  applySelOutAndLighting(grid);
  drawNeoPixelPoseVfx(grid, pose, lut, cx, cy);

  const flip = facing === 'front-right' || facing === 'back-right';
  return { grid: flip ? mirrorGridHorizontal(grid) : grid, lut };
}

export function assembleCreatureStrip(
  creature: CreatureInstance,
  registry: ContentRegistry,
  facing: IsoFacing = 'front-left',
  frameSize = 64,
): AssembledCreatureSheet {
  const columns = NEOPIXEL_POSES.length;
  const colorCanvas = document.createElement('canvas');
  colorCanvas.width = frameSize * columns;
  colorCanvas.height = frameSize;
  const normalCanvas = document.createElement('canvas');
  normalCanvas.width = frameSize * columns;
  normalCanvas.height = frameSize;

  const cCtx = colorCanvas.getContext('2d');
  const nCtx = normalCanvas.getContext('2d');
  if (cCtx) cCtx.imageSmoothingEnabled = false;
  if (nCtx) nCtx.imageSmoothingEnabled = false;

  const frame = registry.framesById.get(creature.genome.frameId);
  const lut = CLASS_PALETTE_LUTS[frame?.class ?? 'tide'];

  NEOPIXEL_POSES.forEach((pose, idx) => {
    const rendered = renderPoseFrame(creature, registry, pose, facing);
    const frameCvs = gridToCanvas(rendered.grid);
    const normCvs = gridToCanvas(bakeNormalMap(rendered.grid));
    cCtx?.drawImage(frameCvs, idx * frameSize, 0, frameSize, frameSize);
    nCtx?.drawImage(normCvs, idx * frameSize, 0, frameSize, frameSize);
  });

  const p = creature.genome.parts;
  const key = `${creature.genome.frameId}|${p.crest}|${p.eyes}|${p.maw}|${p.mantle}|${p.limbs}|${p.tail}|${facing}`;
  return { key, frameSize, columns, facing, colorCanvas, normalCanvas, lut };
}
