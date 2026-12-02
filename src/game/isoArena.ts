import Phaser from 'phaser';

export interface IsoConfig {
  cols: number;
  rows: number;
  tileW: number;
  tileH: number;
  elevStep: number;
  originX: number;
  originY: number;
}

export interface TileCoord {
  gx: number;
  gy: number;
  elev: number;
}

export function isoToScreen(
  gx: number,
  gy: number,
  elev: number,
  cfg: IsoConfig,
): { x: number; y: number } {
  const x = cfg.originX + (gx - gy) * (cfg.tileW * 0.5);
  const y = cfg.originY + (gx + gy) * (cfg.tileH * 0.5) - elev * cfg.elevStep;
  return { x, y };
}

function drawIsoBlock(
  g: Phaser.GameObjects.Graphics,
  gx: number,
  gy: number,
  elev: number,
  cfg: IsoConfig,
  kind: 'moss' | 'stone' | 'water',
): void {
  const p = isoToScreen(gx, gy, elev, cfg);
  const hw = cfg.tileW * 0.5;
  const hh = cfg.tileH * 0.5;
  const depthH = 16 + elev * cfg.elevStep;

  const topCol = kind === 'moss' ? 0x6ea858 : kind === 'water' ? 0x67c7d8 : 0xc6b99a;
  const leftCol = kind === 'water' ? 0x3b8ea8 : 0x7c7466;
  const rightCol = kind === 'water' ? 0x265c74 : 0x454a5c;

  // Left (warm midtone) & right (cool slate shadow) vertical faces
  g.fillStyle(leftCol, 1);
  g.fillPoints(
    [
      { x: p.x - hw, y: p.y },
      { x: p.x, y: p.y + hh },
      { x: p.x, y: p.y + hh + depthH },
      { x: p.x - hw, y: p.y + depthH },
    ],
    true,
  );
  g.fillStyle(rightCol, 1);
  g.fillPoints(
    [
      { x: p.x, y: p.y + hh },
      { x: p.x + hw, y: p.y },
      { x: p.x + hw, y: p.y + depthH },
      { x: p.x, y: p.y + hh + depthH },
    ],
    true,
  );

  // Top face + warm golden top-left rim edge
  g.fillStyle(topCol, kind === 'water' ? 0.88 : 1);
  g.fillPoints(
    [
      { x: p.x, y: p.y - hh },
      { x: p.x + hw, y: p.y },
      { x: p.x, y: p.y + hh },
      { x: p.x - hw, y: p.y },
    ],
    true,
  );
  g.lineStyle(2, 0x242834, 0.9);
  g.strokePoints(
    [
      { x: p.x, y: p.y - hh },
      { x: p.x + hw, y: p.y },
      { x: p.x, y: p.y + hh },
      { x: p.x - hw, y: p.y },
    ],
    true,
  );
  g.lineStyle(2, 0xf5e2a8, 0.55);
  g.lineBetween(p.x - hw + 2, p.y, p.x, p.y - hh + 1);
}

export function drawVolumetricBeams(
  g: Phaser.GameObjects.Graphics,
  width: number,
  height: number,
): void {
  g.clear();
  g.fillStyle(0x1e2229, 1);
  g.fillRect(0, 0, width, height);

  // Warm upper-left sun glow + cool lower-right vignette
  g.fillStyle(0x3a4838, 0.42);
  g.fillEllipse(width * 0.25, height * 0.22, width * 0.85, height * 0.7);
  g.fillStyle(0xf8dc8e, 0.08);
  g.fillTriangle(0, 0, width * 0.45, 0, width * 0.78, height);
  g.fillStyle(0xf8dc8e, 0.06);
  g.fillTriangle(width * 0.14, 0, width * 0.32, 0, width * 0.92, height);
}

export function buildArenaConfig(
  width: number,
  height: number,
  cols: number,
  rows: number,
): IsoConfig {
  const tileW = Math.max(46, Math.min(92, Math.floor(width / (cols + 1.8))));
  const tileH = Math.round(tileW * 0.5);
  const elevStep = Math.round(tileH * 0.34);
  const originX = width * 0.5 - (cols - rows) * (tileW * 0.25);
  const originY = height * (width < 520 ? 0.34 : 0.38);
  return { cols, rows, tileW, tileH, elevStep, originX, originY };
}

export function getElevationAt(gx: number, gy: number): number {
  if (gx >= 4 && gy <= 3) return 1;
  if (gx === 6 && gy === 0) return 2;
  return 0;
}

export function drawDioramaTerrain(
  g: Phaser.GameObjects.Graphics,
  cfg: IsoConfig,
): void {
  g.clear();
  for (let sum = 0; sum <= cfg.cols + cfg.rows - 2; sum++) {
    for (let gx = 0; gx < cfg.cols; gx++) {
      const gy = sum - gx;
      if (gy < 0 || gy >= cfg.rows) continue;
      const elev = getElevationAt(gx, gy);
      const isWater = gx === 0 && gy === cfg.rows - 1;
      const isMoss = (gx + gy) % 3 === 0 || gx === 0 || gy === 0;
      const kind = isWater ? 'water' : isMoss ? 'moss' : 'stone';
      drawIsoBlock(g, gx, gy, elev, cfg, kind);
    }
  }
}

export function drawTacticalGridOverlay(
  g: Phaser.GameObjects.Graphics,
  cfg: IsoConfig,
  visible: boolean,
  allyCoords: readonly TileCoord[],
  targetCoords: readonly TileCoord[],
  selectedCoord: TileCoord | null,
): void {
  g.clear();
  if (!visible) return;
  const hw = cfg.tileW * 0.44;
  const hh = cfg.tileH * 0.44;

  const paintDiamond = (c: TileCoord, fill: number, alpha: number, stroke: number): void => {
    const p = isoToScreen(c.gx, c.gy, c.elev, cfg);
    const pts = [
      { x: p.x, y: p.y - hh },
      { x: p.x + hw, y: p.y },
      { x: p.x, y: p.y + hh },
      { x: p.x - hw, y: p.y },
    ];
    g.fillStyle(fill, alpha);
    g.fillPoints(pts, true);
    g.lineStyle(2, stroke, 0.85);
    g.strokePoints(pts, true);
  };

  for (const c of allyCoords) paintDiamond(c, 0x3b82f6, 0.28, 0x93c5fd);
  for (const c of targetCoords) paintDiamond(c, 0xf59e0b, 0.34, 0xfde68a);
  if (selectedCoord) paintDiamond(selectedCoord, 0xf97316, 0.48, 0xffffff);
}
