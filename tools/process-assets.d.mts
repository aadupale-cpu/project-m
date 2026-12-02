export interface DecodedPng {
  width: number;
  height: number;
  rgba: Buffer;
}

export interface SpriteBox {
  x: number;
  y: number;
  w: number;
  h: number;
  area: number;
}

export function decodePng(buffer: Buffer): DecodedPng;
export function encodePng(width: number, height: number, rgba: Buffer): Buffer;
export function chromaKeyFloodFill(
  rgba: Buffer,
  width: number,
  height: number,
  targetRgb?: readonly [number, number, number],
  tolerance?: number,
): Buffer;
export function sliceConnectedRegions(
  rgba: Buffer,
  width: number,
  height: number,
  minArea?: number,
): SpriteBox[];
export function resizeNearest(
  rgba: Buffer,
  srcW: number,
  srcH: number,
  dstW: number,
  dstH: number,
): Buffer;
export function processSpriteSheet(
  inputPath: string,
  outputDir: string,
  options?: { tolerance?: number; maxSize?: number; minArea?: number },
): {
  source: string;
  count: number;
  frames: { id: string; file: string; width: number; height: number; anchorX: number; anchorY: number }[];
};
