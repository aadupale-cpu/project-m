import fs from 'node:fs';
import path from 'node:path';
import {
  chromaKeyFloodFill,
  decodePng,
  encodePng,
  resizeNearest,
} from './process-assets.mjs';

function sampleCornerBg(rgba, width, height) {
  const ox = Math.min(2, Math.floor(width / 4));
  const oy = Math.min(2, Math.floor(height / 4));
  const coords = [
    [ox, oy],
    [width - 1 - ox, oy],
    [ox, height - 1 - oy],
    [width - 1 - ox, height - 1 - oy],
  ];
  let r = 0;
  let g = 0;
  let b = 0;
  for (const [x, y] of coords) {
    const idx = (y * width + x) * 4;
    r += rgba[idx];
    g += rgba[idx + 1];
    b += rgba[idx + 2];
  }
  return [Math.round(r / 4), Math.round(g / 4), Math.round(b / 4)];
}

function rgbDist(rgba, idx, bg) {
  const dr = rgba[idx] - bg[0];
  const dg = rgba[idx + 1] - bg[1];
  const db = rgba[idx + 2] - bg[2];
  return Math.sqrt(dr * dr + dg * dg + db * db);
}

function stripEdgeFringe(rgba, width, height, bgRgb, maxDist) {
  const out = Buffer.from(rgba);
  const dirs = [[-1, 0], [1, 0], [0, -1], [0, 1]];
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const p = y * width + x;
      const idx = p * 4;
      if (rgba[idx + 3] === 0) continue;
      const touchesEmpty = dirs.some(([dx, dy]) => {
        const nx = x + dx;
        const ny = y + dy;
        return nx < 0 || ny < 0 || nx >= width || ny >= height || rgba[(ny * width + nx) * 4 + 3] === 0;
      });
      if (touchesEmpty && rgbDist(rgba, idx, bgRgb) <= maxDist) {
        out[idx + 3] = 0;
      }
    }
  }
  return out;
}

function clearEnclosedBgPockets(rgba, width, height, bgRgb) {
  const out = Buffer.from(rgba);
  const visited = new Uint8Array(width * height);
  const queue = new Int32Array(width * height);
  for (let start = 0; start < width * height; start++) {
    if (visited[start] || out[start * 4 + 3] === 0 || rgbDist(out, start * 4, bgRgb) > 8) continue;
    let head = 0;
    let tail = 0;
    queue[tail++] = start;
    visited[start] = 1;
    while (head < tail) {
      const p = queue[head++];
      const x = p % width;
      const y = Math.floor(p / width);
      for (const [nx, ny] of [[x - 1, y], [x + 1, y], [x, y - 1], [x, y + 1]]) {
        if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
        const np = ny * width + nx;
        if (!visited[np] && out[np * 4 + 3] > 0 && rgbDist(out, np * 4, bgRgb) <= 8) {
          visited[np] = 1;
          queue[tail++] = np;
        }
      }
    }
    if (tail >= 56) {
      for (let i = 0; i < tail; i++) out[queue[i] * 4 + 3] = 0;
    }
  }
  return out;
}

function removeIsolatedDarkSpecks(rgba, width, height) {
  const out = Buffer.from(rgba);
  const visited = new Uint8Array(width * height);
  const queue = new Int32Array(width * height);
  for (let start = 0; start < width * height; start++) {
    if (visited[start] || out[start * 4 + 3] === 0) continue;
    let head = 0;
    let tail = 0;
    let maxChan = 0;
    let minX = width;
    let maxX = -1;
    let minY = height;
    let maxY = -1;
    queue[tail++] = start;
    visited[start] = 1;
    while (head < tail) {
      const p = queue[head++];
      const idx = p * 4;
      maxChan = Math.max(maxChan, out[idx], out[idx + 1], out[idx + 2]);
      const x = p % width;
      const y = Math.floor(p / width);
      if (x < minX) minX = x;
      if (x > maxX) maxX = x;
      if (y < minY) minY = y;
      if (y > maxY) maxY = y;
      for (let dy = -1; dy <= 1; dy++) {
        for (let dx = -1; dx <= 1; dx++) {
          const nx = x + dx;
          const ny = y + dy;
          if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
          const np = ny * width + nx;
          if (!visited[np] && out[np * 4 + 3] > 0) {
            visited[np] = 1;
            queue[tail++] = np;
          }
        }
      }
    }
    const bw = maxX - minX + 1;
    const bh = maxY - minY + 1;
    const isThinSeam = bw <= 4 && bh >= 8 && maxChan < 72;
    if ((tail < 28 && maxChan < 64) || isThinSeam) {
      for (let i = 0; i < tail; i++) out[queue[i] * 4 + 3] = 0;
    }
  }
  return out;
}

