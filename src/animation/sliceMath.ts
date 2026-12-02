import { NEOPIXEL_POSES, type NeoPixelPose } from '../creatures/schema';

export interface SliceFrameRect {
  readonly index: number;
  readonly pose: NeoPixelPose;
  readonly x: number;
  readonly y: number;
  readonly width: number;
  readonly height: number;
}

export interface SheetSliceConfig {
  readonly columns?: number;
  readonly fps?: Partial<Record<NeoPixelPose, number>>;
  readonly hitFrameIndex?: number;
}

export function computeHorizontalSliceFrames(
  sheetWidth: number,
  sheetHeight: number,
  columns = 4,
): SliceFrameRect[] {
  const safeCols = Math.max(1, columns);
  const frameW = Math.floor(sheetWidth / safeCols);
  const frames: SliceFrameRect[] = [];
  for (let i = 0; i < safeCols; i++) {
    const pose = NEOPIXEL_POSES[i] ?? 'idle';
    frames.push({
      index: i,
      pose,
      x: i * frameW,
      y: 0,
      width: frameW,
      height: sheetHeight,
    });
  }
  return frames;
}
