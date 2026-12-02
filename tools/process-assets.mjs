import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';

const PNG_SIG = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);
const CRC_TABLE = new Uint32Array(256);
for (let n = 0; n < 256; n++) {
  let c = n;
  for (let k = 0; k < 8; k++) {
    c = (c & 1) ? (0xedb88320 ^ (c >>> 1)) : (c >>> 1);
  }
  CRC_TABLE[n] = c >>> 0;
}

function crc32(buf) {
  let c = 0xffffffff;
  for (let i = 0; i < buf.length; i++) {
    c = CRC_TABLE[(c ^ buf[i]) & 0xff] ^ (c >>> 8);
  }
  return (c ^ 0xffffffff) >>> 0;
}

function paeth(a, b, c) {
  const p = a + b - c;
  const pa = Math.abs(p - a);
  const pb = Math.abs(p - b);
  const pc = Math.abs(p - c);
  if (pa <= pb && pa <= pc) return a;
  return pb <= pc ? b : c;
}

function unfilterScanlines(raw, width, height, bpp) {
  const stride = width * bpp;
  const out = Buffer.alloc(height * stride);
  for (let y = 0; y < height; y++) {
    const srcOff = y * (stride + 1);
    const dstOff = y * stride;
    const filter = raw[srcOff];
    for (let x = 0; x < stride; x++) {
      const val = raw[srcOff + 1 + x];
      const left = x >= bpp ? out[dstOff + x - bpp] : 0;
      const up = y > 0 ? out[dstOff - stride + x] : 0;
      const upLeft = y > 0 && x >= bpp ? out[dstOff - stride + x - bpp] : 0;
      let decoded = val;
      if (filter === 1) decoded = (val + left) & 0xff;
      else if (filter === 2) decoded = (val + up) & 0xff;
      else if (filter === 3) decoded = (val + Math.floor((left + up) / 2)) & 0xff;
      else if (filter === 4) decoded = (val + paeth(left, up, upLeft)) & 0xff;
      out[dstOff + x] = decoded;
    }
  }
  return out;
}

export function decodePng(buffer) {
  if (!buffer.subarray(0, 8).equals(PNG_SIG)) {
    throw new Error('Invalid PNG signature');
  }
  let pos = 8;
  let width = 0;
  let height = 0;
  let bitDepth = 8;
  let colorType = 6;
  const idatChunks = [];

  while (pos < buffer.length) {
    const len = buffer.readUInt32BE(pos);
    const type = buffer.subarray(pos + 4, pos + 8).toString('ascii');
    const data = buffer.subarray(pos + 8, pos + 8 + len);
    pos += 12 + len;
    if (type === 'IHDR') {
      width = data.readUInt32BE(0);
      height = data.readUInt32BE(4);
      bitDepth = data[8];
      colorType = data[9];
    } else if (type === 'IDAT') {
      idatChunks.push(data);
    } else if (type === 'IEND') {
      break;
    }
  }

  if (bitDepth !== 8 || (colorType !== 2 && colorType !== 6)) {
    throw new Error(`Unsupported PNG format: depth=${bitDepth}, colorType=${colorType}`);
  }
  const bpp = colorType === 6 ? 4 : 3;
  const raw = zlib.inflateSync(Buffer.concat(idatChunks));
  const pixels = unfilterScanlines(raw, width, height, bpp);

  if (bpp === 4) {
    return { width, height, rgba: pixels };
  }
  const rgba = Buffer.alloc(width * height * 4);
  for (let i = 0, j = 0; i < pixels.length; i += 3, j += 4) {
    rgba[j] = pixels[i];
    rgba[j + 1] = pixels[i + 1];
    rgba[j + 2] = pixels[i + 2];
    rgba[j + 3] = 255;
  }
  return { width, height, rgba };
}

