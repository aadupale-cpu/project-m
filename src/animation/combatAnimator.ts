import Phaser from 'phaser';
import type { ElementalLut, IsoFacing, NeoPixelPose } from '../creatures/schema';
import { isoToScreen, type IsoConfig, type TileCoord } from '../game/isoArena';
import {
  impulseSpring,
  projectGroundShadow,
  spawnElementalPixelBurst,
  stepSpring,
  type SpringState,
} from '../rendering/billboardUnit';

export type CreatureAnimState =
  | 'idle'
  | 'ready'
  | 'hop_move'
  | 'attack'
  | 'cast'
  | 'hit_recoil'
  | 'ko';

export interface AnimatedSpriteUnit {
  readonly uid: string;
  readonly side: 'player' | 'enemy';
  readonly coord: TileCoord;
  readonly sheetKey: string;
  readonly container: Phaser.GameObjects.Container;
  readonly shadow: Phaser.GameObjects.Ellipse;
  readonly sprite: Phaser.GameObjects.Sprite;
  readonly baseSpriteScale: number;
  animState: CreatureAnimState;
  spring: SpringState;
  hopZ: number;
  phaseOffset: number;
  facing: IsoFacing;
  lut: ElementalLut;
}

export function setUnitPoseFrame(unit: AnimatedSpriteUnit, pose: NeoPixelPose): void {
  if (!unit.sprite.scene) return;
  unit.sprite.setFrame(pose);
}

export function tickUnitRig(
  unit: AnimatedSpriteUnit,
  cfg: IsoConfig,
  dtSec: number,
  elapsedSec: number,
  reducedMotion: boolean,
): void {
  if (!unit.sprite.scene) return;
  const base = isoToScreen(unit.coord.gx, unit.coord.gy, unit.coord.elev, cfg);
  const proj = projectGroundShadow(unit.coord, unit.hopZ, cfg);
  unit.shadow.setPosition(proj.x - base.x, proj.y - base.y);
  unit.shadow.setScale(proj.scaleX, proj.scaleY).setAlpha(proj.alpha);

  const springScale = stepSpring(unit.spring, dtSec);
  const breathing =
    !reducedMotion && (unit.animState === 'idle' || unit.animState === 'ready');
  const wave = breathing ? Math.sin(elapsedSec * 4.2 + unit.phaseOffset) : 0;
  const bobY = wave * 1.6;
  const breathSquash = 1 + wave * 0.025;

  unit.sprite.setScale(
    unit.baseSpriteScale * springScale.scaleX * (2 - breathSquash),
    unit.baseSpriteScale * springScale.scaleY * breathSquash,
  );
  unit.sprite.y = 4 - unit.hopZ + bobY;
}

function waitSceneMs(scene: Phaser.Scene, ms: number): Promise<void> {
  if (ms <= 0 || !scene.scene.isActive()) return Promise.resolve();
  return new Promise((resolve) => scene.time.delayedCall(ms, resolve));
}

export async function playHopAttackOrCast(
  scene: Phaser.Scene,
  actor: AnimatedSpriteUnit,
  target: AnimatedSpriteUnit | undefined,
  kind: 'attack' | 'cast',
  stepMs: number,
  reducedMotion: boolean,
  onHitFrame: () => void,
): Promise<void> {
  if (reducedMotion || stepMs <= 0) {
    onHitFrame();
    return;
  }

  actor.animState = 'hop_move';
  setUnitPoseFrame(actor, 'ready');
  impulseSpring(actor.spring, -0.9, 1.4);

  const dir = actor.side === 'player' ? 1 : -1;
  const hopDist = kind === 'attack' ? (target ? 16 * dir : 10 * dir) : 0;
  const jumpHeight = kind === 'attack' ? 14 : 18;

  scene.tweens.add({
    targets: actor,
    hopZ: jumpHeight,
    duration: Math.round(stepMs * 0.25),
    yoyo: true,
    ease: 'Quad.Out',
  });
  scene.tweens.add({
    targets: actor.sprite,
    x: hopDist,
    duration: Math.round(stepMs * 0.48),
    yoyo: true,
    ease: 'Cubic.Out',
  });

  await waitSceneMs(scene, Math.round(stepMs * 0.22));
  if (!actor.sprite.scene) return;

  actor.animState = kind;
  setUnitPoseFrame(actor, kind);
  impulseSpring(actor.spring, 1.2, -0.9);
  spawnElementalPixelBurst(
    scene,
    actor.container.x + hopDist * 0.5,
    actor.container.y,
    actor.lut,
    kind,
    reducedMotion,
  );
  onHitFrame();

  await waitSceneMs(scene, Math.round(stepMs * 0.34));
  if (!actor.sprite.scene) return;

  actor.hopZ = 0;
  actor.animState = 'ready';
  setUnitPoseFrame(actor, 'ready');
  impulseSpring(actor.spring, 0.8, -0.8);
}

export async function playHitRecoil(
  scene: Phaser.Scene,
  target: AnimatedSpriteUnit,
  stepMs: number,
  reducedMotion: boolean,
): Promise<void> {
  if (reducedMotion || stepMs <= 0 || !target.sprite.scene) return;

  target.animState = 'hit_recoil';
  impulseSpring(target.spring, 1.8, -1.6);
  target.sprite.setTintFill(0xfff5d6);
  const knockX = target.side === 'player' ? -8 : 8;

  scene.tweens.add({
    targets: target.sprite,
    x: knockX,
    duration: Math.round(stepMs * 0.22),
    yoyo: true,
    ease: 'Quad.Out',
  });
  spawnElementalPixelBurst(
    scene,
    target.container.x,
    target.container.y,
    target.lut,
    'hit',
    reducedMotion,
  );

  await waitSceneMs(scene, Math.round(stepMs * 0.32));
  if (!target.sprite.scene) return;

  target.sprite.clearTint();
  target.animState = 'ready';
  setUnitPoseFrame(target, 'ready');
}
