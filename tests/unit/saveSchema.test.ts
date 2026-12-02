import { describe, expect, it } from 'vitest';
import {
  computeSaveChecksum,
  createEmptySave,
  isValidSaveFile,
  migrateSaveFile,
  parseSaveEnvelope,
  SAVE_SCHEMA_VERSION,
  serializeSaveEnvelope,
} from '../../src/core/saveSchema';

describe('saveSchema', () => {
  it('creates a valid empty save with deterministic checksum', () => {
    const save = createEmptySave(1700000000000, 'Aster');
    expect(save.schemaVersion).toBe(SAVE_SCHEMA_VERSION);
    expect(save.player.name).toBe('Aster');
    expect(isValidSaveFile(save)).toBe(true);
    expect(computeSaveChecksum(save)).toBe(computeSaveChecksum(save));
  });

  it('round-trips serialized envelopes and rejects tampered checksums', () => {
    const save = createEmptySave(1700000000000);
    const json = serializeSaveEnvelope(save);
    const parsed = parseSaveEnvelope(json);
    expect(parsed).toEqual(save);

    const tampered = json.replace('"day": 1', '"day": 99');
    expect(parseSaveEnvelope(tampered)).toBeNull();
    expect(parseSaveEnvelope('not-json')).toBeNull();
  });

  it('rejects unsupported schema versions during migration', () => {
    const save = createEmptySave(1700000000000);
    expect(migrateSaveFile(save)).toEqual(save);
    expect(migrateSaveFile({ ...save, schemaVersion: 999 })).toBeNull();
    expect(migrateSaveFile({ ...save, schemaVersion: 0 })).toBeNull();
    expect(migrateSaveFile(null)).toBeNull();
  });
});
