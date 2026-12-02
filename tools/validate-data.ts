import fs from 'node:fs';
import path from 'node:path';
import { z } from 'zod';

export const StringTableSchema = z.record(
  z.string().min(1),
  z.string().min(1),
);

export const MetaSchema = z.object({
  canonVersion: z.number().int().min(0),
  placeholder: z.boolean(),
  placeholderKeys: z.array(z.string().min(1)),
});

export interface DataValidationResult {
  stringCount: number;
  placeholderCount: number;
  canonVersion: number;
}

export function validateDataDir(dataDir: string): DataValidationResult {
  const stringsPath = path.join(dataDir, 'strings', 'en.json');
  const metaPath = path.join(dataDir, 'meta.json');

  const rawStrings = JSON.parse(fs.readFileSync(stringsPath, 'utf8')) as unknown;
  const strings = StringTableSchema.parse(rawStrings);

  const rawMeta = JSON.parse(fs.readFileSync(metaPath, 'utf8')) as unknown;
  const meta = MetaSchema.parse(rawMeta);

  for (const key of meta.placeholderKeys) {
    if (!(key in strings)) {
      throw new Error(`Missing placeholder key in en.json: ${key}`);
    }
  }

  return {
    stringCount: Object.keys(strings).length,
    placeholderCount: meta.placeholderKeys.length,
    canonVersion: meta.canonVersion,
  };
}

const isEntrypoint =
  process.argv[1] !== undefined &&
  path.resolve(process.argv[1]) === path.resolve('tools/validate-data.ts');

if (isEntrypoint) {
  const summary = validateDataDir(path.resolve('src/data'));
  console.log(
    `validate:data ok (${summary.stringCount} strings, ${summary.placeholderCount} placeholders, canonVersion=${summary.canonVersion})`,
  );
}
