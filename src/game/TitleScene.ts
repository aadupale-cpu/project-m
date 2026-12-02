import Phaser from 'phaser';
import type { AppEvents, EventBus } from '../core/eventBus';
import { createPreviewCreature, type ChibiSpec } from './creaturePreview';

const PREVIEW_CREATURES: ChibiSpec[] = [
  {
    bodyColor: 0x7dcfa6,
    bellyColor: 0xf7f1d6,
    accentColor: 0xf2b84b,
    crestKind: 'sprout',
    mutationKind: 'stitches',
    scale: 1,
  },
  {
    bodyColor: 0x7dbfe8,
    bellyColor: 0xf3f9fd,
    accentColor: 0x4ca3d9,
    crestKind: 'fin',
    mutationKind: 'thirdEye',
    scale: 0.92,
  },
  {
    bodyColor: 0xf4a27e,
    bellyColor: 0xfff3de,
    accentColor: 0xf06d54,
    crestKind: 'flame',
    mutationKind: 'crackedHalo',
    scale: 0.95,
  },
];

export class TitleScene extends Phaser.Scene {
  private readonly bus: EventBus<AppEvents>;
  private reducedMotion: boolean;
  private backdrop?: Phaser.GameObjects.Graphics;
  private creatures: Phaser.GameObjects.Container[] = [];
  private elapsedMs = 0;
  private unsubscribeSettings?: () => void;

  constructor(bus: EventBus<AppEvents>, initialReducedMotion: boolean) {
    super({ key: 'TitleScene' });
    this.bus = bus;
    this.reducedMotion = initialReducedMotion;
  }

  create(): void {
    this.backdrop = this.add.graphics();
    this.creatures = PREVIEW_CREATURES.map((spec) =>
      createPreviewCreature(this, 0, 0, spec),
    );
    this.layoutScene(this.scale.width, this.scale.height);

    this.scale.on('resize', this.handleResize, this);
    this.unsubscribeSettings = this.bus.on('ui:settingsChanged', (settings) => {
      this.reducedMotion = settings.reducedMotion;
    });
    this.events.once(Phaser.Scenes.Events.SHUTDOWN, () => {
      this.scale.off('resize', this.handleResize, this);
      this.unsubscribeSettings?.();
    });

    this.bus.emit('scene:ready', { scene: 'TitleScene' });
  }

  update(_time: number, delta: number): void {
    if (this.reducedMotion || this.creatures.length === 0) return;
    this.elapsedMs += delta;
    const baseY = this.getMeadowY(this.scale.height);
    for (let i = 0; i < this.creatures.length; i++) {
      const c = this.creatures[i];
      if (!c) continue;
      const offset = Math.sin(this.elapsedMs * 0.003 + i * 1.4) * 6;
      c.y = baseY + (i === 1 ? -10 : 6) + offset;
    }
  }

  private handleResize(gameSize: Phaser.Structs.Size): void {
    this.layoutScene(gameSize.width, gameSize.height);
  }

  private getMeadowY(height: number): number {
    return height < 680 ? height * 0.72 : height * 0.66;
  }

  private layoutScene(width: number, height: number): void {
    this.drawBackdrop(width, height);
    const meadowY = this.getMeadowY(height);
    const spread = Math.min(150, width * 0.25);
    const centerX = width * 0.5;
    const baseScale = width < 480 ? 0.78 : 1;

    for (let i = 0; i < this.creatures.length; i++) {
      const creature = this.creatures[i];
      const spec = PREVIEW_CREATURES[i];
      if (!creature || !spec) continue;
      creature.setPosition(centerX + (i - 1) * spread, meadowY + (i === 1 ? -10 : 6));
      creature.setScale(spec.scale * baseScale);
    }
  }

  private drawBackdrop(width: number, height: number): void {
    const g = this.backdrop;
    if (!g) return;
    g.clear();
    g.fillStyle(0xd9efe2, 1);
    g.fillRect(0, 0, width, height);

    g.fillStyle(0xfdf4d7, 0.9);
    g.fillCircle(width * 0.82, height * 0.16, Math.min(width, height) * 0.12);

    g.fillStyle(0xa7d7b8, 1);
    g.fillEllipse(width * 0.22, height * 0.74, width * 0.95, height * 0.55);

    g.fillStyle(0x88c49e, 1);
    g.fillEllipse(width * 0.78, height * 0.78, width * 0.95, height * 0.52);

    g.fillStyle(0x63a37b, 1);
    g.fillRect(0, height * 0.72, width, height * 0.28);
  }
}
