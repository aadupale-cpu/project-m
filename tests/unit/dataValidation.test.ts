import fs from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { validateDataDir } from '../../tools/validate-data';

describe('data validation', () => {
  it('validates src/data strings and placeholder metadata', () => {
    const result = validateDataDir(path.resolve('src/data'));
    expect(result.stringCount).toBeGreaterThan(10);
    expect(result.canonVersion).toBe(1);
    expect(result.placeholderCount).toBeGreaterThan(0);

    const compiledPath = path.resolve('src/data/story/.compiled');
    const compiled = JSON.parse(fs.readFileSync(compiledPath, 'utf8')) as {
      canonVersion: number;
    };
    expect(compiled.canonVersion).toBe(result.canonVersion);
  });
});
