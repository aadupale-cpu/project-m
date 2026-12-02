import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';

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

function makeChunk(type, data) {
  const typeBuf = Buffer.from(type, 'ascii');
  const lenBuf = Buffer.alloc(4);
  lenBuf.writeUInt32BE(data.length, 0);
  const crcInput = Buffer.concat([typeBuf, data]);
  const crcBuf = Buffer.alloc(4);
  crcBuf.writeUInt32BE(crc32(crcInput), 0);
  return Buffer.concat([lenBuf, typeBuf, data, crcBuf]);
}

function encodePng(width, height, rgba) {
  const signature = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(width, 0);
  ihdr.writeUInt32BE(height, 4);
  ihdr[8] = 8; // bit depth
  ihdr[9] = 6; // RGBA
  ihdr[10] = 0;
  ihdr[11] = 0;
  ihdr[12] = 0;

  const stride = width * 4 + 1;
  const raw = Buffer.alloc(stride * height);
  for (let y = 0; y < height; y++) {
    raw[y * stride] = 0;
    rgba.copy(raw, y * stride + 1, y * width * 4, (y + 1) * width * 4);
  }
  const idat = zlib.deflateSync(raw, { level: 9 });
  return Buffer.concat([
    signature,
    makeChunk('IHDR', ihdr),
    makeChunk('IDAT', idat),
    makeChunk('IEND', Buffer.alloc(0)),
  ]);
}

function setPixel(rgba, size, x, y, r, g, b, a = 255) {
  if (x < 0 || y < 0 || x >= size || y >= size) return;
  const idx = (y * size + x) * 4;
  if (a === 255) {
    rgba[idx] = r;
    rgba[idx + 1] = g;
    rgba[idx + 2] = b;
    rgba[idx + 3] = 255;
    return;
  }
  const srcA = a / 255;
  const dstA = rgba[idx + 3] / 255;
  const outA = srcA + dstA * (1 - srcA);
  if (outA <= 0) return;
  rgba[idx] = Math.round((r * srcA + rgba[idx] * dstA * (1 - srcA)) / outA);
  rgba[idx + 1] = Math.round((g * srcA + rgba[idx + 1] * dstA * (1 - srcA)) / outA);
  rgba[idx + 2] = Math.round((b * srcA + rgba[idx + 2] * dstA * (1 - srcA)) / outA);
  rgba[idx + 3] = Math.round(outA * 255);
}

function fillRoundedRect(rgba, size, pad, radius, color) {
  const min = pad;
  const max = size - pad - 1;
  for (let y = min; y <= max; y++) {
    for (let x = min; x <= max; x++) {
      const dx = Math.max(min + radius - x, 0, x - (max - radius));
      const dy = Math.max(min + radius - y, 0, y - (max - radius));
      if (dx * dx + dy * dy <= radius * radius) {
        setPixel(rgba, size, x, y, color[0], color[1], color[2], color[3]);
      }
    }
  }
}

function fillEllipse(rgba, size, cx, cy, rx, ry, color) {
  const x0 = Math.floor(cx - rx - 1);
  const x1 = Math.ceil(cx + rx + 1);
  const y0 = Math.floor(cy - ry - 1);
  const y1 = Math.ceil(cy + ry + 1);
  for (let y = y0; y <= y1; y++) {
    for (let x = x0; x <= x1; x++) {
      const nx = (x - cx) / rx;
      const ny = (y - cy) / ry;
      const d = nx * nx + ny * ny;
      if (d <= 1.0) {
        setPixel(rgba, size, x, y, color[0], color[1], color[2], color[3]);
      }
    }
  }
}

function drawCreatureIcon(size, maskable) {
  const rgba = Buffer.alloc(size * size * 4);
  const bg = [46, 111, 86, 255];
  const card = [245, 239, 224, 255];
  const outline = [42, 46, 40, 255];
  const body = [125, 207, 166, 255];
  const belly = [247, 241, 214, 255];
  const crest = [242, 184, 75, 255];
  const cheek = [242, 139, 130, 255];
  const eyeWhite = [255, 255, 255, 255];

  if (maskable) {
    fillRoundedRect(rgba, size, 0, 0, bg);
  } else {
    fillRoundedRect(rgba, size, Math.round(size * 0.04), Math.round(size * 0.2), bg);
    fillRoundedRect(rgba, size, Math.round(size * 0.09), Math.round(size * 0.16), card);
  }

  const s = maskable ? size * 0.64 : size * 0.78;
  const cx = size / 2;
  const cy = size * 0.54;
  const stroke = Math.max(3, Math.round(s * 0.04));

  // Cozy crest bud
  fillEllipse(rgba, size, cx, cy - s * 0.31, s * 0.13 + stroke, s * 0.12 + stroke, outline);
  fillEllipse(rgba, size, cx, cy - s * 0.31, s * 0.13, s * 0.12, crest);

  // Ears/horns
  fillEllipse(rgba, size, cx - s * 0.22, cy - s * 0.2, s * 0.09 + stroke, s * 0.13 + stroke, outline);
  fillEllipse(rgba, size, cx + s * 0.22, cy - s * 0.2, s * 0.09 + stroke, s * 0.13 + stroke, outline);
  fillEllipse(rgba, size, cx - s * 0.22, cy - s * 0.2, s * 0.09, s * 0.13, body);
  fillEllipse(rgba, size, cx + s * 0.22, cy - s * 0.2, s * 0.09, s * 0.13, body);

  // Chibi rounded body
  fillEllipse(rgba, size, cx, cy, s * 0.33 + stroke, s * 0.28 + stroke, outline);
  fillEllipse(rgba, size, cx, cy, s * 0.33, s * 0.28, body);
  fillEllipse(rgba, size, cx, cy + s * 0.09, s * 0.2, s * 0.15, belly);

  // Cheeks
  fillEllipse(rgba, size, cx - s * 0.19, cy + s * 0.04, s * 0.055, s * 0.035, cheek);
  fillEllipse(rgba, size, cx + s * 0.19, cy + s * 0.04, s * 0.055, s * 0.035, cheek);

  // Expressive eyes
  fillEllipse(rgba, size, cx - s * 0.11, cy - s * 0.04, s * 0.055, s * 0.068, outline);
  fillEllipse(rgba, size, cx + s * 0.11, cy - s * 0.04, s * 0.055, s * 0.068, outline);
  fillEllipse(rgba, size, cx - s * 0.125, cy - s * 0.06, s * 0.02, s * 0.025, eyeWhite);
  fillEllipse(rgba, size, cx + s * 0.095, cy - s * 0.06, s * 0.02, s * 0.025, eyeWhite);

  return encodePng(size, size, rgba);
}

const outDir = path.resolve('public/icons');
fs.mkdirSync(outDir, { recursive: true });
fs.writeFileSync(path.join(outDir, 'icon-192.png'), drawCreatureIcon(192, false));
fs.writeFileSync(path.join(outDir, 'icon-512.png'), drawCreatureIcon(512, false));
fs.writeFileSync(path.join(outDir, 'icon-maskable-512.png'), drawCreatureIcon(512, true));
console.log('Generated PWA icons in public/icons/');
