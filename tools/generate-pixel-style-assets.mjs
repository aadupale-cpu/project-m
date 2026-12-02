import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { join } from 'node:path';
import { decodePng, encodePng, resizeNearest } from './process-assets.mjs';

const SLOT_SIZES = { eyes: [44, 24], ears: [48, 32], mouth: [28, 18], horn: [40, 36], back: [48, 38], tail: [40, 40] };
const SLOTS = ['eyes', 'ears', 'mouth', 'horn', 'back', 'tail'];
const ASSETS = '/storage/emulated/0/prj/project-m/godot/Assets';
const DATA = '/storage/emulated/0/prj/project-m/godot/Data';

// Bodies
mkdirSync(join(ASSETS, 'pixel_style/bodies'), { recursive: true });
mkdirSync(join(DATA, 'pixel_style/bodies'), { recursive: true });
const bodyHashes = new Set();
for (let i = 1; i <= 23; i++) {
  const id = `body_${String(i).padStart(2, '0')}`;
  const buf = readFileSync(join(ASSETS, 'bodies', id + '.png'));
  const { width, height, rgba } = decodePng(buf);
  const up = resizeNearest(rgba, width, height, width * 4, height * 4);
  const png = encodePng(width * 4, height * 4, up);
  writeFileSync(join(ASSETS, 'pixel_style/bodies', id + '.png'), png);

  let tres = readFileSync(join(DATA, 'bodies', id + '.tres'), 'utf8');
  tres = tres.replace('res://Assets/bodies/', 'res://Assets/pixel_style/bodies/');
  writeFileSync(join(DATA, 'pixel_style/bodies', id + '.tres'), tres);

  const h = createHash('md5').update(png).digest('hex');
  if (bodyHashes.has(h)) throw new Error('Duplicate body: ' + id);
  bodyHashes.add(h);
}
console.log('Bodies: 23 upscaled to 4x pixel_style');

// Parts
for (const slot of SLOTS) {
  mkdirSync(join(ASSETS, 'pixel_style/parts', slot), { recursive: true });
  mkdirSync(join(DATA, 'pixel_style/parts', slot), { recursive: true });
  const [bw, bh] = SLOT_SIZES[slot];
  const hashes = new Set();
  for (let c = 1; c <= 6; c++) {
    for (let v = 1; v <= 6; v++) {
      const id = `${slot}_c${String(c).padStart(2, '0')}_v${String(v).padStart(2, '0')}`;
      const buf = readFileSync(join(ASSETS, 'parts', slot, id + '.png'));
      const { width, height, rgba } = decodePng(buf);
      const up = resizeNearest(rgba, width, height, bw * 4, bh * 4);
      const png = encodePng(bw * 4, bh * 4, up);
      writeFileSync(join(ASSETS, 'pixel_style/parts', slot, id + '.png'), png);

      let tres = readFileSync(join(DATA, 'parts', slot, id + '.tres'), 'utf8');
      tres = tres.replace('res://Assets/parts/', 'res://Assets/pixel_style/parts/');
      writeFileSync(join(DATA, 'pixel_style/parts', slot, id + '.tres'), tres);

      const h = createHash('md5').update(png).digest('hex');
      if (hashes.has(h)) throw new Error('Duplicate part: ' + id);
      hashes.add(h);
    }
  }
  console.log(`Parts ${slot}: 36 upscaled to 4x`);
}

// mapping_manifest.json
const manifest = {
  classes: 9,
  bodies: 23,
  partsPerSlot: 36,
  totalParts: 216,
  archetypes: 54,
  rareClasses: ['Class_07', 'Class_08', 'Class_09'],
  rareShinyPaletteVariant: 1,
};
mkdirSync(join(DATA, 'pixel_style'), { recursive: true });
writeFileSync(join(DATA, 'pixel_style/mapping_manifest.json'), JSON.stringify(manifest, null, 2));

console.log('pixel_style assets generated — all MD5s unique within slot');