import fs from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { loadStarterRegistry } from '../../src/data/combat/bundle';
import { validateDataDir } from '../../tools/validate-data';

describe('data validation', () => {
  it('validates src/data strings, combat data, world canon, and placeholder metadata', () => {
    const result = validateDataDir(path.resolve('src/data'));
    expect(result.stringCount).toBeGreaterThan(10);
    expect(result.canonVersion).toBe(3);
    expect(result.worldYear).toBe(3337);
    expect(result.placeholderCount).toBeGreaterThan(0);
    expect(result.frames).toBe(6);
    expect(result.parts).toBe(36);
    expect(result.cards).toBe(24);
    expect(result.passives).toBe(12);

    const compiledPath = path.resolve('src/data/story/.compiled');
    const compiled = JSON.parse(fs.readFileSync(compiledPath, 'utf8')) as {
      canonVersion: number;
    };
    expect(compiled.canonVersion).toBe(result.canonVersion);

    const registry = loadStarterRegistry();
    expect(registry.classesById.size).toBe(6);
    expect(registry.statusesById.size).toBe(7);
  });
});
