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

export function getElevationAt(gx: number, gy: number): number {
  if (gx >= 4 && gy <= 3) return 1;
  if (gx === 6 && gy === 0) return 2;
  if (gx === 3 && gy <= 2) return 0.5;
  return 0;
}
