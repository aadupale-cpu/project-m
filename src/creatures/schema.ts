import type { ClassId, Slot } from '../core/types';
import { mixRgb, setPixel, shadeRgb, type PixelGrid, type Rgb } from '../game/pixelDraw';

export type IsoFacing = 'front-left' | 'front-right' | 'back-left' | 'back-right';
export type NeoPixelPose = 'idle' | 'ready' | 'attack' | 'cast';
export type TraitLayerSlot = 'base_body' | Slot;

export interface PivotAnchor {
  readonly x: number;
  readonly y: number;
}

export interface ElementalLut {
  readonly id: ClassId;
  readonly outline: Rgb;
  readonly deepShadow: Rgb;
  readonly midtone: Rgb;
  readonly highlight: Rgb;
  readonly rimSpecular: Rgb;
  readonly belly: Rgb;
  readonly vfxAccent: Rgb;
}

export interface AssembledCreatureSheet {
  readonly key: string;
  readonly frameSize: number;
  readonly columns: number;
  readonly facing: IsoFacing;
  readonly colorCanvas: HTMLCanvasElement;
  readonly normalCanvas: HTMLCanvasElement;
  readonly lut: ElementalLut;
}

export const NEOPIXEL_POSES: readonly NeoPixelPose[] = ['idle', 'ready', 'attack', 'cast'];

export const FACING_Z_ORDER: Record<IsoFacing, readonly TraitLayerSlot[]> = {
  'front-left': ['tail', 'mantle', 'base_body', 'limbs', 'crest', 'eyes', 'maw'],
  'front-right': ['tail', 'mantle', 'base_body', 'limbs', 'crest', 'eyes', 'maw'],
  'back-left': ['eyes', 'maw', 'limbs', 'base_body', 'crest', 'mantle', 'tail'],
  'back-right': ['eyes', 'maw', 'limbs', 'base_body', 'crest', 'mantle', 'tail'],
};

export const SHARED_PIVOT_ANCHORS: Record<TraitLayerSlot, PivotAnchor> = {
  base_body: { x: 0.5, y: 0.56 },
  crest: { x: 0.5, y: 0.31 },
  eyes: { x: 0.44, y: 0.51 },
  maw: { x: 0.45, y: 0.62 },
  mantle: { x: 0.56, y: 0.48 },
  limbs: { x: 0.42, y: 0.75 },
  tail: { x: 0.77, y: 0.59 },
};

const OUTLINE_DARK: Rgb = [28, 28, 40];
const WARM_CREAM: Rgb = [248, 240, 218];
const GOLDEN_RIM: Rgb = [255, 232, 162];

export const CLASS_PALETTE_LUTS: Record<ClassId, ElementalLut> = {
  tide: {
    id: 'tide',
    outline: OUTLINE_DARK,
    deepShadow: [42, 92, 138],
    midtone: [76, 174, 216],
    highlight: [148, 226, 244],
    rimSpecular: GOLDEN_RIM,
    belly: WARM_CREAM,
    vfxAccent: [118, 236, 255],
  },
  ember: {
    id: 'ember',
    outline: OUTLINE_DARK,
    deepShadow: [152, 54, 42],
    midtone: [242, 126, 56],
    highlight: [255, 192, 92],
    rimSpecular: GOLDEN_RIM,
    belly: [252, 234, 194],
    vfxAccent: [255, 166, 72],
  },
  bloom: {
    id: 'bloom',
    outline: OUTLINE_DARK,
    deepShadow: [46, 108, 78],
    midtone: [92, 192, 128],
    highlight: [176, 234, 152],
    rimSpecular: GOLDEN_RIM,
    belly: WARM_CREAM,
    vfxAccent: [188, 244, 118],
  },
  gale: {
    id: 'gale',
    outline: OUTLINE_DARK,
    deepShadow: [146, 98, 38],
    midtone: [238, 178, 66],
    highlight: [255, 224, 128],
    rimSpecular: GOLDEN_RIM,
    belly: [252, 244, 212],
    vfxAccent: [255, 236, 110],
  },
  stone: {
    id: 'stone',
    outline: OUTLINE_DARK,
    deepShadow: [82, 88, 108],
    midtone: [152, 160, 178],
    highlight: [216, 220, 226],
    rimSpecular: GOLDEN_RIM,
    belly: [244, 238, 224],
    vfxAccent: [224, 214, 184],
  },
  umbra: {
    id: 'umbra',
    outline: OUTLINE_DARK,
    deepShadow: [78, 52, 124],
    midtone: [152, 104, 212],
    highlight: [204, 164, 242],
    rimSpecular: GOLDEN_RIM,
    belly: [242, 232, 246],
    vfxAccent: [212, 146, 255],
  },
};

function rgbLuma(rgb: Rgb): number {
  return (0.299 * rgb[0] + 0.587 * rgb[1] + 0.114 * rgb[2]) / 255;
}

function bayerOffset(x: number, y: number): number {
  const m = [
    [-0.08, 0.04],
    [0.06, -0.04],
  ];
  return m[y & 1]?.[x & 1] ?? 0;
}

export function applyPaletteLut(grid: PixelGrid, lut: ElementalLut): void {
  const { size, data } = grid;
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const idx = (y * size + x) * 4;
      const a = data[idx + 3] ?? 0;
      if (a === 0) continue;
      const rgb: Rgb = [data[idx] ?? 0, data[idx + 1] ?? 0, data[idx + 2] ?? 0];
      const luma = rgbLuma(rgb);
      // Preserve dark outlines and specular/belly highlights cleanly.
      if (luma < 0.16 || luma > 0.90) continue;

      const dithered = Math.max(0.16, Math.min(0.90, luma + bayerOffset(x, y)));
      let mapped: Rgb;
      if (dithered < 0.42) {
        mapped = mixRgb(lut.deepShadow, lut.midtone, (dithered - 0.16) / 0.26);
      } else if (dithered < 0.68) {
        mapped = mixRgb(lut.midtone, lut.highlight, (dithered - 0.42) / 0.26);
      } else {
        mapped = mixRgb(lut.highlight, lut.belly, (dithered - 0.68) / 0.22);
      }
      setPixel(grid, x, y, shadeRgb(mapped, 1), a);
    }
  }
}
