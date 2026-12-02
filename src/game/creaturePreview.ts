import Phaser from 'phaser';

export type MutationPreviewKind = 'stitches' | 'thirdEye' | 'crackedHalo';

export interface ChibiSpec {
  bodyColor: number;
  bellyColor: number;
  accentColor: number;
  crestKind: 'sprout' | 'fin' | 'flame';
  mutationKind?: MutationPreviewKind;
  scale: number;
}

const OUTLINE_COLOR = 0x262b25;
const SCAR_CRIMSON = 0xd93848;

function drawCrest(
  g: Phaser.GameObjects.Graphics,
  spec: ChibiSpec,
): void {
  g.lineStyle(4, OUTLINE_COLOR, 1);
  g.fillStyle(spec.accentColor, 1);
  if (spec.crestKind === 'sprout') {
    g.fillEllipse(-8, -36, 16, 11);
    g.strokeEllipse(-8, -36, 16, 11);
    g.fillEllipse(8, -38, 16, 11);
    g.strokeEllipse(8, -38, 16, 11);
    return;
  }
  if (spec.crestKind === 'fin') {
    g.fillTriangle(0, -48, -12, -26, 12, -26);
    g.strokeTriangle(0, -48, -12, -26, 12, -26);
    return;
  }
  g.fillCircle(0, -37, 11);
  g.strokeCircle(0, -37, 11);
}

function drawFaceAndLimbs(
  g: Phaser.GameObjects.Graphics,
  spec: ChibiSpec,
): void {
  g.lineStyle(4, OUTLINE_COLOR, 1);
  g.fillStyle(spec.bodyColor, 1);
  g.fillEllipse(-22, 22, 16, 12);
  g.strokeEllipse(-22, 22, 16, 12);
  g.fillEllipse(22, 22, 16, 12);
  g.strokeEllipse(22, 22, 16, 12);

  g.fillStyle(spec.bellyColor, 1);
  g.fillEllipse(0, 10, 42, 28);

  g.fillStyle(0xf28b82, 0.85);
  g.fillEllipse(-20, 4, 11, 7);
  g.fillEllipse(20, 4, 11, 7);

  g.fillStyle(OUTLINE_COLOR, 1);
  g.fillEllipse(-12, -5, 10, 13);
  g.fillEllipse(12, -5, 10, 13);

  g.fillStyle(0xffffff, 1);
  g.fillCircle(-14, -8, 3);
  g.fillCircle(10, -8, 3);

  g.lineStyle(3, OUTLINE_COLOR, 1);
  g.beginPath();
  g.arc(0, 2, 6, 0.2, Math.PI - 0.2, false);
  g.strokePath();
}

function drawMutationAccent(
  g: Phaser.GameObjects.Graphics,
  kind?: MutationPreviewKind,
): void {
  if (!kind) return;
  if (kind === 'stitches') {
    g.lineStyle(3, SCAR_CRIMSON, 1);
    g.lineBetween(-14, 14, 15, 3);
    g.lineStyle(2.5, OUTLINE_COLOR, 1);
    for (const sx of [-10, -2, 6, 12]) {
      const sy = 14 - ((sx + 14) / 29) * 11;
      g.lineBetween(sx - 2, sy - 4, sx + 2, sy + 4);
    }
    return;
  }
  if (kind === 'thirdEye') {
    g.lineStyle(3, OUTLINE_COLOR, 1);
    g.fillStyle(SCAR_CRIMSON, 1);
    g.fillEllipse(0, -17, 13, 10);
    g.strokeEllipse(0, -17, 13, 10);
    g.fillStyle(OUTLINE_COLOR, 1);
    g.fillEllipse(0, -17, 3, 7);
    return;
  }
  // crackedHalo + crimson tear contrast
  g.lineStyle(4, 0xf2b84b, 1);
  g.beginPath();
  g.arc(0, -49, 17, Math.PI * 0.12, Math.PI * 0.85, false);
  g.strokePath();
  g.beginPath();
  g.arc(0, -49, 17, Math.PI * 1.15, Math.PI * 1.88, false);
  g.strokePath();
  g.fillStyle(SCAR_CRIMSON, 1);
  g.fillCircle(12, 3, 3.2);
}

export function createPreviewCreature(
  scene: Phaser.Scene,
  x: number,
  y: number,
  spec: ChibiSpec,
): Phaser.GameObjects.Container {
  const container = scene.add.container(x, y);
  container.setScale(spec.scale);

  const shadow = scene.add.ellipse(0, 32, 68, 18, 0x1a261f, 0.22);
  const g = scene.add.graphics();

  // Tail puff behind body
  g.lineStyle(4, OUTLINE_COLOR, 1);
  g.fillStyle(spec.accentColor, 1);
  g.fillCircle(34, 6, 12);
  g.strokeCircle(34, 6, 12);

  // Ears
  g.fillStyle(spec.bodyColor, 1);
  g.fillEllipse(-24, -22, 16, 22);
  g.strokeEllipse(-24, -22, 16, 22);
  g.fillEllipse(24, -22, 16, 22);
  g.strokeEllipse(24, -22, 16, 22);

  drawCrest(g, spec);

  // Main rounded body
  g.lineStyle(5, OUTLINE_COLOR, 1);
  g.fillStyle(spec.bodyColor, 1);
  g.fillEllipse(0, 0, 72, 60);
  g.strokeEllipse(0, 0, 72, 60);

  drawFaceAndLimbs(g, spec);
  drawMutationAccent(g, spec.mutationKind);
  container.add([shadow, g]);
  return container;
}
