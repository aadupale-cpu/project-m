import fs from 'node:fs';
import path from 'node:path';
import { decodePng, encodePng } from './process-assets.mjs';

function rgbToHsv(r, g, b) {
  const rn = r / 255;
  const gn = g / 255;
  const bn = b / 255;
  const max = Math.max(rn, gn, bn);
  const min = Math.min(rn, gn, bn);
  const d = max - min;
  let h = 0;
  if (d > 0) {
    if (max === rn) h = ((gn - bn) / d) % 6;
    else if (max === gn) h = (bn - rn) / d + 2;
    else h = (rn - gn) / d + 4;
    h *= 60;
    if (h < 0) h += 360;
  }
  const s = max === 0 ? 0 : d / max;
  return [h, s, max];
}

function hsvToRgb(h, s, v) {
  const c = v * s;
  const hp = ((h % 360) + 360) % 360 / 60;
  const x = c * (1 - Math.abs((hp % 2) - 1));
  const [r1, g1, b1] =
    hp < 1 ? [c, x, 0] :
    hp < 2 ? [x, c, 0] :
    hp < 3 ? [0, c, x] :
    hp < 4 ? [0, x, c] :
    hp < 5 ? [x, 0, c] : [c, 0, x];
  const m = v - c;
  return [
    Math.max(0, Math.min(255, Math.round((r1 + m) * 255))),
    Math.max(0, Math.min(255, Math.round((g1 + m) * 255))),
    Math.max(0, Math.min(255, Math.round((b1 + m) * 255))),
  ];
}

export function recolorSpriteSheet(rgba, hueShiftDeg, satMult = 1, valMult = 1) {
  const out = Buffer.from(rgba);
  for (let i = 0; i < out.length; i += 4) {
    if (out[i + 3] === 0) continue;
    const [h, s, v] = rgbToHsv(out[i], out[i + 1], out[i + 2]);
    // Preserve dark outlines, bright specular whites, and warm cream bellies.
    if (v < 0.22) continue;
    if (s < 0.14 && v > 0.72) continue;
    if (h >= 28 && h <= 58 && s < 0.34 && v > 0.72) continue;

    const nh = (h + hueShiftDeg) % 360;
    const ns = Math.max(0, Math.min(1, s * satMult));
    const nv = Math.max(0.22, Math.min(1, v * valMult));
    const [nr, ng, nb] = hsvToRgb(nh, ns, nv);
    out[i] = nr;
    out[i + 1] = ng;
    out[i + 2] = nb;
  }
  return out;
}

const isEntrypoint =
  process.argv[1] !== undefined &&
  path.resolve(process.argv[1]) === path.resolve('tools/recolor-quadruped.mjs');

if (isEntrypoint) {
  const args = process.argv.slice(2);
  const input = args[0];
  const output = args[1];
  if (!input || !output) {
    console.error('Usage: node tools/recolor-quadruped.mjs <input.png> <output.png> --hue=<deg> [--sat=<mult>] [--val=<mult>]');
    process.exit(1);
  }
  const getNum = (prefix, fallback) => {
    const hit = args.find((a) => a.startsWith(prefix));
    return hit ? Number(hit.slice(prefix.length)) : fallback;
  };
  const { width, height, rgba } = decodePng(fs.readFileSync(input));
  const shifted = recolorSpriteSheet(
    rgba,
    getNum('--hue=', 0),
    getNum('--sat=', 1),
    getNum('--val=', 1),
  );
  fs.mkdirSync(path.dirname(output), { recursive: true });
  fs.writeFileSync(output, encodePng(width, height, shifted));
  console.log(`recolor:quadruped ok (${width}x${height} -> ${output})`);
}
