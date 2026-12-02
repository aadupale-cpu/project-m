import Phaser from 'phaser';
import type { AiTier } from '../core/battle/ai';
import type { BattleLogEntry, BattleState } from '../core/battle/state';
import type { AppEvents, BattleSpeed, EventBus } from '../core/eventBus';
import { createCreatureFromFrame } from '../core/genome';
import { loadStarterRegistry } from '../data/combat/bundle';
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
  private cfg?: IsoConfig;
  private units = new Map<string, UnitVisual>();
  private props: { sprite: Phaser.GameObjects.Image; gx: number; gy: number; elev: number }[] = [];
  private gridVisible = true;
  private highlightedUids: string[] = [];
  private selectedUid: string | null = null;
  private currentState?: BattleState;

  constructor(bus: EventBus<AppEvents>, initialReducedMotion: boolean) {
    super({ key: 'BattleScene' });
    this.bus = bus;
    this.reducedMotion = initialReducedMotion;
  }

  create(data?: { state?: BattleState; aiTier?: AiTier }): void {
    this.units.clear();
    this.props = [];
    this.bgGraphics = this.add.graphics().setDepth(0);
    this.terrainGraphics = this.add.graphics().setDepth(1);
    this.gridGraphics = this.add.graphics().setDepth(2);

    this.addProp(0, 0, 0, 'tile_prop_6');
    this.addProp(3, 0, 0, 'tile_prop_4');
    this.addProp(6, 0, 2, 'tile_prop_5');
    this.addProp(6, 4, 0, 'tile_prop_3');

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

  private addProp(gx: number, gy: number, elev: number, key: string): void {
    if (!this.textures.exists(key)) return;
    const sprite = this.add.image(0, 0, key).setOrigin(0.5, 0.88).setDepth(10);
    this.props.push({ sprite, gx, gy, elev });
  }

  private syncBattleState(state: BattleState): void {
    this.currentState = state;
    const registry = loadStarterRegistry();
    const allUnits = [...state.player.combatants, ...state.enemy.combatants];
    const seen = new Set(allUnits.map((u) => u.uid));

    for (const [uid, vis] of this.units.entries()) {
      if (!seen.has(uid)) {
        vis.container.destroy();
        this.units.delete(uid);
      }
    }

    for (const unit of allUnits) {
      let vis = this.units.get(unit.uid);
      if (!vis) {
        const creature = createCreatureFromFrame(unit.uid, unit.frameId, registry);
        const textures = ensureCreatureTextures(this, creature, registry);
        vis = createUnitVisual(this, unit, textures, (uid) => {
          this.bus.emit('battle:unitClicked', { uid });
        });
        this.units.set(unit.uid, vis);
      }
      const ls =
        unit.side === 'player' ? state.player.lastStandRounds > 0 : state.enemy.lastStandRounds > 0;
      updateUnitVisualBars(vis, unit, ls);
    }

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
      if (actor) {
        actor.sprite.setTexture(actor.textures.attack);
        const dx = actor.side === 'player' ? 14 : -14;
        this.tweens.add({
          targets: actor.sprite,
          x: dx,
          duration: Math.round(stepMs * 0.45),
          yoyo: true,
          onComplete: () => {
            if (actor.sprite.scene) actor.sprite.setTexture(actor.textures.stance);
          },
        });
      }
      return this.waitMs(Math.round(stepMs * 0.55));
    }
    if (entry.kind === 'damage') {
      const tgt = this.units.get(entry.targetUid);
      if (tgt) {
        const label = entry.crit ? `-${entry.amount}!` : `-${entry.amount}`;
        spawnFloatingLabel(this, tgt.container.x, tgt.container.y, label, entry.crit ? '#fde047' : '#ff6b6b', stepMs * 1.4);
      }
      return this.waitMs(Math.round(stepMs * 0.65));
    }
    if (entry.kind === 'heal' || entry.kind === 'shield') {
      const tgt = this.units.get(entry.targetUid);
      if (tgt) {
        const color = entry.kind === 'heal' ? '#6ee7b7' : '#7dd3fc';
        spawnFloatingLabel(this, tgt.container.x, tgt.container.y, `+${entry.amount}`, color, stepMs * 1.2);
      }
      return this.waitMs(Math.round(stepMs * 0.45));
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
    if (!this.bgGraphics || !this.terrainGraphics) return;
    drawVolumetricBeams(this.bgGraphics, width, height);
    this.cfg = buildArenaConfig(width, height, 7, 5);
    drawDioramaTerrain(this.terrainGraphics, this.cfg);
    for (const vis of this.units.values()) positionUnitVisual(vis, this.cfg);
    const propScale = this.cfg.tileW / 185;
    for (const pr of this.props) {
      const p = isoToScreen(pr.gx, pr.gy, pr.elev, this.cfg);
      pr.sprite.setPosition(p.x, p.y + 4).setScale(propScale).setDepth(15 + p.y);
    }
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