export function encodePng(width, height, rgba) {
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(width, 0);
  ihdr.writeUInt32BE(height, 4);
  ihdr[8] = 8;
  ihdr[9] = 6;

  const stride = width * 4 + 1;
  const raw = Buffer.alloc(stride * height);
  for (let y = 0; y < height; y++) {
    raw[y * stride] = 0;
    rgba.copy(raw, y * stride + 1, y * width * 4, (y + 1) * width * 4);
  }
  const idat = zlib.deflateSync(raw, { level: 9 });
  const makeChunk = (type, data) => {
    const t = Buffer.from(type, 'ascii');
    const l = Buffer.alloc(4);
    l.writeUInt32BE(data.length, 0);
    const c = Buffer.alloc(4);
    c.writeUInt32BE(crc32(Buffer.concat([t, data])), 0);
    return Buffer.concat([l, t, data, c]);
  };
  return Buffer.concat([PNG_SIG, makeChunk('IHDR', ihdr), makeChunk('IDAT', idat), makeChunk('IEND', Buffer.alloc(0))]);
}

function colorDist(rgba, idx, target) {
  const dr = rgba[idx] - target[0];
  const dg = rgba[idx + 1] - target[1];
  const db = rgba[idx + 2] - target[2];
  return Math.sqrt(dr * dr + dg * dg + db * db);
}

export function chromaKeyFloodFill(rgba, width, height, targetRgb = [30, 34, 41], tolerance = 36) {
  const out = Buffer.from(rgba);
  const visited = new Uint8Array(width * height);
  const queue = new Int32Array(width * height);
  let head = 0;
  let tail = 0;

  const enqueue = (x, y) => {
    if (x < 0 || y < 0 || x >= width || y >= height) return;
    const p = y * width + x;
    if (visited[p]) return;
    visited[p] = 1;
    const idx = p * 4;
    if (out[idx + 3] === 0 || colorDist(out, idx, targetRgb) <= tolerance) {
      queue[tail++] = p;
    }
  };

  for (let x = 0; x < width; x++) {
    enqueue(x, 0);
    enqueue(x, height - 1);
  }
  for (let y = 0; y < height; y++) {
    enqueue(0, y);
    enqueue(width - 1, y);
  }

  while (head < tail) {
    const p = queue[head++];
    out[p * 4 + 3] = 0;
    const x = p % width;
    const y = Math.floor(p / width);
    enqueue(x - 1, y);
    enqueue(x + 1, y);
    enqueue(x, y - 1);
    enqueue(x, y + 1);
  }

  // Hard 0/255 alpha preservation on remaining pixels
  for (let i = 3; i < out.length; i += 4) {
    out[i] = out[i] >= 128 ? 255 : 0;
  }
  return out;
}

export function sliceConnectedRegions(rgba, width, height, minArea = 64) {
  const visited = new Uint8Array(width * height);
  const queue = new Int32Array(width * height);
  const boxes = [];

  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const start = y * width + x;
      if (visited[start] || rgba[start * 4 + 3] === 0) continue;
      let head = 0;
      let tail = 0;
      queue[tail++] = start;
      visited[start] = 1;
      let minX = x;
      let maxX = x;
      let minY = y;
      let maxY = y;
      let area = 0;

      while (head < tail) {
        const p = queue[head++];
        area++;
        const px = p % width;
        const py = Math.floor(p / width);
        if (px < minX) minX = px;
        if (px > maxX) maxX = px;
        if (py < minY) minY = py;
        if (py > maxY) maxY = py;

        for (let dy = -1; dy <= 1; dy++) {
          for (let dx = -1; dx <= 1; dx++) {
            const nx = px + dx;
            const ny = py + dy;
            if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
            const np = ny * width + nx;
            if (!visited[np] && rgba[np * 4 + 3] > 0) {
              visited[np] = 1;
              queue[tail++] = np;
            }
          }
        }
      }

      if (area >= minArea) {
        boxes.push({ x: minX, y: minY, w: maxX - minX + 1, h: maxY - minY + 1, area });
      }
    }
  }

  boxes.sort((a, b) => (Math.abs(a.y - b.y) > 48 ? a.y - b.y : a.x - b.x));
  return boxes;
}