function findColumnSplits(rgba, width, height, columns = 4) {
  const colCounts = new Int32Array(width);
  let activeLeft = width;
  let activeRight = -1;
  for (let x = 0; x < width; x++) {
    let count = 0;
    for (let y = 0; y < height; y++) {
      if (rgba[(y * width + x) * 4 + 3] > 0) count++;
    }
    colCounts[x] = count;
    if (count > 0) {
      if (x < activeLeft) activeLeft = x;
      if (x > activeRight) activeRight = x;
    }
  }
  if (activeRight <= activeLeft) {
    return Array.from({ length: columns + 1 }, (_, i) => Math.floor((i * width) / columns));
  }
  const span = activeRight - activeLeft + 1;
  const splits = [0];
  const window = Math.max(2, Math.floor(span * 0.12));
  for (let c = 1; c < columns; c++) {
    const center = Math.round(activeLeft + (span * c) / columns);
    const start = Math.max(splits[c - 1] + 1, center - window);
    const end = Math.min(width - (columns - c), center + window);
    let bestX = center;
    let bestCount = Number.POSITIVE_INFINITY;
    for (let x = start; x <= end; x++) {
      if (colCounts[x] < bestCount) {
        bestCount = colCounts[x];
        bestX = x;
      }
    }
    splits.push(bestX);
  }
  splits.push(width);
  return splits;
}

function measureBox(rgba, width, height, xStart, xEnd) {
  let minX = xEnd;
  let maxX = xStart - 1;
  let minY = height;
  let maxY = -1;
  for (let y = 0; y < height; y++) {
    for (let x = xStart; x < xEnd; x++) {
      if (rgba[(y * width + x) * 4 + 3] > 0) {
        if (x < minX) minX = x;
        if (x > maxX) maxX = x;
        if (y < minY) minY = y;
        if (y > maxY) maxY = y;
      }
    }
  }
  if (maxX < minX || maxY < minY) {
    return { x: xStart, y: 0, w: Math.max(1, xEnd - xStart), h: height, empty: true };
  }
  return { x: minX, y: minY, w: maxX - minX + 1, h: maxY - minY + 1, empty: false };
}

function cropRect(rgba, srcW, box) {
  const out = Buffer.alloc(box.w * box.h * 4);
  for (let row = 0; row < box.h; row++) {
    const srcOff = ((box.y + row) * srcW + box.x) * 4;
    rgba.copy(out, row * box.w * 4, srcOff, srcOff + box.w * 4);
  }
  return out;
}

function blitRgba(dst, dstW, src, srcW, srcH, ox, oy) {
  for (let y = 0; y < srcH; y++) {
    const dstOff = ((oy + y) * dstW + ox) * 4;
    const srcOff = y * srcW * 4;
    src.copy(dst, dstOff, srcOff, srcOff + srcW * 4);
  }
}

export function packFourPoseSheet(decoded, options = {}) {
  const tolerance = options.tolerance ?? 26;
  const frameSize = options.frameSize ?? 128;
  const columns = 4;
  const { width, height, rgba } = decoded;

  const bgRgb = sampleCornerBg(rgba, width, height);
  const flood = chromaKeyFloodFill(rgba, width, height, bgRgb, tolerance);
  const noPockets = clearEnclosedBgPockets(flood, width, height, bgRgb);
  const noFringe = stripEdgeFringe(noPockets, width, height, bgRgb, tolerance * 1.15);
  const cleaned = removeIsolatedDarkSpecks(noFringe, width, height);
  const splits = findColumnSplits(cleaned, width, height, columns);
  const boxes = [];
  for (let i = 0; i < columns; i++) {
    boxes.push(measureBox(cleaned, width, height, splits[i], splits[i + 1]));
  }

  const nonEmpty = boxes.filter((b) => !b.empty);
  const maxDim = Math.max(1, ...nonEmpty.map((b) => Math.max(b.w, b.h)));
  const sharedScale = (frameSize - 12) / maxDim;
  const outW = frameSize * columns;
  const outH = frameSize;
  const outRgba = Buffer.alloc(outW * outH * 4);

  for (let i = 0; i < columns; i++) {
    const b = boxes[i];
    if (b.empty) continue;
    const dstW = Math.max(1, Math.round(b.w * sharedScale));
    const dstH = Math.max(1, Math.round(b.h * sharedScale));
    const cropped = cropRect(cleaned, width, b);
    const resized = resizeNearest(cropped, b.w, b.h, dstW, dstH);
    const ox = Math.floor(i * frameSize + (frameSize - dstW) * 0.5);
    const oy = Math.max(2, frameSize - 8 - dstH);
    blitRgba(outRgba, outW, resized, dstW, dstH, ox, oy);
  }

  return { width: outW, height: outH, rgba: outRgba, bgRgb, boxes };
}

const isEntrypoint =
  process.argv[1] !== undefined &&
  path.resolve(process.argv[1]) === path.resolve('tools/pack-creature-sheet.mjs');

if (isEntrypoint) {
  const args = process.argv.slice(2);
  const input = args[0];
  const output = args[1];
  if (!input || !output) {
    console.error('Usage: node tools/pack-creature-sheet.mjs <input.png> <output.png> [--tolerance=26] [--frame-size=128]');
    process.exit(1);
  }
  const getNum = (prefix, fallback) => {
    const hit = args.find((a) => a.startsWith(prefix));
    return hit ? Number(hit.slice(prefix.length)) : fallback;
  };
  const decoded = decodePng(fs.readFileSync(input));
  const packed = packFourPoseSheet(decoded, {
    tolerance: getNum('--tolerance=', 26),
    frameSize: getNum('--frame-size=', 128),
  });
  fs.mkdirSync(path.dirname(output), { recursive: true });
  fs.writeFileSync(output, encodePng(packed.width, packed.height, packed.rgba));
  console.log(`pack:creature ok (${packed.width}x${packed.height} -> ${output})`);
}
