// unpack.mjs: writes every project file defined in section 5 of GAME_BRIEF.md.
// Usage: node unpack.mjs [GAME_BRIEF.md] [--force]
import fs from 'node:fs';
import path from 'node:path';

const args = process.argv.slice(2);
const force = args.includes('--force');
const source = args.find((a) => !a.startsWith('--')) ?? 'GAME_BRIEF.md';
const text = fs.readFileSync(source, 'utf8');
const tick = '`'.repeat(4);
const pattern = new RegExp(
  `<!-- FILE: (.+?) -->\\r?\\n${tick}[^\\r\\n]*\\r?\\n([\\s\\S]*?)\\r?\\n${tick}`,
  'g',
);

let written = 0;
let skipped = 0;
for (const match of text.matchAll(pattern)) {
  const rel = match[1].trim();
  if (path.isAbsolute(rel) || rel.split(/[\\/]/).includes('..')) {
    console.error(`refused unsafe path: ${rel}`);
    continue;
  }
  if (fs.existsSync(rel) && !force) {
    console.log(`exists, skipped: ${rel}`);
    skipped++;
    continue;
  }
  fs.mkdirSync(path.dirname(rel), { recursive: true });
  fs.writeFileSync(rel, match[2] + '\n');
  console.log(`wrote: ${rel}`);
  written++;
}
console.log(`done: ${written} written, ${skipped} skipped`);
