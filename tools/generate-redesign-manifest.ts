import fs from 'node:fs';
import path from 'node:path';
import type { FrameDef, PartDef } from '../src/core/types';
import {
  CLASS_PALETTE_LUTS,
  FACING_Z_ORDER,
  NEOPIXEL_POSES,
  SHARED_PIVOT_ANCHORS,
} from '../src/creatures/schema';

interface ClassJson {
  classes: { id: string; name: string; colorHex: string }[];
}

function readJson<T>(relPath: string): T {
  return JSON.parse(fs.readFileSync(path.resolve(relPath), 'utf8')) as T;
}

function rgbToHex(rgb: readonly [number, number, number]): string {
  return `#${rgb.map((v) => v.toString(16).padStart(2, '0')).join('')}`;
}

function buildCreaturePrompt(frame: FrameDef, className: string, midHex: string): string {
  return [
    `2.5D HD-2D NeoPixel tactical RPG sprite sheet for ${frame.name} (${className} organ caste).`,
    'Preserve a quadruped horizontal chubby bean-loaf torso resting on 4 stubby legs (wider than tall, standing on all 4 legs in idle/ready, leaping quadruped pounce in attack, rearing onto hind legs in cast),',
    `oversized expressive eyes revealing subtle once-human vestiges, base midtone ${midHex}, and 6 modular anatomical trait anchors (crest, eyes, maw, mantle, limbs, tail) matching rig ${frame.rig}.`,
    'Render in high-bit crisp pixel art with dark pixel-art sel-out outlines, subtle ordered dithering,',
    'warm top-left golden-hour rim lighting, and grounded contact shadows.',
    'Display 4 consistent isometric 3/4 view poses side by side: idle bounce, combat ready stance, forward lunge attack, and elemental cast pose',
    'on a solid dark charcoal background (#1C1E24), no text, no labels, no borders.',
  ].join(' ');
}

function buildPartPrompt(part: PartDef, className: string): string {
  const accent = part.art.accent ?? '#f2b84b';
  const cleanName = part.name.replace(' [PLACEHOLDER]', '');
  return [
    `2.5D HD-2D NeoPixel modular ${part.slot} trait overlay "${cleanName}" (${className} organ caste, shape ${part.art.shape}, accent ${accent}).`,
    'Aligned to shared chubby bean silhouette pivot anchor for crisp z-depth layering across 4 isometric poses (idle, ready, attack, cast).',
    'High-bit pixel art with dark outline contrast, top-left warm golden rim highlight, and solid #1C1E24 background, no text, no borders.',
  ].join(' ');
}

export function generateRedesignManifest(outPath = 'assets/prompts/creature_redesign_manifest.json'): void {
  const frames = readJson<FrameDef[]>('src/data/combat/frames.json');
  const parts = readJson<PartDef[]>('src/data/combat/parts.json');
  const classTable = readJson<ClassJson>('src/data/combat/classes.json');
  const classNames = new Map(classTable.classes.map((c) => [c.id, c.name]));

  const paletteLuts = Object.fromEntries(
    Object.entries(CLASS_PALETTE_LUTS).map(([id, lut]) => [
      id,
      {
        casteName: classNames.get(id) ?? id,
        outlineHex: rgbToHex(lut.outline),
        deepShadowHex: rgbToHex(lut.deepShadow),
        midtoneHex: rgbToHex(lut.midtone),
        highlightHex: rgbToHex(lut.highlight),
        rimSpecularHex: rgbToHex(lut.rimSpecular),
        bellyHex: rgbToHex(lut.belly),
        vfxAccentHex: rgbToHex(lut.vfxAccent),
      },
    ]),
  );

  const manifest = {
    schemaVersion: 1,
    canonVersion: 4,
    styleDna: {
      aesthetic: '2.5D HD-2D NeoPixel tactical RPG art on chubby bean-shaped modular vessels',
      chromaBackgroundHex: '#1C1E24',
      lighting: 'top-left warm golden-hour rim light with cool slate/indigo lower-right bounce',
      outlines: 'dark sel-out pixel contours with subtle 2x2 ordered dithering',
      constraints: 'no text, no labels, no borders',
    },
    targetSpecs: {
      frameResolution: { width: 128, height: 128 },
      sheetResolution: { width: 512, height: 128 },
      columns: 4,
      poses: [...NEOPIXEL_POSES],
      pivotAnchors: SHARED_PIVOT_ANCHORS,
      zOrderByFacing: FACING_Z_ORDER,
      normalMapBaking: {
        enabled: true,
        algorithm: 'heightfield-sobel',
        tangentSpace: true,
        chromaKeyHex: '#1C1E24',
      },
    },
    paletteLuts,
    creatures: frames.map((frame) => {
      const className = classNames.get(frame.class) ?? frame.class;
      const midHex = rgbToHex(CLASS_PALETTE_LUTS[frame.class].midtone);
      return {
        id: frame.id,
        name: frame.name,
        classId: frame.class,
        casteName: className,
        rig: frame.rig,
        targetFrameSize: { width: 128, height: 128 },
        targetSheetSize: { width: 512, height: 128 },
        normalMapBaking: true,
        defaultParts: Object.fromEntries(
          Object.entries(frame.partPools).map(([slot, list]) => [slot, list[0] ?? '']),
        ),
        prompt: buildCreaturePrompt(frame, className, midHex),
      };
    }),
    modularParts: parts.map((part) => {
      const className = classNames.get(part.class) ?? part.class;
      return {
        id: part.id,
        name: part.name,
        slot: part.slot,
        classId: part.class,
        casteName: className,
        shape: part.art.shape,
        accentHex: part.art.accent ?? null,
        pivotAnchor: SHARED_PIVOT_ANCHORS[part.slot],
        normalMapBaking: true,
        targetSheetSize: { width: 512, height: 128 },
        prompt: buildPartPrompt(part, className),
      };
    }),
  };

  const fullOut = path.resolve(outPath);
  fs.mkdirSync(path.dirname(fullOut), { recursive: true });
  fs.writeFileSync(fullOut, `${JSON.stringify(manifest, null, 2)}\n`, 'utf8');
  console.log(
    `generate:manifest ok (${manifest.creatures.length} creatures, ${manifest.modularParts.length} parts -> ${outPath})`,
  );
}

const isEntrypoint =
  process.argv[1] !== undefined &&
  path.resolve(process.argv[1]) === path.resolve('tools/generate-redesign-manifest.ts');

if (isEntrypoint) {
  generateRedesignManifest();
}