export function resizeNearest(rgba, srcW, srcH, dstW, dstH) {
  const out = Buffer.alloc(dstW * dstH * 4);
  for (let y = 0; y < dstH; y++) {
    const sy = Math.min(srcH - 1, Math.floor((y * srcH) / dstH));
    for (let x = 0; x < dstW; x++) {
      const sx = Math.min(srcW - 1, Math.floor((x * srcW) / dstW));
      const si = (sy * srcW + sx) * 4;
      const di = (y * dstW + x) * 4;
      out[di] = rgba[si];
      out[di + 1] = rgba[si + 1];
      out[di + 2] = rgba[si + 2];
      out[di + 3] = rgba[si + 3];
    }
  }
  return out;
}

function cropBox(rgba, srcW, box) {
  const out = Buffer.alloc(box.w * box.h * 4);
  for (let row = 0; row < box.h; row++) {
    const srcStart = ((box.y + row) * srcW + box.x) * 4;
    rgba.copy(out, row * box.w * 4, srcStart, srcStart + box.w * 4);
  }
  return out;
}

export function processSpriteSheet(inputPath, outputDir, options = {}) {
  const tolerance = options.tolerance ?? 36;
  const maxSize = options.maxSize ?? 128;
  const minArea = options.minArea ?? 150;
  const { width, height, rgba } = decodePng(fs.readFileSync(inputPath));
  const bgSample = [rgba[0], rgba[1], rgba[2]];
  const keyed = chromaKeyFloodFill(rgba, width, height, bgSample, tolerance);
  const boxes = sliceConnectedRegions(keyed, width, height, minArea);

  fs.mkdirSync(outputDir, { recursive: true });
  const frames = [];
  for (let i = 0; i < boxes.length; i++) {
    const b = boxes[i];
    let sprite = cropBox(keyed, width, b);
    let outW = b.w;
    let outH = b.h;
    const longest = Math.max(outW, outH);
    if (maxSize > 0 && longest > maxSize) {
      const scale = maxSize / longest;
      outW = Math.max(1, Math.round(outW * scale));
      outH = Math.max(1, Math.round(outH * scale));
      sprite = resizeNearest(sprite, b.w, b.h, outW, outH);
    }
    const name = `sprite_${String(i).padStart(2, '0')}.png`;
    fs.writeFileSync(path.join(outputDir, name), encodePng(outW, outH, sprite));
    frames.push({ id: `sprite_${String(i).padStart(2, '0')}`, file: name, width: outW, height: outH, anchorX: 0.5, anchorY: 0.9 });
  }
  const atlas = { source: path.basename(inputPath), count: frames.length, frames };
  fs.writeFileSync(path.join(outputDir, 'atlas.json'), JSON.stringify(atlas, null, 2));
  return atlas;
}

const isEntrypoint =
  process.argv[1] !== undefined &&
  path.resolve(process.argv[1]) === path.resolve('tools/process-assets.mjs');

if (isEntrypoint) {
  const args = process.argv.slice(2);
  const input = args[0];
  const output = args[1] ?? 'public/assets/processed/tiles';
  if (!input) {
    console.error('Usage: node tools/process-assets.mjs <input.png> <outputDir> [--max-size=128] [--tolerance=36] [--min-area=150]');
    process.exit(1);
  }
  const getNum = (prefix, fallback) => {
    const hit = args.find((a) => a.startsWith(prefix));
    return hit ? Number(hit.slice(prefix.length)) : fallback;
  };
  const res = processSpriteSheet(input, output, {
    maxSize: getNum('--max-size=', 128),
    tolerance: getNum('--tolerance=', 36),
    minArea: getNum('--min-area=', 150),
  });
  console.log(`process:assets ok (${res.count} frames written to ${output})`);
}
