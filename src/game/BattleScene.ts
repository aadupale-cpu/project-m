import Phaser from 'phaser';
import {
  playHitRecoil,
  playHopAttackOrCast,
  tickUnitRig,
} from '../animation/combatAnimator';
import type { AiTier } from '../core/battle/ai';
import type { BattleLogEntry, BattleState } from '../core/battle/state';
import type { AppEvents, BattleSpeed, EventBus } from '../core/eventBus';
import { createCreatureFromFrame } from '../core/genome';
import { loadStarterRegistry } from '../data/combat/bundle';
import { impulseSpring, spawnElementalPixelBurst } from '../rendering/billboardUnit';
import {
  ARENA_TEXTURE_KEY,
  createArenaBackdrop,
  layoutArenaBackdrop,
  tickArenaMotes,
  type ArenaBackdropLayer,
} from './arenaBackdrop';
import {
  createUnitVisual,
  positionUnitVisual,
  spawnFloatingLabel,
  updateUnitVisualBars,
  type UnitVisual,
} from './battleVisuals';
import { ensureCreatureTextures } from './creatureRenderer';
import {
  buildArenaConfig,
  drawDioramaTerrain,
  drawTacticalGridOverlay,
  drawVolumetricBeams,
  isoToScreen,
  type IsoConfig,
} from './isoArena';

export class BattleScene extends Phaser.Scene {
  private readonly bus: EventBus<AppEvents>;
  private reducedMotion: boolean;
  private bgGraphics?: Phaser.GameObjects.Graphics;
  private terrainGraphics?: Phaser.GameObjects.Graphics;
  private gridGraphics?: Phaser.GameObjects.Graphics;
  private backdrop?: ArenaBackdropLayer;
  private cfg?: IsoConfig;
  private units = new Map<string, UnitVisual>();
  private props: { sprite: Phaser.GameObjects.Image; gx: number; gy: number; elev: number }[] = [];
  private gridVisible = true;
  private highlightedUids: string[] = [];
  private selectedUid: string | null = null;
  private currentState?: BattleState;
  private elapsedSec = 0;

  constructor(bus: EventBus<AppEvents>, initialReducedMotion: boolean) {
    super({ key: 'BattleScene' });
    this.bus = bus;
    this.reducedMotion = initialReducedMotion;
  }

  create(data?: { state?: BattleState; aiTier?: AiTier }): void {
    this.units.clear();
    this.props = [];
    this.elapsedSec = 0;
    this.bgGraphics = this.add.graphics().setDepth(-2);
    this.backdrop = createArenaBackdrop(this, this.scale.width, this.scale.height);
    this.terrainGraphics = this.add.graphics().setDepth(1);
    this.gridGraphics = this.add.graphics().setDepth(4);

    if (!this.textures.exists(ARENA_TEXTURE_KEY)) {
      this.addProp(0, 0, 0, 'tile_prop_6');
      this.addProp(3, 0, 0.5, 'tile_prop_4');
      this.addProp(6, 0, 2, 'tile_prop_5');
      this.addProp(6, 4, 0, 'tile_prop_3');
    }

    if (data?.state) {
      this.syncBattleState(data.state);
    }
    this.layoutScene(this.scale.width, this.scale.height);

    const unsubs = [
      this.bus.on('ui:settingsChanged', (s) => { this.reducedMotion = s.reducedMotion; }),
      this.bus.on('battle:stateSync', (p) => this.syncBattleState(p.state)),
      this.bus.on('battle:highlightTargets', (p) => {
        this.highlightedUids = p.validTargetUids;
        this.selectedUid = p.selectedTargetUid;
        this.redrawGrid();
      }),
      this.bus.on('battle:toggleGrid', (p) => {
        this.gridVisible = p.visible;
        this.redrawGrid();
      }),
      this.bus.on('battle:animateLog', (p) => {
        void this.playLogEntries(p.toState, p.startLogIdx, p.speed);
      }),
      this.bus.on('ui:quitToTitle', () => {
        this.scene.start('TitleScene');
      }),
    ];

    this.scale.on('resize', this.handleResize, this);
    this.events.once(Phaser.Scenes.Events.SHUTDOWN, () => {
      this.scale.off('resize', this.handleResize, this);
      for (const off of unsubs) off();
    });

    this.bus.emit('scene:ready', { scene: 'BattleScene' });
  }

  override update(_time: number, delta: number): void {
    if (!this.cfg) return;
    const dtSec = delta * 0.001;
    this.elapsedSec += dtSec;
    if (this.backdrop) {
      tickArenaMotes(this.backdrop, this.scale.width, this.scale.height, this.elapsedSec, this.reducedMotion);
    }
    for (const vis of this.units.values()) {
      tickUnitRig(vis, this.cfg, dtSec, this.elapsedSec, this.reducedMotion);
    }
  }

  private addProp(gx: number, gy: number, elev: number, key: string): void {
    if (!this.textures.exists(key)) return;
    const sprite = this.add.image(0, 0, key).setOrigin(0.5, 0.88).setDepth(10);
    this.props.push({ sprite, gx, gy, elev });
  }

