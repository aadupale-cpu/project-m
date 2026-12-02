import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { validateDataDir } from '../../tools/validate-data';

describe('data validation', () => {
  it('validates src/data strings and placeholder metadata', () => {
    const result = validateDataDir(path.resolve('src/data'));
    expect(result.stringCount).toBeGreaterThan(10);
    expect(result.canonVersion).toBe(0);
    expect(result.placeholderCount).toBeGreaterThan(0);
  });
});
