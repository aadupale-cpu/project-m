import Phaser from 'phaser';
import type { AppEvents, EventBus } from '../core/eventBus';
import { createCreatureFromFrame } from '../core/genome';
import { loadStarterRegistry } from '../data/combat/bundle';
import { createSpringState, stepSpring, type SpringState } from '../rendering/billboardUnit';
import { applyHD2DPipeline } from '../rendering/litSpritePipeline';
import {
  ARENA_TEXTURE_KEY,
  createArenaBackdrop,
  layoutArenaBackdrop,
  tickArenaMotes,
  type ArenaBackdropLayer,
} from './arenaBackdrop';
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
  baseSpriteScale: number;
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
  private backdrop?: ArenaBackdropLayer;
  private actors: DioramaActor[] = [];
  private cfg?: IsoConfig;
  private elapsedSec = 0;

  constructor(bus: EventBus<AppEvents>, initialReducedMotion: boolean) {
    super({ key: 'TitleScene' });
    this.bus = bus;
    this.reducedMotion = initialReducedMotion;
  }

  create(): void {
    this.actors = [];
    this.elapsedSec = 0;
    this.bgGraphics = this.add.graphics().setDepth(-2);
    this.backdrop = createArenaBackdrop(this, this.scale.width, this.scale.height);
    this.terrainGraphics = this.add.graphics().setDepth(1);

    const registry = loadStarterRegistry();
    const hasArena = this.textures.exists(ARENA_TEXTURE_KEY);
    const coords: readonly [number, number, number, 'front-right' | 'front-left'][] = [
      [1, 2, 0, 'front-right'],
      [2, 1, 0, 'front-right'],
      [4, 2, 0, 'front-left'],
    ];

    TITLE_FRAMES.forEach((frameId, i) => {
      const c = coords[i] ?? [1, 2, 0, 'front-right'];
      const creature = createCreatureFromFrame(`title_${i}`, frameId, registry);
      const bundle = ensureCreatureTextures(this, creature, registry, c[3]);
      const shadow = this.add.ellipse(0, 0, 42, 14, 0x10141c, 0.45).setDepth(3);
      const baseSpriteScale = bundle.isHdSheet ? 0.62 : 1;
      const sprite = this.add
        .sprite(0, 0, bundle.sheetKey, bundle.frames.idle)
        .setOrigin(0.5, bundle.isHdSheet ? 0.92 : 0.85)
        .setDepth(4);
      if (bundle.isHdSheet && c[3] === 'front-left') {
        sprite.setFlipX(true);
      }
      applyHD2DPipeline(sprite);
      this.actors.push({ sprite, shadow, spring: createSpringState(), baseSpriteScale, gx: c[0], gy: c[1], elev: hasArena ? 0 : c[2] });
    });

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
    const dtSec = delta * 0.001;
    this.elapsedSec += dtSec;
    if (this.backdrop) {
      tickArenaMotes(this.backdrop, this.scale.width, this.scale.height, this.elapsedSec, this.reducedMotion);
    }
    const tileScale = this.cfg.tileW / 54;
    for (let i = 0; i < this.actors.length; i++) {
      const a = this.actors[i];
      if (!a) continue;
      const p = isoToScreen(a.gx, a.gy, a.elev, this.cfg);
      const wave = Math.sin(this.elapsedSec * 4.0 + i * 1.4);
      const spr = stepSpring(a.spring, dtSec);
      const squash = 1 + wave * 0.025;
      a.sprite.y = p.y + 4 + wave * 2.0;
      const s = tileScale * a.baseSpriteScale;
      a.sprite.setScale(s * spr.scaleX * (2 - squash), s * spr.scaleY * squash);
    }
  }

  private handleResize(size: Phaser.Structs.Size): void {
    this.layoutScene(size.width, size.height);
  }

  private layoutScene(width: number, height: number): void {
    if (!this.bgGraphics || !this.terrainGraphics || !this.backdrop) return;
    drawVolumetricBeams(this.bgGraphics, width, height);
    const { hasImage, tileCfg } = layoutArenaBackdrop(this.backdrop, width, height);
    const cfg = hasImage ? tileCfg : buildArenaConfig(width, height, 7, 5);
    this.cfg = cfg;
    if (hasImage) {
      this.terrainGraphics.clear();
    } else {
      drawDioramaTerrain(this.terrainGraphics, cfg);
    }

    const tileScale = cfg.tileW / 54;
    for (const a of this.actors) {
      const p = isoToScreen(a.gx, a.gy, a.elev, cfg);
      a.shadow.setPosition(p.x, p.y + 4).setScale(tileScale * 0.78);
      a.sprite.setPosition(p.x, p.y + 4).setScale(tileScale * a.baseSpriteScale).setDepth(20 + p.y);
    }
  }
}
