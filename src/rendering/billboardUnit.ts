import Phaser from 'phaser';
import type { ElementalLut } from '../creatures/schema';
import {
  createSpringState,
  impulseSpring,
  projectGroundShadow,
  stepSpring,
  type ProjectedShadow,
  type SpringState,
} from './springPhysics';

export {
  createSpringState,
  impulseSpring,
  projectGroundShadow,
  stepSpring,
  type ProjectedShadow,
  type SpringState,
};

export type PixelBurstKind = 'attack' | 'cast' | 'hit' | 'heal' | 'shield';

function rgbToHexNum(rgb: readonly [number, number, number]): number {
  return (rgb[0] << 16) | (rgb[1] << 8) | rgb[2];
}

export function spawnElementalPixelBurst(
  scene: Phaser.Scene,
  x: number,
  y: number,
  lut: ElementalLut,
  kind: PixelBurstKind,
  reducedMotion = false,
): void {
  if (reducedMotion || !scene.scene.isActive()) return;

  const palette =
    kind === 'heal'
      ? [0x6ee7b7, 0xfef08a, rgbToHexNum(lut.rimSpecular)]
      : kind === 'shield'
        ? [0x7dd3fc, 0xf8f3e6, rgbToHexNum(lut.highlight)]
        : [rgbToHexNum(lut.vfxAccent), rgbToHexNum(lut.highlight), rgbToHexNum(lut.rimSpecular)];

  const count = kind === 'cast' ? 14 : 10;
  for (let i = 0; i < count; i++) {
    const angle = (Math.PI * 2 * i) / count + (i % 2 === 0 ? 0.15 : -0.15);
    const speed = kind === 'cast' ? 28 + (i % 4) * 10 : 22 + (i % 3) * 11;
    const size = i % 3 === 0 ? 4 : 3;
    const col = palette[i % palette.length] ?? 0xffe8a2;
    const px = scene.add.rectangle(x, y - 16, size, size, col, 1).setDepth(950);

    scene.tweens.add({
      targets: px,
      x: Math.round(x + Math.cos(angle) * speed),
      y: Math.round(y - 18 + Math.sin(angle) * speed * 0.72 - (kind === 'cast' ? 12 : 0)),
      alpha: 0,
      duration: 280 + (i % 3) * 70,
      ease: 'Cubic.Out',
      onComplete: () => px.destroy(),
    });
  }
}