  private syncBattleState(state: BattleState): void {
    this.currentState = state;
    const registry = loadStarterRegistry();
    const flatArena = this.textures.exists(ARENA_TEXTURE_KEY);
    const allUnits = [...state.player.combatants, ...state.enemy.combatants];
    const seen = new Set(allUnits.map((u) => u.uid));

    for (const [uid, vis] of this.units.entries()) {
      if (!seen.has(uid)) {
        vis.container.destroy();
        this.units.delete(uid);
      }
    }

    allUnits.forEach((unit, idx) => {
      let vis = this.units.get(unit.uid);
      if (!vis) {
        const creature = createCreatureFromFrame(unit.uid, unit.frameId, registry);
        const facing = unit.side === 'player' ? 'front-right' : 'front-left';
        const bundle = ensureCreatureTextures(this, creature, registry, facing);
        vis = createUnitVisual(this, unit, bundle, idx, flatArena, (uid) => {
          this.bus.emit('battle:unitClicked', { uid });
        });
        this.units.set(unit.uid, vis);
      }
      const ls =
        unit.side === 'player' ? state.player.lastStandRounds > 0 : state.enemy.lastStandRounds > 0;
      updateUnitVisualBars(vis, unit, ls);
    });

    if (this.cfg) {
      for (const vis of this.units.values()) positionUnitVisual(vis, this.cfg);
      this.redrawGrid();
    }
  }

  private async playLogEntries(
    toState: BattleState,
    startIdx: number,
    speed: BattleSpeed,
  ): Promise<void> {
    const entries = toState.log.slice(startIdx);
    const stepMs = this.reducedMotion ? 0 : Math.round(320 / speed);

    for (const entry of entries) {
      if (!this.scene.isActive()) return;
      if (stepMs > 0) {
        await this.animateSingleEntry(entry, stepMs);
      }
    }
    this.syncBattleState(toState);
    this.bus.emit('battle:animationDone', undefined);
  }

  private animateSingleEntry(entry: BattleLogEntry, stepMs: number): Promise<void> {
    if (entry.kind === 'cardPlayed') {
      const actor = this.units.get(entry.actorUid);
      if (!actor) return Promise.resolve();
      const card = loadStarterRegistry().cardsById.get(entry.cardId);
      const isOffensive = card?.effects.some((e) => e.kind === 'damage') ?? true;
      const target = entry.targetUid ? this.units.get(entry.targetUid) : undefined;
      return playHopAttackOrCast(
        this,
        actor,
        target,
        isOffensive ? 'attack' : 'cast',
        stepMs,
        this.reducedMotion,
        () => {},
      );
    }
    if (entry.kind === 'damage') {
      const tgt = this.units.get(entry.targetUid);
      if (!tgt) return Promise.resolve();
      const label = entry.crit ? `-${entry.amount}!` : `-${entry.amount}`;
      spawnFloatingLabel(this, tgt.container.x, tgt.container.y, label, entry.crit ? '#fde047' : '#ff6b6b', stepMs * 1.4);
      return playHitRecoil(this, tgt, stepMs, this.reducedMotion);
    }
    if (entry.kind === 'heal' || entry.kind === 'shield') {
      const tgt = this.units.get(entry.targetUid);
      if (tgt) {
        const color = entry.kind === 'heal' ? '#6ee7b7' : '#7dd3fc';
        impulseSpring(tgt.spring, -0.8, 0.9);
        spawnElementalPixelBurst(this, tgt.container.x, tgt.container.y, tgt.lut, entry.kind, this.reducedMotion);
        spawnFloatingLabel(this, tgt.container.x, tgt.container.y, `+${entry.amount}`, color, stepMs * 1.2);
      }
      return this.waitMs(Math.round(stepMs * 0.4));
    }
    return Promise.resolve();
  }

  private waitMs(ms: number): Promise<void> {
    if (ms <= 0) return Promise.resolve();
    return new Promise((resolve) => this.time.delayedCall(ms, resolve));
  }

  private handleResize(size: Phaser.Structs.Size): void {
    this.layoutScene(size.width, size.height);
  }

  private layoutScene(width: number, height: number): void {
    if (!this.bgGraphics || !this.terrainGraphics || !this.backdrop) return;
    drawVolumetricBeams(this.bgGraphics, width, height);
    const { hasImage, tileCfg } = layoutArenaBackdrop(this.backdrop, width, height);
    if (hasImage) {
      this.cfg = tileCfg;
      this.terrainGraphics.clear();
    } else {
      this.cfg = buildArenaConfig(width, height, 7, 5);
      drawDioramaTerrain(this.terrainGraphics, this.cfg);
      const propScale = this.cfg.tileW / 185;
      for (const pr of this.props) {
        const p = isoToScreen(pr.gx, pr.gy, pr.elev, this.cfg);
        pr.sprite.setPosition(p.x, p.y + 4).setScale(propScale).setDepth(15 + p.y);
      }
    }
    for (const vis of this.units.values()) positionUnitVisual(vis, this.cfg);
    this.redrawGrid();
  }

  private redrawGrid(): void {
    if (!this.gridGraphics || !this.cfg || !this.currentState) return;
    const allyCoords = this.currentState.player.combatants
      .filter((u) => u.hp > 0)
      .map((u) => this.units.get(u.uid)?.coord)
      .filter((c): c is NonNullable<typeof c> => c !== undefined);

    const targetCoords = this.highlightedUids
      .map((uid) => this.units.get(uid)?.coord)
      .filter((c): c is NonNullable<typeof c> => c !== undefined);

    const selectedCoord = this.selectedUid ? (this.units.get(this.selectedUid)?.coord ?? null) : null;
    drawTacticalGridOverlay(this.gridGraphics, this.cfg, this.gridVisible, allyCoords, targetCoords, selectedCoord);
  }
}
