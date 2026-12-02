import Phaser from 'phaser';
import type { AppEvents, EventBus } from '../core/eventBus';
import { createCreatureFromFrame } from '../core/genome';
import { loadStarterRegistry } from '../data/combat/bundle';
import { createSpringState, stepSpring, type SpringState } from '../rendering/billboardUnit';
import { applyHD2DPipeline } from '../rendering/litSpritePipeline';
import { ensureCreatureTextures } from './creatureRenderer';
import {
  buildArenaConfig,
  drawDioramaTerrain,
  drawVolumetricBeams,
  isoToScreen,
  type IsoConfig,
} from './isoArena';

interface DioramaActor {
  sprite: Phaser.GameObjects.Sprite;
  shadow: Phaser.GameObjects.Ellipse;
  spring: SpringState;
  gx: number;
  gy: number;
  elev: number;
}

const TITLE_FRAMES = ['frame_tide', 'frame_ember', 'frame_umbra'] as const;

export class TitleScene extends Phaser.Scene {
  private readonly bus: EventBus<AppEvents>;
  private reducedMotion: boolean;
  private bgGraphics?: Phaser.GameObjects.Graphics;
  private terrainGraphics?: Phaser.GameObjects.Graphics;
  private actors: DioramaActor[] = [];
  private props: { sprite: Phaser.GameObjects.Image; gx: number; gy: number; elev: number }[] = [];
  private cfg?: IsoConfig;
  private elapsedMs = 0;

  constructor(bus: EventBus<AppEvents>, initialReducedMotion: boolean) {
    super({ key: 'TitleScene' });
    this.bus = bus;
    this.reducedMotion = initialReducedMotion;
  }

  create(): void {
    this.actors = [];
    this.props = [];
    this.bgGraphics = this.add.graphics().setDepth(0);
    this.terrainGraphics = this.add.graphics().setDepth(1);

    const registry = loadStarterRegistry();
    const coords: readonly [number, number, number, 'front-right' | 'front-left'][] = [
      [1, 1, 0, 'front-right'],
      [2, 2, 0, 'front-right'],
      [3, 1, 1, 'front-left'],
    ];

    TITLE_FRAMES.forEach((frameId, i) => {
      const c = coords[i] ?? [1, 1, 0, 'front-right'];
      const creature = createCreatureFromFrame(`title_${i}`, frameId, registry);
      const bundle = ensureCreatureTextures(this, creature, registry, c[3]);
      const shadow = this.add.ellipse(0, 0, 40, 14, 0x10141c, 0.45).setDepth(3);
      const sprite = this.add.sprite(0, 0, bundle.sheetKey, bundle.frames.idle).setOrigin(0.5, 0.85).setDepth(4);
      applyHD2DPipeline(sprite);
      this.actors.push({ sprite, shadow, spring: createSpringState(), gx: c[0], gy: c[1], elev: c[2] });
    });

    this.addProp(0, 0, 0, 'tile_prop_4', 0.45);
    this.addProp(3, 0, 1, 'tile_prop_3', 0.48);
    this.layoutScene(this.scale.width, this.scale.height);

    const unsubs = [
      this.bus.on('ui:settingsChanged', (s) => { this.reducedMotion = s.reducedMotion; }),
      this.bus.on('battle:stateSync', (payload) => { this.scene.start('BattleScene', payload); }),
    ];
    this.scale.on('resize', this.handleResize, this);

    this.events.once(Phaser.Scenes.Events.SHUTDOWN, () => {
      this.scale.off('resize', this.handleResize, this);
      for (const off of unsubs) off();
    });

    this.bus.emit('scene:ready', { scene: 'TitleScene' });
  }

  override update(_time: number, delta: number): void {
    if (this.reducedMotion || !this.cfg) return;
    this.elapsedMs += delta;
    const baseScale = this.cfg.tileW / 54;
    for (let i = 0; i < this.actors.length; i++) {
      const a = this.actors[i];
      if (!a) continue;
      const p = isoToScreen(a.gx, a.gy, a.elev, this.cfg);
      const wave = Math.sin(this.elapsedMs * 0.004 + i * 1.4);
      const spr = stepSpring(a.spring, delta * 0.001);
      const squash = 1 + wave * 0.03;
      a.sprite.y = p.y + 4 + wave * 2.5;
      a.sprite.setScale(baseScale * spr.scaleX * (2 - squash), baseScale * spr.scaleY * squash);
    }
  }

  private addProp(gx: number, gy: number, elev: number, key: string, scale: number): void {
    if (!this.textures.exists(key)) return;
    const sprite = this.add.image(0, 0, key).setOrigin(0.5, 0.88).setScale(scale).setDepth(3);
    this.props.push({ sprite, gx, gy, elev });
  }

  private handleResize(size: Phaser.Structs.Size): void {
    this.layoutScene(size.width, size.height);
  }

  private layoutScene(width: number, height: number): void {
    if (!this.bgGraphics || !this.terrainGraphics) return;
    drawVolumetricBeams(this.bgGraphics, width, height);
    const baseCfg = buildArenaConfig(width, height, 4, 3);
    const cfg: IsoConfig = {
      ...baseCfg,
      originY: height * (height < 680 ? 0.64 : 0.6),
    };
    this.cfg = cfg;
    drawDioramaTerrain(this.terrainGraphics, cfg);

    const spriteScale = cfg.tileW / 54;
    for (const a of this.actors) {
      const p = isoToScreen(a.gx, a.gy, a.elev, cfg);
      a.shadow.setPosition(p.x, p.y + 4).setScale(spriteScale * 0.72);
      a.sprite.setPosition(p.x, p.y + 4).setScale(spriteScale).setDepth(10 + p.y);
    }
    for (const pr of this.props) {
      const p = isoToScreen(pr.gx, pr.gy, pr.elev, cfg);
      pr.sprite.setPosition(p.x, p.y + 2).setScale(cfg.tileW / 180).setDepth(10 + p.y - 1);
    }
  }
}
