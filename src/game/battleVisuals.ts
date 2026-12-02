import Phaser from 'phaser';
import { setUnitPoseFrame, type AnimatedSpriteUnit } from '../animation/combatAnimator';
import type { BattleCombatant, TeamSide } from '../core/battle/state';
import { createSpringState } from '../rendering/billboardUnit';
import { applyHD2DPipeline } from '../rendering/litSpritePipeline';
import type { CreatureTextureBundle } from './creatureRenderer';
import { isoToScreen, type IsoConfig, type TileCoord } from './isoArena';

export interface UnitVisual extends AnimatedSpriteUnit {
  hpFill: Phaser.GameObjects.Rectangle;
  shieldFill: Phaser.GameObjects.Rectangle;
  auraRing: Phaser.GameObjects.Ellipse;
}

export function getUnitCoord(side: TeamSide, position: number, flatArena = false): TileCoord {
  const playerSlots: readonly [number, number][] = [[2, 2], [1, 1], [1, 3]];
  const enemySlots: readonly [number, number][] = [[4, 2], [5, 1], [5, 3]];
  const slot = (side === 'player' ? playerSlots[position] : enemySlots[position]) ?? [2, 2];
  const elev = flatArena ? 0 : side === 'enemy' ? 1 : 0;
  return { gx: slot[0], gy: slot[1], elev };
}

export function createUnitVisual(
  scene: Phaser.Scene,
  unit: BattleCombatant,
  bundle: CreatureTextureBundle,
  slotIndex: number,
  flatArena: boolean,
  onClick: (uid: string) => void,
): UnitVisual {
  const coord = getUnitCoord(unit.side, unit.position, flatArena);
  const container = scene.add.container(0, 0);
  const shadow = scene.add.ellipse(0, 4, 42, 14, 0x10141c, 0.48);
  const auraRing = scene.add.ellipse(0, 2, 46, 18, 0xf2b84b, 0).setStrokeStyle(2, 0xf2b84b, 0.9);
  auraRing.setVisible(false);

  const baseSpriteScale = bundle.isHdSheet ? 0.62 : 1;
  const originY = bundle.isHdSheet ? 0.92 : 0.85;
  const sprite = scene.add
    .sprite(0, 4, bundle.sheetKey, bundle.frames.ready)
    .setOrigin(0.5, originY)
    .setScale(baseSpriteScale);
  if (bundle.isHdSheet) {
    sprite.setFlipX(unit.side === 'enemy');
  }
  applyHD2DPipeline(sprite);
  sprite.setInteractive({ useHandCursor: true });
  sprite.on('pointerdown', () => onClick(unit.uid));

  const barBg = scene.add.rectangle(0, -64, 46, 7, 0x1e2229, 0.92).setStrokeStyle(1, 0xf8f3e6, 0.7);
  const hpColor = unit.side === 'player' ? 0x52b788 : 0xf06d54;
  const hpFill = scene.add.rectangle(-22, -64, 44, 5, hpColor, 1).setOrigin(0, 0.5);
  const shieldFill = scene.add.rectangle(-22, -70, 0, 3, 0x7dbfe8, 1).setOrigin(0, 0.5);

  container.add([shadow, auraRing, sprite, barBg, hpFill, shieldFill]);
  return {
    uid: unit.uid,
    side: unit.side,
    coord,
    sheetKey: bundle.sheetKey,
    container,
    shadow,
    sprite,
    baseSpriteScale,
    hpFill,
    shieldFill,
    auraRing,
    animState: 'ready',
    spring: createSpringState(),
    hopZ: 0,
    phaseOffset: slotIndex * 1.15,
    facing: bundle.facing,
    lut: bundle.lut,
  };
}

export function updateUnitVisualBars(
  vis: UnitVisual,
  unit: BattleCombatant,
  lastStandActive: boolean,
): void {
  const ratio = Math.max(0, Math.min(1, unit.hp / Math.max(1, unit.maxHp)));
  vis.hpFill.width = Math.round(44 * ratio);
  const shieldRatio = Math.max(0, Math.min(1, unit.shield / Math.max(1, unit.maxHp)));
  vis.shieldFill.width = Math.round(44 * shieldRatio);
  vis.auraRing.setVisible(lastStandActive && unit.hp > 0);
  vis.container.setAlpha(unit.hp > 0 ? 1 : 0.22);
  if (unit.hp <= 0) {
    vis.animState = 'ko';
    setUnitPoseFrame(vis, 'idle');
  } else if (vis.animState === 'ko') {
    vis.animState = 'ready';
    setUnitPoseFrame(vis, 'ready');
  }
}

export function positionUnitVisual(
  vis: UnitVisual,
  cfg: IsoConfig,
): void {
  const p = isoToScreen(vis.coord.gx, vis.coord.gy, vis.coord.elev, cfg);
  const scale = cfg.tileW / 54;
  vis.container.setPosition(p.x, p.y).setScale(scale).setDepth(20 + p.y);
}

export function spawnFloatingLabel(
  scene: Phaser.Scene,
  x: number,
  y: number,
  text: string,
  color: string,
  durationMs: number,
): void {
  const label = scene.add
    .text(x, y - 38, text, {
      fontFamily: 'system-ui, -apple-system, sans-serif',
      fontSize: '18px',
      fontStyle: 'bold',
      color,
      stroke: '#1e2229',
      strokeThickness: 4,
    })
    .setOrigin(0.5)
    .setDepth(999);

  if (durationMs <= 40) {
    scene.time.delayedCall(60, () => label.destroy());
    return;
  }
  scene.tweens.add({
    targets: label,
    y: y - 74,
    alpha: 0,
    duration: durationMs,
    ease: 'Cubic.Out',
    onComplete: () => label.destroy(),
  });
}
