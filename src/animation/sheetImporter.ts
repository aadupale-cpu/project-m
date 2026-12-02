import Phaser from 'phaser';
import type { NeoPixelPose } from '../creatures/schema';
import {
  computeHorizontalSliceFrames,
  type SheetSliceConfig,
  type SliceFrameRect,
} from './sliceMath';

export {
  computeHorizontalSliceFrames,
  type SheetSliceConfig,
  type SliceFrameRect,
};

export interface SlicedSheetHandle {
  readonly sheetKey: string;
  readonly normalKey: string;
  readonly frames: Record<NeoPixelPose, string>;
  readonly hitFrameIndex: number;
  readonly fps: Record<NeoPixelPose, number>;
}

const DEFAULT_FPS: Record<NeoPixelPose, number> = {
  idle: 4,
  ready: 6,
  attack: 12,
  cast: 10,
};

export function registerSlicedCreatureSheet(
  scene: Phaser.Scene,
  sheetKey: string,
  colorCanvas: HTMLCanvasElement,
  normalKey: string,
  normalCanvas: HTMLCanvasElement,
  config?: SheetSliceConfig,
): SlicedSheetHandle {
  const cols = config?.columns ?? 4;
  const rects = computeHorizontalSliceFrames(colorCanvas.width, colorCanvas.height, cols);

  if (!scene.textures.exists(sheetKey)) {
    const tex = scene.textures.addCanvas(sheetKey, colorCanvas);
    if (tex) {
      tex.setFilter(Phaser.Textures.FilterMode.NEAREST);
      for (const rect of rects) {
        tex.add(rect.pose, 0, rect.x, rect.y, rect.width, rect.height);
      }
    }
  }

  if (!scene.textures.exists(normalKey)) {
    const nTex = scene.textures.addCanvas(normalKey, normalCanvas);
    if (nTex) {
      nTex.setFilter(Phaser.Textures.FilterMode.NEAREST);
      for (const rect of rects) {
        nTex.add(rect.pose, 0, rect.x, rect.y, rect.width, rect.height);
      }
    }
  }

  return {
    sheetKey,
    normalKey,
    frames: { idle: 'idle', ready: 'ready', attack: 'attack', cast: 'cast' },
    hitFrameIndex: config?.hitFrameIndex ?? 2,
    fps: {
      idle: config?.fps?.idle ?? DEFAULT_FPS.idle,
      ready: config?.fps?.ready ?? DEFAULT_FPS.ready,
      attack: config?.fps?.attack ?? DEFAULT_FPS.attack,
      cast: config?.fps?.cast ?? DEFAULT_FPS.cast,
    },
  };
}
