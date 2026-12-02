import Phaser from 'phaser';
import type { IsoConfig } from './isoArena';

export const ARENA_TEXTURE_KEY = 'arena_verdant_ruin';

export interface DustMote {
  rect: Phaser.GameObjects.Rectangle;
  baseX: number;
  baseY: number;
  ampX: number;
  ampY: number;
  speed: number;
  phase: number;
}

export interface ArenaBackdropLayer {
  bgImage?: Phaser.GameObjects.Image;
  motes: DustMote[];
}

export function computeArenaScale(width: number, height: number): {
  scale: number;
  centerX: number;
  centerY: number;
  tileCfg: IsoConfig;
} {
  const isPortrait = width < 560;
  const scale = isPortrait
    ? Math.max(width / 660, 0.56)
    : Math.max(width / 1280, height / 720);
  const centerX = width * 0.5;
  const centerY = isPortrait ? height * 0.44 : height * 0.5;
  const tileW = Math.round(70 * scale);
  const tileH = Math.round(35 * scale);
  const elevStep = Math.round(tileH * 0.34);
  const originX = centerX - 45 * scale;
  const originY = centerY - 115 * scale;

  return {
    scale,
    centerX,
    centerY,
    tileCfg: { cols: 7, rows: 5, tileW, tileH, elevStep, originX, originY },
  };
}

export function createArenaBackdrop(
  scene: Phaser.Scene,
  width: number,
  height: number,
): ArenaBackdropLayer {
  const layer: ArenaBackdropLayer = { motes: [] };
  if (scene.textures.exists(ARENA_TEXTURE_KEY)) {
    layer.bgImage = scene.add
      .image(width * 0.5, height * 0.5, ARENA_TEXTURE_KEY)
      .setDepth(0);
  }
  for (let i = 0; i < 14; i++) {
    const size = i % 3 === 0 ? 3 : 2;
    const rect = scene.add
      .rectangle(0, 0, size, size, 0xfae090, 0.65)
      .setDepth(8);
    layer.motes.push({
      rect,
      baseX: ((i * 97 + 41) % 100) / 100,
      baseY: ((i * 53 + 17) % 100) / 100,
      ampX: 10 + (i % 4) * 5,
      ampY: 7 + (i % 3) * 4,
      speed: 0.7 + (i % 5) * 0.22,
      phase: i * 1.3,
    });
  }
  layoutArenaBackdrop(layer, width, height);
  return layer;
}

export function layoutArenaBackdrop(
  layer: ArenaBackdropLayer,
  width: number,
  height: number,
): { hasImage: boolean; tileCfg: IsoConfig } {
  const { scale, centerX, centerY, tileCfg } = computeArenaScale(width, height);
  if (layer.bgImage) {
    layer.bgImage.setPosition(centerX, centerY).setScale(scale);
  }
  for (const m of layer.motes) {
    m.rect.setPosition(Math.round(m.baseX * width), Math.round(m.baseY * height));
  }
  return { hasImage: Boolean(layer.bgImage), tileCfg };
}

export function tickArenaMotes(
  layer: ArenaBackdropLayer,
  width: number,
  height: number,
  elapsedSec: number,
  reducedMotion: boolean,
): void {
  if (reducedMotion) return;
  for (const m of layer.motes) {
    const t = elapsedSec * m.speed + m.phase;
    const x = m.baseX * width + Math.sin(t) * m.ampX;
    const y = m.baseY * height + Math.cos(t * 0.85) * m.ampY;
    m.rect.setPosition(Math.round(x), Math.round(y));
    m.rect.setAlpha(0.35 + 0.35 * (0.5 + 0.5 * Math.sin(t * 1.4)));
  }
}
