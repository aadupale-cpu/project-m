import { describe, expect, it } from 'vitest';
import enStrings from '../../src/data/strings/en.json';
import { formatString, getString, isStringTable } from '../../src/core/strings';

describe('strings helpers', () => {
  it('validates string tables', () => {
    expect(isStringTable(enStrings)).toBe(true);
    expect(isStringTable({ '': 'bad' })).toBe(false);
    expect(isStringTable({ ok: 123 })).toBe(false);
    expect(isStringTable(['a'])).toBe(false);
    expect(isStringTable(null)).toBe(false);
  });

  it('resolves existing keys and marks missing keys', () => {
    expect(getString(enStrings, 'app.title')).toBe('Project Menagerie');
    expect(getString(enStrings, 'missing.key')).toBe('[missing:missing.key]');
  });

  it('formats template placeholders safely', () => {
    const out = formatString('Day {day} - {name}', { day: 3, name: 'Kai' });
    expect(out).toBe('Day 3 - Kai');
    expect(formatString('Keep {unknown}', { day: 1 })).toBe('Keep {unknown}');
  });
});
