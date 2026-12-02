export interface DecodedPng {
  width: number;
  height: number;
  rgba: Buffer;
}

export interface PackedSheetResult {
  width: number;
  height: number;
  rgba: Buffer;
  bgRgb: [number, number, number];
  boxes: { x: number; y: number; w: number; h: number; empty: boolean }[];
}

export function packFourPoseSheet(
  decoded: DecodedPng,
  options?: { tolerance?: number; frameSize?: number },
): PackedSheetResult;
