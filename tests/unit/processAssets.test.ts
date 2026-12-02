import { describe, expect, it } from 'vitest';
import {
  chromaKeyFloodFill,
  decodePng,
  encodePng,
  resizeNearest,
  sliceConnectedRegions,
} from '../../tools/process-assets.mjs';

describe('2.5D asset processor', () => {
  it('round-trips RGBA PNG encoding/decoding and removes border background while preserving interior dark outlines', () => {
    const w = 16;
    const h = 16;
    const rgba = Buffer.alloc(w * h * 4);
    for (let y = 0; y < h; y++) {
      for (let x = 0; x < w; x++) {
        const idx = (y * w + x) * 4;
        // Border bg #1E2229
        rgba[idx] = 30;
        rgba[idx + 1] = 34;
        rgba[idx + 2] = 41;
        rgba[idx + 3] = 255;
      }
    }

    // Draw a dark sel-out outlined 8x8 square (x=4..11, y=4..11) with an interior #1E2229 pixel at (7,7)
    for (let y = 4; y <= 11; y++) {
      for (let x = 4; x <= 11; x++) {
        const idx = (y * w + x) * 4;
        const isEdge = x === 4 || x === 11 || y === 4 || y === 11;
        const isCenterHole = x === 7 && y === 7;
        rgba[idx] = isEdge ? 12 : isCenterHole ? 30 : 120;
        rgba[idx + 1] = isEdge ? 14 : isCenterHole ? 34 : 210;
        rgba[idx + 2] = isEdge ? 20 : isCenterHole ? 41 : 140;
        rgba[idx + 3] = 255;
      }
    }

    const encoded = encodePng(w, h, rgba);
    const decoded = decodePng(encoded);
    expect(decoded.width).toBe(w);
    expect(decoded.height).toBe(h);

    const keyed = chromaKeyFloodFill(decoded.rgba, w, h, [30, 34, 41], 18);
    // Border pixel becomes transparent
    expect(keyed[3]).toBe(0);
    // Interior dark pixel surrounded by bright outline stays opaque
    expect(keyed[(7 * w + 7) * 4 + 3]).toBe(255);

    const boxes = sliceConnectedRegions(keyed, w, h, 10);
    expect(boxes).toHaveLength(1);
    expect(boxes[0]).toMatchObject({ x: 4, y: 4, w: 8, h: 8 });

    const resized = resizeNearest(keyed, w, h, 8, 8);
    expect(resized.length).toBe(8 * 8 * 4);
  });
});
